using System;
using UnityEngine;

namespace FutureCommunity.Robots
{
    /// <summary>配送车运行状态。</summary>
    public enum DeliveryRobotStatus
    {
        Idle,
        Loading,
        Driving,
        Dispatching,
        Returning,
        Charging
    }

    /// <summary>
    /// 一个可开合的货舱机构：铰链门、滑出抽屉、升降尾板都共用这一套数据。
    /// 关闭姿态直接读取场景里的初始局部变换，打开时叠加旋转与位移。
    /// </summary>
    [Serializable]
    public class RobotMechanism
    {
        [Tooltip("名称，仅用于调试")]
        public string label;

        [Tooltip("机构枢轴：门铰链、抽屉根节点或尾板枢轴")]
        public Transform pivot;

        [Tooltip("打开时相对关闭姿态再旋转的角度")]
        public Vector3 openEuler;

        [Tooltip("打开时相对关闭姿态的位移（米）")]
        public Vector3 openOffset;

        private Vector3 _closedPosition;
        private Quaternion _closedRotation;
        private bool _captured;

        public void Capture()
        {
            if (_captured || pivot == null)
            {
                return;
            }

            _closedPosition = pivot.localPosition;
            _closedRotation = pivot.localRotation;
            _captured = true;
        }

        public void Apply(float t)
        {
            if (pivot == null)
            {
                return;
            }

            Capture();
            pivot.localRotation = _closedRotation * Quaternion.Euler(openEuler * t);
            pivot.localPosition = _closedPosition + openOffset * t;
        }
    }

    /// <summary>
    /// 配送机器人车体控制器（系列通用）。
    /// 车轮、货舱机构、制冷风扇、无人机平台都是可选引用：
    /// 某一型号没有对应部件时留空即可，不影响其它动画。
    /// </summary>
    [DisallowMultipleComponent]
    public class DeliveryRobotController : MonoBehaviour
    {
        [Header("车轮")]
        [Tooltip("滚动轮（绕本地 X 轴旋转）")]
        public Transform[] spinWheels;
        [Tooltip("转向轮（绕本地 Y 轴旋转）")]
        public Transform[] steerWheels;
        public float wheelRadius = 0.17f;
        public float acceleration = 2.4f;
        public float steerRate = 110f;

        [Header("货舱机构")]
        [Tooltip("双开门、单开门、抽屉、尾板等，统一按 0–1 进度开合")]
        public RobotMechanism[] cargoMechanisms;
        public Transform parcel;
        public float cargoDuration = 0.8f;

        [Header("冷链")]
        [Tooltip("制冷风扇枢轴（绕本地 Z 轴旋转）")]
        public Transform[] coolingFans;
        public float fanSpeed = 720f;

        [Header("无人机平台")]
        public Transform clampLeft;
        public Transform clampRight;
        public DeliveryDroneController drone;

        [Header("状态灯")]
        public Renderer[] statusLamps;
        public Color idleColor = new Color(0.80f, 0.94f, 1f);
        public Color drivingColor = new Color(0.10f, 0.80f, 1f);
        public Color dispatchColor = new Color(0.35f, 1f, 0.62f);
        public float lampIntensity = 4f;

        [Header("运动参数")]
        public float maxSpeed = 2.6f;
        public float maxSteerAngle = 32f;

        private float _speed;
        private float _targetSpeed;
        private float _steer;
        private float _targetSteer;
        private float _spinAngle;
        private float _cargoT;
        private float _cargoTarget;
        private float _clampT;
        private float _clampTarget;
        private float _fanAngle;
        private DeliveryRobotStatus _status = DeliveryRobotStatus.Idle;
        private MaterialPropertyBlock _block;

        /// <summary>当前运动速度（m/s），负值为倒车。</summary>
        public float Speed => _speed;
        /// <summary>当前前轮转角（度）。</summary>
        public float Steer => _steer;
        /// <summary>当前状态。</summary>
        public DeliveryRobotStatus Status => _status;
        /// <summary>货舱开启进度 0–1。</summary>
        public float CargoOpenAmount => _cargoT;

        private void Awake()
        {
            if (parcel != null)
            {
                parcel.gameObject.SetActive(false);
            }

            if (cargoMechanisms != null)
            {
                for (int i = 0; i < cargoMechanisms.Length; i++)
                {
                    cargoMechanisms[i].Capture();
                }
            }

            ApplyStatusLamp();
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            _speed = Mathf.MoveTowards(_speed, _targetSpeed, acceleration * dt);
            _steer = Mathf.MoveTowards(_steer, _targetSteer, steerRate * dt);

            // 车轮滚动：角速度 = 线速度 / 半径
            _spinAngle += _speed / Mathf.Max(0.01f, wheelRadius) * Mathf.Rad2Deg * dt;
            _spinAngle = Mathf.Repeat(_spinAngle, 360f);

            if (spinWheels != null)
            {
                for (int i = 0; i < spinWheels.Length; i++)
                {
                    Transform wheel = spinWheels[i];
                    if (wheel != null)
                    {
                        wheel.localRotation = Quaternion.Euler(_spinAngle, 0f, 0f);
                    }
                }
            }

            if (steerWheels != null)
            {
                for (int i = 0; i < steerWheels.Length; i++)
                {
                    Transform wheel = steerWheels[i];
                    if (wheel != null)
                    {
                        wheel.localRotation = Quaternion.Euler(0f, _steer, 0f);
                    }
                }
            }

            // 货舱机构
            _cargoT = Mathf.MoveTowards(_cargoT, _cargoTarget, dt / Mathf.Max(0.05f, cargoDuration));
            float eased = Mathf.SmoothStep(0f, 1f, _cargoT);

            if (cargoMechanisms != null)
            {
                for (int i = 0; i < cargoMechanisms.Length; i++)
                {
                    cargoMechanisms[i].Apply(eased);
                }
            }

            if (parcel != null)
            {
                // 只在"正在打开"时显示包裹；关门指令一下达就立即收起
                bool showParcel = _cargoTarget > 0.5f && _cargoT > 0.35f;
                if (parcel.gameObject.activeSelf != showParcel)
                {
                    parcel.gameObject.SetActive(showParcel);
                }
            }

            // 冷链风扇持续转动
            if (coolingFans != null && coolingFans.Length > 0)
            {
                _fanAngle = Mathf.Repeat(_fanAngle + fanSpeed * dt, 360f);
                for (int i = 0; i < coolingFans.Length; i++)
                {
                    Transform fan = coolingFans[i];
                    if (fan != null)
                    {
                        fan.localRotation = Quaternion.Euler(0f, 0f, _fanAngle);
                    }
                }
            }

            // 无人机平台夹爪：起飞前向外张开
            _clampT = Mathf.MoveTowards(_clampT, _clampTarget, dt / 0.55f);
            float clampAngle = Mathf.SmoothStep(0f, 1f, _clampT) * 64f;
            if (clampLeft != null)
            {
                clampLeft.localRotation = Quaternion.Euler(0f, 0f, clampAngle);
            }

            if (clampRight != null)
            {
                clampRight.localRotation = Quaternion.Euler(0f, 0f, -clampAngle);
            }

            if (_status == DeliveryRobotStatus.Driving && Mathf.Abs(_speed) < 0.05f)
            {
                SetStatus(DeliveryRobotStatus.Idle);
            }
        }

        /// <summary>设置目标速度与转向角（m/s、度）。</summary>
        public void SetDrive(float speed, float steer)
        {
            _targetSpeed = Mathf.Clamp(speed, -maxSpeed, maxSpeed);
            _targetSteer = Mathf.Clamp(steer, -maxSteerAngle, maxSteerAngle);

            if (Mathf.Abs(_targetSpeed) > 0.05f)
            {
                SetStatus(DeliveryRobotStatus.Driving);
            }
        }

        /// <summary>目标速度归零（车轮仍会随惯性减速）。</summary>
        public void Brake()
        {
            _targetSpeed = 0f;
        }

        /// <summary>打开全部货舱机构，并显示包裹。</summary>
        public void OpenCargo()
        {
            _cargoTarget = 1f;
            SetStatus(DeliveryRobotStatus.Loading);
        }

        /// <summary>关闭全部货舱机构并收起包裹。</summary>
        public void CloseCargo()
        {
            _cargoTarget = 0f;
            SetStatus(DeliveryRobotStatus.Idle);
        }

        /// <summary>张开平台夹爪并派出无人机。</summary>
        public void DispatchDrone()
        {
            if (drone == null)
            {
                return;
            }

            _clampTarget = 1f;
            if (!drone.IsAirborne)
            {
                drone.Launch();
            }

            SetStatus(DeliveryRobotStatus.Dispatching);
        }

        /// <summary>召回无人机并重新夹紧。</summary>
        public void RecallDrone()
        {
            if (drone == null)
            {
                return;
            }

            drone.Recall();
            _clampTarget = 0f;
            SetStatus(DeliveryRobotStatus.Returning);
        }

        /// <summary>切换状态灯颜色。</summary>
        public void SetStatus(DeliveryRobotStatus status)
        {
            if (_status == status)
            {
                return;
            }

            _status = status;
            ApplyStatusLamp();
        }

        /// <summary>编辑器预览用：不进入 Play Mode 也能摆出开舱/悬停姿态。</summary>
        public void EditorPreview(bool cargoOpen, bool droneAirborne)
        {
            _cargoTarget = cargoOpen ? 1f : 0f;
            _cargoT = _cargoTarget;

            if (cargoMechanisms != null)
            {
                for (int i = 0; i < cargoMechanisms.Length; i++)
                {
                    cargoMechanisms[i].Apply(_cargoT);
                }
            }

            if (parcel != null)
            {
                parcel.gameObject.SetActive(cargoOpen);
            }

            _clampTarget = droneAirborne ? 1f : 0f;
            _clampT = _clampTarget;

            if (clampLeft != null)
            {
                clampLeft.localRotation = Quaternion.Euler(0f, 0f, _clampT * 64f);
            }

            if (clampRight != null)
            {
                clampRight.localRotation = Quaternion.Euler(0f, 0f, -_clampT * 64f);
            }

            if (drone != null)
            {
                drone.EditorPreview(droneAirborne, 24f);
            }
        }

        private void ApplyStatusLamp()
        {
            if (statusLamps == null || statusLamps.Length == 0)
            {
                return;
            }

            Color color;
            switch (_status)
            {
                case DeliveryRobotStatus.Driving:
                case DeliveryRobotStatus.Returning:
                    color = drivingColor;
                    break;
                case DeliveryRobotStatus.Dispatching:
                    color = dispatchColor;
                    break;
                default:
                    color = idleColor;
                    break;
            }

            if (_block == null)
            {
                _block = new MaterialPropertyBlock();
            }

            for (int i = 0; i < statusLamps.Length; i++)
            {
                Renderer lamp = statusLamps[i];
                if (lamp == null)
                {
                    continue;
                }

                lamp.GetPropertyBlock(_block);
                _block.SetColor("_EmissionColor", color * lampIntensity);
                lamp.SetPropertyBlock(_block);
            }
        }

        [ContextMenu("测试/打开货舱")]
        private void TestOpenCargo()
        {
            OpenCargo();
        }

        [ContextMenu("测试/关闭货舱")]
        private void TestCloseCargo()
        {
            CloseCargo();
        }

        [ContextMenu("测试/派出无人机")]
        private void TestDispatchDrone()
        {
            DispatchDrone();
        }

        [ContextMenu("测试/召回无人机")]
        private void TestRecallDrone()
        {
            RecallDrone();
        }
    }
}
