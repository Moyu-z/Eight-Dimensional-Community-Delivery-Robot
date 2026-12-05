using UnityEngine;

namespace FutureCommunity.Robots
{
    /// <summary>
    /// 重载车尾板升降台：货舱打开且车已停稳时，平台先向后滑出、再降到地面、最后放下翻转小舌板，
    /// 形成上货斜面；货舱关闭或车辆起步时按相反顺序收回。
    /// 行程按平台在车体空间里的实际高度计算，换车型自动适配，不会插进地面。
    /// </summary>
    public class RobotTailLift : MonoBehaviour
    {
        [Tooltip("尾板平台枢轴（TailLift）")]
        public Transform platform;

        [Tooltip("小舌板铰链（LiftHinge）")]
        public Transform lipHinge;

        [Tooltip("读取货舱状态的控制器")]
        public DeliveryRobotController robot;

        [Header("行程")]
        [Tooltip("向后滑出的距离（米）：重载站背板离车尾只有 1 m，滑太多会插进背板")]
        public float slideOut = 0.28f;

        [Tooltip("最大下降量（米）；实际下降还会受平台离地高度限制")]
        public float dropToGround = 0.32f;

        [Tooltip("小舌板放平角度（度）")]
        public float lipAngle = 82f;

        [Header("节奏")]
        public float deploySeconds = 1.5f;
        public float stowSeconds = 1.1f;

        private Vector3 _closedPosition;
        private Quaternion _lipClosed;
        private float _t;
        private bool _captured;
        private float _groundDrop;

        public float Progress => _t;
        public bool IsDeployed => _t > 0.95f;

        private void Awake()
        {
            Capture();
        }

        /// <summary>记录收起姿态，并算出平台落到地面需要的行程。</summary>
        public void Capture()
        {
            if (_captured || platform == null)
            {
                return;
            }

            _closedPosition = platform.localPosition;
            if (lipHinge != null)
            {
                _lipClosed = lipHinge.localRotation;
            }

            float baseY = robot != null ? robot.transform.position.y : transform.position.y;
            float platformTop = platform.position.y + 0.025f;
            _groundDrop = Mathf.Clamp(platformTop - baseY, 0f, dropToGround);
            _captured = true;
        }

        private bool ShouldDeploy
        {
            get
            {
                if (robot == null)
                {
                    return false;
                }

                bool cargoOpen = robot.CargoOpenAmount > 0.6f;
                bool stopped = Mathf.Abs(robot.Speed) < 0.2f;
                return cargoOpen && stopped;
            }
        }

        private void Update()
        {
            if (platform == null)
            {
                return;
            }

            Capture();

            float step = ShouldDeploy
                ? Time.deltaTime / Mathf.Max(0.1f, deploySeconds)
                : -Time.deltaTime / Mathf.Max(0.1f, stowSeconds);

            _t = Mathf.Clamp01(_t + step);
            Apply(_t);
        }

        private void Apply(float t)
        {
            // 0–0.45 滑出，0.45–0.85 下降，0.85–1 放平小舌板
            float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.45f));
            float lower = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.45f) / 0.40f));
            float lip = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.85f) / 0.15f));

            platform.localPosition = _closedPosition +
                                     new Vector3(0f, -_groundDrop * lower, -slideOut * slide);

            if (lipHinge != null)
            {
                lipHinge.localRotation = _lipClosed * Quaternion.Euler(-lipAngle * lip, 0f, 0f);
            }
        }
    }
}
