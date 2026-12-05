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

        /// <summary>给这台车预定一扇空柜门（出发时就锁，避免两台车抢同一扇）。</summary>
        public CargoLocker Reserve(DeliveryRobotController robot)
        {
            if (lockers == null || lockers.Length == 0)
            {
                lockers = GetComponentsInChildren<CargoLocker>();
            }

            return CargoLocker.ReserveNearest(lockers, robot);
        }

        /// <summary>打开出发时锁定的那扇门；锁丢了就退回“挑一扇空的”。</summary>
        public void PlayDeliveryAt(DeliveryRobotController robot, CargoLocker reserved)
        {
            if (reserved != null && reserved.AvailableFor(robot))
            {
                reserved.OpenFor(robot);
                return;
            }

            PlayDelivery(robot);
        }

        /// <summary>只开离机器人最近的一个空柜门；机器人离开后柜门自动关闭。</summary>
        public void PlayDelivery(DeliveryRobotController robot)
        {
            if (lockers == null || robot == null)
            {
                return;
            }

            CargoLocker best = CargoLocker.ReserveNearest(lockers, robot);
            if (best != null)
            {
                best.OpenFor(robot);
            }
        }
    }
}
