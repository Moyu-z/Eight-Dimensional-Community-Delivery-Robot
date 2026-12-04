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
        Returning
    }

    /// <summary>
    /// 小车 + 无人机协作配送机器人的车体控制器。
    /// 负责车轮滚动与转向、货柜双开门、无人机停机平台夹爪、状态灯，
    /// 并把起降指令转发给 <see cref="DeliveryDroneController"/>。
    /// 所有动画都由运行时插值驱动，不需要 Animation Clip。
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

        [Header("货柜")]
        public Transform cargoDoorLeft;
        public Transform cargoDoorRight;
        public Transform parcel;
        public float doorOpenAngle = 105f;
        public float doorDuration = 0.75f;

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
        private float _doorT;
        private float _doorTarget;
        private float _clampT;
        private float _clampTarget;
        private DeliveryRobotStatus _status = DeliveryRobotStatus.Idle;
        private MaterialPropertyBlock _block;

        /// <summary>当前运动速度（m/s），负值为倒车。</summary>
        public float Speed => _speed;
        /// <summary>当前前轮转角（度）。</summary>
        public float Steer => _steer;
        /// <summary>当前状态。</summary>
        public DeliveryRobotStatus Status => _status;
        /// <summary>货柜门开启进度 0–1。</summary>
        public float CargoOpenAmount => _doorT;

        private void Awake()
        {
            if (parcel != null)
            {
                parcel.gameObject.SetActive(false);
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

            // 货柜双开门
            _doorT = Mathf.MoveTowards(_doorT, _doorTarget, dt / Mathf.Max(0.05f, doorDuration));
            float doorAngle = Mathf.SmoothStep(0f, 1f, _doorT) * doorOpenAngle;
            if (cargoDoorLeft != null)
            {
                cargoDoorLeft.localRotation = Quaternion.Euler(0f, doorAngle, 0f);
            }

            if (cargoDoorRight != null)
            {
                cargoDoorRight.localRotation = Quaternion.Euler(0f, -doorAngle, 0f);
            }

            if (parcel != null)
            {
                // 只在"正在打开"时显示包裹；关门指令一下达就立即收起
                bool showParcel = _doorTarget > 0.5f && _doorT > 0.35f;
                if (parcel.gameObject.activeSelf != showParcel)
                {
                    parcel.gameObject.SetActive(showParcel);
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

        /// <summary>设置目标速度与转向角（m/s、度）。速度会自动限幅并缓动。</summary>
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

        /// <summary>打开后部货柜双开门，并弹出包裹。</summary>
        public void OpenCargo()
        {
            _doorTarget = 1f;
            SetStatus(DeliveryRobotStatus.Loading);
        }

        /// <summary>关闭货柜门并收起包裹。</summary>
        public void CloseCargo()
        {
            _doorTarget = 0f;
            SetStatus(DeliveryRobotStatus.Idle);
        }

        /// <summary>张开平台夹爪并派出无人机。</summary>
        public void DispatchDrone()
        {
            _clampTarget = 1f;
            if (drone != null && !drone.IsAirborne)
            {
                drone.Launch();
            }

            SetStatus(DeliveryRobotStatus.Dispatching);
        }

        /// <summary>召回无人机并重新夹紧。</summary>
        public void RecallDrone()
        {
            if (drone != null)
            {
                drone.Recall();
            }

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

        /// <summary>
        /// 编辑器预览用：不进入 Play Mode 也能摆出"开柜/无人机悬停"的姿态。
        /// </summary>
        public void EditorPreview(bool cargoOpen, bool droneAirborne)
        {
            _doorTarget = cargoOpen ? 1f : 0f;
            _doorT = _doorTarget;
            float angle = cargoOpen ? doorOpenAngle : 0f;
            if (cargoDoorLeft != null)
            {
                cargoDoorLeft.localRotation = Quaternion.Euler(0f, angle, 0f);
            }

            if (cargoDoorRight != null)
            {
                cargoDoorRight.localRotation = Quaternion.Euler(0f, -angle, 0f);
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

        [ContextMenu("测试/打开货柜")]
        private void TestOpenCargo()
        {
            OpenCargo();
        }

        [ContextMenu("测试/关闭货柜")]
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
