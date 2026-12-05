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

        /// <summary>机器人到达时打开一个空柜门，动画结束会自动关闭。</summary>
        public void PlayDelivery()
        {
            if (lockers == null || lockers.Length == 0)
            {
                return;
            }

            int opened = 0;
            for (int i = 0; i < lockers.Length && opened < 2; i++)
            {
                if (lockers[i] != null && !lockers[i].IsOpen)
                {
                    lockers[i].Open();
                    opened++;
                }
            }
        }
    }
}
