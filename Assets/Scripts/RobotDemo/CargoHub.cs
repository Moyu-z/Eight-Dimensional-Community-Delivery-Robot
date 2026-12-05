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

        /// <summary>
        /// 给这台车预定一扇空柜门（出发时就锁，避免两台车抢同一扇）。
        /// 优先挑朝向停靠点那一排的柜门，这样投递位的横向偏移才有意义。
        /// </summary>
        public CargoLocker Reserve(DeliveryRobotController robot)
        {
            if (lockers == null || lockers.Length == 0)
            {
                lockers = GetComponentsInChildren<CargoLocker>();
            }

            if (lockers.Length == 0 || robot == null)
            {
                return null;
            }

            Vector3 forward = FacingDirection();
            CargoLocker bestFront = null;
            float bestFrontDistance = float.MaxValue;
            CargoLocker bestAny = null;
            float bestAnyDistance = float.MaxValue;

            for (int i = 0; i < lockers.Length; i++)
            {
                CargoLocker locker = lockers[i];
                if (locker == null || !locker.AvailableFor(robot))
                {
                    continue;
                }

                float distance = Vector3.Distance(locker.transform.position, robot.transform.position);
                if (distance < bestAnyDistance)
                {
                    bestAnyDistance = distance;
                    bestAny = locker;
                }

                Vector3 toLocker = locker.transform.position - transform.position;
                toLocker.y = 0f;
                if (Vector3.Dot(toLocker, forward) > 0f && distance < bestFrontDistance)
                {
                    bestFrontDistance = distance;
                    bestFront = locker;
                }
            }

            CargoLocker chosen = bestFront != null ? bestFront : bestAny;
            return chosen != null && chosen.TryReserve(robot) ? chosen : null;
        }

        /// <summary>
        /// 这台车投递时该停在哪：进深沿用 DropPoint，横向对准自己锁定的那扇柜门，
        /// 同站两台车因此停在不同列，不会挤在同一个点上互相顶住。
        /// </summary>
        public Vector3 DropPointFor(CargoLocker locker)
        {
            Vector3 basePoint = dropPoint != null ? dropPoint.position : transform.position;
            if (locker == null)
            {
                return basePoint;
            }

            Vector3 forward = FacingDirection();
            Vector3 offset = basePoint - transform.position;
            offset.y = 0f;
            float depth = offset.magnitude;
            if (depth < 0.01f)
            {
                return basePoint;
            }

            Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 toLocker = locker.transform.position - transform.position;
            toLocker.y = 0f;

            // 只有朝停靠点那一排的柜门才按柜门列偏移；背面柜门直接停在原点。
            float lateral = Vector3.Dot(toLocker, forward) > 0f ? Vector3.Dot(toLocker, side) : 0f;

            Vector3 point = transform.position + forward * depth + side * lateral;
            point.y = basePoint.y;
            return point;
        }

        /// <summary>柜群正面朝向（从柜群指向停靠点）。</summary>
        private Vector3 FacingDirection()
        {
            Vector3 basePoint = dropPoint != null ? dropPoint.position : transform.position;
            Vector3 forward = basePoint - transform.position;
            forward.y = 0f;
            return forward.sqrMagnitude > 0.01f ? forward.normalized : transform.forward;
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
