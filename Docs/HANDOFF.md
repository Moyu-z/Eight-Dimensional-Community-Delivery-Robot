# 交接说明（HANDOFF）

> 用途：这个会话已经历多次上下文压缩，后续如果开新会话，把本文件作为第一条上下文即可继续。
> 最后更新：2026-12-05，提交 `6ece7ec`（一站多机收尾 + 无灯路口机动车灯 + Heavy 尾板升降台）。

## 新会话开场提示（复制这段即可）

> 读 `Docs/HANDOFF.md` 和 `Docs/DevLog.md` 最近三节，继续未来社区配送机器人项目。
> 一站多机（A）、无灯路口机动车灯（B）、Heavy 尾板升降台（C）都已完成，见“已完成”与“下一阶段任务卡”。
> 每次改动按“recompile → 重建场景 → Play 实测 → 提交推送”走，先读现有代码再动手。

## 项目

- 路径：`D:\work\My project`
- Unity：6000.3.9f1（URP 17.3），主场景 `Assets/Scenes/FutureCommunity_Blockout.unity`
- 场景是**程序化生成**的：菜单 `Tools → Future Community → Build Blockout Scene 未来社区`，或 eval：
  ```csharp
  FutureCommunity.EditorTools.FutureCommunityBlockoutBuilder.Build();
  ```
- 全量重建约 90 秒；必须**先退出 Play Mode**，否则报“请先退出 Play Mode”。
- 改了机器人 prefab（`DeliveryRobotBuilder`）后要先跑
  `FutureCommunity.EditorTools.DeliveryRobotBuilder.BuildAll()` 再重建场景，否则站点里还是旧 prefab。

## 关键脚本

| 文件 | 作用 |
|---|---|
| `Assets/Editor/FutureCommunityBlockoutBuilder.cs` | 总构建入口，依次生成街区、站点、货柜群、行人灯/机动车灯、交通、机器人系统 |
| `Assets/Editor/FutureCommunityRobotStationBuilder.cs` | 5 个机器人站点：站台 5.6 m、`ParkingSlot_1/2`、双机器人、货柜银行落位校验 |
| `Assets/Editor/FutureCommunityCargoHubBuilder.cs` | 4 个片区共享货柜群（住宅/餐饮/医院/冷链），落位校验、充电桩 |
| `Assets/Editor/FutureCommunityCrossingSignalBuilder.cs` | 无灯过街点补灯：缺行人灯补行人灯、缺机动车灯补 `SignalLens_*` 灯头（挂在 `TrafficSignals` 下） |
| `Assets/Editor/FutureCommunityLockerBuilder.cs` | 精细货柜 prefab + 原型场景 `Assets/Scenes/LockerPrototype.unity` |
| `Assets/Editor/DeliveryRobotBuilder.cs` | 5 款机器人 prefab；Heavy 带 `RobotTailLift` 尾板 |
| `Assets/Scripts/RobotDemo/RobotRoutePlanner.cs` | 1 m 网格 A*：道路禁止、斑马线挖通、草坪禁行、站台/货柜前场清空、地面高度图 |
| `Assets/Scripts/RobotDemo/RobotDeliveryTrips.cs` | **每车一份 `TripState`** 的配送状态机；同站错峰 2 s、柜门预定、互避与侧移让路 |
| `Assets/Scripts/RobotDemo/RobotDemoController.cs` | 选择、电量、**按机器人**的阶段/进度/充电、日志、HUD 数据 |
| `Assets/Scripts/RobotDemo/RobotRegistry.cs` | 机器人清单、显示名（带 1 号/2 号）、StationOf/StationShortName |
| `Assets/Scripts/RobotDemo/RobotParkingSlot.cs` | 停机位：位号、所属站点、占用者 |
| `Assets/Scripts/RobotDemo/RobotHud.cs` | 深色 HUD：单行紧凑清单 + 滚动视口、底部指令面板、事件日志、姓名牌 |
| `Assets/Scripts/RobotDemo/CargoLocker.cs` / `CargoHub.cs` | 柜门动画（105°）、**柜门占用表** `ReservedBy/TryReserve/Release`、按柜门对齐的投递位 |
| `Assets/Scripts/CommunityTrafficSignalController.cs` | 全局机动车/行人灯相位；灯名 `SignalLens_{NS|EW}_{Left|Straight|Right}` |
| `Assets/Scripts/RobotTailLift.cs` | 重载车尾板：滑出 → 落地 → 放平舌板，开舱自动展开、关舱收回 |

## 当前已完成并验证

- **一站多机**：5 个站点共 9 台机器人，站台 5.6 m + 两个停机位，每车独立状态机可同时配送；
- 同站两车错峰 2 s 出发，取件柜与片区柜门在派车时按车预定，不会抢同一扇门；
- 两车互避：前方 1.5 m 内有车就停，1.2 s 后侧移让路，HUD 显示“让行中”；
- 配送闭环：本站取件柜 → 本站片区货柜群 → 精确回位（回位坐标/朝向与出发完全一致）；
- 过街只走斑马线、等待机动车红灯，机动车会为机器人刹车；冷链接口已补行人灯 + 机动车灯头；
- 草坪/种植带禁止通行；道路只允许横道通过；
- 站点双柜银行（Parcel/Meal/Cold 各 4 台，Medical 2 个单柜），Heavy 不生成柜子；
- 柜门只开最近一扇、机器人离开自动关、占用自动释放（90 s 超时兜底）；
- 低电 <30% 在站点充到 80% 再继续；
- Heavy 尾板升降台有完整展开/收回动画，落地行程按车体高度自适应；
- 站台/货柜都有碰撞体，机器人 SphereCast 遇撞停车。

## 已知问题 / 下一步

1. **中段横道补灯不完整**：只按 4 个站台附近补灯；场景里还有若干中段横道没有机动车灯（横道被车道标线切碎成很多片段，需要先正确合并成路口）；
2. **窄通道让行**：互避是“正面让行 + 侧移”，窄路仍靠 6 s 兜底减速通过，可考虑给 A* 加靠右横向偏置；
3. **Heavy 站没有货柜**（站台贴建筑、落位校验不通过），因此 Heavy 只跑站内流程，不参与片区配送；
4. **货柜开门只有柜门动画**，没有货箱/屏幕联动；
5. 出场/贴边仍建议加“胶囊体逐帧扫掠 + 回退到安全点”。

## 测试方法

1. Play；
2. 左侧清单点机器人（或点模型），底部显示该车状态；
3. 点“开始配送”：单台验证“本站取件柜取货 → 片区柜货柜群交付” → “完成 … 并返回停机位”；
4. 多机验证：连续点两台同站机器人（如 Parcel 1 号、2 号）各按一次“开始配送”，
   期望两台同时 Running，各自进度独立、只开各自那扇柜门、先后回位到各停机位；
5. 验证点：清单在途数量、柜门只开一扇、离开后关门、回位坐标与出发一致、Console 0 报错。

## 工程注意

- Unity MCP 工具偶尔报 400/unknown tool，重试或改用 `unity_eval` 即可；
- 生成场景后务必保存（Builder 内部会保存）；
- 临时相机截图要 `DestroyImmediate`，RenderTexture 用 `ReleaseTemporary`；
- 用 `simulate_pointer` 点 UI 时**先 move 再 click**，否则按钮收不到点击；
- 每次改动后：recompile →（如涉及 prefab/场景）重建 → Play 实测 → 提交推送。

## 最近提交

- `6ece7ec` 无灯路口机动车灯 + Heavy 尾板升降台动画 + 文档
- `7781858` 机器人互避、按柜门对齐的投递位与同行让路
- `70f63d9` 每车状态机、柜门占用与同站错峰出发
- `0151d35` 阶段/进度/电量按机器人各自一份，HUD 清单压缩 + 滚动
- `0e97df0` 站台加宽 5.6 m、双停机位与每站两台机器人

---

## 审查结论（2026-12-05，一站多机完成后）

### 已经稳定、可以当作基线的部分

- 网格 A*：道路禁行、斑马线挖通、草坪按最上层地表禁行、地面高度、站点/货柜前场清空；
- 多机调度：每车一份 `TripState` + 柜门占用表 + 同站错峰，6 台同场并发全部完成并精确回位；
- 互避：正面 1.5 m 刹停、1.2 s 后侧移让路、6 s 兜底减速通过，未出现互穿与永久卡死；
- 交通：行人灯/机动车灯同相位，机动车会为机器人刹车，横道内垂直过街；
- 货柜：精细 prefab、出发按车锁门、离开 2.8 m 自动关、落位不压路不嵌楼；
- 站点：5.6 m 站台 + 双停机位，机器人包围盒完全在站台内；
- 重载尾板：三段式展开/收回，落地行程按车体高度自适应。

### 仍然存在的技术债

| 风险 | 位置 | 说明 | 建议 |
|---|---|---|---|
| 横道片段识别 | `FutureCommunityCrossingSignalBuilder` | 2.5 m 邻接聚类会把一条横道切碎，全场景补灯会补错位置 | 先按车道/路沿几何合并成完整横道，再聚成路口 |
| 窄通道会车 | `RobotDeliveryTrips.BlockedByRobot` | 只有正面让行 + 侧移，窄路依赖 6 s 兜底 | A* 加靠右偏置，或加“倒车让行”状态 |
| Heavy 无货柜 | `FutureCommunityRobotStationBuilder.BuildCargoBank` | 站点贴建筑，落位校验永远不通过 | 换站址或放宽 Heavy 的落位校验 |
| 柜门与状态联动 | `CargoLocker.ApplyGlow` | 只有柜门 + LED，没有货箱/屏幕文案 | 加装卸状态文字/货箱出现动画 |

---

## 下一阶段任务卡

### 任务 A：全场景横道补灯（优先级最高）

- 先把斑马线条按“同一条横道”合并（同一路口各进口道分别为一条），再以横道中心 22 m 聚成路口；
- 每个路口按存在的方向补 `SignalLens_<轴向>_Straight`，仍沿用全局相位；
- 验收：场景内所有完整横道 20 m 内都有同轴向机动车灯，Console 0 报错，机器人过街行为不变。

### 任务 B：窄通道靠右行驶与倒车让行

- A* 生成路径后按 lane side 偏移 0.6–0.8 m，或对向冲突时给一台车“倒车让行”状态；
- 验收：同站两车在同一条路上相向而行时不再有互相等待超过 2 s 的情况。

### 任务 C：货柜装卸状态联动（可选）

- 柜门打开时屏幕显示“取件中/投递中”，货箱出现在柜口；
- 验收：截图可见屏幕文案与货箱，不穿模。

### 建议顺序与节奏

1. A（横道合并 + 全场景补灯）→ 重建 + 截图验证；
2. B（靠右行驶）→ Play 双机对向验证；
3. C（联动）→ 截图。

每一步都提交一次，避免一次性大改后难回滚。
