using UnityEngine;

namespace FutureCommunity.Traffic
{
    /// <summary>
    /// 车辆纵向速度控制：只处理油门/刹车带来的加减速，
    /// 目标速度由驾驶决策层给出。
    /// </summary>
    [DisallowMultipleComponent]
    public class VehicleMotor : MonoBehaviour
    {
        [Header("动力参数")]
        [Tooltip("最高速度（m/s）")]
        public float maxSpeed = 11f;

        [Tooltip("加速度（m/s²）")]
        public float acceleration = 3.5f;

        [Tooltip("常用制动减速度（m/s²）")]
        public float brakeDeceleration = 6f;

        [Tooltip("停车时允许的微小速度")]
        public float stopThreshold = 0.05f;

        private float _targetSpeed;
        private float _speed;

        /// <summary>当前实际速度（m/s）。</summary>
        public float Speed => _speed;

        /// <summary>制动减速度，供驾驶层估算刹车距离。</summary>
        public float BrakeDeceleration => Mathf.Max(0.1f, brakeDeceleration);

        /// <summary>驾驶层下发的目标速度（m/s）。</summary>
        public float TargetSpeed
        {
            get => _targetSpeed;
            set => _targetSpeed = Mathf.Clamp(value, 0f, maxSpeed);
        }

        private void Update()
        {
            Apply(Time.deltaTime);
        }

        /// <summary>
        /// 推进一帧速度。加速用 acceleration、减速用 brakeDeceleration，
        /// 速度平滑变化，不会瞬间跳变。
        /// </summary>
        public void Apply(float deltaTime)
        {
            float rate = _targetSpeed > _speed ? acceleration : brakeDeceleration;
            _speed = Mathf.MoveTowards(_speed, _targetSpeed, rate * deltaTime);

            if (_speed < stopThreshold && _targetSpeed < stopThreshold)
            {
                _speed = 0f;
            }
        }

        /// <summary>按加速度估算从当前速度刹停所需距离。</summary>
        public float EstimateBrakingDistance(float targetSpeed = 0f)
        {
            float delta = Mathf.Max(0f, _speed - targetSpeed);
            return delta * delta / (2f * BrakeDeceleration);
        }
    }
}
