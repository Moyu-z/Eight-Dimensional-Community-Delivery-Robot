using System;
using UnityEngine;

namespace FutureCommunity.Traffic
{
    /// <summary>
    /// 路线上的一个停车点：车辆沿路线前进到该距离时，
    /// 若对应轴向不是绿灯，就需要在停车线前减速停住。
    /// </summary>
    [Serializable]
    public class RouteStop
    {
        [Tooltip("沿路线的距离（米）")]
        public float distance;

        [Tooltip("该停车点受哪个轴向的信号控制")]
        public TrafficAxis axis;

        [Tooltip("该停车点对应的转向：直行 / 左转 / 右转")]
        public TrafficMovement movement = TrafficMovement.Straight;

        public RouteStop()
        {
        }

        public RouteStop(float distance, TrafficAxis axis, TrafficMovement movement = TrafficMovement.Straight)
        {
            this.distance = distance;
            this.axis = axis;
            this.movement = movement;
        }
    }

    /// <summary>
    /// 一条车道中心线：只负责几何采样与速度上限，不处理信号和驾驶决策。
    /// 路径点使用本地坐标，路线物体放在世界原点即可直接当世界坐标用。
    /// </summary>
    [DisallowMultipleComponent]
    public class LaneRoute : MonoBehaviour
    {
        [Tooltip("车道中心线的路径点（本地坐标，按行驶方向排列）")]
        public Vector3[] points = Array.Empty<Vector3>();

        [Tooltip("该车道的限速（m/s）")]
        public float speedLimit = 8f;

        [Tooltip("沿线的信号停车点")]
        public RouteStop[] stops = Array.Empty<RouteStop>();

        [Tooltip("走到终点后是否从起点循环，形成持续车流")]
        public bool loopRoute;

        private float[] _cumulative = Array.Empty<float>();

        /// <summary>整条路线的长度（米）。</summary>
        public float Length { get; private set; }

        private void Awake()
        {
            Rebuild();
        }

        private void OnValidate()
        {
            Rebuild();
        }

        /// <summary>根据路径点重算累计长度。</summary>
        public void Rebuild()
        {
            if (points == null || points.Length < 2)
            {
                Length = 0f;
                _cumulative = Array.Empty<float>();
                return;
            }

            _cumulative = new float[points.Length];
            _cumulative[0] = 0f;
            for (int i = 1; i < points.Length; i++)
            {
                _cumulative[i] = _cumulative[i - 1] + Vector3.Distance(points[i - 1], points[i]);
            }

            Length = _cumulative[_cumulative.Length - 1];
        }

        /// <summary>按行驶距离采样位置与朝向。</summary>
        public void Sample(float distance, out Vector3 position, out Vector3 forward)
        {
            if (points == null || points.Length < 2)
            {
                position = transform.position;
                forward = transform.forward;
                return;
            }

            distance = Mathf.Clamp(distance, 0f, Length);

            for (int i = 1; i < points.Length; i++)
            {
                if (distance > _cumulative[i])
                {
                    continue;
                }

                float segment = _cumulative[i] - _cumulative[i - 1];
                float t = segment <= 0.0001f ? 0f : (distance - _cumulative[i - 1]) / segment;
                Vector3 a = transform.TransformPoint(points[i - 1]);
                Vector3 b = transform.TransformPoint(points[i]);
                position = Vector3.Lerp(a, b, t);
                forward = (b - a).normalized;
                if (forward.sqrMagnitude < 0.0001f)
                {
                    forward = transform.forward;
                }

                return;
            }

            position = transform.TransformPoint(points[points.Length - 1]);
            forward = (transform.TransformPoint(points[points.Length - 1]) - transform.TransformPoint(points[points.Length - 2])).normalized;
        }
    }
}
