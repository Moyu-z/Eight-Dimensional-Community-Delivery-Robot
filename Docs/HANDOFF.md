# 交接说明（HANDOFF）

> 用途：这个会话已经历两次上下文压缩，后续如果开新会话，把本文件作为第一条上下文即可继续。
> 最后更新：2026-12-05，提交 `9c5c794`（开门对齐最近柜门 + 本交接文档）。

## 新会话开场提示（复制这段即可）

> 读 `Docs/HANDOFF.md` 和 `Docs/DevLog.md` 最近三节，继续未来社区配送机器人项目。
> 当前主线是“一站多机”：先做站台扩容与双停机位，再做多机调度与柜门占用，最后补无灯路口机动车灯、Heavy 站升降台动画。
> 每次改动按“recompile → 重建场景 → Play 实测 → 提交推送”走，先读现有代码再动手。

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

- `9c5c794` 开门对齐最近柜门 + 本交接文档
- `637b399` 单门开启、离开即关、精确回位、出场转向
- `4f02dfd` 横道内垂直过街 + 冷链接口行人灯
- `c313909` 站点双柜银行 + 落位校验
- `c0c087b` 精细货柜 prefab + 原型场景

---

## 审查结论（2026-12-05）

### 已经稳定、可以当作基线的部分

- 网格 A*：道路禁行、斑马线挖通、草坪按最上层地表禁行、地面高度、站点/货柜前场清空；
- 单机配送闭环：取件柜 → 片区货柜群 → 精确回位，约 35 秒，日志与进度正常；
- 交通：行人灯/机动车灯同相位，机动车会为机器人刹车，横道内垂直过街；
- 货柜：精细 prefab、只开最近一扇、离开 2.8 m 自动关、落位不压路不嵌楼；
- 碰撞：站台/货柜有 Collider，机器人 SphereCast 遇撞停车。

### 结构性问题（做“一站多机”前必须处理）

| 风险 | 位置 | 说明 | 建议 |
|---|---|---|---|
| 单例配送状态 | `RobotDeliveryTrips`（`IsBusy`/`Robot`/`_phase` 单份） | 同一时间只能有一台机器人在跑 | 改成每台机器人一份 `TripState`（字典或每机器人挂一个组件） |
| 全局配送阶段 | `RobotDemoController.Phase`、`DeliveryProgress` 单份 | HUD 所有机器人共享一个进度 | 进度/阶段改为按机器人查询 |
| 柜门无占用表 | `CargoLocker.OpenFor` | 两台机器人同时到达会各开一扇，但无法表达“这扇被占用” | 加 `ReservedBy` 与 `TryReserve(robot)`，离开释放 |
| 机器人互穿 | 机器人 Collider 是 Trigger，SphereCast 忽略 | 多机同场会互相穿过 | 机器人之间距离 <1.5 m 刹车，或加非 Trigger 碰撞层 |
| HUD 列表固定高度 | `RobotHud` 左侧列表 | 5 台正好，9 台会溢出 | 行高压缩 + 滚动视图 |
| 停机位不存在 | 站点生成 | 目前只有一块 Pad | 站台加宽到 5.6 m，两个停机位 x=±1.15 |

### 其他技术债

- 无灯路口只有行人灯，没有机动车灯；
- Heavy 站 `LiftPlatform`/`LiftLip` 是静态装饰，无升降动画；
- 出场第一段是“原地转向 + 直行”，但没有胶囊体扫掠兜底；
- 货柜开门只有柜门动画，屏幕/LED 没有和装卸状态联动。

---

## 下一阶段任务卡

### 任务 A：一站多机（优先级最高）

范围：
1. `FutureCommunityRobotStationBuilder`
   - 站台宽度 3.2 → 5.6 m，深度 +0.4 m，雨棚同步加宽；
   - 两个停机位 `ParkingSlot_1/2`，局部 x = ±1.15；
   - 机器人实例 2 台/站（`Robot_<Kind>_Station`、`_2`），Truck 型只放 1 台；
   - 柜银行候选位置随站台加宽重新校验，避免压停机位。
2. `RobotRegistry`
   - 收集全部机器人，`PrettyName` 增加“1 号/2 号”；
   - HUD 列表行高 34 px、最多 8 行 + 滚动。
3. `RobotDemoController`
   - 电池、状态、进度全部按机器人键；
   - 只对当前选中机器人显示进度。
4. `RobotDeliveryTrips`
   - 每台机器人独立状态机：`Dictionary<DeliveryRobotController, TripState>`；
   - 同站两台机器人错峰 2 秒出发，避免抢柜门；
   - 柜门 `TryReserve`，取件/交付完成或离开时释放。
5. 机器人互避
   - 移动前检查其它机器人距离，<1.5 m 且在自己前方时刹车等待。

验收：
- 9 台机器人各自停在停机位，包围盒不与站台构件相交；
- 任选一台开始配送，其它机器人面板状态不被改写；
- 两个不同站点可同时配送；
- 同站两台不会开同一扇柜门，也不会互相穿过；
- 回位坐标与各自停机位一致。

### 任务 B：无灯路口机动车灯

- 复用 `FutureCommunityCrossingSignalBuilder` 的“找无灯过街点”逻辑；
- 以横道中心聚成路口，若 20 m 内无 `SignalLens_`，补一组机动车灯头；
- 新灯头挂在 `TrafficSignals` 控制器节点下，命名 `SignalLens_NS_Straight` 等，沿用全局相位；
- 验收：补灯路口有机动车灯，机器人过街仍按红灯等待，Console 0 报错。

### 任务 C：Heavy 站升降台

- 二选一：
  1. 删除 `LiftPlatform`/`LiftLip`；
  2. 新增 `HeavyLiftPlatform`：机器人进入 3 m 内且开舱时平台降到地面，完成后升回。
- 验收：动画不穿模、不挡机器人。

### 建议顺序与节奏

1. A-1 站台加宽 + 双停机位 + 双机器人（只生成，不改调度）→ 重建看外观；
2. A-2 注册/HUD/面板按机器人拆分 → 逐台选中验证；
3. A-3 每机器人状态机 + 柜门占用 → 两站并发配送；
4. A-4 机器人互避 → 同站双机同时出发；
5. B → C。

每一步都提交一次，避免一次性大改后难回滚。
