using UnityEngine;
using FutureCommunity.Robots;

namespace FutureCommunity.Traffic
{
    /// <summary>
    /// 车辆驾驶决策：根据限速、信号灯、前车距离和路线终点，
    /// 算出一个目标速度交给 VehicleMotor，再由 RouteFollower 推进位置。
    /// 只做决策，不做速度积分，也不直接改位置。
    /// </summary>
    [DisallowMultipleComponent]
    public class VehicleDriver : MonoBehaviour
    {
        [Header("组件引用")]
        public RouteFollower follower;
        public VehicleMotor motor;
        public TrafficSignalBridge signals;

        [Header("跟车")]
        [Tooltip("探测前车的距离（米）")]
        public float probeDistance = 28f;

        [Tooltip("停车后与前车保留的净距（米）")]
        public float followingGap = 3.5f;

        [Tooltip("参与跟车探测的层")]
        public LayerMask obstacleMask = ~0;

        [Header("信号灯")]
        [Tooltip("停车线前额外留出的距离（米）")]
        public float stopBuffer = 0.6f;

        [Tooltip("黄灯时若已进入该距离内则继续通过")]
        public float yellowCommitDistance = 2.5f;

        private void Update()
        {
            if (follower == null || motor == null || follower.route == null)
            {
                return;
            }

            float target = follower.route.speedLimit;
            target = Mathf.Min(target, SignalSpeedLimit());
            target = Mathf.Min(target, FollowingSpeedLimit());
            if (!follower.route.loopRoute)
            {
                target = Mathf.Min(target, RouteEndSpeedLimit());
            }

            motor.TargetSpeed = target;
            motor.Apply(Time.deltaTime);
            follower.Advance(motor.Speed * Time.deltaTime);
        }

        /// <summary>红灯 / 黄灯时把目标速度压到"能在停车线前停住"的值。</summary>
        private float SignalSpeedLimit()
        {
            if (signals == null)
            {
                return float.PositiveInfinity;
            }

            float limit = float.PositiveInfinity;
            float traveled = follower.Distance;

            foreach (RouteStop stop in follower.route.stops)
            {
                if (stop == null)
                {
                    continue;
                }

                float toStopCenter = stop.distance - traveled;
                if (toStopCenter < -1f)
                {
                    continue; // 已经越过停车线
                }

                TrafficLightState state = signals.GetState(stop.axis, stop.movement);

                // 借道左转：单车道断面没有专用左转车道，左转车在直行绿灯、
                // 且前方对向车道没有来车时，借空隙完成左转，避免堵死直行车道。
                if (state == TrafficLightState.Red &&
                    stop.movement == TrafficMovement.Left &&
                    signals.GetState(stop.axis, TrafficMovement.Straight) == TrafficLightState.Green &&
                    LeftTurnGapClear())
                {
                    continue;
                }

                if (state == TrafficLightState.Green)
                {
                    continue;
                }

                if (state == TrafficLightState.Yellow && toStopCenter < yellowCommitDistance)
                {
                    continue; // 黄灯时已经太近，安全通过
                }

                float gap = Mathf.Max(0f, toStopCenter - follower.frontOffset - stopBuffer);
                float allowed = Mathf.Sqrt(2f * motor.BrakeDeceleration * gap);
                limit = Mathf.Min(limit, allowed);
            }

            return limit;
        }

        /// <summary>
        /// 根据前方车辆距离限制目标速度，保证不会追尾。
        /// 只把带 VehicleDriver 的碰撞体当作前车，避免把桥头、路灯等
        /// 静态物体误判成障碍而停在路中间。
        /// </summary>
        private float FollowingSpeedLimit()
        {
            Vector3 origin = transform.position
                              + Vector3.up * 1.0f
                              + transform.forward * (follower.frontOffset + 0.8f);
            Vector3 halfExtents = new Vector3(0.75f, 0.4f, 0.5f);

            RaycastHit[] hits = Physics.BoxCastAll(origin, halfExtents, transform.forward,
                transform.rotation, probeDistance, obstacleMask, QueryTriggerInteraction.Ignore);

            float nearest = float.PositiveInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider collider = hits[i].collider;
                if (collider == null)
                {
                    continue;
                }

                // 只把车辆和配送机器人当作前方障碍，静态场景不参与跟车。
                bool isVehicle = collider.GetComponentInParent<VehicleDriver>() != null;
                bool isRobot = collider.GetComponentInParent<DeliveryRobotController>() != null;
                if (!isVehicle && !isRobot)
                {
                    continue;
                }

                if (hits[i].distance < nearest)
                {
                    nearest = hits[i].distance;
                }
            }

            if (float.IsPositiveInfinity(nearest))
            {
                return float.PositiveInfinity;
            }

            float gap = Mathf.Max(0f, nearest - followingGap);
            return Mathf.Sqrt(2f * motor.BrakeDeceleration * gap);
        }

        /// <summary>检查左转前方（含对向车道）是否没有来车，用于借道左转。</summary>
        private bool LeftTurnGapClear()
        {
            Vector3 center = transform.position + transform.forward * 13f - transform.right * 4f;
            Collider[] hits = Physics.OverlapBox(center, new Vector3(5.5f, 1.5f, 13f),
                Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits.Length; i++)
            {
                VehicleDriver other = hits[i].GetComponentInParent<VehicleDriver>();
                if (other != null && other != this)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>接近路线终点时平滑刹停，避免冲出车道。</summary>
        private float RouteEndSpeedLimit()
        {
            float remaining = follower.Remaining;
            return Mathf.Sqrt(2f * motor.BrakeDeceleration * Mathf.Max(0f, remaining));
        }
    }
}
