using UnityEngine;

namespace FutureCommunity.Demo
{
    /// <summary>
    /// 站点停机位：站台上的一个泊位，记录位号与所属站点。
    /// 站点生成时按位号摆放机器人；调度层按位号错峰出车、按位回位。
    /// </summary>
    public class RobotParkingSlot : MonoBehaviour
    {
        [Tooltip("位号，从 1 开始；1 号位为主位")]
        public int index = 1;

        [Tooltip("所属站点根节点名，如 RobotStation_Parcel")]
        public string stationRoot;

        [Tooltip("停在本位的机器人（运行时由 RobotRegistry 填充）")]
        public FutureCommunity.Robots.DeliveryRobotController occupant;

        public bool IsOccupied => occupant != null;

        /// <summary>机器人是否已经离开本位（用于判断泊位可复用）。</summary>
        public bool IsFree => occupant == null ||
                              Vector3.Distance(occupant.transform.position, transform.position) > 1.6f;
    }
}
