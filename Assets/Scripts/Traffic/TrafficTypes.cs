namespace FutureCommunity.Traffic
{
    /// <summary>路口放行轴向：南北向或东西向。</summary>
    public enum TrafficAxis
    {
        NorthSouth,
        EastWest
    }

    /// <summary>某一轴向当前的灯色。</summary>
    public enum TrafficLightState
    {
        Red,
        Yellow,
        Green
    }

    /// <summary>车辆在路口的行驶方向，用于查询对应相位。</summary>
    public enum TrafficMovement
    {
        Straight,
        Left,
        Right
    }

    /// <summary>
    /// 车辆读取信号灯状态的抽象接口。
    /// 车辆不直接依赖具体信号控制器，方便换成别的路口实现或在测试里替换。
    /// </summary>
    public interface ITrafficSignalSource
    {
        TrafficLightState GetState(TrafficAxis axis, TrafficMovement movement = TrafficMovement.Straight);
    }
}
