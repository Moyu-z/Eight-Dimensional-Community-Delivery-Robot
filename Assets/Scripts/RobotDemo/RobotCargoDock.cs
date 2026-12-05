using FutureCommunity.Robots;
using UnityEngine;

namespace FutureCommunity.Demo
{
    public enum CargoDockKind
    {
        Pickup,
        Delivery
    }

    /// <summary>站点旁的货柜：取件柜或送件柜，机器人只服务本站的货柜。</summary>
    public class RobotCargoDock : MonoBehaviour
    {
        public CargoDockKind kind;
        public Transform approach;
        public string stationRoot;

        private CargoLocker[] _lockers;

        /// <summary>这组柜子里的货柜门（取件柜/送件柜，通常两台）。</summary>
        public CargoLocker[] Lockers
        {
            get
            {
                if (_lockers == null || _lockers.Length == 0)
                {
                    _lockers = GetComponentsInChildren<CargoLocker>();
                }

                return _lockers;
            }
        }

        /// <summary>
        /// 给这台车锁定一扇柜门，并返回该门前的停靠点。
        /// 一站多机时两台车会各自锁到不同柜门，从而停在不同位置，不会挤在同一点抢门。
        /// </summary>
        public bool TryReserveApproach(DeliveryRobotController robot, out Vector3 point, out CargoLocker locker)
        {
            locker = CargoLocker.ReserveNearest(Lockers, robot);

            if (locker != null)
            {
                // 柜门正前方 1.15 m：与整组柜子中心停靠点同样的进深，只是横向对准自己的门。
                point = locker.transform.position + transform.forward * 1.15f;
                point.y = approach != null ? approach.position.y : locker.transform.position.y + 0.25f;
                return true;
            }

            if (approach != null)
            {
                point = approach.position;
                return true;
            }

            point = transform.position;
            return false;
        }
    }
}
