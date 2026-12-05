using System.Collections.Generic;
using FutureCommunity.Robots;
using FutureCommunity.Traffic;
using UnityEngine;

namespace FutureCommunity.Demo
{
    /// <summary>
    /// 配送流程：出站 → 去取货站装货 → 去目的站交付 → 返回本站。
    /// 每段路线由 A* 规划，过街只走人行横道并等待机动车红灯。
    /// </summary>
    public class RobotDeliveryTrips : MonoBehaviour
    {
        public RobotRoutePlanner planner;
        public RobotDemoController controller;
        public RobotDockRegistry docks;
        public CargoHubRegistry hubs;

        public bool IsBusy { get; private set; }
        public DeliveryRobotController Robot { get; private set; }
        public DeliveryRobotController PickupRobot { get; private set; }
        public DeliveryRobotController DeliveryRobot { get; private set; }
        public string HubDistrict => _hubDistrict;

        /// <summary>这台机器人是否正在跑路线任务（一站多机时逐台判断）。</summary>
        public bool IsBusyFor(DeliveryRobotController robot)
        {
            return IsBusy && robot != null && robot == Robot;
        }

        /// <summary>这台机器人这趟的目的片区。</summary>
        public string HubDistrictOf(DeliveryRobotController robot)
        {
            return IsBusyFor(robot) ? _hubDistrict : null;
        }

        private const float Speed = 2.2f;
        private const float ArriveRadius = 0.45f;
        private const float LoadSeconds = 2.5f;
        private const float DeliverSeconds = 3.5f;

        private CommunityTrafficSignalController _signals;

        private Vector3[] _toPickup;
        private Vector3[] _toDelivery;
        private Vector3[] _home;

        private Vector3[] _active;
        private float[] _activeCumulative;
        private float _activeTotal;

        private int _index;
        private int _phase; // 0 去取货，1 装货，2 去送达，3 交付，4 返程
        private float _timer;
        private float _progressStart;
        private float _progressSpan;
        private float _progress;
        private float _homeYaw;
        private float _heightOffset;
        private string _hubDistrict;
        private CargoHub _activeHub;
        private Vector3 _homePosition;

        private void Start()
        {
            _signals = Object.FindFirstObjectByType<CommunityTrafficSignalController>();
        }

        private void Update()
        {
            if (!IsBusy || Robot == null)
            {
                return;
            }

            switch (_phase)
            {
                case 0:
                    Follow(OnReachedPickup);
                    break;
                case 1:
                    _timer += Time.deltaTime;
                    _progress = _progressStart + _progressSpan * Mathf.Clamp01(_timer / LoadSeconds);
                    controller.ReportProgress(Robot, _progress);
                    if (_timer >= LoadSeconds)
                    {
                        Robot.CloseCargo();
                        BeginLeg(_toDelivery, 2, 0.4f, 0.35f);
                    }
                    break;
                case 2:
                    Follow(OnReachedDelivery);
                    break;
                case 3:
                    _timer += Time.deltaTime;
                    _progress = _progressStart + _progressSpan * Mathf.Clamp01(_timer / DeliverSeconds);
                    controller.ReportProgress(Robot, _progress);
                    if (_timer >= DeliverSeconds)
                    {
                        Robot.CloseCargo();
                        if (Robot.drone != null && Robot.drone.IsAirborne)
                        {
                            Robot.RecallDrone();
                        }

                        BeginLeg(_home, 4, 0.85f, 0.15f);
                    }
                    break;
                case 4:
                    Follow(OnReturned);
                    break;
            }
        }

        /// <summary>本站闭环配送：本机器人只管本站的取件柜和送件柜，不再跑去别的机器人站点。</summary>
        public bool DispatchStationLoop(DeliveryRobotController robot)
        {
            if (IsBusy || robot == null || planner == null || docks == null)
            {
                return false;
            }

            RobotCargoDock pickup = docks.Get(robot, CargoDockKind.Pickup);
            RobotCargoDock delivery = docks.Get(robot, CargoDockKind.Delivery);
            if (pickup == null || delivery == null || pickup.approach == null || delivery.approach == null)
            {
                return false;
            }

            if (!TryFindExit(robot, out Vector3 exit))
            {
                return false;
            }

            Vector3 pickupPoint = pickup.approach.position;
            CargoHub hub = hubs != null ? hubs.GetFor(robot.transform.parent.name) : null;
            Vector3 deliveryPoint = hub != null && hub.dropPoint != null
                ? hub.dropPoint.position
                : delivery.approach.position;
            _hubDistrict = hub != null ? hub.district : null;
            _activeHub = hub;

            Vector3[] first = planner.GetRoute(exit, pickupPoint);
            Vector3[] second = planner.GetRoute(pickupPoint, deliveryPoint);
            Vector3[] home = planner.GetRoute(deliveryPoint, robot.transform.position);

            if (first == null || second == null || home == null ||
                first.Length < 2 || second.Length < 2 || home.Length < 2)
            {
                return false;
            }

            Robot = robot;
            PickupRobot = null;
            DeliveryRobot = null;
            _toPickup = Prepend(robot.transform.position, exit, first);
            _toDelivery = second;
            _home = home;
            _homeYaw = robot.transform.eulerAngles.y;
            _homePosition = robot.transform.position;
            _heightOffset = robot.transform.position.y - planner.GroundHeight(robot.transform.position);
            IsBusy = true;

            BeginLeg(_toPickup, 0, 0f, 0.3f);
            return true;
        }

        /// <summary>按“最近取货站 + 最近目的站”派车，两段路线都规划成功才执行。</summary>
        public bool DispatchPickupDelivery(DeliveryRobotController robot, List<DeliveryRobotController> candidates)
        {
            if (IsBusy || robot == null || candidates == null || planner == null)
            {
                return false;
            }

            var others = new List<DeliveryRobotController>();
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i] != null && candidates[i] != robot)
                {
                    others.Add(candidates[i]);
                }
            }

            others.Sort((a, b) =>
                (a.transform.position - robot.transform.position).sqrMagnitude
                    .CompareTo((b.transform.position - robot.transform.position).sqrMagnitude));

            Vector3 exit = robot.transform.position + robot.transform.forward * 2.6f;

            for (int p = 0; p < others.Count; p++)
            {
                DeliveryRobotController pickup = others[p];
                Vector3[] first = planner.GetRoute(exit, pickup.transform.position);
                if (first == null || first.Length < 2)
                {
                    continue;
                }

                var destinations = new List<DeliveryRobotController>(others);
                destinations.Remove(pickup);
                destinations.Sort((a, b) =>
                    (a.transform.position - pickup.transform.position).sqrMagnitude
                        .CompareTo((b.transform.position - pickup.transform.position).sqrMagnitude));

                for (int d = 0; d < destinations.Count; d++)
                {
                    DeliveryRobotController delivery = destinations[d];
                    Vector3[] second = planner.GetRoute(pickup.transform.position, delivery.transform.position);
                    if (second == null || second.Length < 2)
                    {
                        continue;
                    }

                    Vector3[] home = planner.GetRoute(delivery.transform.position, robot.transform.position);
                    if (home == null || home.Length < 2)
                    {
                        continue;
                    }

                    Robot = robot;
                    PickupRobot = pickup;
                    DeliveryRobot = delivery;

                    _toPickup = Prepend(robot.transform.position, exit, first);
                    _toDelivery = second;
                    _home = home;

                    _homeYaw = robot.transform.eulerAngles.y;
                    _heightOffset = robot.transform.position.y - planner.GroundHeight(robot.transform.position);
                    _index = 1;
                    _timer = 0f;
                    _progress = 0f;
                    IsBusy = true;

                    BeginLeg(_toPickup, 0, 0f, 0.3f);
                    return true;
                }
            }

            return false;
        }

        private void BeginLeg(Vector3[] points, int phase, float progressStart, float progressSpan)
        {
            _active = points;
            _activeCumulative = BuildCumulative(points, out _activeTotal);
            _index = 1;
            _phase = phase;
            _timer = 0f;
            _progressStart = progressStart;
            _progressSpan = progressSpan;

            controller.ReportProgress(Robot, progressStart);
        }

        private void Follow(System.Action onArrive)
        {
            if (_active == null)
            {
                return;
            }

            if (_index >= _active.Length)
            {
                Robot.Brake();
                onArrive();
                return;
            }

            Vector3 position = Robot.transform.position;
            Vector3 target = _active[_index];
            target = ConstrainToCrossing(position, target);
            Vector3 to = target - position;
            to.y = 0f;
            float distance = to.magnitude;

            if (distance < ArriveRadius)
            {
                _index++;
                if (_index >= _active.Length)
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

            // 出场第一段先原地转向，避免边转边走把车身扫进站台。
            if (_index == 1 && Mathf.Abs(signedAngle) > 25f)
            {
                Robot.Brake();
                return;
            }

            Robot.SetDrive(Speed, Mathf.Clamp(signedAngle, -30f, 30f));

            float move = Mathf.Min(Speed * Time.deltaTime, distance);
            move = Mathf.Min(move, 0.2f);
            Vector3 next = position + direction * move;

            // 移动前兜底：只在“当前还站在合法格子上”时拦截；
            // 如果已经被挤到边缘，允许先走出来，否则会永久卡死。
            bool currentFree = planner.IsFootprintFree(new Vector3(position.x, 0.3f, position.z), 0.1f);
            if (currentFree && _index < _active.Length - 1 &&
                !planner.IsFootprintFree(new Vector3(next.x, 0.3f, next.z), 0.1f))
            {
                Robot.Brake();
                return;
            }

            // 实体碰撞兜底：站台、货柜、车辆现在都有碰撞体，撞到就停，不再穿过去。
            Vector3 probeOrigin = position + Vector3.up * 0.7f;
            if (!Physics.CheckSphere(probeOrigin, 0.30f, ~0, QueryTriggerInteraction.Ignore) &&
                Physics.SphereCast(probeOrigin, 0.30f, direction, out _, move + 0.05f, ~0,
                    QueryTriggerInteraction.Ignore))
            {
                Robot.Brake();
                return;
            }

            float groundY = planner.GroundHeight(next) + _heightOffset;
            next.y = Mathf.MoveTowards(position.y, groundY, 1.6f * Time.deltaTime);            Robot.transform.position = next;

            float segStart = _index > 0 ? _activeCumulative[_index - 1] : 0f;
            float segLength = _activeCumulative[_index] - segStart;
            float walked = segStart + Mathf.Max(0f, segLength - distance);
            _progress = _progressStart + _progressSpan * Mathf.Clamp01(walked / Mathf.Max(1f, _activeTotal));
            controller.ReportProgress(Robot, _progress);
        }

        /// <summary>
        /// 进入/处于人行横道时，把行进方向约束成“垂直道路”：只沿横道长度方向推进，
        /// 横向坐标锁到横道中心线，避免贴着斑马线边缘斜穿。
        /// </summary>
        private Vector3 ConstrainToCrossing(Vector3 position, Vector3 target)
        {
            if (planner == null)
            {
                return target;
            }

            Vector2 p = new Vector2(position.x, position.z);
            Vector2 t = new Vector2(target.x, target.z);

            for (int i = 0; i < planner.Crossings.Count; i++)
            {
                RobotCrossing crossing = planner.Crossings[i];
                Rect area = crossing.area;
                bool inside = area.Contains(p);
                bool entering = area.Contains(t) && DistanceToRect(p, area) < 1.8f;

                if (!inside && !entering)
                {
                    continue;
                }

                Vector2 center = area.center;
                if (crossing.axis == TrafficAxis.NorthSouth)
                {
                    // 横穿南北向道路：沿 X 走，锁住 Z。
                    target.z = center.y;
                }
                else
                {
                    // 横穿东西向道路：沿 Z 走，锁住 X。
                    target.x = center.x;
                }

                target.y = position.y;
                return target;
            }

            return target;
        }

        private static float DistanceToRect(Vector2 point, Rect rect)
        {
            Vector2 nearest = new Vector2(
                Mathf.Clamp(point.x, rect.xMin, rect.xMax),
                Mathf.Clamp(point.y, rect.yMin, rect.yMax));
            return (nearest - point).magnitude;
        }

        private void OnReachedPickup()
        {
            RobotCargoDock pickup = docks != null ? docks.Get(Robot, CargoDockKind.Pickup) : null;
            if (pickup != null)
            {
                CargoLocker[] lockers = pickup.GetComponentsInChildren<CargoLocker>();
                CargoLocker best = null;
                float bestDistance = float.MaxValue;

                for (int i = 0; i < lockers.Length; i++)
                {
                    if (lockers[i].IsOpen)
                    {
                        continue;
                    }

                    float distance = Vector3.Distance(lockers[i].transform.position, Robot.transform.position);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = lockers[i];
                    }
                }

                if (best != null)
                {
                    best.OpenFor(Robot);
                }
            }

            Robot.OpenCargo();
            _phase = 1;
            _timer = 0f;
            _progressStart = 0.3f;
            _progressSpan = 0.1f;
            controller.ReportProgress(Robot, _progressStart);
        }

        private void OnReachedDelivery()
        {
            if (_activeHub != null)
            {
                _activeHub.PlayDelivery(Robot);
            }

            if (Robot.drone != null)
            {
                Robot.DispatchDrone();
            }
            else
            {
                Robot.OpenCargo();
            }

            _phase = 3;
            _timer = 0f;
            _progressStart = 0.75f;
            _progressSpan = 0.1f;
            controller.ReportProgress(Robot, _progressStart);
        }

        private void OnReturned()
        {
            Robot.Brake();
            Robot.transform.position = new Vector3(_homePosition.x,
                planner.GroundHeight(_homePosition) + _heightOffset, _homePosition.z);
            Robot.transform.rotation = Quaternion.Euler(0f, _homeYaw, 0f);
            Robot.SetStatus(DeliveryRobotStatus.Idle);

            IsBusy = false;
            _phase = 5;
            controller.ReportProgress(Robot, 1f);

            string message = RobotRegistry.PrettyName(Robot) + " 完成本站取送货并返回站点";
            if (!string.IsNullOrEmpty(_hubDistrict))
            {
                message = RobotRegistry.PrettyName(Robot) + " 完成 " + _hubDistrict + " 投递并返回站点";
            }
            else if (PickupRobot != null && DeliveryRobot != null)
            {
                message = RobotRegistry.PrettyName(Robot) + " 从 " + RobotRegistry.PrettyName(PickupRobot) +
                          " 取货并送达 " + RobotRegistry.PrettyName(DeliveryRobot);
            }

            controller.CompleteDelivery(Robot, message);
        }

        /// <summary>过街前检查：进入横道时若该方向机动车不是红灯，就在横道外等待。</summary>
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

                if (Vector2.Distance(from, crossing.area.center) > 10f + crossing.area.size.magnitude)
                {
                    continue;
                }

                // 离横道还远时不要提前停住，走到横道前 4 m 内才开始等灯。
                Vector2 nearest = new Vector2(
                    Mathf.Clamp(from.x, crossing.area.xMin, crossing.area.xMax),
                    Mathf.Clamp(from.y, crossing.area.yMin, crossing.area.yMax));
                if ((nearest - from).sqrMagnitude > 16f)
                {
                    continue;
                }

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

        /// <summary>从站台中心找一个 4 m 内净空都通过的方向（优先正前方），用于安全出场。</summary>
        private bool TryFindExit(DeliveryRobotController robot, out Vector3 exit)
        {
            float baseYaw = robot.transform.eulerAngles.y;

            for (int i = 0; i < 12; i++)
            {
                float offset = i * 30f;
                for (int sign = 0; sign < 2; sign++)
                {
                    float angle = sign == 0 ? offset : -offset;
                    Quaternion rotation = Quaternion.Euler(0f, baseYaw + angle, 0f);
                    Vector3 direction = rotation * Vector3.forward;
                    bool clear = true;

                    for (float d = 1.2f; d <= 4.0f; d += 0.7f)
                    {
                        Vector3 sample = robot.transform.position + direction * d;
                        if (!planner.IsFootprintFree(new Vector3(sample.x, 0.3f, sample.z), 0.35f))
                        {
                            clear = false;
                            break;
                        }
                    }

                    if (clear)
                    {
                        exit = robot.transform.position + direction * 3.6f;
                        exit.y = 0.34f;
                        return true;
                    }
                }
            }

            exit = Vector3.zero;
            return false;
        }

        private static Vector3[] Prepend(Vector3 first, Vector3 second, Vector3[] rest)
        {
            var points = new List<Vector3>(rest.Length + 2) { first, second };
            for (int i = 1; i < rest.Length; i++)
            {
                points.Add(rest[i]);
            }

            return points.ToArray();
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
