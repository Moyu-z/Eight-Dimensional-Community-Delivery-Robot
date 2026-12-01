# 场景与路网核查报告（2026-12-01）

**核查对象**：`Assets/Scenes/FutureCommunity_Blockout.unity` 当前状态（8014 个 Transform / 73 个沥青路面网格）
**核查依据**：`Docs/Requirement.md`（FR-01 / FR-11 / FR-12 / FR-13）、`Docs/MasterPlan.md`、`Docs/UrbanPlanning_References.md`
**结论**：**不满足**现有需求与规范要求，且道路存在系统性错位，不是单点瑕疵。

---

## 0. 一句话结论

东西向两条主路的**宽度参数与实际路面正好对调**（Z=0 建了 14 m、Z=100 只建了 6 m，而断面表/路口表按相反宽度生成），由此连带出斑马线、转角、信号灯、人行道、路缘石、盲道全部错位；再叠加**旧路未清、运河两处无桥、两座桥宽度不匹配**，当前路网不能算"正确"。

![路网问题定位](../Assets/Screenshots/Review/Overview_Annotated.png)

| 编号 | 问题 | 编号 | 问题 |
|---|---|---|---|
| 1 | Z=0 主路建 14 m、断面按 6 m | 6 | Z=100 桥 18 m / 路 6 m |
| 2 | Z=100 主路建 6 m、断面按 14 m | 7 | T 字路口北侧多余斑马线 |
| 3 | 南环路无桥穿运河 | 8 | 校门路距东环路 2 m |
| 4 | 北环路无桥穿运河 | 9 | 体育馆压在接入路上 |
| 5 | Z=0 桥 9 m / 路 14 m | 10 | 医院院区压占 D04 |

---

## 1. 核查方法（可复现）

| 手段 | 说明 |
|---|---|
| 场景读取 | `unity_eval` 遍历场景，统计道路/建筑/断面对象与包围盒 |
| 断面采样 | 沿 9 条街的横断面每 1–2 m 向下射线取顶面，判定"实际可见表面" |
| 人行道连续性 | 沿 18 条人行道中心线每 2 m 采样，判定顶面是否为 `Walk` |
| 俯视出图 | 正交俯视相机分块渲染（近景约 7–8 cm/px），见 `Assets/Screenshots/Review/` |
| 相交检测 | 建筑 AABB × 道路 AABB、道路 × 水系、道路接缝 AABB |

---

## 1.5 修复记录（2026-12-01 第二轮，已改代码并重建场景）

> 本节记录首轮核查后已落地的修改；下面 §2–§4 保留的是**修复前**的问题记录。

**已修复**

| # | 修改 | 位置 |
|---|---|---|
| 1 | Z=0 改 6 m、Z=100 改 14 m，Z=100 起点 −84.5；断面、路口、桥、信号灯全部跟随 `Bands` | `CommunityRoadNetwork.cs` 横向道路段 |
| 2 | 删除 D01/D02/D04 的 7 条旧路（9 m，顶面 0.10–0.12 m） | `FutureCommunityBlockoutBuilder.CreateRoadNetwork`、`FutureCommunityDistrict04Builder.CreateRoadGrid` |
| 3 | 路口改为自动推导：18 个路口全部生成 47 块转角铺装、485 条斑马线；按进口道判断，T 字路口不再画多余斑马线；人行道只在有路的一侧断开 | `GetIntersections` / `CreateCornerFillets` / `CreateCrosswalks` / `RoadSpans` |
| 4 | 8 处信号灯按实际路宽重算（`half + 2.4`），T 口只放 3 盏 | `CreateSignals` |
| 5 | 桥宽按断面生成（Z=0 13 m、Z=100 23 m），含两侧人行道桥面与栏杆 | `CreateBridge` |
| 6 | 南环路、北环路在两岸断开（各止于滨河路），不再压水面，水闸/跌水堰不再被路压住 | `Bands` + `CreateLatitudinalRoads` |
| 7 | 7 m 次干路取消 3 m 非机动车道（原来只剩 1 m 机动车道）；14 m 主路取消多余车道虚线 | `GetSideSection` / `CreateRoad` |
| 8 | D04 无人配送带、机器人驿站、雨水花园、滨水行道树、长椅移出 14 m 车行道 | `FutureCommunityDistrict04Builder`、`CreateStreetFurniture` |

**仍然待处理（需设计决策）**

1. ~~医院院区 131×170 m 压占 D04（35×33 m）与 D11（35×97 m）~~ → 已在 §1.8 通过院区东移（55…146）解决。
2. ~~医院院区内部暂无车行环路~~ → 已在 §1.8 重建为 6 m 完整环路。

---

## 1.6 修复记录（2026-12-01 第三轮：分区道路接驳与压占）

**已修复**

| # | 修改 | 位置 |
|---|---|---|
| 1 | 新增 `Openings` 接入点表，分区道路处切断路网人行道/盲道/路缘石/中央分隔带 | `CommunityRoadNetwork.Openings` + `RoadSpans` |
| 2 | D06 西岸街东端 −90 → −87.5，接上滨河西路 | `FutureCommunityDistrict06Builder.CreateStreets` |
| 3 | D08 校园街西端 160 → 158，接上东环路；删除穿两栋楼的 `CampusStreet_NS` | `FutureCommunityOuterDistrictsBuilder.BuildEastCampus` |
| 4 | D09 校门路西端 160 → 158，西侧围墙开 8 m 车行门（原四面封闭） | `FutureCommunityCivicBuilder.BuildSchool` |
| 5 | 删除 D03 医院 4 条内环路（穿门诊/急诊/住院 A/科研/感染/后勤） | `FutureCommunityZoningBuilder.BuildHospital` |
| 6 | D10 接入路改为北门到南环路 7 m 引道，不再穿 D06 与体育馆；北门 0 m → 12 m | `FutureCommunityCivicBuilder.BuildSportsCenter` |
| 7 | D07 支路人行道按主路/次路廊道切成三段，不再横穿车行道 | `FutureCommunityOuterDistrictsBuilder.BuildSouthResidential` |
| 8 | 删除 D06 压在滨河西路上的 10 m 绿带与 13 棵行道树 | `FutureCommunityDistrict06Builder.CreateRiversideGreen` |
| 9 | D09 西侧围墙 161 → 163，退出东环路东侧人行道 | `FutureCommunityCivicBuilder.BuildSchool` |
| 10 | 桥面 0.48 → 0.66 m（高于驳岸 0.60 m），引道坡度 6.4° | `CommunityRoadNetwork.CreateBridge` |

**结果**：建筑压道路从 20 处降到 **0 处**；三条断头路全部接通；学校、体育馆都有真实出入口。

---

## 1.7 修复记录（2026-12-01 第四轮：桥头广场与路口斑马线）

| # | 修改 | 位置 |
|---|---|---|
| 1 | 桥头广场缩到 10.2 m 宽并西移到滨河西路以西（X −98.7…−88.5），铺装与花池不再压车行道/斑马线 | `FutureCommunityDistrict06Builder.CreateLandingPlazas` |
| 2 | D07 支路在主路/次路车行道边缘断开（X −7 / 97 / 103），路口交给干道本身 | `FutureCommunityOuterDistrictsBuilder.BuildSouthResidential` |
| 3 | D07 两个路口按标准十字路口补 4 条斑马线（南北横穿主路、东西横穿支路）；中央护栏断口加宽到覆盖斑马线；支路中心虚线在路口断开 | `CommunityRoadNetwork.CreateCrosswalks` / `RoadSpans` / `NearCrossing` |
| 4 | 体育中心北围墙在滨河西路处留 8 m 缺口（世界 −88.5…−80.5），不再横跨车道 | `FutureCommunityCivicBuilder.BuildSportsCenter` |

**结果**：斑马线被花池/护栏切断 2 处 → 0；D07 路口无斑马线 → 每口 4 条；支路整条压主干路 → 只在路口断开。

---

## 1.8 修复记录（2026-12-01 第五轮：滨水步道与人行道，医院重建）

| # | 修改 | 位置 |
|---|---|---|
| 1 | 运河滨水步道 6 → 4 m（西岸 −78…−74、东岸 −56…−52），两岸滨河路临水侧人行道恢复（19%/20% → 88%/91%） | `CommunityRoadNetwork.CreateCanalExtension`、`FutureCommunityDistrict04Builder` |
| 2 | D04 雨水花园由 Z 109…110.6 移回路缘绿化带 Z 107.6…108.8，不再占人行道 | `FutureCommunityDistrict04Builder.CreatePlazaAndCourt` |
| 3 | 医院整体东移到 X 55…146、Z 117…286（91×170），退出 D04/D11 用地；按"门诊—医技—住院"轴重建，8 栋功能楼 + 6 m 环路 + 3 个出入口 + 屋顶直升机坪 | `FutureCommunityZoningBuilder.BuildHospital` |
| 4 | 医院门诊/急诊入口引道接 Z=100 主路、感染门接东环路，并在路网人行道对应位置开口 | `CommunityRoadNetwork.Openings` |

**至此，首轮核查提出的道路问题全部关闭**：建筑压道路 0、断头路 0、斑马线遮挡 0、路面压水 0、医院与 D04/D11 重叠 0。

---

## 2. P0：路网本体错误（修复前记录）

### P0-1 东西向主路宽度对调，整条街的断面错位

| 项目 | Z=0 路 | Z=100 路 |
|---|---|---|
| 实际沥青（`CreateRoad`） | **14 m**（`Road_MainCross`） | **6 m**（`Road_SecondaryCross`） |
| 断面表 `Bands` 认定 | **6 m**（grade 2） | **14 m**（grade 0） |
| 路口表（斑马线/转角）认定 | 半宽 3 m | 半宽 7 m |

- **证据 1（代码）**：[`CommunityRoadNetwork.cs:121-122`](../Assets/Editor/CommunityRoadNetwork.cs) 中 `Road_MainCross` 传 14 m、`Road_SecondaryCross` 传 6 m，与 [`:559-562`](../Assets/Editor/CommunityRoadNetwork.cs) 的 `Bands`（Z=0 宽 6、Z=100 宽 14）相反。
- **证据 2（实测断面，X=30）**：Z=0 路 14 m 沥青范围内，在 Z=±3 m 出现 **0.30 m 高路缘石**、Z=4–6.5 m 出现 **0.20 m 高人行道与绿化带**——人行道直接铺在车行道里，整条路看起来只剩 6 m 宽。
- **证据 3（实测断面，X=30）**：Z=100 路只有 6 m 沥青（Z 97–103），但人行道被画在 Z 88.5–91.5 与 108.5–111.5，**距路缘 5.5 m**，中间是绿地和机器人配送带；盲道、路缘石同样悬空。
- **连带错误**：Z=0 的斑马线画在 Z 3.5–6.9（应落在 7 m 路缘以外，约 7.5–10.9），实际落在 14 m 车行道中部；Z=100 的斑马线按 14 m 画在 6 m 路上。
- **修复**：Z=0 改 6 m、Z=100 改 14 m；Z=100 起点由 `-49` 改为 `-84.5`（与 `Bands` 一致，跨河段由桥面覆盖）；**建议把"宽度"收敛为单一数据源**（见 §6）。

### P0-2 旧路未清理，压在新路网之上

场景中仍有 7 条旧路（D01/D02/D04），宽 8–9 m，顶面 0.10–0.12 m，**高于新路网 0.095 m**：

| 旧路对象 | 范围 | 顶面 |
|---|---|---|
| D01 `Road_EastWest` / `Road_NorthSouth` | X −50…50 / Z −50…50 | 0.10 / 0.12 |
| D02 `Road_EastWest` / `Road_NorthSouth` | X 50…150 / Z −50…50 | 0.10 / 0.12 |
| D04 `Road_Main_NorthSouth` / `Road_Cross_EastWest` / `Road_Riverside_Slow` | Z 50…150 | 0.12 / 0.10 / 0.11 |

- **后果 1**：X=0 主路在 D01/D02 段被 9 m 旧路盖住，新路网的车道虚线（0.105）**埋在旧路面以下**，看不到分道线。
- **后果 2**：X=100 处旧路 9 m 比新路 6 m 还宽，新路缘石（±2.87 m）**立在车行道里**。
- **根因**：[`FutureCommunityBlockoutBuilder.cs:1036-1057`](../Assets/Editor/FutureCommunityBlockoutBuilder.cs)（D01/D02 共用同一方法）、`FutureCommunityDistrict04Builder.cs:109-125`（D04）。
- **修复**：删除这 7 条旧路（或加 `buildLegacyRoads=false` 开关），统一由 `CommunityRoadNetwork` 出路面。

### P0-3 南环路、北环路直接横穿运河（无桥）

- Z=−54.5 南环路：X −73…−57 段顶面为 `Road_SouthRing` 沥青 **y=0.095**，下面是水面 0.07，且两侧 0.6 m 高驳岸被路切断。
- Z=294.5 北环路：同样直接压在运河上（y=0.095）。
- 更糟：南端**水闸**（Z −60…−55、顶面 2.0 m）压在车道上方，净空约 1.1 m；北端**跌水堰**（Z 297…299、高 0.9 m）立在北环路车行道内。
- **修复**：两种方案任选——① 南/北环在运河处改桥（桥宽按断面 23 m）；② 南/北环在两岸断开，只保留 Z=0 / Z=100 两座车行桥，水闸/堰移到桥位以外。

### P0-4 两座跨河桥宽度与道路不匹配

| 桥 | 桥面宽 | 所在道路 | 结果 |
|---|---|---|---|
| `Bridge_Z0`（Z=0） | **9 m** | 14 m | 桥两侧各 2.5 m 路面 + 4.5 m 人行道悬空在水面上（实测 Z=±5、±7 处为 Walk/Asphalt，下面即水面） |
| `Bridge_Z100`（Z=100） | **18 m** | 6 m | 桥比路宽 3 倍；两侧人行道（Z 88.5–91.5 / 108.5–111.5）仍在桥外水面上 |

- 根因：[`CommunityRoadNetwork.cs:494-495`](../Assets/Editor/CommunityRoadNetwork.cs) 把 9 / 18 m 写死，没有跟随道路宽度。
- **修复**：桥宽 = 车行道 + 2 ×（绿化带 + 人行道）= 14 + 2×4.5 = **23 m**；或桥面只做车行道 + 护栏，人行道在桥头收边设过街。

---

## 3. P1：路口与连通性

### P1-1 19 个路口只有 8 个做了转角/斑马线/信号灯

路网实际有 19 个交叉口（5 纵 × 4 横 = 20，其中 X=100 只到 Z=100、少 1 个北环路口），`CreateCornerFillets` / `CreateCrosswalks` / `CreateSignals` 只覆盖 8 个。其余 11 个：

- 人行道在路口处断开 **10–19 m** 并露出草地（实测 X=−90.5、Z=−64…−50；X=161、Z=−58…−44）；
- 无斑马线、无转角铺装，行人被迫在草地与车行道之间穿越。

与 FR-01"道路、人行道和地面在相邻地块边界处必须连续"直接冲突。

### P1-2 T 字路口（100, 100）多出一条北侧斑马线

北侧无路，但 `CreateCrosswalks` 无条件画四条，Z 107.5–110.9 的 14 条斑马线落在医院前广场/绿地上（俯视图可见）。

### P1-3 信号灯杆位按错误的半宽计算

| 路口 | 传入半宽 | 实际路缘 | 杆位 | 问题 |
|---|---|---|---|---|
| (0,0)、(100,0) | Z 向 4.5 m | Z=0 路半宽 7 m | Z=±6.9 m | **杆立在车行道内**（且只有 0.1 m 余量） |
| (0,100)、(100,100) | Z 向 9 m | Z=100 路半宽 3 m | Z=±11.4 m | 距路缘 **8.4 m**，退到人行道外缘 |

根因：`CreateSignals` 的 halfX/halfZ 与 `Bands` 不一，且 `offset = half + 2.4` 假设 2.4 m 外即路缘。

### P1-4 三条外围道路差 2–2.5 m 接不上主路网（断头）

| 道路 | 终点 | 主路边缘 | 缺口 |
|---|---|---|---|
| D06 `Street_EW`（西岸街区） | X=−90 | 西岸路 −87.5 | **2.5 m** |
| D08 `CampusStreet_EW`（研发区） | X=160 | 东环路 158 | **2.0 m** |
| D09 `AccessRoad`（学校） | X=160 | 东环路 158 | **2.0 m** |

与 FR-12"外围组团的道路必须与主路网轴线对齐，不得出现错位或断头"冲突。

### P1-5 7 m 道路的"非机动车道"吃掉整条路

`GetSideSection(1)` 给 7 m 路各配 3 m 非机动车道（画在车行道内），两侧共 6 m，**只剩 1 m 机动车道**——东环路、南环路、北环路合计约 0.93 km 都是这个断面，路中出现两条相距 1 m 的白线。

### P1-6 学校没有真正接入路网

- 校门在南侧 Z=156（宽 24 m，X 218–242），面向 5 m 空地，距东环路 60 m 以上；
- 校内"接入道路"在围墙内 Z=165，西端 X=160 距东环 2 m，且被西侧围墙挡住；
- 结论：学校实际处于"无车行入口"状态，违反 FR-13"不得成为孤岛"。

---

## 4. P2：道路与建筑/景观互相压占

| # | 位置 | 现象 | 面积/尺寸 |
|---|---|---|---|
| 1 | D03 医院内环 | 环路穿门诊楼、急诊楼、住院 A、科研、感染、后勤 6 处 | 门诊 330 m²、急诊 121 m² 等 |
| 2 | D08 研发区 | `CampusStreet_NS` 穿两栋研发楼 | 各约 120 m² |
| 3 | D10 体育中心 | `AccessRoad` 穿体育馆 | 349 m²；且北门 `gateWidth=0`，等于没开门 |
| 4 | D07 南侧居住 | 支路两侧 1.4 m 人行道横穿 X=0 主路，20 cm 高差横在车道上 | 2 处 |
| 5 | 医院院区 | 131×170 m 院区压进 D04（35×33 m）与 D11（35×97 m）；D04 康养/托育中心压在院区南边界上，南围墙穿过建筑 | — |
| 6 | 西岸路西侧 | D06 滨河绿带（0.24 m）多处压在人行道外缘，盲道被埋（实测 Z=−40、Z=20 顶面为绿带石边） | 断续约 150 m |
| 7 | 东环路东侧 | D09 围墙（FenceCap 2.66 m）立在人行道正中（自 Z≈158 起） | 约 140 m |
| 8 | 建筑互撞 | `Residential_NW1`/`NW2`、`Block_West_D`/`Block_South_Edge_W` | 2.9×13.6 m 等 |

---

## 5. 与"社区要求"的符合性对照

| 要求 | 出处 | 现状 | 结论 |
|---|---|---|---|
| 5 纵 4 横、统一 9 m | FR-11 | 14 / 7 / 6 混用，且两条主路互换 | **不符** |
| 运河贯通、南端不断头 | FR-11 | Z −59…300，有水闸/堰 | 满足（但被路压住） |
| 跨河桥 ≥ 2 座、桥面与引道平顺 | FR-11 | 2 座，宽度错 | **不符** |
| 路口有中心虚线、斑马线，8 m 内不画线 | FR-11 | 8/19 有；T 口多画 | **部分不符** |
| 8 个主要路口有信号灯 | FR-11 | 8 个，杆位错 | **部分不符** |
| 外围道路与主路网对齐、不断头 | FR-12 | 3 处 2–2.5 m 断头 | **不符** |
| 学校/体育中心接入主路网、不孤岛 | FR-13 | 学校无车行入口、体育馆被路穿过 | **不符** |
| 地块边界道路/人行道连续 | FR-01 | 11 个路口断开 | **不符** |
| 支路红线 14–20 m | 规范汇编 2.1 | 支路 6 m 车行道 + 两侧 3.5 m 铺装 = 13 m（不含 0.5 m 退界） | 略低于 14 m 下限 |
| 人行道 ≥ 2.5 m | 规范汇编 2.1 | 2.5 / 3.0 m | 满足 |
| 交叉口转弯半径 R ≥ 12 m | 规范汇编 2.4 | 仅 8 个路口 6×6 m 切角 | **不符** |
| 消防车道 ≥ 4 m | 规范汇编 2.4 | 6–14 m | 满足（无回车场） |
| 未来社区九大场景 | 浙政发〔2019〕8 号 | 邻里中心/礼堂/康养/托育/双创/学校/医院/体育/公园齐备 | 基本满足（医院压占 D04/D11） |

---

## 6. 修复顺序（建议按此执行）

**Step 1（参数级，收益最大）**
把"道路宽度"收敛为一张表：`CommunityRoadNetwork` 的 mesh、`Bands`、路口表、桥宽、信号灯位全部由它派生。先改两条：
- Z=0：6 m（支路，grade 2）
- Z=100：14 m（主干路，grade 0），范围 −84.5…159

**Step 2（清理）** 删除 D01/D02/D04 的 7 条旧路。

**Step 3（水系）**
- 南/北环：改桥，或在两岸断开；
- 水闸（Z −60…−55）、跌水堰（Z 297…299）移到桥位外；
- 桥宽改为 `roadWidth + 2×(verge + walk)`，Z=0 / Z=100 均为 23 m，并让两侧人行道落在桥面上。

**Step 4（路口）**
- 19 个路口统一生成：转角铺装改为 12×12 m 或真正的四分之一圆（R≈12）；
- T 字路口按"实际存在的进口道"生成斑马线；
- 信号灯杆位 = 实际路缘 + 1.0 m。

**Step 5（断面细节）**
- 非机动车道仅在车行道 ≥ 10 m 时生成，宽度 = min(3, 车行道/4)；
- 7 m 环路的断面改为"2×3.25 m 混行车道 + 两侧 1.5 m 绿化 + 3 m 人行道"。

**Step 6（外围组团）**
- D06 / D08 / D09 三条断头路补 2–2.5 m 接到主路；
- D07 人行道在 X=0、X=100 处断开；
- D08 校园街绕开研发楼；D10 接入路移到体育馆西侧或沿场地西边界走；D03 内环外移，避免穿楼；
- 医院院区退回到与 D04/D11 的用地边界（或重新划地）。

**Step 7（文档同步）**
`README.md`、`Requirement.md`（FR-11 仍是"统一 9 m"、运河 −150…200）、`MasterPlan.md`（"5 纵 4 横全部 9 m"）需在改完后同步为 14/7/6 与新运河范围。

**Step 8（防回归）**
加一个编辑器校验（可挂在生成器末尾）：
1. 每条街的 mesh 宽度 == `Bands.Width`；
2. 任何路面不得出现在水面范围内（除桥面）；
3. 人行道中心线连续率 ≥ 95%；
4. 建筑 AABB 与道路 AABB 不相交。

---

## 7. 截图与复现

| 文件 | 内容 |
|---|---|
| `Assets/Screenshots/Review/Overview_Annotated.png` | 全社区俯视 + 10 处问题编号 |
| `Assets/Screenshots/Review/A_Cross_Z0.png` | Z=0 路口：人行道压进 14 m 车行道 |
| `Assets/Screenshots/Review/B_Cross_Z100.png` | Z=100 街景：人行道/盲道悬在路外 |
| `Assets/Screenshots/Review/C_Tee_Hospital.png` | T 字路口多余的北侧斑马线 |
| `Assets/Screenshots/Review/D_CanalSouth.png` | 南环路穿运河 + 水闸压路 |
| `Assets/Screenshots/Review/E_CanalNorth.png` | 北环路穿运河 + 跌水堰压路 |
| `Assets/Screenshots/Review/H_Bridge_Z0.png` | 9 m 桥 + 14 m 路 |
| `Assets/Screenshots/Review/I_Bridge_Z100.png` | 18 m 桥 + 6 m 路 |
| `Assets/Screenshots/Review/F_D07.png` | D07 人行道横穿主路 |
| `Assets/Screenshots/Review/G_School.png` | 校门路差 2 m |
| `Assets/Screenshots/Review/J_D10_Sports.png` | 体育馆压在接入路上 |
| `Assets/Screenshots/Review/K_Hospital.png` | 医院院区与 D04 交界 |
| `Assets/Screenshots/Review/L_Bridge_Z100.png` | Z=100 桥面与人行道 |
| `Assets/Screenshots/Review/M_Z100_Intersection.png` | Z=100 交叉口全貌 |

> 复现方式：Unity 菜单 `Tools → Future Community → Build Blockout Scene` 重建后，用断面采样脚本（`Physics.Raycast` 向下取顶面）在 X=30、Z=0/100，以及 X=−65、Z=−54.5/294.5 处复核即可。
