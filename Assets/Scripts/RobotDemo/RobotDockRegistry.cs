using System.Collections.Generic;
using FutureCommunity.Robots;
using UnityEngine;

namespace FutureCommunity.Demo
{
    /// <summary>收集所有站点的货柜，按机器人所属站点取对应的取件/送件柜。</summary>
    public class RobotDockRegistry : MonoBehaviour
    {
        public readonly List<RobotCargoDock> Docks = new List<RobotCargoDock>();

        private void Awake()
        {
            Docks.Clear();
            Docks.AddRange(Object.FindObjectsByType<RobotCargoDock>(FindObjectsSortMode.None));
        }

        public RobotCargoDock Get(DeliveryRobotController robot, CargoDockKind kind)
        {
            if (robot == null || robot.transform.parent == null)
            {
                return null;
            }

            string station = robot.transform.parent.name;
            for (int i = 0; i < Docks.Count; i++)
            {
                RobotCargoDock dock = Docks[i];
                if (dock != null && dock.kind == kind && dock.stationRoot == station)
                {
                    return dock;
                }
            }

            return null;
        }
    }
}
