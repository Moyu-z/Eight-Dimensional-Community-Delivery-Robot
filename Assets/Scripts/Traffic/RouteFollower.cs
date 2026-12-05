using UnityEngine;

namespace FutureCommunity.Traffic
{
    /// <summary>
    /// 沿 LaneRoute 推进位置。只负责"走到路线的第几米"，
    /// 不决定快慢、也不看红绿灯。
    /// </summary>
    [DisallowMultipleComponent]
    public class RouteFollower : MonoBehaviour
    {
        public LaneRoute route;

        [Tooltip("出生时位于路线上的距离")]
        public float startDistance;

        [Tooltip("车辆前保险杠到轴心的距离，用于信号停车修正")]
        public float frontOffset = 2.1f;

        private float _distance;

        /// <summary>当前沿路线走过的距离。</summary>
        public float Distance => _distance;

        /// <summary>剩余可行驶距离。</summary>
        public float Remaining => route == null ? 0f : route.Length - _distance;

        /// <summary>是否已经走到路线终点。</summary>
        public bool IsFinished => route != null && _distance >= route.Length - 0.05f;

        private void Start()
        {
            if (route == null)
            {
                enabled = false;
                return;
            }

            route.Rebuild();
            _distance = Mathf.Clamp(startDistance, 0f, route.Length);
            Apply();
        }

        /// <summary>按速度推进（米/秒）。路线允许循环时从终点回到起点。</summary>
        public void Advance(float meters)
        {
            if (route == null)
            {
                return;
            }

            _distance += Mathf.Max(0f, meters);
            if (route.loopRoute && route.Length > 0.1f && _distance > route.Length)
            {
                _distance = Mathf.Repeat(_distance, route.Length);
            }
            else
            {
                _distance = Mathf.Clamp(_distance, 0f, route.Length);
            }

            Apply();
        }

        /// <summary>把当前距离换算成世界坐标并更新朝向。</summary>
        public void Apply()
        {
            if (route == null)
            {
                return;
            }

            route.Sample(_distance, out Vector3 position, out Vector3 forward);
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
        }
    }
}
