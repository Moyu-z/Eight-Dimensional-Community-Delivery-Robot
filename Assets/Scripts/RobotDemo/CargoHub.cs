using FutureCommunity.Robots;
using UnityEngine;

namespace FutureCommunity.Demo
{
    /// <summary>片区共享货柜群：多组大柜体，负责一片区域的收件；机器人按所属片区到这里投递。</summary>
    public class CargoHub : MonoBehaviour
    {
        public string district;
        public string stationRoot;
        public Transform dropPoint;
        public int lockerCount;
        public CargoLocker[] lockers;

        private void Awake()
        {
            lockers = GetComponentsInChildren<CargoLocker>();
        }

        /// <summary>只开离机器人最近的一个空柜门；机器人离开后柜门自动关闭。</summary>
        public void PlayDelivery(DeliveryRobotController robot)
        {
            if (lockers == null || robot == null)
            {
                return;
            }

            CargoLocker best = null;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < lockers.Length; i++)
            {
                if (lockers[i] == null || lockers[i].IsOpen)
                {
                    continue;
                }

                float distance = Vector3.Distance(lockers[i].transform.position, robot.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = lockers[i];
                }
            }

            if (best != null)
            {
                best.OpenFor(robot);
            }
        }
    }
}
