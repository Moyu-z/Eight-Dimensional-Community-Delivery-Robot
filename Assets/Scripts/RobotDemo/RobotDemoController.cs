using System;
using System.Collections.Generic;
using FutureCommunity.Robots;
using UnityEngine;

namespace FutureCommunity.Demo
{
    /// <summary>
    /// 配送机器人演示的调度层：维护选中机器人、电量、事件日志，
    /// 把界面按钮翻译成机器人控制器上的命令。
    /// </summary>
    public class RobotDemoController : MonoBehaviour
    {
        public RobotRegistry registry;
        public CameraRig rig;

        public DeliveryRobotController Selected { get; private set; }
        public event Action Changed;

        public readonly List<string> Logs = new List<string>();

        private readonly Dictionary<DeliveryRobotController, float> _battery =
            new Dictionary<DeliveryRobotController, float>();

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
