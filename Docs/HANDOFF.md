# 交接说明（HANDOFF）

> 用途：这个会话已经历两次上下文压缩，后续如果开新会话，把本文件作为第一条上下文即可继续。
> 最后更新：2026-12-05，提交 `637b399` 之后（开门对齐修正待提交）。

## 项目

- 路径：`D:\work\My project`
- Unity：6000.3.9f1（URP 17.3），主场景 `Assets/Scenes/FutureCommunity_Blockout.unity`
- 场景是**程序化生成**的：菜单 `Tools → Future Community → Build Blockout Scene 未来社区`，或 eval：
  ```csharp
  FutureCommunity.EditorTools.FutureCommunityBlockoutBuilder.Build();
  ```
- 全量重建约 90 秒；必须**先退出 Play Mode**，否则报“请先退出 Play Mode”。

## 关键脚本

| 文件 | 作用 |
|---|---|
| `Assets/Editor/FutureCommunityBlockoutBuilder.cs` | 总构建入口，依次生成街区、站点、货柜群、行人灯、交通、机器人系统 |
| `Assets/Editor/FutureCommunityRobotStationBuilder.cs` | 5 个机器人站点、站台构件、双柜银行、站点碰撞体 |
| `Assets/Editor/FutureCommunityCargoHubBuilder.cs` | 4 个片区共享货柜群（住宅/餐饮/医院/冷链），落位校验、充电桩 |
| `Assets/Editor/FutureCommunityCrossingSignalBuilder.cs` | 给缺信号灯的过街点补行人灯杆 |
| `Assets/Editor/FutureCommunityLockerBuilder.cs` | 精细货柜 prefab + 原型场景 `Assets/Scenes/LockerPrototype.unity` |
| `Assets/Scripts/RobotDemo/RobotRoutePlanner.cs` | 1 m 网格 A*：道路禁止、斑马线挖通、草坪按最上层地表禁行、站台/货柜前场清空、地面高度图 |
| `Assets/Scripts/RobotDemo/RobotDeliveryTrips.cs` | 配送状态机：出场 → 取件柜装货 → 片区货柜群交付 → 回位；过街等灯、横道内垂直约束、精确回位 |
| `Assets/Scripts/RobotDemo/RobotDemoController.cs` | 选择、电池、低电充电、日志、HUD 数据 |
| `Assets/Scripts/RobotDemo/CargoHub.cs` / `CargoLocker.cs` | 货柜群交互；柜门 105° 动画，只开离机器人最近的一扇，机器人离开 2.8 m 自动关 |
| `Assets/Scripts/CommunityTrafficSignalController.cs` | 全局机动车/行人灯相位；行人灯按 `_NS`/`_EW` 后缀匹配 |
| `Assets/Scripts/DeliveryRobotController.cs` | 机器人货舱/无人机机构、状态 |

## 当前已完成并验证

- 配送闭环：本站取件柜 → 本站片区货柜群 → 精确回位；Parcel 全程约 35 秒；
- 过街只走斑马线、等待机动车红灯，机动车会为机器人刹车；
- 草坪/种植带禁止通行；道路只允许横道通过；
- 站点双柜银行（各 2 台，Medical 2 个单柜），Heavy 不生成柜子；
- 柜门只开最近一扇、机器人离开自动关；
- 低电 <30% 在站点充到 80% 再继续；
- 冷链接口补了 2 根行人灯；
- 站台/货柜都有碰撞体，机器人 SphereCast 遇撞停车。

## 已知问题 / 下一步

1. **一站多机**：站台仍是一台机器人，需要加宽站台、两个停机位、HUD 列表滚动、按停机位调度；
2. **无灯路口的机动车灯**：目前只补了行人灯；
3. **Heavy 站的 `LiftPlatform` / `LiftLip`**：是重载站的上货升降台模型，目前只是静态装饰，没有升降动画；
4. 出站/贴边仍建议加“胶囊体逐帧扫掠 + 回退到安全点”；
5. 货柜开门动画只有柜门，没有货箱/屏幕联动。

## 测试方法

1. Play；
2. 左侧选机器人（或点模型）；
3. 点“开始配送”；
4. 期望日志：“本站取件柜取货 → 片区货柜群 交付”→“完成 … 投递并返回站点”；
5. 验证点：只开一扇柜门、机器人离开后关门、回位坐标与出发一致、Console 0 报错。

## 工程注意

- Unity MCP 工具偶尔报 400/unknown tool，重试或改用 `unity_eval` 即可；
- 生成场景后务必保存（Builder 内部会保存）；
- 临时相机截图要 `DestroyImmediate`，RenderTexture 用 `ReleaseTemporary`；
- 每次改动后：recompile → （如涉及场景）rebuild → Play 实测 → 提交推送。

## 最近提交

- `637b399` 单门开启、离开即关、精确回位、出场转向
- `4f02dfd` 横道内垂直过街 + 冷链接口行人灯
- `c313909` 站点双柜银行 + 落位校验
- `c0c087b` 精细货柜 prefab + 原型场景
