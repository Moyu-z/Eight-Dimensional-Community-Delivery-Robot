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

        /// <summary>把 prefab 名转成界面显示名。</summary>
        public static string PrettyName(DeliveryRobotController robot)
        {
            string raw = robot.name.Replace("Robot_", string.Empty).Replace("_Station", string.Empty);

            switch (raw)
            {
                case "Parcel": return "标准配送 · Parcel";
                case "Cold": return "冷链配送 · ColdChain";
                case "Meal": return "餐饮热食 · Meal";
                case "Medical": return "医疗冷链 · Medical";
                case "Heavy": return "重载搬运 · Heavy";
                default: return raw;
            }
        }
    }
}
