using UnityEngine;

namespace FutureCommunity.Robots
{
    /// <summary>
    /// 配送无人机控制器：四桨反转、起飞加速、悬停浮动、返航降落。
    /// 无人机是车顶停机平台上的子物体，所有动画都在本地空间完成。
    /// </summary>
    [DisallowMultipleComponent]
    public class DeliveryDroneController : MonoBehaviour
    {
        [Header("螺旋桨")]
        [Tooltip("四个螺旋桨枢轴，相邻两个反向旋转")]
        public Transform[] propellers;
        [Tooltip("额定转速（度/秒）")]
        public float propellerSpeed = 1900f;
        public float propellerAccel = 2600f;

        [Header("起降")]
        [Tooltip("机体质心所在根节点，用于悬停时的轻微倾斜")]
        public Transform tiltRoot;
        public float launchHeight = 1.30f;
        public float ascendSpeed = 1.00f;
        public float hoverAmplitude = 0.045f;
        public float hoverFrequency = 0.85f;
        public float spoolTime = 0.45f;

        [Header("指示灯")]
        public Renderer[] beacons;
        public float beaconIntensity = 4f;

        private enum FlightState
        {
            Docked,
            Spooling,
            Ascending,
            Hovering,
            Descending,
            Landing
        }

        private FlightState _state = FlightState.Docked;
        private float _propSpeed;
        private float _propTarget;
        private float _altitude;
        private float _altTarget;
        private float _spoolTimer;
        private float _spin;
        private float _time;
        private Vector3 _restLocalPosition;
        private bool _restCaptured;
        private MaterialPropertyBlock _block;

        private static readonly Color AirborneColor = new Color(0.25f, 1f, 0.70f);
        private static readonly Color DockedColor = new Color(0.10f, 0.55f, 1f);

        /// <summary>是否在空中（起飞或悬停）。</summary>
        public bool IsAirborne => _state == FlightState.Ascending || _state == FlightState.Hovering;
        /// <summary>当前离停机平台的相对高度（m）。</summary>
        public float Altitude => _altitude;

        private void Awake()
        {
            CaptureRestPosition();
            ApplyBeacon(DockedColor);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _time += dt;

            _propSpeed = Mathf.MoveTowards(_propSpeed, _propTarget, propellerAccel * dt);
            _spin = Mathf.Repeat(_spin + _propSpeed * dt, 360f);

            if (propellers != null)
            {
                for (int i = 0; i < propellers.Length; i++)
                {
                    Transform propeller = propellers[i];
                    if (propeller == null)
                    {
                        continue;
                    }

                    // 相邻螺旋桨反向旋转，抵消反扭矩
                    float direction = (i % 2 == 0) ? 1f : -1f;
                    propeller.localRotation = Quaternion.Euler(0f, _spin * direction, 0f);
                }
            }

            switch (_state)
            {
                case FlightState.Spooling:
                    _spoolTimer += dt;
                    if (_spoolTimer >= spoolTime)
                    {
                        _state = FlightState.Ascending;
                        _altTarget = launchHeight;
                    }

                    break;

                case FlightState.Ascending:
                    _altitude = Mathf.MoveTowards(_altitude, _altTarget, ascendSpeed * dt);
                    if (Mathf.Abs(_altitude - _altTarget) < 0.01f)
                    {
                        _state = FlightState.Hovering;
                        ApplyBeacon(AirborneColor);
                    }

                    break;

                case FlightState.Hovering:
                    _altitude = launchHeight + Mathf.Sin(_time * hoverFrequency * Mathf.PI * 2f) * hoverAmplitude;
                    break;

                case FlightState.Descending:
                    _altitude = Mathf.MoveTowards(_altitude, 0f, ascendSpeed * 0.85f * dt);
                    if (_altitude <= 0.005f)
                    {
                        _altitude = 0f;
                        _state = FlightState.Landing;
                        _propTarget = 0f;
                        ApplyBeacon(DockedColor);
                    }

                    break;

                case FlightState.Landing:
                    _altitude = Mathf.MoveTowards(_altitude, 0f, ascendSpeed * dt);
                    if (_propSpeed < 1f)
                    {
                        _state = FlightState.Docked;
                    }

                    break;
            }

            Vector3 position = _restLocalPosition;
            position.y += _altitude;
            transform.localPosition = position;

            if (tiltRoot != null)
            {
                float tiltX = 0f;
                float tiltZ = 0f;
                if (_state == FlightState.Hovering)
                {
                    // 悬停时的轻微摇晃，避免机体完全静止
                    tiltX = Mathf.Sin(_time * 1.7f) * 1.6f;
                    tiltZ = Mathf.Cos(_time * 1.3f) * 1.2f;
                }

                Quaternion target = Quaternion.Euler(tiltX, 0f, tiltZ);
                tiltRoot.localRotation = Quaternion.Slerp(tiltRoot.localRotation, target, 1f - Mathf.Exp(-4f * dt));
            }
        }

        /// <summary>起飞：先加速螺旋桨，再垂直升到巡航高度。</summary>
        public void Launch()
        {
            if (_state == FlightState.Spooling || _state == FlightState.Ascending || _state == FlightState.Hovering)
            {
                return;
            }

            _state = FlightState.Spooling;
            _spoolTimer = 0f;
            _propTarget = propellerSpeed;
        }

        /// <summary>返航：从当前高度降回停机平台，螺旋桨随后停转。</summary>
        public void Recall()
        {
            if (_state != FlightState.Ascending && _state != FlightState.Hovering)
            {
                return;
            }

            _state = FlightState.Descending;
            _altTarget = 0f;
        }

        /// <summary>编辑器预览用：直接把无人机摆到悬停或停靠姿态。</summary>
        public void EditorPreview(bool airborne, float rotorAngle)
        {
            CaptureRestPosition();

            _state = airborne ? FlightState.Hovering : FlightState.Docked;
            _altitude = airborne ? launchHeight : 0f;
            _propTarget = _propSpeed = airborne ? propellerSpeed : 0f;
            _spin = airborne ? rotorAngle : 0f;

            Vector3 position = _restLocalPosition;
            position.y += _altitude;
            transform.localPosition = position;

            if (propellers != null)
            {
                for (int i = 0; i < propellers.Length; i++)
                {
                    Transform propeller = propellers[i];
                    if (propeller == null)
                    {
                        continue;
                    }

                    float direction = (i % 2 == 0) ? 1f : -1f;
                    propeller.localRotation = Quaternion.Euler(0f, rotorAngle * direction, 0f);
                }
            }

            if (tiltRoot != null)
            {
                tiltRoot.localRotation = airborne ? Quaternion.Euler(-4f, 0f, 6f) : Quaternion.identity;
            }

            ApplyBeacon(airborne ? AirborneColor : DockedColor);
        }

        private void CaptureRestPosition()
        {
            if (_restCaptured)
            {
                return;
            }

            _restLocalPosition = transform.localPosition;
            _restCaptured = true;
        }

        private void ApplyBeacon(Color color)
        {
            if (beacons == null || beacons.Length == 0)
            {
                return;
            }

            if (_block == null)
            {
                _block = new MaterialPropertyBlock();
            }

            for (int i = 0; i < beacons.Length; i++)
            {
                Renderer beacon = beacons[i];
                if (beacon == null)
                {
                    continue;
                }

                beacon.GetPropertyBlock(_block);
                _block.SetColor("_EmissionColor", color * beaconIntensity);
                beacon.SetPropertyBlock(_block);
            }
        }
    }
}
