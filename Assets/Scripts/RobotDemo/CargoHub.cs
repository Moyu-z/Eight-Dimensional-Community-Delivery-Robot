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
    }
}
