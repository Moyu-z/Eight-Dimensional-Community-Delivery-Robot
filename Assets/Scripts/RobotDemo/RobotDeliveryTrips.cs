using FutureCommunity.Robots;
using FutureCommunity.Traffic;
using UnityEngine;

namespace FutureCommunity.Demo
{
    /// <summary>
    /// 机器人出车配送：按规划器给出的路点行驶到目标站点，开舱/派机完成交付，
    /// 再沿原路返回。过街只走人行横道，并等待机动车方向红灯。
    /// </summary>
    public class RobotDeliveryTrips : MonoBehaviour
    {
        public RobotRoutePlanner planner;
        public RobotDemoController controller;

        private CommunityTrafficSignalController _signals;

        private void Start()
        {
            _signals = Object.FindFirstObjectByType<CommunityTrafficSignalController>();
        }

        public bool IsBusy { get; private set; }
        public DeliveryRobotController Robot { get; private set; }
        public DeliveryRobotController TargetRobot { get; private set; }

        private const float Speed = 2.2f;
        private const float ArriveRadius = 0.45f;
        private const float DeliverSeconds = 3.5f;

        private Vector3[] _outbound;
        private Vector3[] _inbound;
        private float[] _outCumulative;
        private float[] _inCumulative;
        private float _outTotal;
        private float _inTotal;
        private int _index;
        private int _phase; // 0 去程，1 交付，2 返程
        private float _deliverTimer;
        private float _progress;
        private float _homeYaw;

        private void Update()
        {
            if (!IsBusy || Robot == null)
            {
                return;
            }

            if (_phase == 0)
            {
                Follow(_outbound, OnArrived);
            }
            else if (_phase == 1)
            {
                _deliverTimer += Time.deltaTime;
                _progress = Mathf.Lerp(0.45f, 0.6f, _deliverTimer / DeliverSeconds);
                controller.ReportProgress(_progress);

                if (_deliverTimer >= DeliverSeconds)
                {
                    FinishDelivery();
                }
            }
            else
            {
                Follow(_inbound, OnReturned);
            }
        }

        /// <summary>从候选机器人里按直线距离从近到远尝试派车，全部无路时返回 false。</summary>
        public bool DispatchNearest(DeliveryRobotController robot, System.Collections.Generic.List<DeliveryRobotController> candidates)
        {
            if (IsBusy || robot == null || candidates == null)
            {
                return false;
            }

            var sorted = new System.Collections.Generic.List<DeliveryRobotController>(candidates);
            sorted.Sort((a, b) =>
                (a.transform.position - robot.transform.position).sqrMagnitude
                    .CompareTo((b.transform.position - robot.transform.position).sqrMagnitude));

            for (int i = 0; i < sorted.Count; i++)
            {
                DeliveryRobotController target = sorted[i];
                if (target == null || target == robot)
                {
                    continue;
                }

                if (Dispatch(robot, target.transform.position))
                {
                    TargetRobot = target;
                    return true;
                }
            }

            return false;
        }

        /// <summary>尝试派车；没有可行路线时返回 false，由调用方回退。</summary>
        public bool Dispatch(DeliveryRobotController robot, Vector3 destination)
        {
            if (IsBusy || robot == null || planner == null)
            {
                return false;
            }

            Vector3[] route = planner.GetRoute(robot.transform.position, destination);
            if (route == null || route.Length < 2)
            {
                return false;
            }

            Robot = robot;
            _outbound = route;
            _inbound = Reverse(route);
            _outCumulative = BuildCumulative(_outbound, out _outTotal);
            _inCumulative = BuildCumulative(_inbound, out _inTotal);
            _index = 1;
            _phase = 0;
            _deliverTimer = 0f;
            _progress = 0f;
            _homeYaw = robot.transform.eulerAngles.y;
            IsBusy = true;

            controller.ReportProgress(0f);
            return true;
        }

        private void Follow(Vector3[] points, System.Action onArrive)
        {
            if (_index >= points.Length)
            {
                Robot.Brake();
                onArrive();
                return;
            }

            Vector3 position = Robot.transform.position;
            Vector3 target = points[_index];
            Vector3 to = target - position;
            to.y = 0f;
            float distance = to.magnitude;

            if (distance < ArriveRadius)
            {
                _index++;
                if (_index >= points.Length)
                {
                    Robot.Brake();
                    onArrive();
                }

                return;
            }

            Vector3 direction = to / distance;

            if (ShouldWaitForCrossing(position, target))
            {
                Robot.Brake();
                return;
            }

            Quaternion look = Quaternion.LookRotation(direction, Vector3.up);
            float turn = 1f - Mathf.Exp(-6f * Time.deltaTime);
            Robot.transform.rotation = Quaternion.Slerp(Robot.transform.rotation, look, turn);

            float signedAngle = Vector3.SignedAngle(Robot.transform.forward, direction, Vector3.up);
            Robot.SetDrive(Speed, Mathf.Clamp(signedAngle, -30f, 30f));

            float move = Mathf.Min(Speed * Time.deltaTime, distance);
            Vector3 next = position + direction * move;
            next.y = Mathf.MoveTowards(position.y, 0.34f, 2f * Time.deltaTime);
            Robot.transform.position = next;

            float[] cumulative = _phase == 0 ? _outCumulative : _inCumulative;
            float total = _phase == 0 ? _outTotal : _inTotal;
            float segStart = _index > 0 ? cumulative[_index - 1] : 0f;
            float segLength = cumulative[_index] - segStart;
            float walked = segStart + Mathf.Max(0f, segLength - distance);

            float phaseStart = _phase == 0 ? 0f : 0.6f;
            float phaseSpan = _phase == 0 ? 0.45f : 0.4f;
            _progress = phaseStart + phaseSpan * Mathf.Clamp01(walked / Mathf.Max(1f, total));
            controller.ReportProgress(_progress);
        }

        /// <summary>
        /// 过街前检查：如果下一段要进入人行横道，而该方向机动车还在绿灯，就停在横道外等待。
        /// 已经踩在横道上的话继续走完，避免停在车流里。
        /// </summary>
        private bool ShouldWaitForCrossing(Vector3 position, Vector3 target)
        {
            if (_signals == null || planner == null)
            {
                return false;
            }

            Vector2 from = new Vector2(position.x, position.z);
            Vector2 to = new Vector2(target.x, target.z);

            for (int i = 0; i < planner.Crossings.Count; i++)
            {
                RobotCrossing crossing = planner.Crossings[i];
                if (crossing.area.Contains(from))
                {
                    continue;
                }

                if (!SegmentEntersRect(from, to, crossing.area))
                {
                    continue;
                }

                if (_signals.GetState(crossing.axis) != TrafficLightState.Red)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool SegmentEntersRect(Vector2 from, Vector2 to, Rect rect)
        {
            float distance = Vector2.Distance(from, to);
            int steps = Mathf.CeilToInt(distance / 0.5f);

            for (int i = 1; i <= steps; i++)
            {
                Vector2 point = Vector2.Lerp(from, to, i / (float)steps);
                if (rect.Contains(point))
                {
                    return true;
                }
            }

            return false;
        }

        private void OnArrived()
        {
            _phase = 1;
            _deliverTimer = 0f;

            if (Robot.drone != null)
            {
                Robot.DispatchDrone();
            }
            else
            {
                Robot.OpenCargo();
            }
        }

        private void FinishDelivery()
        {
            Robot.CloseCargo();
            if (Robot.drone != null && Robot.drone.IsAirborne)
            {
                Robot.RecallDrone();
            }

            _phase = 2;
            _index = 1;
            _progress = 0.6f;
            controller.ReportProgress(_progress);
        }

        private void OnReturned()
        {
            Robot.Brake();
            Robot.transform.rotation = Quaternion.Euler(0f, _homeYaw, 0f);
            Robot.SetStatus(DeliveryRobotStatus.Idle);

            IsBusy = false;
            controller.ReportProgress(1f);
            controller.CompleteDelivery(RobotRegistry.PrettyName(Robot) + " 配送完成并返回站点");
        }

        private static Vector3[] Reverse(Vector3[] points)
        {
            var reversed = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                reversed[i] = points[points.Length - 1 - i];
            }

            return reversed;
        }

        private static float[] BuildCumulative(Vector3[] points, out float total)
        {
            var cumulative = new float[points.Length];
            for (int i = 1; i < points.Length; i++)
            {
                cumulative[i] = cumulative[i - 1] + Vector3.Distance(points[i - 1], points[i]);
            }

            total = points.Length > 0 ? cumulative[points.Length - 1] : 0f;
            return cumulative;
        }
    }
}
