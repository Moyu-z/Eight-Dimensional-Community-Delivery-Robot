using System.Collections.Generic;
using FutureCommunity.Robots;
using UnityEngine;

namespace FutureCommunity.Demo
{
    /// <summary>
    /// 运行时机器人清单：收集场景里的所有配送机器人，生成显示名，
    /// 并给没有碰撞体的机器人补一个触发器包围盒，供鼠标拾取使用。
    /// </summary>
    public class RobotRegistry : MonoBehaviour
    {
        public readonly List<DeliveryRobotController> Robots = new List<DeliveryRobotController>();
        public readonly List<string> DisplayNames = new List<string>();

        private void Awake()
        {
            Reb();
        }

        public void Reb()
        {
            Robots.Clear();
            DisplayNames.Clear();

            var found = new List<DeliveryRobotController>(
                Object.FindObjectsByType<DeliveryRobotController>(FindObjectsSortMode.None));
            found.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            foreach (DeliveryRobotController robot in found)
            {
                Robots.Add(robot);
                DisplayNames.Add(PrettyName(robot));
                EnsureCollider(robot);
            }
        }

        private static void EnsureCollider(DeliveryRobotController robot)
        {
            if (robot.GetComponent<Collider>() != null)
            {
                return;
            }

            Renderer[] renderers = robot.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            BoxCollider box = robot.gameObject.AddComponent<BoxCollider>();
            box.center = robot.transform.InverseTransformPoint(bounds.center);
            box.size = bounds.size;
            box.isTrigger = true;
        }

        /// <summary>把 prefab 名转成界面显示名；一站多机时带停机位号（1 号 / 2 号）。</summary>
        public static string PrettyName(DeliveryRobotController robot)
        {
            if (robot == null)
            {
                return "-";
            }

            string raw = robot.name.Replace("Robot_", string.Empty).Replace("_Station", string.Empty);

            int slot = 1;
            if (raw.EndsWith("_2", System.StringComparison.Ordinal))
            {
                slot = 2;
                raw = raw.Substring(0, raw.Length - 2);
            }
            else if (raw.EndsWith("_3", System.StringComparison.Ordinal))
            {
                slot = 3;
                raw = raw.Substring(0, raw.Length - 2);
            }

            string label;
            switch (raw)
            {
                case "Parcel": label = "标准配送 · Parcel"; break;
                case "Cold": label = "冷链配送 · ColdChain"; break;
                case "Meal": label = "餐饮热食 · Meal"; break;
                case "Medical": label = "医疗冷链 · Medical"; break;
                case "Heavy": label = "重载搬运 · Heavy"; break;
                default: label = raw; break;
            }

            return label + " " + slot + " 号";
        }

        /// <summary>机器人所属站点根节点名，如 RobotStation_Parcel。</summary>
        public static string StationOf(DeliveryRobotController robot)
        {
            return robot != null && robot.transform.parent != null ? robot.transform.parent.name : string.Empty;
        }

        /// <summary>站点短名，如 Parcel。</summary>
        public static string StationShortName(DeliveryRobotController robot)
        {
            return StationOf(robot).Replace("RobotStation_", string.Empty);
        }
    }
}
