using FutureCommunity;
using UnityEngine;

namespace FutureCommunity.Traffic
{
    /// <summary>
    /// 把场景里的 CommunityTrafficSignalController 适配成车辆可读的信号源。
    /// 车辆只依赖 ITrafficSignalSource，不直接引用具体控制器。
    /// </summary>
    [DisallowMultipleComponent]
    public class TrafficSignalBridge : MonoBehaviour, ITrafficSignalSource
    {
        [Tooltip("场景里的信号灯总控制器")]
        public CommunityTrafficSignalController controller;

        [Tooltip("找不到控制器时使用的兜底灯色")]
        public TrafficLightState fallback = TrafficLightState.Green;

        public TrafficLightState GetState(TrafficAxis axis, TrafficMovement movement = TrafficMovement.Straight)
        {
            return controller != null ? controller.GetState(axis, movement) : fallback;
        }
    }
}
