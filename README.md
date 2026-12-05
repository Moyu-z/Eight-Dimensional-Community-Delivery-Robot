# 基于 Unity 的八维通未来社区智能配送机器人虚拟仿真软件

> 2023 级数字媒体技术专业毕业设计 · Unity 6 虚拟仿真项目

## 项目简介

本项目面向未来社区中的智能配送场景，使用 Unity 搭建可交互、可扩展的社区数字沙盘，为配送机器人的路径规划、任务调度和运行验证提供虚拟仿真环境。

当前版本已完成三个相邻地块的基础白模与场景骨架：

- **District_01 住宅区**：100 × 100 m，包含十字道路、12 栋住宅楼、低矮商业配套、社区配送站、路灯与行道树。
- **District_02 商业科技区**：100 × 100 m，包含 5 栋蓝色半透明玻璃板楼、3 条空中连廊、2 个银色商业综合体和未来感路灯。
- **District_03 医疗区**：100 × 100 m，包含 T 字路口、大型白色医院综合体、屋顶红十字，以及与商业区之间的绿化隔离带。
- **District_04 拱墅运河未来社区**：100 × 100 m，北侧紧邻运河带（18 m 水面 + 6 m 滨水步道 + 步行桥），包含邻里中心、社区礼堂、康养中心、托育中心、双创街区、住宅组团、运动场，以及光伏连廊、无人配送带、机器人驿站、智慧灯杆等未来感设施。
- **District_05 半山生态公园**：240 × 120 m，程序化高度场地形（主峰约 24 m），含登山步道、观景亭、溪流水系与林地。
- **District_06 运河西岸文创街区**：90 × 200 m，四级台地（0.14 / 0.95 / 1.75 / 2.55 m）、六组文创建筑、码头与滨河步道。
- **District_07 南侧居住组团**：200 × 90 m，六栋住宅 + 线型公园 + 东西向支路。
- **District_08 东侧研发组团**：110 × 210 m，六栋研发体量 + 中央绿轴 + 内部十字街。
- **District_09 教育园区**：140 × 170 m，两栋教学楼、实验楼、报告厅、图书馆、两栋宿舍、食堂、风雨操场、200 m 田径场。
- **District_10 体育中心**：110 × 90 m，56 × 40 × 22 m 体育馆、训练馆、室外球场群与健身广场。
- **District_11 北侧居住组团**：100 × 100 m，12 栋住宅，填补医院以西的空地。

十个片区组成约 470 × 570 m 的社区级场景。**全社区道路由 `CommunityRoadNetwork` 统一定义**：5 条纵向道路（滨河西路、滨河东路、主路、次路、东环路）× 4 条横向道路（南环路、支路、主路、北环路），主干路 14 m、次干路 7 m、支路 6 m，路面 / 断面 / 路口 / 桥宽全部由同一张参数表派生；运河从 Z=−59 贯通到 Z=300（南端水闸、北端跌水堰），跨河车行桥两座（Z=0、Z=100），南环路与北环路在两岸断开，八个主要路口布置信号灯。医院按"一主两翼 + 中央塔楼"做到 96 m 面宽、150 m 进深，半山游步道为贴地之字形盘山道。全社区路灯、信号灯、长椅、护柱均由同一套基础设施标准件生成。

![三地块总览](Assets/Screenshots/Phase5_ThreeDistricts_Overview.png)

![四地块总览](Assets/Screenshots/District04_Overview.png)

![运河未来社区](Assets/Screenshots/District04_Hero.png)

![社区总览](Assets/Screenshots/Community_Overview.png)

![路口基础设施](Assets/Screenshots/Infrastructure_Closeup.png)

![配送机器人](Assets/Screenshots/Robot/01_Robot_Front.png)

## 核心内容

- 三地块 L 形社区沙盘，地块尺寸统一为 100 × 100 m。
- 主干道、T 字路口、人行道、斑马线、中心虚线和道路衔接。
- 住宅、商业、医疗三类建筑体块与差异化材质风格。
- 社区配送站：蓝色主体、入口三级台阶、发光顶棚、机器人停靠圆盘、充电桩与入口锚点。
- 商业区空中连廊：Y = 15 m，两端嵌入塔楼，玻璃桥体 + 银色桥底板。
- 大型医院：白色主楼、中央塔楼、屋顶红十字、入口雨棚与绿化隔离带。
- 高俯瞰主相机，可一次查看三个地块。
- **运河带**：18 m 宽水面、石质驳岸、6 m 滨水步道、木平台码头、三级亲水台阶、钢结构步行桥。
- **工业遗存**：12 m 高门式龙门吊、砖红双坡顶旧仓库、铁锈色遗存广场。
- **九大场景公建**：邻里中心（数字驾驶舱大屏 + 屋顶光伏 + 无人机停机坪）、社区礼堂、康养中心、托育中心、双创空间、沿街商业、智能公交站。
- **未来感设施**：光伏连廊、屋顶光伏阵列、无人配送发光带、机器人驿站、智慧多杆灯、智能快件箱、光储充一体车棚、雨水花园、社区南入口门架。
- **基础设施标准件**：统一路灯（标准/智慧两种变体，灯臂自动朝向车行道）、三色交通信号灯 + 人行灯（4 个主要路口）、长椅、护柱、垃圾桶。
- **地形**：运河水面（Z=-150…200 贯通）、四级台地、山地高度场（Perlin 噪声 + 高斯山体）、挡土墙与台阶。
- **路网**：5 纵 4 横主干路 + 各地块内部支路，8 个信号灯路口，2 座跨河车行桥。
- **山路**：之字形盘山步道（6 次转折、按 3 m 加密采样贴地生成）替代原来的单根斜板。
- **教育设施**：九年一贯制学校，含 200 m 田径场、两片篮球场、实验楼与报告厅。
- **体育设施**：社区体育馆（56 × 40 m、高 22 m）+ 训练馆 + 室外球场。
- **医疗**：三甲级医院，96 m 面宽，主楼 20 m、塔楼 36 m、东西两翼与急诊、停车楼、屋顶直升机坪。

## 技术栈

| 类别 | 技术 / 版本 |
|---|---|
| 游戏引擎 | Unity **6000.3.9f1**（Unity 6.3） |
| 渲染管线 | Universal Render Pipeline **17.3.0** |
| 输入系统 | Unity Input System **1.18.0** |
| 导航 | Unity AI Navigation **2.0.10**（已安装，寻路功能待接入） |
| 编辑器自动化 | `com.unity.pipeline` **0.9.1-exp.1** |
| MCP | Unity Pipeline 命令通道 + MCP 工具链 |
| AI 辅助开发 | DeepSeek Harness |
| 编程语言 | C# |
| 版本管理 | Git + GitHub |

> MCP（Model Context Protocol）用于将 Unity 编辑器能力暴露给 AI 工具链；DeepSeek 用于辅助脚本生成、场景批量构建、代码检查和文档整理。核心场景结构、功能逻辑与最终实现由项目开发者负责。

## 场景入口

主场景：

```text
Assets/Scenes/FutureCommunity_Blockout.unity
```

其他场景为历史实验或模板场景，不作为当前主入口：

- `Assets/Scenes/FutureCommunityCrossroad.unity`
- `Assets/Scenes/Main.unity`
- `Assets/Scenes/SampleScene.unity`

## 目录结构

```text
My project/
├─ Assets/
│  ├─ Scenes/
│  │  └─ FutureCommunity_Blockout.unity   # 主场景
│  ├─ Editor/
│  │  └─ FutureCommunityBlockoutBuilder.cs # 程序化白模生成器
│  ├─ Materials/
│  │  └─ FutureCommunityBlockout/          # 场景专用材质
│  ├─ Prefabs/                             # 预制体资源
│  ├─ Resources/                           # 导入的第三方模型与素材
│  ├─ Road/                                # 道路相关预制体
│  ├─ Settings/                            # URP 渲染配置
│  ├─ Screenshots/                         # 各阶段效果截图
│  └─ TutorialInfo/                        # Unity 模板说明
├─ Docs/
│  ├─ Requirement.md                       # 需求说明书
│  └─ DevLog.md                            # 开发日志
├─ Packages/
│  ├─ manifest.json
│  └─ packages-lock.json
├─ ProjectSettings/
├─ .gitignore
└─ README.md
```

## 场景层级

```text
FutureCommunity_Blockout（District_01 住宅区）
├─ Ground_100x100
├─ Roads
├─ Sidewalks
├─ RoadMarkings
├─ ResidentialBuildings（12 栋）
├─ CommercialBuildings（3 栋）
├─ DeliveryStation
└─ StreetFurniture
   ├─ StreetLights（24 盏）
   └─ StreetTrees（21 棵）

District_02_Expansion（商业科技区）
├─ Ground_100x100_District02
├─ Roads
├─ Sidewalks
├─ RoadMarkings
├─ BlueGlassTowers（5 栋板楼）
├─ Skybridges（3 条）
├─ SilverCommercialComplexes（2 个）
└─ FutureStreetLights（16 盏）

District_03_Medical（医疗区）
├─ Ground_100x100_District03
├─ Roads（T 字路口）
├─ Sidewalks
├─ RoadMarkings
├─ MedicalBuffer（绿化带、绿篱、门柱）
└─ HospitalComplex（大型医院）

District_04_CanalCommunity（拱墅运河未来社区）
├─ Ground_100x100_District04
├─ Canal_XiaojiaYang（水面、驳岸、滨水步道、码头、西岸绿带）
├─ Canal_Footbridge（钢结构步行桥）
├─ Roads（主街、横街、滨江慢行路）／Sidewalks／RoadMarkings
├─ IndustrialHeritage（龙门吊、旧仓库、遗存广场）
├─ NeighborhoodCenter（邻里中心、大屏、屋顶光伏、无人机停机坪）
├─ CommunityHall（社区礼堂）
├─ WellnessCenter（康养中心）
├─ NurseryCenter（托育中心）
├─ StartupBlocks（双创 A/B、沿街商业）
├─ ResidentialGroup（住宅 NW1/NW2/NW3、口袋公园）
├─ CommunityPlaza（广场、运动场、雨水花园）
├─ SmartBusStop／SolarParkingCanopy
├─ RobotDeliveryLane／RobotDock／SmartParcelLocker
├─ SmartPoles（14 盏智慧灯杆）
├─ StreetGreen（滨水与主街行道树）
└─ SolarCorridor（光伏连廊）

District_05_BanshanPark（半山生态公园）
├─ Ground_240x120_District05
├─ Stream_UpperCanal（溪流与石质河岸）
├─ Terrain_Banshan（高度场网格 + MeshCollider）
├─ EntryPlaza（山门、铺装、绿带）
├─ MountainTrail（5 级观景平台 + 缓坡步道 + 护栏）
├─ SummitPavilion（山顶观景亭）
├─ MountainTrees（约 90 株乔木 + 灌木带）
└─ Infrastructure（统一路灯、长椅、垃圾桶、护柱）

District_06_WestBankCreative（运河西岸文创街区）
├─ Ground_90x200_District06
├─ Terraces（4 级台地、挡土墙、3 组台阶、横向步道、滨河栏杆）
├─ CreativeBlocks（A–F 六组文创建筑 + 滨河小型商业）
├─ BridgeLandingPlaza（运河桥落桥广场）
├─ CanalPier_WestBank（码头与亲水台阶）
├─ WestBankGreen（滨河与台地行道树）
└─ Infrastructure（统一路灯、长椅、垃圾桶、护柱）

Canal_RoadBridge（运河车行桥）
TrafficSignals（4 个路口、16 组三色信号灯）

Directional Light / Fill Light / Main Camera
```

## 配送机器人系列（五款）

机器人按配送功能分成五款，全部由 `Tools → Future Community → Build Delivery Robots` 参数化生成，共用 `DeliveryRobotController` 的机构动画框架（门组、抽屉、尾板、风扇、轮组、无人机起降）。

| 型号 | prefab | 功能定位 | 结构特点 | 无人机 |
|---|---|---|---|---|
| D1 标准快递 | `DeliveryRobot.prefab` | 包裹、快递 | 双开门货柜 + 车顶停机平台 | 有 |
| D2 冷链生鲜 | `DeliveryRobot_ColdChain.prefab` | 生鲜、冷藏 | 加厚保温箱、车顶制冷机组 + 侧置冷凝风扇、侧面格栅、单开保温门 | 无 |
| D3 餐饮热食 | `DeliveryRobot_Meal.prefab` | 外卖、热食 | 上下双温舱、两扇下翻门，车身更小 | 无 |
| D4 医疗物资 | `DeliveryRobot_Medical.prefab` | 药品、标本 | 密封抽屉、观察窗、红十字标识 | 有（0.85 倍） |
| D5 重载大件 | `DeliveryRobot_Heavy.prefab` | 大件、重物 | 六轮、加长底盘、尾板、黄黑警示条 | 无 |

- **生成入口**：`Tools → Future Community → Build Delivery Robots`（会覆盖 5 个 prefab、两个场景与全部截图）
- **演示场景**：`Assets/Scenes/RobotWorkbench.unity`（标准款，Play 后自动演示开柜 → 行车 → 派机 → 返航）
- **对比场景**：`Assets/Scenes/RobotShowroom.unity`，五款并排，含关门/开舱两组对比图
- **机构**：`RobotMechanism` 用"枢轴 + 旋转 + 位移"统一描述双开门、单开门、下翻门、抽屉与尾板；控制器里所有部件都是可空引用，缺哪个就不驱动哪个
- **尺寸**（含凸出件）：标准 1.08 × 1.44 × 1.13 m，冷链 1.12 × 1.58 × 1.26 m，餐饮 0.96 × 1.28 × 1.05 m，医疗 1.02 × 1.38 × 1.11 m，重载 1.27 × 2.58 × 1.34 m
- **接口**：`DeliveryRobotController`（车速、转向、开舱、派机、状态）与 `DeliveryDroneController`（起飞、返航）；prefab 内置**禁用**的 `NavMeshAgent`，寻路接入后启用

![五款机器人列队](Assets/Screenshots/Robot/10_Lineup.png)

![标准款](Assets/Screenshots/Robot/11_Standard.png)

![冷链款](Assets/Screenshots/Robot/12_ColdChain.png)

### 功能站点

五款车型分别对应五个取件/换电站，随主场景一起由 `Tools → Future Community → Build Blockout Scene` 生成，重新生成不会丢失：

| 站点 | 位置 | 对应车型 | 主题道具 |
|---|---|---|---|
| 标准快递站 | `(10, 85.2)` 机器人驿站南侧 | D1 标准 | 8 格快递柜 |
| 冷链生鲜站 | `(-37, -50)` 超市南侧 | D2 冷链 | 冷冻箱 + 散热格栅 |
| 餐饮热食站 | `(-10, 126)` 美食街口 | D3 餐饮 | 保温箱 + 菜单板 |
| 医疗物资站 | `(81, 124)` 急诊广场 | D4 医疗 | 标本柜 + 红十字 |
| 重载大件站 | `(44, -18)` 科技园西南基座 | D5 重载 | 地磅 + 托盘 + 防撞柱 |

![标准快递站](Assets/Screenshots/Stations/S1_Parcel.png)

![医疗物资站](Assets/Screenshots/Stations/S4_Medical.png)

### 餐饮街

运河东岸原三栋住宅已整体移除，改为一条 **6.4 m 宽步行街 + 两排共 14 间餐饮店铺**：

- 每排 7 间，6 种业态（火锅、面馆、甜品、茶楼、烧烤、咖啡）在层高、墙面、屋顶色块、雨棚和招牌上区分；
- 屋顶用不同颜色区分业态，俯视也能看出店铺差异；
- 街口两端各有一座门架，街内铺装、坐凳、花箱一并生成；
- 店铺位置固定，构建时清掉落在店位里的树池灯杆，与其它建筑互穿 0 处。

![餐饮街两排店铺](Assets/Screenshots/Layout/FoodStreet_Street.png)

### 配送机器人调度（HUD + 镜头）

主场景里的 `RobotDemoSystem` 提供一套可交互的调度演示：

- **深色科技风 HUD**：左侧 5 台机器人清单（型号 / 状态 / 电量 / 货舱），底部指令面板，右侧事件日志，顶部镜头与选中状态；
- **三模式镜头**：全局总览、跟随选中机器人、站点特写，切换时位置与朝向平滑过渡；右键拖拽旋转、滚轮缩放，`1 / 2 / 3` 切换；
- **指令**：开/关货舱、派出/召回无人机、跟随/特写/全局镜头；快捷键 `F` 开合货舱、`G` 派收无人机；
- 鼠标左键点击机器人即可选中，点在 UI 上不会误触；
- **选中反馈**：机器人脚下青色光环 + 屏幕空间姓名牌（跟随选中对象）；
- **货柜与交互动画**：片区货柜使用精细 `CargoLocker` prefab（门框、铰链门、把手、屏幕、灯带、散热格栅等 29 个构件），机器人到达时自动开柜门、4.5 秒后关闭；外观可在独立原型场景 `Assets/Scenes/LockerPrototype.unity` 里单独调整，再重建主场景应用。
- **配送任务**：点击“开始配送”，机器人先到**本站取件柜**装货（取件柜与目的地货柜同为精细 `CargoLocker` prefab，到达自动开门），再送到本站所属**片区共享货柜群**（住宅 6 柜 / 餐饮·医院·冷链各 4 柜，带雨棚与充电桩），最后回位；电量低于 30% 会先在本站充电到 80% 再自动继续；**草坪/种植带禁止通行**，只走人行道、广场、非机动车道和斑马线带；过街等机动车红灯，机动车遇机器人会刹车；树木、长椅、花箱、立柱都参与净空判断；Heavy 站台在 0.8 m 高台上、四周有防撞柱，无法进出时自动回退站内流程。

![调度 HUD 全局视图](Assets/Screenshots/RobotDemo/HUD_Global.png)

![跟随视图](Assets/Screenshots/RobotDemo/HUD_Follow.png)

### 道路交通与信号联动

主场景 `(0,0)` 路口布置了四条直行车道与 8 台程序化轿车，Play Mode 下按信号灯停车/起步：

- **脚本按职责拆分**：`LaneRoute`（车道几何）、`RouteFollower`（位置推进）、`VehicleMotor`（加减速）、`VehicleDriver`（目标速度决策）、`TrafficSignalBridge`（信号适配）、`TrafficFleetSpawner`（车队生成）；
- `CommunityTrafficSignalController` 实现 `ITrafficSignalSource`，车辆按轴向查询直行灯色；
- 红灯时按 `v = √(2·a·d)` 在停车线前平滑刹停，绿灯自动起步，黄灯近距离通过；
- 跟车只识别其它车辆，桥头、灯杆等静态物体不会造成误刹；
- 车辆模型来自项目内的 `kenney_car-kit`（**只用车辆模型，不使用 Kenney 的建筑与道路**），默认车队 8 种车型：轿车、运动轿车、两厢车、SUV、豪华 SUV、厢式车、配送车、出租车；
- **车辆设计器**：`Tools → Future Community → Vehicle Designer 车辆设计器`，可浏览车型、拖拽旋转预览、调整比例、命名并生成 prefab；
- 车道偏移按道路实际断面计算：南北主路取机动车道中心 2.1 m（不越过 4.0 m 非机动车道分界线），东西向 6 m 道路取 1.5 m；车辆只在机动车道内行驶，停车位置在人行横道外；
- 路口支持**右转和左转**：右转随直行绿灯放行；左转优先走左转专用相位，没有专用道时在直行绿灯且对向有空隙时借道左转（4 条右转 + 4 条左转贝塞尔路线，转弯限速 7 m/s），不改道路断面。
- 车辆 prefab 位于 `Assets/Prefabs/Traffic/Vehicles/`，运行时随机抽取车型生成。

![路口车辆与信号灯](Assets/Screenshots/Traffic/T2_KenneyCars.png)

## 关键坐标

| 对象 | 位置 / 参数 |
|---|---|
| District_01 中心 | `(0, 0, 0)` |
| District_02 中心 | `(100, 0, 0)` |
| District_03 中心 | `(100, 0, 100)` |
| District_04 中心 | `(0, 0, 100)` |
| 运河水面 | `X -74…-56`，`Z 50…150`，宽 18 m |
| 邻里中心 | `(24, 0, 75)` |
| 机器人驿站 | `(10, 0, 92.5)` |
| 光伏连廊 | 街区中段，`Z = 116`，`X -20…20`，标高 7.2 m（跨路段步行连廊，避开 (0,100) 路口） |
| 社区南入口门架 | `(0, 0, 53)` |
| District_05 中心 | `(45, 0, 220)` |
| 半山主峰 | 约 `(90, 24, 238)`，海拔约 24 m |
| District_06 中心 | `(-125, 0, 50)` |
| 运河车行桥 | 中心 `(-65, 0.55, 100)`，跨 30 m |
| 台地标高 | 0.14 / 0.95 / 1.75 / 2.55 m |
| T 字路口 | 世界坐标 `(100, 0, 100)` |
| 配送站 | 世界坐标 `(16, 0, -16)` |
| 配送站入口锚点 | `(9.8, 0.2, -13)` |
| 医院主楼 | 约 `76 × 30 × 18 m`，范围 X 62–138、Z 112–142 |
| Main Camera | `(50, 150, -100)`，旋转 `(45°, 0, 0)`，FOV `60°` |

## 快速开始

1. 克隆仓库并安装 **Unity 6000.3.9f1**。
2. 在 Unity Hub 中添加项目根目录。
3. 打开主场景：

   ```text
   Assets/Scenes/FutureCommunity_Blockout.unity
   ```

4. 进入 Play Mode 或直接在 Scene 视图中检查场景。
5. 当前主相机为静态高空俯瞰视角，可在编辑器中自由移动 Scene 视图查看局部。

### 重新生成白模

菜单入口：

```text
Tools → Future Community → Build Blockout Scene
```

该操作会重新创建一个完整场景并保存到主场景路径，**会覆盖当前场景中的手工修改**。执行前请先保存或备份场景。

## 开发路线

- [x] 三地块社区白模与道路网络
- [x] 住宅区、商业科技区、医疗区建筑体块
- [x] 商业区板楼与空中连廊
- [x] T 字路口与大型医院
- [x] 社区配送站与入口锚点
- [x] 拱墅区未来社区资料调研与 District_04 总平面设计
- [x] District_04 运河未来社区（运河、公建、光伏连廊、无人配送带、智慧灯杆）
- [x] District_05 半山生态公园（高度场地形、登山步道、观景亭）
- [x] District_06 运河西岸文创街区（四级台地、文创建筑、码头）
- [x] 基础设施标准件：统一路灯、交通信号灯、街道家具
- [x] 配送机器人系列（五款功能型号，参数化生成）
- [ ] NavMesh 烘焙与机器人寻路
- [ ] 配送任务状态机与多点配送
- [ ] 运行 HUD、任务面板与路径可视化
- [ ] 性能测试与答辩演示脚本

## 文档

- [需求说明书](Docs/Requirement.md)
- [开发日志](Docs/DevLog.md)
- [拱墅区未来社区资料汇编与设计依据](Docs/Research_Gongshu_FutureCommunity.md)
- [总平面规划说明](Docs/MasterPlan.md)
- [城市规划与建筑设计规范汇编](Docs/UrbanPlanning_References.md)
- [文献与资料汇编](Docs/Literature_Review.md)
- [建筑设计资料与未来城市设计](Docs/ArchitectureAndFutureCity.md)

## 版本管理

项目使用 Git 进行版本管理，远程仓库：

https://github.com/Moyu-z/Eight-Dimensional-Community-Delivery-Robot

提交规范采用 Conventional Commits 风格，例如：

```text
feat: 完成商业区板楼与空中连廊
docs: 添加 README、需求说明书及首日开发日志
fix: 修复道路接缝处的材质错位
```

## 第三方素材说明

`Assets/Resources/` 中包含用于原型验证的第三方模型与贴图素材（如 Kenney 资源包），其版权归原作者所有，仅用于本毕业设计的教学与演示。正式发布前需按对应素材许可进行确认或替换。
