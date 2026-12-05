using System.Collections.Generic;
using FutureCommunity.Robots;
using FutureCommunity.Traffic;
using UnityEngine;

namespace FutureCommunity.Demo
{
    /// <summary>
    /// 配送流程：出站 → 去本站取货柜装货 → 去片区货柜群交付 → 返回停机位。
    /// 一站多机：每台机器人一份 TripState，可同时跑多条路线；
    /// 同站两台车错峰 2 秒出发，取件柜和货柜门在出发时就按车预定，不会两车抢同一扇门。
    /// </summary>
    public class RobotDeliveryTrips : MonoBehaviour
    {
        /// <summary>一台机器人的一趟配送：路线、阶段、计时、进度、回家位置与占用的柜门。</summary>
        private sealed class TripState
        {
            public DeliveryRobotController Robot;

            public RobotCargoDock PickupDock;
            public CargoHub Hub;
            public string HubDistrict;
            public CargoLocker PickupLocker;
            public CargoLocker DeliveryLocker;

            public Vector3[] ToPickup;
            public Vector3[] ToDelivery;
            public Vector3[] Home;

            public Vector3[] Active;
            public float[] ActiveCumulative;
            public float ActiveTotal;

            public int Index;
            public int Phase; // 0 去取货，1 装货，2 去送达，3 交付，4 返程
            public float Timer;
            public float DepartDelay;
            public float BlockedTime;
            public float SideStepTime;
            public int YieldSide;
            public float ProgressStart;
            public float ProgressSpan;
            public float Progress;

            public Vector3 HomePosition;
            public float HomeYaw;
            public float HeightOffset;
        }

        public RobotRoutePlanner planner;
        public RobotDemoController controller;
        public RobotDockRegistry docks;
        public CargoHubRegistry hubs;

        private const float Speed = 2.2f;
        private const float ArriveRadius = 0.45f;
        private const float LoadSeconds = 2.5f;
        private const float DeliverSeconds = 3.5f;
        private const float DepartStagger = 2f;

        private readonly Dictionary<DeliveryRobotController, TripState> _trips =
            new Dictionary<DeliveryRobotController, TripState>();

        private readonly List<TripState> _active = new List<TripState>();

        private CommunityTrafficSignalController _signals;
        private DeliveryRobotController _lastRobot;
        private string _lastHubDistrict;

        /// <summary>是否还有车在跑任务。</summary>
        public bool IsBusy => _active.Count > 0;

        /// <summary>最近一次派车的机器人（兼容旧接口）。</summary>
        public DeliveryRobotController Robot => _lastRobot;

        /// <summary>最近一次派车的片区（兼容旧接口；按车查询请用 HubDistrictOf）。</summary>
        public string HubDistrict => _lastHubDistrict;

        /// <summary>在途车辆数。</summary>
        public int ActiveTrips => _active.Count;

        /// <summary>这台机器人是否正在跑路线任务。</summary>
        public bool IsBusyFor(DeliveryRobotController robot)
        {
            return robot != null && _trips.ContainsKey(robot);
        }

        /// <summary>这台机器人这趟的目的片区。</summary>
        public string HubDistrictOf(DeliveryRobotController robot)
        {
            return robot != null && _trips.TryGetValue(robot, out TripState state) ? state.HubDistrict : null;
        }

        /// <summary>这台机器人是否正被别的车挡住让行（HUD 显示“让行中”）。</summary>
        public bool IsWaitingForRobot(DeliveryRobotController robot)
        {
            return robot != null && _trips.TryGetValue(robot, out TripState state) && state.BlockedTime > 0.25f;
        }

        private void Start()
        {
            _signals = Object.FindFirstObjectByType<CommunityTrafficSignalController>();
        }

        private void Update()
        {
            if (_active.Count == 0)
            {
                return;
            }

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (i >= _active.Count)
                {
                    continue;
                }

                TripState state = _active[i];
                if (state == null || state.Robot == null)
                {
                    _active.RemoveAt(i);
                    continue;
                }

                UpdateTrip(state);

                // 回位时 OnReturned 已经把这一趟从表里摘掉，这里只需跳过。
            }
        }

        private void UpdateTrip(TripState state)
        {
            // 同站错峰：前车刚出站，这台先在自己的停机位等 2 秒再走，避免一起挤向取件柜。
            if (state.DepartDelay > 0f)
            {
                state.DepartDelay -= Time.deltaTime;
                state.Robot.Brake();
                return;
            }

            switch (state.Phase)
            {
                case 0:
                    Follow(state, OnReachedPickup);
                    break;
                case 1:
                    state.Timer += Time.deltaTime;
                    state.Progress = state.ProgressStart +
                                     state.ProgressSpan * Mathf.Clamp01(state.Timer / LoadSeconds);
                    controller.ReportProgress(state.Robot, state.Progress);
                    if (state.Timer >= LoadSeconds)
                    {
                        state.Robot.CloseCargo();
                        BeginLeg(state, state.ToDelivery, 2, 0.4f, 0.35f);
                    }

                    break;
                case 2:
                    Follow(state, OnReachedDelivery);
                    break;
                case 3:
                    state.Timer += Time.deltaTime;
                    state.Progress = state.ProgressStart +
                                     state.ProgressSpan * Mathf.Clamp01(state.Timer / DeliverSeconds);
                    controller.ReportProgress(state.Robot, state.Progress);
                    if (state.Timer >= DeliverSeconds)
                    {
                        state.Robot.CloseCargo();
                        if (state.Robot.drone != null && state.Robot.drone.IsAirborne)
                        {
                            state.Robot.RecallDrone();
                        }

                        BeginLeg(state, state.Home, 4, 0.85f, 0.15f);
                    }

                    break;
                case 4:
                    Follow(state, OnReturned);
                    break;
            }
        }

        /// <summary>本站闭环配送：本机器人只管本站的取件柜和片区货柜群，不跨站。</summary>
        public bool DispatchStationLoop(DeliveryRobotController robot)
        {
            if (robot == null || planner == null || docks == null || _trips.ContainsKey(robot))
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

            string stationName = robot.transform.parent != null ? robot.transform.parent.name : string.Empty;
            CargoHub hub = hubs != null ? hubs.GetFor(stationName) : null;

            // 出发就把取件柜门和片区柜门按车锁好：同站两台车会各自拿到不同的一扇。
            if (!pickup.TryReserveApproach(robot, out Vector3 pickupPoint, out CargoLocker pickupLocker))
            {
                return false;
            }

            CargoLocker deliveryLocker = hub != null ? hub.Reserve(robot) : null;
            Vector3 deliveryPoint = hub != null && hub.dropPoint != null
                ? hub.DropPointFor(deliveryLocker)
                : delivery.TryReserveApproach(robot, out Vector3 fallbackPoint, out _) ? fallbackPoint : delivery.approach.position;

            Vector3[] first = planner.GetRoute(exit, pickupPoint);
            Vector3[] second = planner.GetRoute(pickupPoint, deliveryPoint);
            Vector3[] home = planner.GetRoute(deliveryPoint, robot.transform.position);

            if (first == null || second == null || home == null ||
                first.Length < 2 || second.Length < 2 || home.Length < 2)
            {
                // 规划失败要把已锁的柜门还回去，否则这两扇门要被占 90 秒。
                if (pickupLocker != null)
                {
                    pickupLocker.Release(robot);
                }

                if (deliveryLocker != null)
                {
                    deliveryLocker.Release(robot);
                }

                return false;
            }

            var state = new TripState
            {
                Robot = robot,
                PickupDock = pickup,
                Hub = hub,
                HubDistrict = hub != null ? hub.district : null,
                PickupLocker = pickupLocker,
                DeliveryLocker = deliveryLocker,
                ToPickup = Prepend(robot.transform.position, exit, first),
                ToDelivery = second,
                Home = home,
                HomePosition = robot.transform.position,
                HomeYaw = robot.transform.eulerAngles.y,
                HeightOffset = robot.transform.position.y - planner.GroundHeight(robot.transform.position),
                DepartDelay = SameStationBusy(robot) ? DepartStagger : 0f
            };

            _lastRobot = robot;
            _lastHubDistrict = state.HubDistrict;

            _trips[robot] = state;
            _active.Add(state);
            BeginLeg(state, state.ToPickup, 0, 0f, 0.3f);
            return true;
        }

        /// <summary>本站有没有别的车正在跑任务（同站第二台车要错峰出发）。</summary>
        private bool SameStationBusy(DeliveryRobotController robot)
        {
            string station = robot.transform.parent != null ? robot.transform.parent.name : string.Empty;

            for (int i = 0; i < _active.Count; i++)
            {
                TripState other = _active[i];
                if (other == null || other.Robot == null || other.Robot == robot)
                {
                    continue;
                }

                if (other.Robot.transform.parent != null && other.Robot.transform.parent.name == station)
                {
                    return true;
                }
            }

            return false;
        }

        private void BeginLeg(TripState state, Vector3[] points, int phase, float progressStart, float progressSpan)
        {
            state.Active = points;
            state.ActiveCumulative = BuildCumulative(points, out state.ActiveTotal);
            state.Index = 1;
            state.Phase = phase;
            state.Timer = 0f;
            state.ProgressStart = progressStart;
            state.ProgressSpan = progressSpan;

            controller.ReportProgress(state.Robot, progressStart);
        }

        private void Follow(TripState state, System.Action<TripState> onArrive)
        {
            DeliveryRobotController robot = state.Robot;

            if (state.Active == null)
            {
                return;
            }

            if (state.Index >= state.Active.Length)
            {
                robot.Brake();
                onArrive(state);
                return;
            }

            Vector3 position = robot.transform.position;
            Vector3 target = state.Active[state.Index];
            target = ConstrainToCrossing(position, target);
            Vector3 to = target - position;
            to.y = 0f;
            float distance = to.magnitude;

            if (distance < ArriveRadius)
            {
                state.Index++;
                if (state.Index >= state.Active.Length)
                {
                    robot.Brake();
                    onArrive(state);
                }

                return;
            }

            Vector3 direction = to / distance;

            if (ShouldWaitForCrossing(position, target))
            {
                robot.Brake();
                return;
            }

            Quaternion look = Quaternion.LookRotation(direction, Vector3.up);
            float turn = 1f - Mathf.Exp(-6f * Time.deltaTime);
            robot.transform.rotation = Quaternion.Slerp(robot.transform.rotation, look, turn);

            float signedAngle = Vector3.SignedAngle(robot.transform.forward, direction, Vector3.up);

            // 出场第一段先原地转向，避免边转边走把车身扫进站台。
            if (state.Index == 1 && Mathf.Abs(signedAngle) > 25f)
            {
                robot.Brake();
                return;
            }

            // 多机互避：前方锥内 1.5 m 有别的车就停住等待，不再互相穿过；
            // 顶住 1.2 秒后向侧面挪一点让出通道（同一条路上相向而行的常见解法）；
            // 挪不开就继续等，6 秒后放行并减速通过，保证不会永久卡死。
            if (BlockedByRobot(state, position, direction))
            {
                state.BlockedTime += Time.deltaTime;
                robot.Brake();

                if (state.BlockedTime > 1.2f)
                {
                    SideStep(state, position, direction);
                }

                if (state.BlockedTime < 6f)
                {
                    return;
                }
            }
            else
            {
                state.BlockedTime = 0f;
                state.SideStepTime = 0f;
                state.YieldSide = 0;
            }

            float cruise = state.BlockedTime > 0f ? Speed * 0.45f : Speed;
            robot.SetDrive(cruise, Mathf.Clamp(signedAngle, -30f, 30f));

            float move = Mathf.Min(cruise * Time.deltaTime, distance);
            move = Mathf.Min(move, 0.2f);
            Vector3 next = position + direction * move;

            // 移动前兜底：只在“当前还站在合法格子上”时拦截；
            // 如果已经被挤到边缘，允许先走出来，否则会永久卡死。
            bool currentFree = planner.IsFootprintFree(new Vector3(position.x, 0.3f, position.z), 0.1f);
            if (currentFree && state.Index < state.Active.Length - 1 &&
                !planner.IsFootprintFree(new Vector3(next.x, 0.3f, next.z), 0.1f))
            {
                robot.Brake();
                return;
            }

            // 实体碰撞兜底：站台、货柜、车辆现在都有碰撞体，撞到就停，不再穿过去。
            Vector3 probeOrigin = position + Vector3.up * 0.7f;
            if (!Physics.CheckSphere(probeOrigin, 0.30f, ~0, QueryTriggerInteraction.Ignore) &&
                Physics.SphereCast(probeOrigin, 0.30f, direction, out _, move + 0.05f, ~0,
                    QueryTriggerInteraction.Ignore))
            {
                robot.Brake();
                return;
            }

            float groundY = planner.GroundHeight(next) + state.HeightOffset;
            next.y = Mathf.MoveTowards(position.y, groundY, 1.6f * Time.deltaTime);
            robot.transform.position = next;

            int segment = Mathf.Min(state.Index, state.ActiveCumulative.Length - 1);
            float segStart = segment > 0 ? state.ActiveCumulative[segment - 1] : 0f;
            float segLength = state.ActiveCumulative[segment] - segStart;
            float walked = segStart + Mathf.Max(0f, segLength - distance);
            state.Progress = state.ProgressStart +
                             state.ProgressSpan * Mathf.Clamp01(walked / Mathf.Max(1f, state.ActiveTotal));
            controller.ReportProgress(robot, state.Progress);
        }

        /// <summary>
        /// 被别的车顶住时向侧面挪一点，给对面留出通过的空隙（最多挪 0.8 m）。
        /// 先挑有 1.2 m 净空的一侧；两侧都不空就原地等。
        /// </summary>
        private void SideStep(TripState state, Vector3 position, Vector3 direction)
        {
            if (state.SideStepTime > 1.5f)
            {
                return;
            }

            Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;

            if (state.YieldSide == 0)
            {
                if (SideIsClear(position, right))
                {
                    state.YieldSide = 1;
                }
                else if (SideIsClear(position, -right))
                {
                    state.YieldSide = -1;
                }
                else
                {
                    return;
                }
            }

            Vector3 side = right * state.YieldSide;
            Vector3 next = position + side * (0.55f * Time.deltaTime);
            if (!planner.IsFootprintFree(new Vector3(next.x, 0.3f, next.z), 0.35f))
            {
                return;
            }

            next.y = position.y;
            state.Robot.transform.position = next;
            state.SideStepTime += Time.deltaTime;
        }

        private bool SideIsClear(Vector3 position, Vector3 side)
        {
            for (float d = 0.4f; d <= 1.2f; d += 0.4f)
            {
                Vector3 sample = position + side * d;
                if (!planner.IsFootprintFree(new Vector3(sample.x, 0.3f, sample.z), 0.35f))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 前进方向前方约 70° 锥内、1.5 m 以内有别的机器人就判为被挡。
        /// 连续被挡超过 6 秒后不再拦，交给后面的逐帧兜底，防止两台车互等死锁。
        /// </summary>
        private bool BlockedByRobot(TripState state, Vector3 position, Vector3 direction)
        {
            if (state.BlockedTime >= 6f || controller == null || controller.registry == null)
            {
                return false;
            }

            List<DeliveryRobotController> robots = controller.registry.Robots;
            for (int i = 0; i < robots.Count; i++)
            {
                DeliveryRobotController other = robots[i];
                if (other == null || other == state.Robot)
                {
                    continue;
                }

                Vector3 delta = other.transform.position - position;
                delta.y = 0f;
                float distance = delta.magnitude;
                if (distance > 1.5f || distance < 0.01f)
                {
                    continue;
                }

                if (Vector3.Dot(delta / distance, direction) < 0.35f)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        /// <summary>进入/处于人行横道时，把行进方向约束成“垂直道路”：只沿横道长度方向推进，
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

        private void OnReachedPickup(TripState state)
        {
            DeliveryRobotController robot = state.Robot;

            if (state.PickupDock != null)
            {
                CargoLocker locker = state.PickupLocker;
                if (locker == null || !locker.AvailableFor(robot))
                {
                    locker = CargoLocker.ReserveNearest(state.PickupDock.Lockers, robot);
                    state.PickupLocker = locker;
                }

                if (locker != null)
                {
                    locker.OpenFor(robot);
                }
            }

            robot.OpenCargo();
            state.Phase = 1;
            state.Timer = 0f;
            state.ProgressStart = 0.3f;
            state.ProgressSpan = 0.1f;
            controller.ReportProgress(robot, state.ProgressStart);
        }

        private void OnReachedDelivery(TripState state)
        {
            DeliveryRobotController robot = state.Robot;

            if (state.Hub != null)
            {
                state.Hub.PlayDeliveryAt(robot, state.DeliveryLocker);
            }

            if (robot.drone != null)
            {
                robot.DispatchDrone();
            }
            else
            {
                robot.OpenCargo();
            }

            state.Phase = 3;
            state.Timer = 0f;
            state.ProgressStart = 0.75f;
            state.ProgressSpan = 0.1f;
            controller.ReportProgress(robot, state.ProgressStart);
        }

        private void OnReturned(TripState state)
        {
            DeliveryRobotController robot = state.Robot;

            robot.Brake();
            robot.transform.position = new Vector3(state.HomePosition.x,
                planner.GroundHeight(state.HomePosition) + state.HeightOffset, state.HomePosition.z);
            robot.transform.rotation = Quaternion.Euler(0f, state.HomeYaw, 0f);
            robot.SetStatus(DeliveryRobotStatus.Idle);

            // 归位就把这一趟占的柜门全部还回去（门本身按距离自动关）。
            if (state.PickupLocker != null)
            {
                state.PickupLocker.Release(robot);
            }

            if (state.DeliveryLocker != null)
            {
                state.DeliveryLocker.Release(robot);
            }

            _trips.Remove(robot);
            _active.Remove(state);

            controller.ReportProgress(robot, 1f);

            string message = RobotRegistry.PrettyName(robot) + " 完成本站取送货并返回停机位";
            if (!string.IsNullOrEmpty(state.HubDistrict))
            {
                message = RobotRegistry.PrettyName(robot) + " 完成 " + state.HubDistrict + " 投递并返回停机位";
            }

            controller.CompleteDelivery(robot, message);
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

        /// <summary>
        /// 从停机位找一个安全的出场方向：优先正前方、净空最长，且不能往别的机器人/停机位上开。
        /// 一站多机时正前方常被本站货柜组挡住，因此按“通畅距离 − 角度惩罚”打分，
        /// 而不是要求每条方向都得有 4 m 净空（那样两个停机位会互相从对方身上横穿出去）。
        /// </summary>
        private bool TryFindExit(DeliveryRobotController robot, out Vector3 exit)
        {
            float baseYaw = robot.transform.eulerAngles.y;
            Vector3 origin = robot.transform.position;

            float bestScore = float.NegativeInfinity;
            float bestClear = 0f;
            exit = Vector3.zero;

            for (int i = 0; i < 12; i++)
            {
                for (int sign = 0; sign < 2; sign++)
                {
                    if (i == 0 && sign == 1)
                    {
                        continue;
                    }

                    float offset = i * 30f;
                    float angle = sign == 0 ? offset : -offset;
                    Vector3 direction = Quaternion.Euler(0f, baseYaw + angle, 0f) * Vector3.forward;

                    // 不往别的机器人所在的位置开（同站另一台车就停在旁边）。
                    if (ExitRunsIntoRobot(robot, origin, direction))
                    {
                        continue;
                    }

                    float clear = ClearRun(origin, direction, 4.2f);
                    if (clear < 1.2f)
                    {
                        continue;
                    }

                    float score = clear - Mathf.Abs(angle) * 0.02f;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestClear = clear;
                        float run = Mathf.Clamp(clear - 0.35f, 1.2f, 3.3f);
                        exit = origin + direction * run;
                        exit.y = 0.34f;
                    }
                }
            }

            return bestScore > float.NegativeInfinity && bestClear >= 1.2f;
        }

        /// <summary>沿方向逐点扫，返回能连续保持净空的长度（最多 max）。</summary>
        private float ClearRun(Vector3 origin, Vector3 direction, float max)
        {
            float clear = 0.9f;
            for (float d = 0.9f; d <= max; d += 0.35f)
            {
                Vector3 sample = origin + direction * d;
                if (!planner.IsFootprintFree(new Vector3(sample.x, 0.3f, sample.z), 0.35f))
                {
                    break;
                }

                clear = d;
            }

            return clear;
        }

        /// <summary>这条方向会不会撞进别的机器人（1.6 m 内；含车身宽度，避免两车出场时交叉别住）。</summary>
        private bool ExitRunsIntoRobot(DeliveryRobotController robot, Vector3 origin, Vector3 direction)
        {
            if (controller == null || controller.registry == null)
            {
                return false;
            }

            List<DeliveryRobotController> robots = controller.registry.Robots;
            for (float d = 0.8f; d <= 4.2f; d += 0.4f)
            {
                Vector3 sample = origin + direction * d;
                for (int i = 0; i < robots.Count; i++)
                {
                    DeliveryRobotController other = robots[i];
                    if (other == null || other == robot)
                    {
                        continue;
                    }

                    Vector3 delta = other.transform.position - sample;
                    delta.y = 0f;
                    if (delta.sqrMagnitude < 1.6f * 1.6f)
                    {
                        return true;
                    }
                }
            }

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
