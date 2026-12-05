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
    }
}
