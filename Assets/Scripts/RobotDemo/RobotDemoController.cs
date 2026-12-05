using System;
using System.Collections.Generic;
using FutureCommunity.Robots;
using UnityEngine;

namespace FutureCommunity.Demo
{
    /// <summary>配送任务阶段。</summary>
    public enum DeliveryPhase
    {
        None,
        Working,
        Completed
    }

    /// <summary>
    /// 配送机器人演示的调度层：维护选中机器人、电量、事件日志，
    /// 把界面按钮翻译成机器人控制器上的命令。
    /// 一站多机后，阶段/进度/充电全部按机器人各自一份，界面只显示当前选中那台。
    /// </summary>
    public class RobotDemoController : MonoBehaviour
    {
        /// <summary>单台机器人的任务状态（阶段、进度、充电标记、站内兜底计时）。</summary>
        public sealed class MissionState
        {
            public DeliveryPhase Phase;
            public float Progress;
            public float FallbackTime;
            public bool Charging;
        }

        public RobotRegistry registry;
        public CameraRig rig;
        public RobotDeliveryTrips trips;

        public DeliveryRobotController Selected { get; private set; }
        public event Action Changed;

        private const float DeliveryDuration = 6f;

        public readonly List<string> Logs = new List<string>();

        private readonly Dictionary<DeliveryRobotController, float> _battery =
            new Dictionary<DeliveryRobotController, float>();

        private readonly Dictionary<DeliveryRobotController, MissionState> _missions =
            new Dictionary<DeliveryRobotController, MissionState>();

        private void Start()
        {
            if (registry == null)
            {
                registry = GetComponent<RobotRegistry>();
            }

            if (rig == null)
            {
                rig = GetComponent<CameraRig>();
            }

            for (int i = 0; i < registry.Robots.Count; i++)
            {
                _battery[registry.Robots[i]] = 58f + (i * 11) % 38;
                MissionOf(registry.Robots[i]);
            }

            AddLog("调度系统就绪：" + registry.Robots.Count + " 台配送机器人、5 个站点");

            if (registry.Robots.Count > 0)
            {
                SelectRobot(registry.Robots[0], false);
            }
        }

        private void Update()
        {
            bool drained = false;
            foreach (DeliveryRobotController robot in registry.Robots)
            {
                if (robot == null || robot.Status == DeliveryRobotStatus.Idle)
                {
                    continue;
                }

                _battery[robot] = Mathf.Max(8f, _battery[robot] - Time.deltaTime * 0.25f);
                drained = true;
            }

            if (drained && Time.frameCount % 30 == 0)
            {
                Changed?.Invoke();
            }

            UpdateDelivery();
        }

        /// <summary>逐台推进没有被路线任务接管的“站内配送”兜底流程。</summary>
        private void UpdateDelivery()
        {
            foreach (DeliveryRobotController robot in registry.Robots)
            {
                if (robot == null)
                {
                    continue;
                }

                MissionState mission = MissionOf(robot);
                if (mission.Phase != DeliveryPhase.Working)
                {
                    continue;
                }

                // 有 A* 路线任务时由 RobotDeliveryTrips 回报进度，不走兜底计时。
                if (IsTripActive(robot))
                {
                    continue;
                }

                mission.FallbackTime += Time.deltaTime;
                mission.Progress = Mathf.Clamp01(mission.FallbackTime / DeliveryDuration);
                if (mission.Progress < 1f)
                {
                    continue;
                }

                robot.CloseCargo();
                if (robot.drone != null && robot.drone.IsAirborne)
                {
                    robot.RecallDrone();
                }

                mission.Phase = DeliveryPhase.Completed;
                AddLog(RobotRegistry.PrettyName(robot) + " 配送完成");
            }
        }

        /// <summary>对当前选中的机器人下发送货任务：优先开到下一个站点，找不到路时回退站内流程。</summary>
        public void StartDelivery()
        {
            StartDeliveryFor(Selected);
        }

        /// <summary>对指定机器人下达任务（充电完成后自动继续也走这里，避免误派到别的车）。</summary>
        public void StartDeliveryFor(DeliveryRobotController robot)
        {
            if (robot == null)
            {
                AddLog("没有选中机器人");
                return;
            }

            MissionState mission = MissionOf(robot);

            if (mission.Phase == DeliveryPhase.Working)
            {
                AddLog(RobotRegistry.PrettyName(robot) + " 已在配送中");
                return;
            }

            // 低电先在本站电桩补到 80%，再自动继续任务。
            if (BatteryOf(robot) < 30f && !mission.Charging)
            {
                StartCoroutine(ChargeThenDeliver(robot));
                return;
            }

            // 本站闭环：去本站取件柜取货，再到本站送件柜或片区货柜群交付，不跨站。
            if (trips != null && trips.DispatchStationLoop(robot))
            {
                mission.Phase = DeliveryPhase.Working;
                mission.Progress = 0f;
                mission.FallbackTime = 0f;

                string target = string.IsNullOrEmpty(trips.HubDistrictOf(robot))
                    ? "送件柜"
                    : trips.HubDistrictOf(robot);
                AddLog(RobotRegistry.PrettyName(robot) + " 本站取件柜取货 → " + target + " 交付");
                return;
            }

            mission.Phase = DeliveryPhase.Working;
            mission.Progress = 0f;
            mission.FallbackTime = 0f;

            if (robot.drone != null)
            {
                robot.DispatchDrone();
            }
            else
            {
                robot.OpenCargo();
            }

            AddLog(RobotRegistry.PrettyName(robot) + " 开始配送（站内）");
        }

        /// <summary>低电时在站点电桩补电到 80%，然后自动继续被推迟的配送。</summary>
        private System.Collections.IEnumerator ChargeThenDeliver(DeliveryRobotController robot)
        {
            MissionState mission = MissionOf(robot);
            mission.Charging = true;
            robot.SetStatus(DeliveryRobotStatus.Charging);
            AddLog(RobotRegistry.PrettyName(robot) + " 电量低，在站点充电");

            while (BatteryOf(robot) < 80f)
            {
                _battery[robot] = Mathf.Min(100f, BatteryOf(robot) + 6f * Time.deltaTime);
                yield return null;
            }

            robot.SetStatus(DeliveryRobotStatus.Idle);
            mission.Charging = false;
            AddLog(RobotRegistry.PrettyName(robot) + " 充电完成（80%），继续任务");
            StartDeliveryFor(robot);
        }

        /// <summary>行驶途中由 RobotDeliveryTrips 回报进度。</summary>
        public void ReportProgress(DeliveryRobotController robot, float value)
        {
            if (robot == null)
            {
                return;
            }

            MissionOf(robot).Progress = Mathf.Clamp01(value);
            if (Time.frameCount % 8 == 0)
            {
                Changed?.Invoke();
            }
        }

        /// <summary>单台机器人完成整趟配送。</summary>
        public void CompleteDelivery(DeliveryRobotController robot, string message)
        {
            if (robot == null)
            {
                return;
            }

            MissionState mission = MissionOf(robot);
            mission.Phase = DeliveryPhase.Completed;
            mission.Progress = 1f;
            AddLog(message);
        }

        public MissionState MissionOf(DeliveryRobotController robot)
        {
            if (robot == null)
            {
                return null;
            }

            if (!_missions.TryGetValue(robot, out MissionState mission))
            {
                mission = new MissionState();
                _missions[robot] = mission;
            }

            return mission;
        }

        public DeliveryPhase PhaseOf(DeliveryRobotController robot)
        {
            return robot != null ? MissionOf(robot).Phase : DeliveryPhase.None;
        }

        public float ProgressOf(DeliveryRobotController robot)
        {
            return robot != null ? MissionOf(robot).Progress : 0f;
        }

        public bool IsCharging(DeliveryRobotController robot)
        {
            return robot != null && MissionOf(robot).Charging;
        }

        public bool IsTripActive(DeliveryRobotController robot)
        {
            return trips != null && trips.IsBusyFor(robot);
        }

        /// <summary>正在执行任务的机器人数（HUD 顶部显示）。</summary>
        public int ActiveMissionCount()
        {
            int count = 0;
            for (int i = 0; i < registry.Robots.Count; i++)
            {
                if (PhaseOf(registry.Robots[i]) == DeliveryPhase.Working)
                {
                    count++;
                }
            }

            return count;
        }

        public void SelectRobot(DeliveryRobotController robot, bool focusCamera = true)
        {
            if (robot == null)
            {
                return;
            }

            Selected = robot;

            if (focusCamera && rig != null)
            {
                rig.Follow(robot.transform);
            }

            AddLog("选中 " + RobotRegistry.PrettyName(robot));
        }

        public float BatteryOf(DeliveryRobotController robot)
        {
            return _battery.TryGetValue(robot, out float value) ? value : 0f;
        }

        public string StatusText(DeliveryRobotController robot)
        {
            if (robot == null)
            {
                return "-";
            }

            // 被别的车挡住正在侧向让路时，状态显示“让行中”，比单纯“待命”更好解释。
            if (trips != null && trips.IsWaitingForRobot(robot))
            {
                return "让行中";
            }

            switch (robot.Status)
            {
                case DeliveryRobotStatus.Idle: return "待命";
                case DeliveryRobotStatus.Loading: return "装卸中";
                case DeliveryRobotStatus.Driving: return "行驶中";
                case DeliveryRobotStatus.Dispatching: return "派件中";
                case DeliveryRobotStatus.Returning: return "返航中";
                case DeliveryRobotStatus.Charging: return "充电中";
                default: return robot.Status.ToString();
            }
        }

        public void ToggleCargo()
        {
            if (Selected == null)
            {
                return;
            }

            if (Selected.CargoOpenAmount > 0.5f)
            {
                Selected.CloseCargo();
                AddLog(RobotRegistry.PrettyName(Selected) + " 关闭货舱");
            }
            else
            {
                Selected.OpenCargo();
                AddLog(RobotRegistry.PrettyName(Selected) + " 打开货舱");
            }
        }

        public void ToggleDrone()
        {
            if (Selected == null)
            {
                return;
            }

            if (Selected.drone == null)
            {
                AddLog(RobotRegistry.PrettyName(Selected) + " 没有无人机平台");
                return;
            }

            if (Selected.drone.IsAirborne)
            {
                Selected.RecallDrone();
                AddLog(RobotRegistry.PrettyName(Selected) + " 召回无人机");
            }
            else
            {
                Selected.DispatchDrone();
                AddLog(RobotRegistry.PrettyName(Selected) + " 派出无人机");
            }
        }

        public void FollowSelected()
        {
            if (Selected != null && rig != null)
            {
                rig.Follow(Selected.transform);
                AddLog("镜头切换：跟随");
            }
        }

        public void FocusSelected()
        {
            if (Selected != null && rig != null)
            {
                rig.Focus(Selected.transform);
                AddLog("镜头切换：特写");
            }
        }

        public void ShowGlobal()
        {
            if (rig != null)
            {
                rig.GoGlobal();
                AddLog("镜头切换：全局");
            }
        }

        public void AddLog(string message)
        {
            Logs.Insert(0, DateTime.Now.ToString("HH:mm:ss") + "   " + message);
            while (Logs.Count > 8)
            {
                Logs.RemoveAt(Logs.Count - 1);
            }

            Changed?.Invoke();
        }
    }
}
