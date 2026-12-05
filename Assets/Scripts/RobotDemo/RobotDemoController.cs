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
    /// </summary>
    public class RobotDemoController : MonoBehaviour
    {
        public RobotRegistry registry;
        public CameraRig rig;
        public RobotDeliveryTrips trips;

        public DeliveryRobotController Selected { get; private set; }
        public event Action Changed;

        public DeliveryPhase Phase { get; private set; }
        public float DeliveryProgress { get; private set; }
        public DeliveryRobotController DeliveryRobot { get; private set; }

        private const float DeliveryDuration = 6f;
        private float _deliveryTime;

        public readonly List<string> Logs = new List<string>();

        private readonly Dictionary<DeliveryRobotController, float> _battery =
            new Dictionary<DeliveryRobotController, float>();

        private bool _charging;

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
            }

            AddLog("调度系统就绪：" + registry.Robots.Count + " 台配送机器人");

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

        private void UpdateDelivery()
        {
            if (trips != null && trips.IsBusy)
            {
                return;
            }

            if (Phase != DeliveryPhase.Working || DeliveryRobot == null)
            {
                return;
            }

            _deliveryTime += Time.deltaTime;
            DeliveryProgress = Mathf.Clamp01(_deliveryTime / DeliveryDuration);

            if (DeliveryProgress < 1f)
            {
                return;
            }

            DeliveryRobot.CloseCargo();
            if (DeliveryRobot.drone != null && DeliveryRobot.drone.IsAirborne)
            {
                DeliveryRobot.RecallDrone();
            }

            Phase = DeliveryPhase.Completed;
            AddLog(RobotRegistry.PrettyName(DeliveryRobot) + " 配送完成");
        }

        /// <summary>对当前选中的机器人下发送货任务：优先开到下一个站点，找不到路时回退站内流程。</summary>
        public void StartDelivery()
        {
            if (Selected == null)
            {
                AddLog("没有选中机器人");
                return;
            }

            if (Phase == DeliveryPhase.Working)
            {
                AddLog("已有配送任务进行中");
                return;
            }

            // 低电先在本站电桩补到 80%，再自动继续任务。
            if (BatteryOf(Selected) < 30f && !_charging)
            {
                StartCoroutine(ChargeThenDeliver(Selected));
                return;
            }

            // 本站闭环：去本站取件柜取货，再到本站送件柜或片区货柜群交付，不跨站。
            if (trips != null && trips.DispatchStationLoop(Selected))
            {
                DeliveryRobot = Selected;
                _deliveryTime = 0f;
                DeliveryProgress = 0f;
                Phase = DeliveryPhase.Working;

                string target = string.IsNullOrEmpty(trips.HubDistrict)
                    ? "送件柜"
                    : trips.HubDistrict;
                AddLog(RobotRegistry.PrettyName(Selected) + " 本站取件柜取货 → " + target + " 交付");
                return;
            }

            DeliveryRobot = Selected;
            _deliveryTime = 0f;
            DeliveryProgress = 0f;
            Phase = DeliveryPhase.Working;

            if (DeliveryRobot.drone != null)
            {
                DeliveryRobot.DispatchDrone();
            }
            else
            {
                DeliveryRobot.OpenCargo();
            }

            AddLog(RobotRegistry.PrettyName(DeliveryRobot) + " 开始配送（站内）");
        }

        /// <summary>低电时在站点电桩补电到 80%，然后自动继续被推迟的配送。</summary>
        private System.Collections.IEnumerator ChargeThenDeliver(DeliveryRobotController robot)
        {
            _charging = true;
            robot.SetStatus(DeliveryRobotStatus.Charging);
            AddLog(RobotRegistry.PrettyName(robot) + " 电量低，在站点充电");

            while (BatteryOf(robot) < 80f)
            {
                _battery[robot] = Mathf.Min(100f, BatteryOf(robot) + 6f * Time.deltaTime);
                yield return null;
            }

            robot.SetStatus(DeliveryRobotStatus.Idle);
            _charging = false;
            AddLog(RobotRegistry.PrettyName(robot) + " 充电完成（80%），继续任务");
            StartDelivery();
        }

        /// <summary>行驶途中由 RobotDeliveryTrips 回报进度。</summary>
        public void ReportProgress(float value)
        {
            DeliveryProgress = Mathf.Clamp01(value);
            if (Time.frameCount % 8 == 0)
            {
                Changed?.Invoke();
            }
        }

        /// <summary>跨站配送完成。</summary>
        public void CompleteDelivery(string message)
        {
            Phase = DeliveryPhase.Completed;
            DeliveryProgress = 1f;
            AddLog(message);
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
