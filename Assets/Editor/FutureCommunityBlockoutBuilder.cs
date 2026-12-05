using System;
using System.Collections.Generic;
using FutureCommunity.Demo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 使用 Plane / Cube / Cylinder 等基础几何体程序化搭建未来社区白模。
    /// District_01：100x100 住宅区，含十字道路、深灰人行道、12 栋住宅、
    /// 低矮商业配套、蓝色配送站、路灯与行道树。
    /// District_02：东侧 100x100 扩展地块，含无缝对接道路、5 栋加宽的蓝色
    /// 半透明玻璃板楼、3 条 15m 高空中连廊、2 个银色商业综合体和未来路灯。
    /// District_03：北侧 100x100 医疗地块，主干道在此 T 字断头，后方为
    /// 大型白色医院综合体，屋顶设红十字，并以绿化带和绿篱与商业区隔离。
    /// 菜单入口：Tools/Future Community/Build Blockout Scene
    /// </summary>
    public static class FutureCommunityBlockoutBuilder
    {
        private const string ScenePath = "Assets/Scenes/FutureCommunity_Blockout.unity";
        internal const string MaterialFolder = "Assets/Materials/FutureCommunityBlockout";

        private const float GroundSize = 100f;
        private const float RoadWidth = 9f;
        private const float RoadHalfWidth = RoadWidth * 0.5f;
        private const float SidewalkWidth = 2.5f;
        private const float SidewalkOuter = RoadHalfWidth + SidewalkWidth;
        private const float ClearCorridorHalfWidth = 8f;
        private const float PodiumHeight = 3f;
        private const float PodiumExtra = 2f;

        // 建筑围绕十字路口四象限布置，全部避开道路与人行道。
        // 东侧（主路以东）的 NE / SE 两象限已整体改为 District_13 科技园，此处不再布置住宅。
        private static readonly BuildingSpec[] BuildingSpecs =
        {
            // 西北象限
            new BuildingSpec("Residential_NW_01", -18f, 18f, 12f, 12f, 32f, 1),
            new BuildingSpec("Residential_NW_02", -36f, 18f, 12f, 12f, 22f, 0),
            new BuildingSpec("Residential_NW_03", -17f, 37f, 12f, 13f, 40f, 2),

            // 西南象限
            new BuildingSpec("Residential_SW_01", -18f, -18f, 12f, 12f, 36f, 2),
            new BuildingSpec("Residential_SW_02", -37f, -18f, 12f, 12f, 24f, 0),
            new BuildingSpec("Residential_SW_03", -18f, -37f, 12f, 12f, 30f, 1),
        };

        // 低矮宽体商业配套：南侧超市、南侧社区医院、北侧社区商业。
        private static readonly CommercialSpec[] CommercialSpecs =
        {
            new CommercialSpec("Commercial_Supermarket", -31.5f, -42f, 10f, 7f, 5.5f, 0),
        };

        // District_02 原蓝玻璃板楼 / 银色商业 / 天桥已由 District_13 科技园取代（见 FutureCommunityTechParkBuilder）。
        private static readonly TowerSpec[] District02Towers = new TowerSpec[0];

        private static readonly MallSpec[] District02Malls = new MallSpec[0];

        private static readonly SkybridgeSpec[] District02Skybridges = new SkybridgeSpec[0];

        [MenuItem("Tools/Future Community/Build Blockout Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Build();

            EditorUtility.DisplayDialog(
                "Future Community",
                "未来社区基础白模已生成并保存：\n" + ScenePath,
                "好");
        }

        /// <summary>
        /// 供命令行批处理调用的入口，失败时返回非 0 退出码。
        /// </summary>
        public static void BuildFromCommandLine()
        {
            try
            {
                Build();
                Debug.Log("[BlockoutBuilder] 场景生成完成：" + ScenePath);
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError("[BlockoutBuilder] 场景生成失败：\n" + exception);
                EditorApplication.Exit(1);
            }
        }

        public static void Build()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("请先退出 Play Mode 再生成白模场景。");

            EnsureFolder(MaterialFolder);
            MigrateObsoleteMaterials();
            MaterialSet materials = CreateMaterials();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureEnvironment();
            CreateCameraAndSun();

            GameObject root = new GameObject("FutureCommunity_Blockout");
            Transform rootTransform = root.transform;

            CreateGround(rootTransform, materials);
            CreateContextGround(rootTransform, materials);
            CreateRoadNetwork(rootTransform, materials);
            // 人行道与标线统一由 CommunityRoadNetwork 生成，地块内不再重复铺设。

            List<Footprint> footprints = new List<Footprint>();
            CreateBuildings(rootTransform, materials, footprints);
            CreateCommercialBuildings(rootTransform, materials, footprints);
            CreateStreetFurniture(rootTransform, materials);

            // 第二阶段扩展地块：先完成地面、十字道路、人行道和标线，
            // 道路中心与 District_01 完全保持一致，便于后续对接。
            GameObject expansionDistrict = CreateExpansionDistrict(materials);

            // 第三阶段：医院整体落位到中央红色区块（x 0–100 / z 0–100 的可建带内）。
            GameObject medicalDistrict = FutureCommunityZoningBuilder.BuildHospital(rootTransform, materials);

            // 医学产业园 / 科研孵化：医院西侧的研发孵化楼、检验检测与展示服务中心。
            FutureCommunityZoningBuilder.BuildMedicalPark(rootTransform, materials);

            // 第四阶段：拱墅运河未来社区，主街与 District_01 南北向道路同轴衔接。
            GameObject canalDistrict = FutureCommunityDistrict04Builder.Build(rootTransform, materials);

            // 第五、六阶段：北侧半山生态公园与运河西岸文创街区，把场景扩到社区级规模。
            FutureCommunityDistrict05Builder.Build(rootTransform, materials);
            FutureCommunityDistrict06Builder.Build(rootTransform, materials);

            // 第七、八阶段：南侧居住组团与东侧研发组团。
            FutureCommunityOuterDistrictsBuilder.BuildSouthResidential(rootTransform, materials);
            FutureCommunityOuterDistrictsBuilder.BuildEastCampus(rootTransform, materials);
            FutureCommunityOuterDistrictsBuilder.BuildNorthHousing(rootTransform, materials);

            // 第九、十阶段：教育园区与体育中心。
            FutureCommunityCivicBuilder.BuildSchool(rootTransform, materials);
            FutureCommunityCivicBuilder.BuildSportsCenter(rootTransform, materials);

            // 全社区统一路网、运河延长段、跨河桥与交通信号灯。
            CommunityRoadNetwork.Build(rootTransform, materials);

            // 以路网网格为基准拟合街坊：收进廊道之间，必要时压缩。
            int regularized = FitBlocksToGrid(scene);

            Debug.Log("[BlockoutBuilder] 按路网网格拟合街坊：" + regularized + " 次调整。");

            int removedTrees = RemoveTreesInsideBuildings(scene);
            if (removedTrees > 0)
                Debug.Log("[BlockoutBuilder] 移除压占建筑的树：" + removedTrees + " 棵。");

            int remaining = ReportStreetIntrusions(scene);
            Debug.Log("[BlockoutBuilder] 仍有 " + remaining + " 处建筑压占道路廊道（待人工调整）。");

            ValidateLayout(footprints);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("无法保存场景：" + ScenePath);

            RegisterSceneInBuildSettings();
            AssetDatabase.SaveAssets();
            // District_13 科技园：主路东侧四个街区，配送中心在西南象限。
            FutureCommunityTechParkBuilder.Build(rootTransform, materials);

            // 配送机器人功能站点 + 对应车型停放
            FutureCommunityRobotStationBuilder.Build(rootTransform);
            FutureCommunityCargoHubBuilder.Build(rootTransform);
            FutureCommunityCrossingSignalBuilder.Build(rootTransform);

            // 餐饮街：清空运河东岸原住宅体量后，沿步行街重建两排餐饮店铺。
            FutureCommunityFoodStreetBuilder.Build(rootTransform, materials);

            // 道路交通演示：车辆车道、停车线与信号灯联动
            TrafficDemoBuilder.Build(rootTransform);

            // 配送机器人调度 UI + 三模式镜头
            BuildRobotDemoSystem(rootTransform);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("无法保存场景：" + ScenePath);

            AssetDatabase.Refresh();
            FrameSceneView();

            Selection.activeGameObject = canalDistrict;
            Debug.Log(
                "[BlockoutBuilder] 白模生成完成。District_01 住宅 " + BuildingSpecs.Length +
                " 栋、商业配套 " + CommercialSpecs.Length +
                " 栋；District_13 科技园（4 个抬高基座组团、5 栋玻璃塔、配送中心）；District_03 医院；District_04 运河未来社区已完成，场景已保存至 " + ScenePath);
        }

        /// <summary>
        /// 在场景里搭配送机器人演示系统：注册表、三模式镜头、调度层、鼠标拾取和 HUD。
        /// </summary>
        private static void BuildRobotDemoSystem(Transform parent)
        {
            GameObject root = new GameObject("RobotDemoSystem");
            root.transform.SetParent(parent, false);

            RobotRegistry registry = root.AddComponent<RobotRegistry>();
            CameraRig rig = root.AddComponent<CameraRig>();

            RobotDemoController controller = root.AddComponent<RobotDemoController>();
            controller.registry = registry;
            controller.rig = rig;

            RobotRoutePlanner planner = root.AddComponent<RobotRoutePlanner>();
            RobotDockRegistry dockRegistry = root.AddComponent<RobotDockRegistry>();
            CargoHubRegistry hubRegistry = root.AddComponent<CargoHubRegistry>();
            RobotDeliveryTrips trips = root.AddComponent<RobotDeliveryTrips>();
            trips.planner = planner;
            trips.controller = controller;
            trips.docks = dockRegistry;
            trips.hubs = hubRegistry;
            controller.trips = trips;

            RobotPicker picker = root.AddComponent<RobotPicker>();
            picker.controller = controller;
            picker.rig = rig;

            RobotHud hud = root.AddComponent<RobotHud>();
            hud.controller = controller;

            RobotSelectionFeedback feedback = root.AddComponent<RobotSelectionFeedback>();
            feedback.controller = controller;
        }

        private static void ConfigureEnvironment()
        {
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.64f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.40f, 0.43f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.21f, 0.20f);
            RenderSettings.ambientIntensity = 1.18f;
            RenderSettings.fog = false;
        }

        private static void CreateCameraAndSun()
        {
            GameObject sunObject = new GameObject("Directional Light");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.89f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            // 大平面白模容易产生自阴影锯齿（acne），加大法线偏移与深度偏移来消除闪烁。
            sun.shadowBias = 0.08f;
            sun.shadowNormalBias = 0.6f;
            sun.shadowNearPlane = 0.3f;
            sunObject.transform.position = new Vector3(0f, 40f, 0f);
            sunObject.transform.rotation = Quaternion.Euler(48f, -36f, 0f);
            RenderSettings.sun = sun;

            // 摄像机方向的补光，避免背光面的体块过暗、失去白模层次。
            GameObject fillObject = new GameObject("Fill Light");
            Light fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.68f, 0.76f, 0.90f);
            fill.intensity = 0.38f;
            fill.shadows = LightShadows.None;
            fillObject.transform.rotation = Quaternion.Euler(45f, 0f, 0f);

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<UniversalAdditionalCameraData>();
            // 白模展示使用中性冷灰背景，避免默认天空盒的暖褐色地平线干扰体块阅读。
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.68f, 0.72f, 0.77f);
            // 62 度俯视下用 38 度视场角，把 L 形三地块与北侧运河社区全部纳入画面。
            camera.fieldOfView = 40f;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 4000f;
            camera.allowHDR = true;
            // 十个片区（南至 Z=-150、北至教育园区 Z=285、西至体育中心 X=-160、东至学校 X=285）。
            cameraObject.transform.position = new Vector3(65f, 500f, -540f);
            cameraObject.transform.rotation = Quaternion.Euler(36.5f, 0f, 0f);
        }

        private static GameObject CreateGround(
            Transform parent,
            MaterialSet materials,
            string groundName = "Ground_100x100")
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = groundName;
            ground.transform.SetParent(parent, false);
            ground.transform.localPosition = Vector3.zero;
            // Plane 的原始尺寸为 10x10，缩放 10 倍后得到 100x100 的地面。
            ground.transform.localScale = new Vector3(GroundSize / 10f, 1f, GroundSize / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = materials.Ground;
            return ground;
        }

        private static void CreateCanalRoadBridge(Transform parent, MaterialSet materials)
        {
            // 连接 District_04 横街与 District_06 落桥广场的车行桥，跨越运河。
            Transform bridge = new GameObject("Canal_RoadBridge").transform;
            bridge.SetParent(parent, false);

            CreatePrimitive(PrimitiveType.Cube, "BridgeDeck", bridge,
                new Vector3(-65f, 0.55f, 100f), new Vector3(30f, 0.35f, 8f), materials.Asphalt);
            CreatePrimitive(PrimitiveType.Cube, "BridgeRail_North", bridge,
                new Vector3(-65f, 1.05f, 103.8f), new Vector3(30f, 0.9f, 0.2f), materials.Sidewalk);
            CreatePrimitive(PrimitiveType.Cube, "BridgeRail_South", bridge,
                new Vector3(-65f, 1.05f, 96.2f), new Vector3(30f, 0.9f, 0.2f), materials.Sidewalk);

            // 两端引道：0.10 m 路面抬到 0.72 m 桥面。
            CreatePrimitive(PrimitiveType.Cube, "Approach_East", bridge,
                new Vector3(-47f, 0.40f, 100f), new Vector3(6f, 0.3f, 8f), materials.Asphalt)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 3.8f);
            CreatePrimitive(PrimitiveType.Cube, "Approach_West", bridge,
                new Vector3(-83f, 0.40f, 100f), new Vector3(6f, 0.3f, 8f), materials.Asphalt)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -3.8f);

            // 桥墩。
            CreatePrimitive(PrimitiveType.Cylinder, "Pier_East", bridge,
                new Vector3(-59f, 0.30f, 100f), new Vector3(1.4f, 0.30f, 1.4f), materials.BuildingPodium);
            CreatePrimitive(PrimitiveType.Cylinder, "Pier_West", bridge,
                new Vector3(-71f, 0.30f, 100f), new Vector3(1.4f, 0.30f, 1.4f), materials.BuildingPodium);
        }

        private static void CreateTrafficSignals(Transform parent)
        {
            // 四个主要路口统一布置三色信号灯与人行灯。
            Transform signals = new GameObject("TrafficSignals").transform;
            signals.SetParent(parent, false);

            CommunityInfrastructureKit.IntersectionSignals(signals, 0f, 0f, 4.5f, 4.5f);
            CommunityInfrastructureKit.IntersectionSignals(signals, 100f, 0f, 4.5f, 4.5f);
            CommunityInfrastructureKit.IntersectionSignals(signals, 0f, 100f, 4.5f, 4f);
            CommunityInfrastructureKit.IntersectionSignals(signals, 100f, 100f, 4.5f, 4f);
        }

        private static void CreateContextGround(Transform parent, MaterialSet materials)
        {
            // 2000x2000 的远景地坪，避免相机拉到四个地块外时出现背景空洞与地坪边缘。
            GameObject context = GameObject.CreatePrimitive(PrimitiveType.Plane);
            context.name = "Ground_Context";
            context.transform.SetParent(parent, false);
            context.transform.localPosition = new Vector3(35f, -0.1f, 50f);
            context.transform.localScale = new Vector3(200f, 1f, 200f);
            context.GetComponent<Renderer>().sharedMaterial = materials.Ground;
        }

        private static GameObject CreateExpansionDistrict(MaterialSet materials)
        {
            // 新地块整体作为一个独立父节点，内部坐标与 District_01 完全一致，
            // 只是根节点整体平移 +100m，因此道路断面、宽度和高度可以无缝复制。
            GameObject district = new GameObject("District_02_Expansion");
            district.transform.position = new Vector3(GroundSize, 0f, 0f);

            CreateGround(district.transform, materials, "Ground_100x100_District02");
            CreateRoadNetwork(district.transform, materials);
            // 路网标线统一由 CommunityRoadNetwork 生成。
            CreateDistrict02Buildings(district.transform, materials);
            CreateDistrict02Skybridges(district.transform, materials);
            // 园区内的灯具由路网与 District_13 统一布置，旧的 D02 散点路灯不再生成。

            Debug.Log(
                "[BlockoutBuilder] District_02_Expansion 完成：地面中心 (100,0,0)，" +
                "东西向道路 x=50..150，与 District_01 在 x=50 处无缝对接；" +
                "蓝玻璃板楼 " + District02Towers.Length + " 栋，银色商业体 " + District02Malls.Length +
                " 个，天桥 " + District02Skybridges.Length + " 条。");
            return district;
        }

        private static GameObject CreateMedicalDistrict(MaterialSet materials)
        {
            // 第三地块位于 District_02 正北：x=50..150，z=50..150。
            // 主干道从南侧进入，在本地 z=0（世界 Z=100）处与横向道路形成 T 字。
            GameObject district = new GameObject("District_03_Medical");
            district.transform.position = new Vector3(100f, 0f, 100f);

            // 医疗地块向北加长 40 m（100 × 140），给三甲医院留出足够的进深。
            GameObject medicalGround = GameObject.CreatePrimitive(PrimitiveType.Plane);
            medicalGround.name = "Ground_100x140_District03";
            medicalGround.transform.SetParent(district.transform, false);
            medicalGround.transform.localPosition = new Vector3(0f, 0f, 70f);
            medicalGround.transform.localScale = new Vector3(10f, 1f, 24f);
            medicalGround.GetComponent<Renderer>().sharedMaterial = materials.Ground;
            CreateTeeRoadNetwork(district.transform, materials);
            CreateTeeSidewalks(district.transform, materials);
            CreateTeeRoadMarkings(district.transform, materials);
            CreateMedicalBuffer(district.transform, materials);
            CreateHospitalComplex(district.transform, materials);

            Debug.Log("[BlockoutBuilder] District_03_Medical 完成：T 字路口、绿化隔离带、大型医院综合体。");
            return district;
        }

        private static void CreateTeeRoadNetwork(Transform district, MaterialSet materials)
        {
            Transform roadsRoot = new GameObject("Roads").transform;
            roadsRoot.SetParent(district, false);

            // 横向道路（T 字横杆），顶面 0.10。
            CreatePrimitive(PrimitiveType.Cube, "Road_Tee_Crossbar", roadsRoot,
                new Vector3(0f, 0.05f, 0f),
                new Vector3(GroundSize, 0.10f, RoadWidth),
                materials.Asphalt);

            // 主干道（T 字竖杆）从南边界 z=-50 延伸到横杆北沿 z=4.5，顶面 0.12。
            CreatePrimitive(PrimitiveType.Cube, "Road_Tee_Stem", roadsRoot,
                new Vector3(0f, 0.06f, -22.75f),
                new Vector3(RoadWidth, 0.12f, 54.5f),
                materials.Asphalt);
        }

        private static void CreateTeeSidewalks(Transform district, MaterialSet materials)
        {
            Transform sidewalksRoot = new GameObject("Sidewalks").transform;
            sidewalksRoot.SetParent(district, false);

            const float armLength = GroundSize * 0.5f - RoadHalfWidth; // 45.5
            const float armCenter = RoadHalfWidth + armLength * 0.5f;  // 27.25
            const float sidewalkCenter = RoadHalfWidth + SidewalkWidth * 0.5f; // 5.75

            // 横杆北侧连续人行道；南侧在主干道入口处断开。
            CreatePrimitive(PrimitiveType.Cube, "Sidewalk_T_North", sidewalksRoot,
                new Vector3(0f, 0.08f, sidewalkCenter),
                new Vector3(GroundSize, 0.16f, SidewalkWidth), materials.Sidewalk);

            CreatePrimitive(PrimitiveType.Cube, "Sidewalk_T_South_E", sidewalksRoot,
                new Vector3(armCenter, 0.08f, -sidewalkCenter),
                new Vector3(armLength, 0.16f, SidewalkWidth), materials.Sidewalk);
            CreatePrimitive(PrimitiveType.Cube, "Sidewalk_T_South_W", sidewalksRoot,
                new Vector3(-armCenter, 0.08f, -sidewalkCenter),
                new Vector3(armLength, 0.16f, SidewalkWidth), materials.Sidewalk);

            // 主干道两侧人行道，从南边界一直到横杆南侧人行道。
            CreatePrimitive(PrimitiveType.Cube, "Sidewalk_T_Stem_E", sidewalksRoot,
                new Vector3(sidewalkCenter, 0.08f, -armCenter),
                new Vector3(SidewalkWidth, 0.16f, armLength), materials.Sidewalk);
            CreatePrimitive(PrimitiveType.Cube, "Sidewalk_T_Stem_W", sidewalksRoot,
                new Vector3(-sidewalkCenter, 0.08f, -armCenter),
                new Vector3(SidewalkWidth, 0.16f, armLength), materials.Sidewalk);
        }

        private static void CreateTeeRoadMarkings(Transform district, MaterialSet materials)
        {
            Transform markingsRoot = new GameObject("RoadMarkings").transform;
            markingsRoot.SetParent(district, false);

            // 横向道路中心虚线。
            for (float x = -46f; x <= 46f; x += 6f)
            {
                if (Mathf.Abs(x) < 8f)
                    continue;

                CreatePrimitive(PrimitiveType.Cube, "LaneDash_T_EW", markingsRoot,
                    new Vector3(x, 0.106f, 0f),
                    new Vector3(3f, 0.012f, 0.18f), materials.Marking);
            }

            // 主干道中心虚线，到 T 字口前结束。
            for (float z = -46f; z <= -10f; z += 6f)
            {
                CreatePrimitive(PrimitiveType.Cube, "LaneDash_T_NS", markingsRoot,
                    new Vector3(0f, 0.126f, z),
                    new Vector3(0.18f, 0.012f, 3f), materials.Marking);
            }

            for (int i = 0; i < 5; i++)
            {
                float lateral = -3.6f + i * 1.8f;

                // 横杆北侧、主干道入口前的斑马线。
                CreatePrimitive(PrimitiveType.Cube, "Crosswalk_T_Stem", markingsRoot,
                    new Vector3(lateral, 0.126f, -7.3f),
                    new Vector3(0.55f, 0.012f, 2.2f), materials.Marking);

                // 横杆东西两侧的斑马线。
                CreatePrimitive(PrimitiveType.Cube, "Crosswalk_T_E", markingsRoot,
                    new Vector3(7.3f, 0.106f, lateral),
                    new Vector3(2.2f, 0.012f, 0.55f), materials.Marking);
                CreatePrimitive(PrimitiveType.Cube, "Crosswalk_T_W", markingsRoot,
                    new Vector3(-7.3f, 0.106f, lateral),
                    new Vector3(2.2f, 0.012f, 0.55f), materials.Marking);
            }
        }

        private static void CreateMedicalBuffer(Transform district, MaterialSet materials)
        {
            Transform bufferRoot = new GameObject("MedicalBuffer").transform;
            bufferRoot.SetParent(district, false);

            // 商业区与医疗区之间的绿篱边界（原来的 12 m 草带在加宽路网后成了多余的空地，已移除）。
            CreatePrimitive(PrimitiveType.Cube, "HedgeBase_West", bufferRoot,
                new Vector3(-28f, 0.3f, -38f),
                new Vector3(40f, 0.6f, 0.9f),
                materials.BuildingTrim);
            CreatePrimitive(PrimitiveType.Cube, "HedgeBase_East", bufferRoot,
                new Vector3(28f, 0.3f, -38f),
                new Vector3(40f, 0.6f, 0.9f),
                materials.BuildingTrim);

            CreatePrimitive(PrimitiveType.Cube, "Hedge_West", bufferRoot,
                new Vector3(-28f, 1.5f, -38f),
                new Vector3(40f, 1.8f, 0.8f),
                materials.TreeLeaf);
            CreatePrimitive(PrimitiveType.Cube, "Hedge_East", bufferRoot,
                new Vector3(28f, 1.5f, -38f),
                new Vector3(40f, 1.8f, 0.8f),
                materials.TreeLeaf);

            CreatePrimitive(PrimitiveType.Cube, "GatePillar_West", bufferRoot,
                new Vector3(-8.5f, 1.5f, -38f),
                new Vector3(0.9f, 3f, 0.9f),
                materials.SilverMetal);
            CreatePrimitive(PrimitiveType.Cube, "GatePillar_East", bufferRoot,
                new Vector3(8.5f, 1.5f, -38f),
                new Vector3(0.9f, 3f, 0.9f),
                materials.SilverMetal);

            float[] treeXs = { -34f, -18f, 18f, 34f };
            for (int i = 0; i < treeXs.Length; i++)
            {
                CreateStreetTree(bufferRoot, new Vector3(treeXs[i], 0.22f, -44f), i, materials);
            }
        }

        private static void CreateHospitalComplex(Transform district, MaterialSet materials)
        {
            // 三甲医院按"分部门建筑群"组织：门诊、急诊、医技、两栋住院部、后勤、感染楼，
            // 各楼独立成栋，用架空连廊连接，院区四周设 2.4 m 高围墙并留主入口。
            Transform hospitalRoot = new GameObject("HospitalComplex").transform;
            hospitalRoot.SetParent(district, false);

            // 院前广场与落客区（围墙外）。
            CreatePrimitive(PrimitiveType.Cube, "HospitalForecourt", hospitalRoot,
                new Vector3(0f, 0.08f, 6f),
                new Vector3(100f, 0.16f, 10f),
                materials.Plaza);

            // 院区围墙：南侧 20 m 人员主入口，北侧 14 m 后勤/污物专用出入口（规范要求 ≥2 处）。
            CommunityInfrastructureKit.FenceRect(
                hospitalRoot, 0f, 99f, 92f, 172f, 0.16f, true, 20f, true);

            // 门诊楼：朝向主入口，4 层，带入口雨棚。
            GameObject outpatient = CreateDepartment(hospitalRoot, "Dept_Outpatient",
                0f, 32f, 44f, 20f, 18f, materials);
            CreatePrimitive(PrimitiveType.Cube, "OutpatientCanopy", outpatient.transform,
                new Vector3(0f, 6f, -11f), new Vector3(24f, 0.5f, 4f), materials.SilverMetal);
            CreatePrimitive(PrimitiveType.Cube, "OutpatientGlass", outpatient.transform,
                new Vector3(0f, 3f, -10.2f), new Vector3(28f, 5.5f, 0.2f), materials.Glass);

            // 急诊楼：独立入口，紧邻主入口西侧。
            GameObject emergency = CreateDepartment(hospitalRoot, "Dept_Emergency",
                -33f, 30f, 18f, 16f, 12f, materials);
            CreatePrimitive(PrimitiveType.Cube, "EmergencyCanopy", emergency.transform,
                new Vector3(0f, 5f, -9f), new Vector3(12f, 0.4f, 5f), materials.SilverMetal);

            // 医技楼：体量居中，连接门诊与住院。
            CreateDepartment(hospitalRoot, "Dept_MedicalTech",
                0f, 66f, 36f, 18f, 22f, materials);

            // 两栋住院部塔楼：分列东西，保证每栋都有独立采光面。
            GameObject inpatientA = CreateDepartment(hospitalRoot, "Dept_Inpatient_A",
                -24f, 108f, 24f, 20f, 46f, materials);
            GameObject inpatientB = CreateDepartment(hospitalRoot, "Dept_Inpatient_B",
                24f, 108f, 24f, 20f, 46f, materials);

            // 后勤楼与感染楼：放在院区北端，与诊疗区分开。
            CreateDepartment(hospitalRoot, "Dept_Logistics",
                -30f, 150f, 22f, 14f, 10f, materials);
            CreateDepartment(hospitalRoot, "Dept_Infectious",
                24f, 150f, 18f, 12f, 9f, materials);

            // 停车楼。
            CreatePrimitive(PrimitiveType.Cube, "HospitalParking", hospitalRoot,
                new Vector3(34f, 5f, 30f), new Vector3(24f, 10f, 16f), materials.BuildingTrim);

            // 架空连廊：门诊 → 医技 → 住院部。
            CreatePrimitive(PrimitiveType.Cube, "SkyCorridor_South", hospitalRoot,
                new Vector3(0f, 7f, 50f), new Vector3(10f, 4f, 20f), materials.Glass);
            CreatePrimitive(PrimitiveType.Cube, "SkyCorridor_Mid", hospitalRoot,
                new Vector3(0f, 7f, 82f), new Vector3(10f, 4f, 18f), materials.Glass);
            CreatePrimitive(PrimitiveType.Cube, "SkyCorridor_Cross", hospitalRoot,
                new Vector3(0f, 7f, 96f), new Vector3(40f, 4f, 6f), materials.Glass);

            // 建筑正立面高处的红十字（国内医院做法：不放在屋顶平面）。
            AddHospitalFacadeCross(inpatientA, 24f, 20f, 46f, materials);
            AddHospitalFacadeCross(inpatientB, 24f, 20f, 46f, materials);

            // 院区内部结构：环路 + 三段广场 + 停车 + 行道树，避免建筑之间留出无意义的空地。
            CreatePrimitive(PrimitiveType.Cube, "HospitalRing_South", hospitalRoot,
                new Vector3(0f, 0.06f, 18f), new Vector3(84f, 0.12f, 7f), materials.Asphalt);
            CreatePrimitive(PrimitiveType.Cube, "HospitalRing_North", hospitalRoot,
                new Vector3(0f, 0.06f, 136f), new Vector3(84f, 0.12f, 7f), materials.Asphalt);
            CreatePrimitive(PrimitiveType.Cube, "HospitalRing_West", hospitalRoot,
                new Vector3(-40f, 0.06f, 77f), new Vector3(7f, 0.12f, 118f), materials.Asphalt);
            CreatePrimitive(PrimitiveType.Cube, "HospitalRing_East", hospitalRoot,
                new Vector3(40f, 0.06f, 77f), new Vector3(7f, 0.12f, 118f), materials.Asphalt);

            // 三段广场：门诊—医技之间、医技—住院之间、住院前区。
            CreatePrimitive(PrimitiveType.Cube, "Plaza_Outpatient", hospitalRoot,
                new Vector3(0f, 0.1f, 50f), new Vector3(40f, 0.2f, 8f), materials.Plaza);
            CreatePrimitive(PrimitiveType.Cube, "Plaza_MedicalTech", hospitalRoot,
                new Vector3(0f, 0.1f, 87f), new Vector3(40f, 0.2f, 10f), materials.Plaza);
            CreatePrimitive(PrimitiveType.Cube, "Plaza_Inpatient", hospitalRoot,
                new Vector3(0f, 0.1f, 126f), new Vector3(60f, 0.2f, 10f), materials.Plaza);

            // 停车场（东侧）与后勤卸货场（北侧）。
            CreatePrimitive(PrimitiveType.Cube, "HospitalParkingLot", hospitalRoot,
                new Vector3(28f, 0.08f, 50f), new Vector3(14f, 0.16f, 16f), materials.BuildingPodium);
            CreatePrimitive(PrimitiveType.Cube, "HospitalServiceYard", hospitalRoot,
                new Vector3(0f, 0.08f, 166f), new Vector3(44f, 0.16f, 14f), materials.BuildingPodium);

            // 院区行道树：沿环路内侧布置，避开住院部塔楼。
            for (int i = 0; i < 6; i++)
            {
                float z = 24f + i * 12f;
                CreateStreetTree(hospitalRoot, new Vector3(-34f, 0.16f, z), i, materials);
                CreateStreetTree(hospitalRoot, new Vector3(34f, 0.16f, z), i + 2, materials);
            }

            List<Footprint> footprints = new List<Footprint>
            {
                new Footprint("Dept_Outpatient", -22f, 22f, 44f, 20f),
                new Footprint("Dept_Emergency", -42f, 22f, 18f, 16f),
                new Footprint("Dept_MedicalTech", -18f, 57f, 36f, 18f),
                new Footprint("Dept_Inpatient_A", -36f, 98f, 24f, 20f),
                new Footprint("Dept_Inpatient_B", 12f, 98f, 24f, 20f),
                new Footprint("Dept_Logistics", -41f, 143f, 22f, 14f),
                new Footprint("Dept_Infectious", 15f, 144f, 18f, 12f)
            };
            ValidateHospitalLayout(footprints);
        }

        /// <summary>生成一栋分部门建筑：基座 + 主体 + 窗带 + 压顶。</summary>
        private static GameObject CreateDepartment(
            Transform parent,
            string name,
            float x,
            float z,
            float width,
            float depth,
            float height,
            MaterialSet materials)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(x, 0f, z);

            CreatePrimitive(PrimitiveType.Cube, "Podium", root.transform,
                new Vector3(0f, 0.6f, 0f), new Vector3(width + 2f, 1.2f, depth + 2f), materials.BuildingPodium);
            CreatePrimitive(PrimitiveType.Cube, "Mass", root.transform,
                new Vector3(0f, 1.2f + height * 0.5f, 0f), new Vector3(width, height, depth),
                materials.BuildingMaterials[0]);
            CreatePrimitive(PrimitiveType.Cube, "Crown", root.transform,
                new Vector3(0f, 1.2f + height + 0.25f, 0f), new Vector3(width + 0.8f, 0.5f, depth + 0.8f),
                materials.SilverMetal);

            // 南立面窗带，每 3.5 m 一道。
            int floors = Mathf.Max(1, Mathf.FloorToInt(height / 3.5f));
            for (int i = 0; i < floors; i++)
            {
                float y = 2.4f + i * 3.5f;
                if (y > height)
                    break;
                CreatePrimitive(PrimitiveType.Cube, "WindowBand", root.transform,
                    new Vector3(0f, y, -depth * 0.5f - 0.06f),
                    new Vector3(width * 0.92f, 1.3f, 0.16f), materials.Glass);
            }

            return root;
        }

        private static void AddHospitalFacadeCross(
            GameObject building,
            float width,
            float depth,
            float height,
            MaterialSet materials)
        {
            // 十字贴在建筑正立面（-Z 面）上部，是国内医院最常见的标识方式。
            float y = 1.2f + height * 0.78f;
            float z = -depth * 0.5f - 0.25f;

            CreatePrimitive(PrimitiveType.Cube, "FacadeCross_V", building.transform,
                new Vector3(0f, y, z), new Vector3(1.8f, 9f, 0.35f), materials.HospitalSign);
            CreatePrimitive(PrimitiveType.Cube, "FacadeCross_H", building.transform,
                new Vector3(0f, y, z), new Vector3(9f, 1.8f, 0.35f), materials.HospitalSign);

            // 十字下方的白色标识带，增强立面层次。
            CreatePrimitive(PrimitiveType.Cube, "FacadeSignBand", building.transform,
                new Vector3(0f, y - 6f, z + 0.05f), new Vector3(width * 0.6f, 1.2f, 0.25f),
                materials.SilverMetal);
        }

        private static void ValidateHospitalLayout(List<Footprint> footprints)
        {
            // T 字地块的主干道只存在于 z<=8 的南半区，北半区允许医院跨越道路中线。
            Rect crossbarCorridor = Rect.MinMaxRect(-GroundSize * 0.5f, -ClearCorridorHalfWidth,
                GroundSize * 0.5f, ClearCorridorHalfWidth);
            Rect stemCorridor = Rect.MinMaxRect(-ClearCorridorHalfWidth, -GroundSize * 0.5f,
                ClearCorridorHalfWidth, ClearCorridorHalfWidth);

            const float edgeMargin = 1f;
            // 医疗地块向北加长到 Z=90，校核范围随之放宽。
            const float medicalNorthLimit = 189f;
            for (int i = 0; i < footprints.Count; i++)
            {
                Footprint current = footprints[i];
                Rect area = current.Area;

                if (area.xMin < -GroundSize * 0.5f + edgeMargin ||
                    area.xMax > GroundSize * 0.5f - edgeMargin ||
                    area.yMin < -GroundSize * 0.5f + edgeMargin ||
                    area.yMax > medicalNorthLimit)
                {
                    throw new InvalidOperationException(
                        "District_03: " + current.Name + " 超出医疗地块范围（至少保留 1 米边距）。");
                }

                if (Overlaps(area, crossbarCorridor) || Overlaps(area, stemCorridor))
                {
                    throw new InvalidOperationException(
                        "District_03: " + current.Name + " 压占了 T 字道路或人行道，请调整位置。");
                }

                for (int j = i + 1; j < footprints.Count; j++)
                {
                    Footprint other = footprints[j];
                    if (Overlaps(area, other.Area))
                    {
                        throw new InvalidOperationException(
                            "District_03: " + current.Name + " 与 " + other.Name + " 重叠，请调整位置或尺寸。");
                    }
                }
            }

            Debug.Log("[BlockoutBuilder] District_03 医院布局校验通过。");
        }

        private static void CreateDistrict02Buildings(Transform district, MaterialSet materials)
        {
            List<Footprint> footprints = new List<Footprint>();

            Transform towersRoot = new GameObject("BlueGlassTowers").transform;
            towersRoot.SetParent(district, false);

            foreach (TowerSpec spec in District02Towers)
            {
                CreateGlassTower(towersRoot, spec, materials);

                // 4 米高银色基座 + 外挑 2 米，作为塔楼的占位/碰撞边界。
                footprints.Add(new Footprint(
                    spec.Name,
                    spec.X - (spec.Width + 2f) * 0.5f,
                    spec.Z - (spec.Depth + 2f) * 0.5f,
                    spec.Width + 2f,
                    spec.Depth + 2f));
            }

            Transform mallsRoot = new GameObject("SilverCommercialComplexes").transform;
            mallsRoot.SetParent(district, false);

            for (int i = 0; i < District02Malls.Length; i++)
            {
                MallSpec spec = District02Malls[i];
                CreateSilverMall(mallsRoot, spec, i, materials);

                // 屋顶挑檐每侧外挑 0.7 米，用 1.4 米的额外宽度做校验。
                footprints.Add(new Footprint(
                    spec.Name,
                    spec.X - (spec.Width + 1.4f) * 0.5f,
                    spec.Z - (spec.Depth + 1.4f) * 0.5f,
                    spec.Width + 1.4f,
                    spec.Depth + 1.4f));
            }

            ValidateLocalDistrictLayout(footprints, "District_02");
        }

        private static void CreateDistrict02Skybridges(Transform district, MaterialSet materials)
        {
            Transform bridgesRoot = new GameObject("Skybridges").transform;
            bridgesRoot.SetParent(district, false);

            foreach (SkybridgeSpec spec in District02Skybridges)
            {
                Transform bridgeRoot = new GameObject(spec.Name).transform;
                bridgeRoot.SetParent(bridgesRoot, false);
                bridgeRoot.localPosition = new Vector3(spec.X, 15f, spec.Z);

                // 半透明玻璃连廊主体，高度约 15m，两端各嵌入塔楼约 2m。
                GameObject glass = CreatePrimitive(PrimitiveType.Cube, "GlassBridge", bridgeRoot,
                    Vector3.zero,
                    new Vector3(spec.Width, spec.Height, spec.Length),
                    materials.BlueGlass);
                glass.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

                // 银色桥底板，让玻璃连廊在鸟瞰视角下有清晰的结构边界。
                CreatePrimitive(PrimitiveType.Cube, "BridgeFloor", bridgeRoot,
                    new Vector3(0f, -spec.Height * 0.5f - 0.15f, 0f),
                    new Vector3(spec.Width + 0.4f, 0.3f, spec.Length + 0.4f),
                    materials.SilverMetal);

                // 两侧细银色护栏。
                CreatePrimitive(PrimitiveType.Cube, "BridgeRail_L", bridgeRoot,
                    new Vector3(-spec.Width * 0.5f - 0.08f, 0.15f, 0f),
                    new Vector3(0.16f, 0.35f, spec.Length),
                    materials.SilverMetal);
                CreatePrimitive(PrimitiveType.Cube, "BridgeRail_R", bridgeRoot,
                    new Vector3(spec.Width * 0.5f + 0.08f, 0.15f, 0f),
                    new Vector3(0.16f, 0.35f, spec.Length),
                    materials.SilverMetal);
            }

            Debug.Log("[BlockoutBuilder] District_02 天桥完成：共 " + District02Skybridges.Length + " 条，中心高度 Y=15。");
        }

        private static void CreateGlassTower(
            Transform parent,
            TowerSpec spec,
            MaterialSet materials)
        {
            Transform towerRoot = new GameObject(spec.Name).transform;
            towerRoot.SetParent(parent, false);
            towerRoot.localPosition = new Vector3(spec.X, 0f, spec.Z);

            const float podiumHeight = 4f;
            CreatePrimitive(PrimitiveType.Cube, "Podium", towerRoot,
                new Vector3(0f, podiumHeight * 0.5f, 0f),
                new Vector3(spec.Width + 2f, podiumHeight, spec.Depth + 2f),
                materials.SilverDark);

            GameObject glassBody = CreatePrimitive(PrimitiveType.Cube, "GlassCurtainWall", towerRoot,
                new Vector3(0f, podiumHeight + spec.Height * 0.5f, 0f),
                new Vector3(spec.Width, spec.Height, spec.Depth),
                materials.BlueGlass);
            // 半透明幕墙不投射完全不透明的硬阴影，使体块更接近玻璃。
            glassBody.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            float halfWidth = spec.Width * 0.5f;
            float halfDepth = spec.Depth * 0.5f;
            float centerY = podiumHeight + spec.Height * 0.5f;

            // 四角银色竖向框架。
            foreach (float xSign in new[] { -1f, 1f })
            {
                foreach (float zSign in new[] { -1f, 1f })
                {
                    CreatePrimitive(PrimitiveType.Cube, "CornerMullion", towerRoot,
                        new Vector3(xSign * halfWidth, centerY, zSign * halfDepth),
                        new Vector3(0.42f, spec.Height, 0.42f),
                        materials.SilverMetal);
                }
            }

            // 水平楼层线，透过玻璃可见，强化幕墙分层。
            for (int floor = 1; floor <= 4; floor++)
            {
                float y = podiumHeight + spec.Height * floor / 5f;
                CreatePrimitive(PrimitiveType.Cube, "FloorBand", towerRoot,
                    new Vector3(0f, y, 0f),
                    new Vector3(spec.Width + 0.36f, 0.22f, spec.Depth + 0.36f),
                    materials.SilverMetal);
            }

            // 南、西、东三个立面增加竖向细框，避免玻璃盒子过于单调。
            for (int bay = 1; bay <= 2; bay++)
            {
                float x = -halfWidth + spec.Width * bay / 3f;
                CreatePrimitive(PrimitiveType.Cube, "Mullion_S", towerRoot,
                    new Vector3(x, centerY, -halfDepth - 0.06f),
                    new Vector3(0.16f, spec.Height, 0.16f),
                    materials.SilverMetal);

                float z = -halfDepth + spec.Depth * bay / 3f;
                CreatePrimitive(PrimitiveType.Cube, "Mullion_W", towerRoot,
                    new Vector3(-halfWidth - 0.06f, centerY, z),
                    new Vector3(0.16f, spec.Height, 0.16f),
                    materials.SilverMetal);
                CreatePrimitive(PrimitiveType.Cube, "Mullion_E", towerRoot,
                    new Vector3(halfWidth + 0.06f, centerY, z),
                    new Vector3(0.16f, spec.Height, 0.16f),
                    materials.SilverMetal);
            }

            CreatePrimitive(PrimitiveType.Cube, "RoofCap", towerRoot,
                new Vector3(0f, podiumHeight + spec.Height + 0.35f, 0f),
                new Vector3(spec.Width + 0.8f, 0.7f, spec.Depth + 0.8f),
                materials.SilverMetal);

            CreatePrimitive(PrimitiveType.Cube, "RoofCrown", towerRoot,
                new Vector3(0f, podiumHeight + spec.Height + 0.7f + 1.5f, 0f),
                new Vector3(spec.Width * 0.34f, 3f, spec.Depth * 0.34f),
                materials.SilverDark);
        }

        private static void CreateSilverMall(
            Transform parent,
            MallSpec spec,
            int index,
            MaterialSet materials)
        {
            Transform mallRoot = new GameObject(spec.Name).transform;
            mallRoot.SetParent(parent, false);
            mallRoot.localPosition = new Vector3(spec.X, 0f, spec.Z);

            const float plinthHeight = 0.4f;
            CreatePrimitive(PrimitiveType.Cube, "Plinth", mallRoot,
                new Vector3(0f, plinthHeight * 0.5f, 0f),
                new Vector3(spec.Width + 1f, plinthHeight, spec.Depth + 1f),
                materials.SilverDark);

            CreatePrimitive(PrimitiveType.Cube, "Body", mallRoot,
                new Vector3(0f, plinthHeight + spec.Height * 0.5f, 0f),
                new Vector3(spec.Width, spec.Height, spec.Depth),
                materials.SilverMetal);

            float top = plinthHeight + spec.Height;
            CreatePrimitive(PrimitiveType.Cube, "RoofSlab", mallRoot,
                new Vector3(0f, top + 0.3f, 0f),
                new Vector3(spec.Width + 1.4f, 0.6f, spec.Depth + 1.4f),
                materials.SilverMetal);

            CreatePrimitive(PrimitiveType.Cube, "RoofUnit", mallRoot,
                new Vector3(0f, top + 0.6f + 0.9f, 0f),
                new Vector3(spec.Width * 0.28f, 1.8f, spec.Depth * 0.34f),
                materials.SilverMetal);

            float faceZ = spec.Depth * 0.5f + 0.08f;
            GameObject glassSouth = CreatePrimitive(PrimitiveType.Cube, "GlassBand_S", mallRoot,
                new Vector3(0f, plinthHeight + 2.2f, -faceZ),
                new Vector3(spec.Width * 0.82f, 3.2f, 0.16f),
                materials.BlueGlass);
            glassSouth.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            GameObject glassNorth = CreatePrimitive(PrimitiveType.Cube, "GlassBand_N", mallRoot,
                new Vector3(0f, plinthHeight + 2.2f, faceZ),
                new Vector3(spec.Width * 0.82f, 3.2f, 0.16f),
                materials.BlueGlass);
            glassNorth.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            CreatePrimitive(PrimitiveType.Cube, "Canopy_S", mallRoot,
                new Vector3(0f, plinthHeight + 3.95f, -faceZ - 0.8f),
                new Vector3(spec.Width * 0.55f, 0.2f, 1.6f),
                materials.SilverMetal);
            CreatePrimitive(PrimitiveType.Cube, "Canopy_N", mallRoot,
                new Vector3(0f, plinthHeight + 3.95f, faceZ + 0.8f),
                new Vector3(spec.Width * 0.55f, 0.2f, 1.6f),
                materials.SilverMetal);

            // 屋顶边缘的青色发光带与南立面的发光媒体屏，形成未来商业界面。
            CreatePrimitive(PrimitiveType.Cube, "GlowBand_S", mallRoot,
                new Vector3(0f, top + 0.25f, -spec.Depth * 0.5f - 0.1f),
                new Vector3(spec.Width * 0.7f, 0.18f, 0.2f),
                materials.TechGlow);
            CreatePrimitive(PrimitiveType.Cube, "GlowBand_N", mallRoot,
                new Vector3(0f, top + 0.25f, spec.Depth * 0.5f + 0.1f),
                new Vector3(spec.Width * 0.7f, 0.18f, 0.2f),
                materials.TechGlow);

            CreatePrimitive(PrimitiveType.Cube, "MediaScreen_S", mallRoot,
                new Vector3(0f, plinthHeight + 4.8f, -faceZ - 0.02f),
                new Vector3(spec.Width * 0.32f, 2.4f, 0.16f),
                materials.TechGlow);

            // 第一座购物中心增加一个退台体块，避免两栋商业体完全一样。
            if (index == 0)
            {
                CreatePrimitive(PrimitiveType.Cube, "UpperMass", mallRoot,
                    new Vector3(0f, top + 0.6f + 2f, 0f),
                    new Vector3(spec.Width * 0.42f, 4f, spec.Depth * 0.66f),
                    materials.SilverMetal);
                CreatePrimitive(PrimitiveType.Cube, "UpperMassGlow", mallRoot,
                    new Vector3(0f, top + 0.6f + 4.1f, 0f),
                    new Vector3(spec.Width * 0.3f, 0.2f, spec.Depth * 0.5f),
                    materials.TechGlow);
            }
        }

        private static void CreateDistrict02StreetLights(Transform district, MaterialSet materials)
        {
            Transform lightsRoot = new GameObject("FutureStreetLights").transform;
            lightsRoot.SetParent(district, false);

            float[] positions = { -40f, -20f, 20f, 40f };
            foreach (float position in positions)
            {
                CreateFutureStreetLight(lightsRoot, new Vector3(position, 0.16f, 6.3f), materials);
                CreateFutureStreetLight(lightsRoot, new Vector3(position, 0.16f, -6.3f), materials);
                CreateFutureStreetLight(lightsRoot, new Vector3(6.3f, 0.16f, position), materials);
                CreateFutureStreetLight(lightsRoot, new Vector3(-6.3f, 0.16f, position), materials);
            }
        }

        private static void CreateFutureStreetLight(
            Transform parent,
            Vector3 position,
            MaterialSet materials)
        {
            // 统一灯型：商业区不再单独使用青色光球，改为同一套标准路灯。
            float yaw = Mathf.Abs(position.z) >= Mathf.Abs(position.x)
                ? (position.z >= 0f ? 90f : -90f)
                : (position.x >= 0f ? 180f : 0f);

            CommunityInfrastructureKit.StreetLight(parent, position.x, position.z, position.y, yaw);
        }

        private static void ValidateLocalDistrictLayout(List<Footprint> footprints, string districtName)
        {
            Rect verticalCorridor = Rect.MinMaxRect(-ClearCorridorHalfWidth, -GroundSize * 0.5f,
                ClearCorridorHalfWidth, GroundSize * 0.5f);
            Rect horizontalCorridor = Rect.MinMaxRect(-GroundSize * 0.5f, -ClearCorridorHalfWidth,
                GroundSize * 0.5f, ClearCorridorHalfWidth);

            const float edgeMargin = 1f;
            for (int i = 0; i < footprints.Count; i++)
            {
                Footprint current = footprints[i];
                Rect area = current.Area;

                if (area.xMin < -GroundSize * 0.5f + edgeMargin ||
                    area.xMax > GroundSize * 0.5f - edgeMargin ||
                    area.yMin < -GroundSize * 0.5f + edgeMargin ||
                    area.yMax > GroundSize * 0.5f - edgeMargin)
                {
                    throw new InvalidOperationException(
                        districtName + ": " + current.Name + " 超出扩展地块范围（至少保留 1 米边距）。");
                }

                if (Overlaps(area, verticalCorridor) || Overlaps(area, horizontalCorridor))
                {
                    throw new InvalidOperationException(
                        districtName + ": " + current.Name + " 压占了道路或人行道，请调整位置。");
                }

                for (int j = i + 1; j < footprints.Count; j++)
                {
                    Footprint other = footprints[j];
                    if (Overlaps(area, other.Area))
                    {
                        throw new InvalidOperationException(
                            districtName + ": " + current.Name + " 与 " + other.Name + " 重叠，请调整位置或尺寸。");
                    }
                }
            }

            Debug.Log(
                "[BlockoutBuilder] " + districtName + " 布局校验通过：共 " + footprints.Count +
                " 个建筑占位，无重叠、未压占道路，且均位于扩展地块范围内。");
        }

        private static void CreateRoadNetwork(Transform parent, MaterialSet materials)
        {
            // 路面由 CommunityRoadNetwork 统一生成。
            // 历史遗留的 9 m 旧路（顶面 0.10–0.12 m）会压在新路 0.095 m 之上，
            // 把车道线埋掉并让路宽在新旧路之间跳变，故这里不再生成。
        }

        private static void CreateSidewalks(Transform parent, MaterialSet materials)
        {
            Transform sidewalksRoot = new GameObject("Sidewalks").transform;
            sidewalksRoot.SetParent(parent, false);

            const float armLength = GroundSize * 0.5f - RoadHalfWidth; // 45.5
            const float armCenter = RoadHalfWidth + armLength * 0.5f;  // 27.25
            const float verticalArmLength = GroundSize * 0.5f - SidewalkOuter; // 43
            const float verticalArmCenter = SidewalkOuter + verticalArmLength * 0.5f; // 28.5
            const float sidewalkCenter = RoadHalfWidth + SidewalkWidth * 0.5f; // 5.75

            // 东西向道路两侧的人行道，包含路口四个转角铺装。
            CreatePrimitive(PrimitiveType.Cube, "Sidewalk_EW_N_NE", sidewalksRoot,
                new Vector3(armCenter, 0.08f, sidewalkCenter),
                new Vector3(armLength, 0.16f, SidewalkWidth), materials.Sidewalk);
            CreatePrimitive(PrimitiveType.Cube, "Sidewalk_EW_N_NW", sidewalksRoot,
                new Vector3(-armCenter, 0.08f, sidewalkCenter),
                new Vector3(armLength, 0.16f, SidewalkWidth), materials.Sidewalk);
            CreatePrimitive(PrimitiveType.Cube, "Sidewalk_EW_S_NE", sidewalksRoot,
                new Vector3(armCenter, 0.08f, -sidewalkCenter),
                new Vector3(armLength, 0.16f, SidewalkWidth), materials.Sidewalk);
            CreatePrimitive(PrimitiveType.Cube, "Sidewalk_EW_S_NW", sidewalksRoot,
                new Vector3(-armCenter, 0.08f, -sidewalkCenter),
                new Vector3(armLength, 0.16f, SidewalkWidth), materials.Sidewalk);

            // 南北向道路两侧的人行道，从转角铺装外侧开始，避免与上表面重叠。
            CreatePrimitive(PrimitiveType.Cube, "Sidewalk_NS_E_NE", sidewalksRoot,
                new Vector3(sidewalkCenter, 0.08f, verticalArmCenter),
                new Vector3(SidewalkWidth, 0.16f, verticalArmLength), materials.Sidewalk);
            CreatePrimitive(PrimitiveType.Cube, "Sidewalk_NS_E_SE", sidewalksRoot,
                new Vector3(sidewalkCenter, 0.08f, -verticalArmCenter),
                new Vector3(SidewalkWidth, 0.16f, verticalArmLength), materials.Sidewalk);
            CreatePrimitive(PrimitiveType.Cube, "Sidewalk_NS_W_NW", sidewalksRoot,
                new Vector3(-sidewalkCenter, 0.08f, verticalArmCenter),
                new Vector3(SidewalkWidth, 0.16f, verticalArmLength), materials.Sidewalk);
            CreatePrimitive(PrimitiveType.Cube, "Sidewalk_NS_W_SW", sidewalksRoot,
                new Vector3(-sidewalkCenter, 0.08f, -verticalArmCenter),
                new Vector3(SidewalkWidth, 0.16f, verticalArmLength), materials.Sidewalk);
        }

        private static void CreateRoadMarkings(Transform parent, MaterialSet materials)
        {
            Transform markingsRoot = new GameObject("RoadMarkings").transform;
            markingsRoot.SetParent(parent, false);

            // 中心虚线：跳过路口区域，避免标线铺满交叉口。
            for (float offset = -46f; offset <= 46f; offset += 6f)
            {
                if (Mathf.Abs(offset) < 8f)
                    continue;

                CreatePrimitive(PrimitiveType.Cube, "LaneDash_EW", markingsRoot,
                    new Vector3(offset, 0.106f, 0f),
                    new Vector3(3f, 0.012f, 0.18f), materials.Marking);

                CreatePrimitive(PrimitiveType.Cube, "LaneDash_NS", markingsRoot,
                    new Vector3(0f, 0.126f, offset),
                    new Vector3(0.18f, 0.012f, 3f), materials.Marking);
            }

            // 四条人行横道（斑马线），分别位于路口四侧。
            for (int i = 0; i < 5; i++)
            {
                float lateral = -3.6f + i * 1.8f;

                CreatePrimitive(PrimitiveType.Cube, "Crosswalk_N", markingsRoot,
                    new Vector3(lateral, 0.126f, 7.3f),
                    new Vector3(0.55f, 0.012f, 2.2f), materials.Marking);
                CreatePrimitive(PrimitiveType.Cube, "Crosswalk_S", markingsRoot,
                    new Vector3(lateral, 0.126f, -7.3f),
                    new Vector3(0.55f, 0.012f, 2.2f), materials.Marking);
                CreatePrimitive(PrimitiveType.Cube, "Crosswalk_E", markingsRoot,
                    new Vector3(7.3f, 0.106f, lateral),
                    new Vector3(2.2f, 0.012f, 0.55f), materials.Marking);
                CreatePrimitive(PrimitiveType.Cube, "Crosswalk_W", markingsRoot,
                    new Vector3(-7.3f, 0.106f, lateral),
                    new Vector3(2.2f, 0.012f, 0.55f), materials.Marking);
            }
        }

        private static void CreateBuildings(
            Transform parent,
            MaterialSet materials,
            List<Footprint> footprints)
        {
            Transform buildingsRoot = new GameObject("ResidentialBuildings").transform;
            buildingsRoot.SetParent(parent, false);

            for (int i = 0; i < BuildingSpecs.Length; i++)
            {
                BuildingSpec spec = BuildingSpecs[i];
                CreateBuilding(buildingsRoot, spec, i, materials);

                // 用带 1 米退台的基座作为碰撞/占位校验范围。
                footprints.Add(new Footprint(
                    spec.Name,
                    spec.X - (spec.Width + PodiumExtra) * 0.5f,
                    spec.Z - (spec.Depth + PodiumExtra) * 0.5f,
                    spec.Width + PodiumExtra,
                    spec.Depth + PodiumExtra));
            }
        }

        private static void CreateBuilding(
            Transform parent,
            BuildingSpec spec,
            int index,
            MaterialSet materials)
        {
            Transform buildingRoot = new GameObject(spec.Name).transform;
            buildingRoot.SetParent(parent, false);
            buildingRoot.localPosition = new Vector3(spec.X, 0f, spec.Z);

            Material towerMaterial =
                materials.BuildingMaterials[spec.MaterialIndex % materials.BuildingMaterials.Length];

            // 深色基座让塔楼落地更稳，也便于后续做入口与裙房。
            CreatePrimitive(PrimitiveType.Cube, "Podium", buildingRoot,
                new Vector3(0f, PodiumHeight * 0.5f, 0f),
                new Vector3(spec.Width + PodiumExtra, PodiumHeight, spec.Depth + PodiumExtra),
                materials.BuildingPodium);

            CreatePrimitive(PrimitiveType.Cube, "Tower", buildingRoot,
                new Vector3(0f, PodiumHeight + spec.Height * 0.5f, 0f),
                new Vector3(spec.Width, spec.Height, spec.Depth),
                towerMaterial);

            float roofTop = PodiumHeight + spec.Height;
            CreatePrimitive(PrimitiveType.Cube, "RoofCap", buildingRoot,
                new Vector3(0f, roofTop + 0.25f, 0f),
                new Vector3(spec.Width + 0.7f, 0.5f, spec.Depth + 0.7f),
                materials.BuildingTrim);

            CreatePrimitive(PrimitiveType.Cube, "RoofUnit", buildingRoot,
                new Vector3(0f, roofTop + 1.1f, 0f),
                new Vector3(spec.Width * 0.26f, 1.2f, spec.Depth * 0.22f),
                materials.BuildingPodium);

            // 首层界面：落地玻璃 + 入口雨棚 + 门洞，避免近看是一整面白墙。
            CreatePrimitive(PrimitiveType.Cube, "GroundGlass", buildingRoot,
                new Vector3(0f, PodiumHeight + 1.6f, -spec.Depth * 0.5f - 0.07f),
                new Vector3(spec.Width * 0.82f, 2.6f, 0.12f),
                materials.Glass);
            CreatePrimitive(PrimitiveType.Cube, "EntranceCanopy", buildingRoot,
                new Vector3(0f, PodiumHeight + 3.4f, -spec.Depth * 0.5f - 1.2f),
                new Vector3(5.1f, 0.24f, 2.6f),
                materials.BuildingTrim);
            CreatePrimitive(PrimitiveType.Cube, "EntranceDoor", buildingRoot,
                new Vector3(0f, PodiumHeight + 1.2f, -spec.Depth * 0.5f - 0.15f),
                new Vector3(2.6f, 2.4f, 0.1f),
                materials.BuildingTrim);

            // 每 3.2 m 一道楼层线脚，近看有尺度感。
            for (float y = PodiumHeight + 3.2f; y < roofTop - 1f; y += 3.2f)
            {
                CreatePrimitive(PrimitiveType.Cube, "FloorBand", buildingRoot,
                    new Vector3(0f, y, -spec.Depth * 0.5f - 0.06f),
                    new Vector3(spec.Width, 0.14f, 0.1f),
                    materials.BuildingTrim);
            }

            // 窗格：按 3.2 m 层高布置三列窗洞，正立面与侧立面都做。
            int floors = Mathf.Max(1, Mathf.FloorToInt((spec.Height - 1.2f) / 3.2f));
            float windowZ = -spec.Depth * 0.5f - 0.08f;

            for (int f = 0; f < floors; f++)
            {
                float y = PodiumHeight + 1.7f + f * 3.2f;

                for (int c = 0; c < 3; c++)
                {
                    float wx = -spec.Width * 0.28f + c * spec.Width * 0.28f;
                    CreatePrimitive(PrimitiveType.Cube, "Window", buildingRoot,
                        new Vector3(wx, y, windowZ),
                        new Vector3(1.7f, 1.5f, 0.1f),
                        materials.Glass);
                    CreatePrimitive(PrimitiveType.Cube, "WindowSill", buildingRoot,
                        new Vector3(wx, y - 0.82f, windowZ - 0.04f),
                        new Vector3(1.9f, 0.12f, 0.18f),
                        materials.BuildingTrim);
                }

                // 隔层做阳台，增加立面的凹凸与阴影。
                if (f % 2 == 1)
                {
                    CreatePrimitive(PrimitiveType.Cube, "BalconySlab", buildingRoot,
                        new Vector3(0f, y - 0.85f, -spec.Depth * 0.5f - 0.55f),
                        new Vector3(3.6f, 0.16f, 1.1f),
                        materials.BuildingTrim);
                    CreatePrimitive(PrimitiveType.Cube, "BalconyRail", buildingRoot,
                        new Vector3(0f, y - 0.25f, -spec.Depth * 0.5f - 1.05f),
                        new Vector3(3.6f, 1.0f, 0.08f),
                        materials.Glass);
                }
            }

            // 每隔三栋加一根屋顶天线，打破天际线的重复感。
            if (index % 3 == 0)
            {
                CreatePrimitive(PrimitiveType.Cube, "RoofAntenna", buildingRoot,
                    new Vector3(0f, roofTop + 3f, 0f),
                    new Vector3(0.14f, 5.5f, 0.14f),
                    materials.BuildingTrim);
            }

            // 面向道路的玻璃竖条，让纯体块也能读出立面方向。
            if (index % 2 == 0)
            {
                CreatePrimitive(PrimitiveType.Cube, "FacadeAccent", buildingRoot,
                    new Vector3(-spec.Width * 0.25f, PodiumHeight + spec.Height * 0.5f,
                        -spec.Depth * 0.5f - 0.08f),
                    new Vector3(1.9f, spec.Height * 0.86f, 0.16f),
                    materials.Glass);
            }
            else
            {
                CreatePrimitive(PrimitiveType.Cube, "FacadeAccent", buildingRoot,
                    new Vector3(spec.Width * 0.5f + 0.08f, PodiumHeight + spec.Height * 0.5f,
                        spec.Depth * 0.22f),
                    new Vector3(0.16f, spec.Height * 0.86f, 1.9f),
                    materials.Glass);
            }

            // 住宅入口朝向南北向主路，形成统一的街道界面。
            float frontSign = spec.Z > 0f ? -1f : 1f;
            float frontZ = frontSign * (spec.Depth * 0.5f + PodiumExtra * 0.5f);

            CreatePrimitive(PrimitiveType.Cube, "Entrance", buildingRoot,
                new Vector3(-spec.Width * 0.18f, 1.25f, frontZ + frontSign * 0.08f),
                new Vector3(2.4f, 2.5f, 0.16f),
                materials.Glass);

            CreatePrimitive(PrimitiveType.Cube, "EntranceCanopy", buildingRoot,
                new Vector3(-spec.Width * 0.18f, 2.72f, frontZ + frontSign * 0.55f),
                new Vector3(3.8f, 0.18f, 1.2f),
                materials.BuildingTrim);
        }

        private static void CreateCommercialBuildings(
            Transform parent,
            MaterialSet materials,
            List<Footprint> footprints)
        {
            Transform commercialRoot = new GameObject("CommercialBuildings").transform;
            commercialRoot.SetParent(parent, false);

            for (int i = 0; i < CommercialSpecs.Length; i++)
            {
                CommercialSpec spec = CommercialSpecs[i];
                CreateCommercialBuilding(commercialRoot, spec, materials);

                const float plinthExtra = 0.8f;
                footprints.Add(new Footprint(
                    spec.Name,
                    spec.X - (spec.Width + plinthExtra) * 0.5f,
                    spec.Z - (spec.Depth + plinthExtra) * 0.5f,
                    spec.Width + plinthExtra,
                    spec.Depth + plinthExtra));
            }
        }

        private static void CreateCommercialBuilding(
            Transform parent,
            CommercialSpec spec,
            MaterialSet materials)
        {
            Transform buildingRoot = new GameObject(spec.Name).transform;
            buildingRoot.SetParent(parent, false);
            buildingRoot.localPosition = new Vector3(spec.X, 0f, spec.Z);

            Material wallMaterial;
            Material signMaterial;
            if (spec.Style == 1)
            {
                wallMaterial = materials.BuildingMaterials[0];
                signMaterial = materials.HospitalSign;
            }
            else if (spec.Style == 2)
            {
                wallMaterial = materials.CommercialWallAlt;
                signMaterial = materials.MarketSign;
            }
            else
            {
                wallMaterial = materials.CommercialWall;
                signMaterial = materials.MarketSign;
            }

            const float plinthHeight = 0.3f;
            CreatePrimitive(PrimitiveType.Cube, "Plinth", buildingRoot,
                new Vector3(0f, plinthHeight * 0.5f, 0f),
                new Vector3(spec.Width + 0.8f, plinthHeight, spec.Depth + 0.8f),
                materials.BuildingPodium);

            CreatePrimitive(PrimitiveType.Cube, "Body", buildingRoot,
                new Vector3(0f, plinthHeight + spec.Height * 0.5f, 0f),
                new Vector3(spec.Width, spec.Height, spec.Depth),
                wallMaterial);

            float top = plinthHeight + spec.Height;
            CreatePrimitive(PrimitiveType.Cube, "RoofSlab", buildingRoot,
                new Vector3(0f, top + 0.18f, 0f),
                new Vector3(spec.Width + 0.9f, 0.36f, spec.Depth + 0.9f),
                materials.BuildingTrim);

            CreatePrimitive(PrimitiveType.Cube, "RoofUnit", buildingRoot,
                new Vector3(0f, top + 0.36f + 0.45f, 0f),
                new Vector3(spec.Width * 0.24f, 0.9f, spec.Depth * 0.34f),
                materials.BuildingPodium);

            float faceZ = spec.Depth * 0.5f + 0.08f;
            float glassY = plinthHeight + 1.25f;
            float canopyY = plinthHeight + 2.95f;

            // 商业体两侧都做长条玻璃橱窗，朝向社区一侧和临街一侧都能读出商业界面。
            CreatePrimitive(PrimitiveType.Cube, "Storefront_S", buildingRoot,
                new Vector3(0f, glassY, -faceZ),
                new Vector3(spec.Width * 0.82f, 2.4f, 0.16f),
                materials.Glass);
            CreatePrimitive(PrimitiveType.Cube, "Storefront_N", buildingRoot,
                new Vector3(0f, glassY, faceZ),
                new Vector3(spec.Width * 0.82f, 2.4f, 0.16f),
                materials.Glass);

            CreatePrimitive(PrimitiveType.Cube, "Canopy_S", buildingRoot,
                new Vector3(0f, canopyY, -faceZ - 0.6f),
                new Vector3(spec.Width * 0.74f, 0.18f, 1.2f),
                materials.BuildingTrim);
            CreatePrimitive(PrimitiveType.Cube, "Canopy_N", buildingRoot,
                new Vector3(0f, canopyY, faceZ + 0.6f),
                new Vector3(spec.Width * 0.74f, 0.18f, 1.2f),
                materials.BuildingTrim);

            if (spec.Style == 1)
            {
                // 社区医院：南侧立面放醒目的红色十字，北侧放发光标识。
                float crossY = top - 2.2f;
                CreatePrimitive(PrimitiveType.Cube, "HospitalCross_V", buildingRoot,
                    new Vector3(0f, crossY, -faceZ - 0.05f),
                    new Vector3(0.7f, 2.8f, 0.2f),
                    signMaterial);
                CreatePrimitive(PrimitiveType.Cube, "HospitalCross_H", buildingRoot,
                    new Vector3(0f, crossY, -faceZ - 0.05f),
                    new Vector3(2.8f, 0.7f, 0.2f),
                    signMaterial);
                CreatePrimitive(PrimitiveType.Cube, "Sign_N", buildingRoot,
                    new Vector3(0f, top - 1.2f, faceZ + 0.05f),
                    new Vector3(spec.Width * 0.58f, 0.9f, 0.18f),
                    signMaterial);
            }
            else
            {
                float signY = top - 1.35f;
                CreatePrimitive(PrimitiveType.Cube, "Sign_S", buildingRoot,
                    new Vector3(0f, signY, -faceZ - 0.02f),
                    new Vector3(spec.Width * 0.58f, 0.95f, 0.18f),
                    signMaterial);
                CreatePrimitive(PrimitiveType.Cube, "Sign_N", buildingRoot,
                    new Vector3(0f, signY, faceZ + 0.02f),
                    new Vector3(spec.Width * 0.58f, 0.95f, 0.18f),
                    signMaterial);
            }
        }

        private static GameObject CreateDeliveryStation(
            Transform parent,
            MaterialSet materials,
            List<Footprint> footprints)
        {
            Transform stationRoot = new GameObject("DeliveryStation").transform;
            stationRoot.SetParent(parent, false);
            stationRoot.localPosition = new Vector3(16f, 0f, -16f);

            // 站前广场：从 x=8 开始，正好避开通往交叉口的人行道。
            CreatePrimitive(PrimitiveType.Cube, "Forecourt", stationRoot,
                new Vector3(0f, 0.07f, 0f),
                new Vector3(16f, 0.14f, 14f),
                materials.Plaza);

            // 两处接驳坡道，把站前广场分别与西侧、北侧人行道连通。
            CreatePrimitive(PrimitiveType.Cube, "Access_West", stationRoot,
                new Vector3(-8.5f, 0.08f, 0f),
                new Vector3(1f, 0.16f, 4f),
                materials.Sidewalk);
            CreatePrimitive(PrimitiveType.Cube, "Access_North", stationRoot,
                new Vector3(0f, 0.08f, 8f),
                new Vector3(4f, 0.16f, 2f),
                materials.Sidewalk);

            CreatePrimitive(PrimitiveType.Cube, "StationBody", stationRoot,
                new Vector3(0f, 0.14f + 2.2f, 0f),
                new Vector3(9f, 4.4f, 7f),
                materials.StationBlue);

            CreatePrimitive(PrimitiveType.Cube, "StationSkirt", stationRoot,
                new Vector3(0f, 0.14f + 0.2f, 0f),
                new Vector3(9.5f, 0.4f, 7.5f),
                materials.StationDark);

            CreatePrimitive(PrimitiveType.Cube, "Canopy", stationRoot,
                new Vector3(0f, 5.02f, 0f),
                new Vector3(11.4f, 0.35f, 9.4f),
                materials.StationDark);

            // 顶棚四周的发光包边：鸟瞰时形成清晰的青色轮廓，强化驿站识别度。
            CreatePrimitive(PrimitiveType.Cube, "CanopyGlow_W", stationRoot,
                new Vector3(-5.79f, 5.27f, 0f),
                new Vector3(0.18f, 0.16f, 9.58f),
                materials.StationSign);
            CreatePrimitive(PrimitiveType.Cube, "CanopyGlow_E", stationRoot,
                new Vector3(5.79f, 5.27f, 0f),
                new Vector3(0.18f, 0.16f, 9.58f),
                materials.StationSign);
            CreatePrimitive(PrimitiveType.Cube, "CanopyGlow_N", stationRoot,
                new Vector3(0f, 5.275f, 4.79f),
                new Vector3(11.58f, 0.16f, 0.18f),
                materials.StationSign);
            CreatePrimitive(PrimitiveType.Cube, "CanopyGlow_S", stationRoot,
                new Vector3(0f, 5.275f, -4.79f),
                new Vector3(11.58f, 0.16f, 0.18f),
                materials.StationSign);

            float[] columnXs = { -5.1f, 5.1f };
            float[] columnZs = { -4.1f, 4.1f };
            foreach (float x in columnXs)
            {
                foreach (float z in columnZs)
                {
                    CreatePrimitive(PrimitiveType.Cube, "CanopyColumn", stationRoot,
                        new Vector3(x, 2.5f, z),
                        new Vector3(0.32f, 5f, 0.32f),
                        materials.StationDark);
                }
            }

            // 驿站入口与发光门头位于西侧，正对社区道路和机器人停靠区。
            CreatePrimitive(PrimitiveType.Cube, "EntranceDoor", stationRoot,
                new Vector3(-4.58f, 1.84f, 0f),
                new Vector3(0.2f, 2.8f, 3f),
                materials.Glass);

            // 门口三级台阶：从站前广场（0.14m）逐级抬升到入口门槛（0.44m）。
            CreatePrimitive(PrimitiveType.Cube, "EntranceStep_1", stationRoot,
                new Vector3(-6.5f, 0.19f, 0f),
                new Vector3(0.8f, 0.10f, 3f),
                materials.Sidewalk);
            CreatePrimitive(PrimitiveType.Cube, "EntranceStep_2", stationRoot,
                new Vector3(-5.7f, 0.24f, 0f),
                new Vector3(0.8f, 0.20f, 3f),
                materials.Sidewalk);
            CreatePrimitive(PrimitiveType.Cube, "EntranceStep_3", stationRoot,
                new Vector3(-4.9f, 0.29f, 0f),
                new Vector3(0.8f, 0.30f, 3f),
                materials.Sidewalk);

            CreatePrimitive(PrimitiveType.Cube, "StationSign", stationRoot,
                new Vector3(-4.66f, 4.02f, 0f),
                new Vector3(0.26f, 1.05f, 6.2f),
                materials.StationSign);

            // 屋顶信标灯，在鸟瞰视角下作为配送站的视觉锚点。
            CreatePrimitive(PrimitiveType.Cube, "BeaconPole", stationRoot,
                new Vector3(3.6f, 6.2f, 2.6f),
                new Vector3(0.18f, 2.2f, 0.18f),
                materials.StationDark);
            CreatePrimitive(PrimitiveType.Cube, "Beacon", stationRoot,
                new Vector3(3.6f, 7.55f, 2.6f),
                new Vector3(0.9f, 0.9f, 0.9f),
                materials.StationSign);

            // 广场角落的立式导视牌，远处也能识别驿站位置。
            CreatePrimitive(PrimitiveType.Cube, "PylonBase", stationRoot,
                new Vector3(-6.8f, 0.25f, -5.6f),
                new Vector3(1.1f, 0.5f, 1.1f),
                materials.StationDark);
            CreatePrimitive(PrimitiveType.Cube, "PylonPole", stationRoot,
                new Vector3(-6.8f, 4.3f, -5.6f),
                new Vector3(0.3f, 7.6f, 0.3f),
                materials.StationDark);
            CreatePrimitive(PrimitiveType.Cube, "PylonSign", stationRoot,
                new Vector3(-6.8f, 8.9f, -5.6f),
                new Vector3(0.45f, 2.5f, 3.6f),
                materials.StationSign);

            // 台阶北侧布置机器人停靠圆盘与充电桩，避免遮挡入口。
            CreatePrimitive(PrimitiveType.Cylinder, "DeliveryPad", stationRoot,
                new Vector3(-6.2f, 0.17f, 3f),
                new Vector3(2.4f, 0.04f, 2.4f),
                materials.StationSign);

            CreatePrimitive(PrimitiveType.Cube, "ChargePost_L", stationRoot,
                new Vector3(-6.6f, 0.6f, 6f),
                new Vector3(0.45f, 1.2f, 0.45f),
                materials.StationDark);
            CreatePrimitive(PrimitiveType.Cube, "ChargePost_R", stationRoot,
                new Vector3(-4.4f, 0.6f, 6f),
                new Vector3(0.45f, 1.2f, 0.45f),
                materials.StationDark);
            CreatePrimitive(PrimitiveType.Cube, "ChargePostCap_L", stationRoot,
                new Vector3(-6.6f, 1.24f, 6f),
                new Vector3(0.5f, 0.12f, 0.5f),
                materials.StationSign);
            CreatePrimitive(PrimitiveType.Cube, "ChargePostCap_R", stationRoot,
                new Vector3(-4.4f, 1.24f, 6f),
                new Vector3(0.5f, 0.12f, 0.5f),
                materials.StationSign);

            // 简单的包裹堆，帮助从场景中一眼识别配送功能。
            CreatePrimitive(PrimitiveType.Cube, "ParcelStack_A", stationRoot,
                new Vector3(5.6f, 0.54f, 3.9f),
                new Vector3(1.1f, 0.8f, 1.1f),
                materials.Parcel);
            CreatePrimitive(PrimitiveType.Cube, "ParcelStack_B", stationRoot,
                new Vector3(5.6f, 1.34f, 3.9f),
                new Vector3(0.8f, 0.8f, 0.8f),
                materials.Parcel);
            CreatePrimitive(PrimitiveType.Cube, "ParcelStack_C", stationRoot,
                new Vector3(4.4f, 0.44f, 4.1f),
                new Vector3(0.8f, 0.6f, 0.9f),
                materials.Parcel);

            GameObject anchor = new GameObject("DeliveryStationAnchor");
            anchor.transform.SetParent(stationRoot, false);
            anchor.transform.localPosition = new Vector3(-6.2f, 0.2f, 3f);

            footprints.Add(new Footprint(
                "DeliveryStation",
                stationRoot.position.x - 8f,
                stationRoot.position.z - 7f,
                16f,
                14f));

            return stationRoot.gameObject;
        }

        private static void CreateStreetFurniture(Transform parent, MaterialSet materials)
        {
            Transform furnitureRoot = new GameObject("StreetFurniture").transform;
            furnitureRoot.SetParent(parent, false);

            Transform lightsRoot = new GameObject("StreetLights").transform;
            lightsRoot.SetParent(furnitureRoot, false);

            Transform treesRoot = new GameObject("StreetTrees").transform;
            treesRoot.SetParent(furnitureRoot, false);

            // 沿四条街边按 15 米间距布置路灯与行道树，路口 7 米范围内留空。
            float[] along = { -40f, -25f, -10f, 10f, 25f, 40f };
            for (int i = 0; i < along.Length; i++)
            {
                float x = along[i];
                float z = along[i];

                CreateStreetLight(lightsRoot, new Vector3(x, 0.16f, 6.3f), materials);
                TryCreateStreetTree(treesRoot, new Vector3(x + 2.2f, 0.16f, 6.3f), i, materials);
                CreateStreetLight(lightsRoot, new Vector3(x, 0.16f, -6.3f), materials);
                TryCreateStreetTree(treesRoot, new Vector3(x + 2.2f, 0.16f, -6.3f), i + 1, materials);

                CreateStreetLight(lightsRoot, new Vector3(6.3f, 0.16f, z), materials);
                TryCreateStreetTree(treesRoot, new Vector3(6.3f, 0.16f, z + 2.2f), i + 2, materials);
                CreateStreetLight(lightsRoot, new Vector3(-6.3f, 0.16f, z), materials);
                TryCreateStreetTree(treesRoot, new Vector3(-6.3f, 0.16f, z + 2.2f), i + 3, materials);
            }
        }

        private static void CreateStreetLight(
            Transform parent,
            Vector3 position,
            MaterialSet materials)
        {
            // 统一灯型：灯臂始终朝向相邻车行道。
            float yaw = Mathf.Abs(position.z) >= Mathf.Abs(position.x)
                ? (position.z >= 0f ? 90f : -90f)
                : (position.x >= 0f ? 180f : 0f);

            CommunityInfrastructureKit.StreetLight(parent, position.x, position.z, position.y, yaw);
        }

        private static void TryCreateStreetTree(
            Transform parent,
            Vector3 position,
            int index,
            MaterialSet materials)
        {
            // 驿站入口和停靠区前方不种树，避免遮挡门头、台阶和机器人泊位。
            if (position.x > 4f && position.x < 26f &&
                position.z > -26f && position.z < -4f)
                return;

            CreateStreetTree(parent, position, index, materials);
        }

        private static void CreateStreetTree(
            Transform parent,
            Vector3 position,
            int index,
            MaterialSet materials)
        {
            // 树只能种在绿化带里。
            if (!CommunityRoadNetwork.CanPlantTree(position))
                return;

            Transform treeRoot = new GameObject("StreetTree").transform;
            treeRoot.SetParent(parent, false);
            treeRoot.localPosition = position;

            float variation = 0.9f + (index % 3) * 0.08f;

            // 树干收细，树冠改为三层叠球，近看不再是一根棍顶一个球。
            CreatePrimitive(PrimitiveType.Cylinder, "Trunk", treeRoot,
                new Vector3(0f, 1.3f * variation, 0f),
                new Vector3(0.34f * variation, 1.3f * variation, 0.34f * variation),
                materials.TreeTrunk);

            CreatePrimitive(PrimitiveType.Sphere, "Canopy_Low", treeRoot,
                new Vector3(0f, 3.2f * variation, 0f),
                new Vector3(2.8f, 2.0f, 2.8f) * variation,
                materials.TreeLeaf);
            CreatePrimitive(PrimitiveType.Sphere, "Canopy_Mid", treeRoot,
                new Vector3(0.15f, 4.2f * variation, 0f),
                new Vector3(2.1f, 1.7f, 2.1f) * variation,
                materials.TreeLeaf);
            CreatePrimitive(PrimitiveType.Sphere, "Canopy_Top", treeRoot,
                new Vector3(-0.1f, 5.0f * variation, 0f),
                new Vector3(1.4f, 1.3f, 1.4f) * variation,
                materials.TreeLeaf);

            // 三根斜向枝干，撑起树冠。
            for (int b = 0; b < 3; b++)
            {
                float angle = b * 120f;
                Transform branch = new GameObject("Branch").transform;
                branch.SetParent(treeRoot, false);
                branch.localPosition = new Vector3(0f, 2.4f * variation, 0f);
                branch.localRotation = Quaternion.Euler(0f, angle, 28f);

                CreatePrimitive(PrimitiveType.Cylinder, "BranchMesh", branch,
                    new Vector3(0f, 0.9f * variation, 0f),
                    new Vector3(0.18f, 0.9f, 0.18f),
                    materials.TreeTrunk);
            }
        }

        /// <summary>
        /// 以路网为基准做建筑退界校正：凡是侵入"车行道 + 绿化带 + 人行道 + 退界"的建筑，
        /// 沿横向整体推出到廊道之外。这样建筑的位置由道路决定，而不是反过来。
        /// </summary>
        private static int RegularizeSetbacks(Transform root)
        {
            CommunityRoadNetwork.StreetInfo[] streets = CommunityRoadNetwork.GetStreets();
            var candidates = new List<Transform>();
            var seen = new HashSet<Transform>();

            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                string name = renderer.gameObject.name;
                bool isBuilding =
                    name.Contains("Mass") || name.StartsWith("Bar_") || name.Contains("Podium_") ||
                    name.StartsWith("Block") || name.StartsWith("Dept") || name.Contains("Hall") ||
                    name.Contains("Warehouse");
                if (!isBuilding || renderer.bounds.size.y < 3f)
                    continue;

                Transform candidate = renderer.transform.parent;
                if (candidate == null || candidate == root)
                    continue;

                if (seen.Add(candidate))
                    candidates.Add(candidate);
            }

            int moved = 0;

            foreach (Transform block in candidates)
            {
                for (int pass = 0; pass < 6; pass++)
                {
                    Bounds bounds = AggregateBounds(block);
                    bool shifted = false;

                    foreach (CommunityRoadNetwork.StreetInfo street in streets)
                    {
                        float limit = CommunityRoadNetwork.CorridorLimit(street.Width, street.Grade);
                        float alongMin = street.AlongZ ? bounds.min.z : bounds.min.x;
                        float alongMax = street.AlongZ ? bounds.max.z : bounds.max.x;
                        if (alongMax < street.From || alongMin > street.To)
                            continue;

                        float acrossMin = street.AlongZ ? bounds.min.x : bounds.min.z;
                        float acrossMax = street.AlongZ ? bounds.max.x : bounds.max.z;
                        float acrossCenter = (acrossMin + acrossMax) * 0.5f;

                        if (acrossMax <= street.Center - limit || acrossMin >= street.Center + limit)
                            continue;

                        // 整块都在廊道内说明是跨路的特殊构件，跳过。
                        if (acrossMin > street.Center - limit && acrossMax < street.Center + limit)
                            continue;

                        int side = acrossCenter >= street.Center ? 1 : -1;
                        float intrusion = side > 0
                            ? (street.Center + limit) - acrossMin
                            : acrossMax - (street.Center - limit);

                        if (intrusion <= 0.01f)
                            continue;

                        Vector3 shift = street.AlongZ
                            ? new Vector3(side * (intrusion + 0.6f), 0f, 0f)
                            : new Vector3(0f, 0f, side * (intrusion + 0.6f));

                        // 位移后如果又侵入另一条街，说明这个街坊本身塞不进两条街之间，跳过交给人工。
                        if (WouldViolateAnotherStreet(bounds, shift, streets))
                            continue;

                        block.position += shift;
                        shifted = true;
                        moved++;
                        break;
                    }

                    if (!shifted)
                        break;
                }
            }

            return moved;
        }

        /// <summary>
        /// 按路网网格重新拟合街坊：把每个建筑组团收进两侧廊道之间的可建带。
        /// 太大就沿该轴压缩，位置偏了就对中。这样街坊尺寸由道路反算，而不是写死。
        /// </summary>
        private static int FitBlocksToGrid(UnityEngine.SceneManagement.Scene scene)
        {
            CommunityRoadNetwork.StreetInfo[] streets = CommunityRoadNetwork.GetStreets();
            var candidates = new List<Transform>();
            var seen = new HashSet<Transform>();

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    string name = renderer.gameObject.name;
                    bool isBuilding =
                        name.Contains("Mass") || name.StartsWith("Bar_") || name.Contains("Podium_") ||
                        name.StartsWith("Block") || name.StartsWith("Dept") || name.Contains("Hall") ||
                        name.Contains("Tower");
                    if (!isBuilding || renderer.bounds.size.y < 3f)
                        continue;

                    Transform candidate = renderer.transform.parent;
                    if (candidate == null || candidate.parent == null)
                        continue;

                    if (seen.Add(candidate))
                        candidates.Add(candidate);
                }
            }

            int adjusted = 0;

            foreach (Transform block in candidates)
            {
                for (int pass = 0; pass < 4; pass++)
                {
                    Bounds bounds = AggregateBounds(block);
                    bool changed = false;

                    // 分别处理 X、Z 两个方向。
                    for (int axis = 0; axis < 2; axis++)
                    {
                        bool alongZ = axis == 0; // 处理 X 方向时，边界来自南北向街道
                        float low = float.NegativeInfinity;
                        float high = float.PositiveInfinity;

                        foreach (CommunityRoadNetwork.StreetInfo street in streets)
                        {
                            if (street.AlongZ != alongZ)
                                continue;

                            float alongMin = alongZ ? bounds.min.z : bounds.min.x;
                            float alongMax = alongZ ? bounds.max.z : bounds.max.x;
                            if (alongMax < street.From || alongMin > street.To)
                                continue;

                            float limit = CommunityRoadNetwork.CorridorLimit(street.Width, street.Grade);
                            float center = bounds.center.x * (alongZ ? 1f : 0f) + bounds.center.z * (alongZ ? 0f : 1f);

                            if (street.Center <= bounds.center.x && alongZ)
                                low = Mathf.Max(low, street.Center + limit);
                            else if (street.Center > bounds.center.x && alongZ)
                                high = Mathf.Min(high, street.Center - limit);
                            else if (street.Center <= bounds.center.z && !alongZ)
                                low = Mathf.Max(low, street.Center + limit);
                            else
                                high = Mathf.Min(high, street.Center - limit);
                        }

                        if (float.IsNegativeInfinity(low) || float.IsPositiveInfinity(high))
                            continue;

                        float available = high - low;
                        if (available < 8f)
                            continue;

                        float size = alongZ ? bounds.size.x : bounds.size.z;
                        float minNow = alongZ ? bounds.min.x : bounds.min.z;
                        float maxNow = alongZ ? bounds.max.x : bounds.max.z;
                        float centerNow = (minNow + maxNow) * 0.5f;

                        // 已经完整落在可建带内 → 不动，绝不“对中”。
                        bool tooWide = size > available - 0.4f;
                        bool outLow = minNow < low - 0.05f;
                        bool outHigh = maxNow > high + 0.05f;
                        if (!tooWide && !outLow && !outHigh)
                            continue;

                        float scale = tooWide ? Mathf.Max(0.3f, (available - 0.6f) / Mathf.Max(size, 0.1f)) : 1f;

                        // 压缩后重新计算需要的位移（只推到刚好贴边，不多推）。
                        float newHalf = size * scale * 0.5f;
                        float targetCenter = tooWide
                            ? Mathf.Clamp(centerNow, low + newHalf, high - newHalf)
                            : Mathf.Clamp(centerNow, low + newHalf, high - newHalf);

                        Vector3 pos = block.position;
                        if (alongZ)
                        {
                            block.localScale = new Vector3(block.localScale.x * scale, block.localScale.y, block.localScale.z);
                            pos.x += targetCenter - centerNow;
                        }
                        else
                        {
                            block.localScale = new Vector3(block.localScale.x, block.localScale.y, block.localScale.z * scale);
                            pos.z += targetCenter - centerNow;
                        }

                        block.position = pos;
                        adjusted++;
                        changed = true;
                        break;
                    }

                    if (!changed)
                        break;
                }
            }

            return adjusted;
        }

        /// <summary>删除落在建筑占地范围内的树（树只能长在绿化带或街坊庭院外）。</summary>
        private static int RemoveTreesInsideBuildings(UnityEngine.SceneManagement.Scene scene)
        {
            var footprints = new List<Bounds>();

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    string name = renderer.gameObject.name;
                    bool isBuilding =
                        name.Contains("Mass") || name.StartsWith("Bar_") || name.Contains("Podium_") ||
                        name.StartsWith("Block") || name.StartsWith("Dept") || name.Contains("Hall") ||
                        name.Contains("Tower");

                    if (isBuilding && renderer.bounds.size.y > 3f)
                        footprints.Add(renderer.bounds);
                }
            }

            var doomed = new List<GameObject>();

            foreach (Transform transform in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!transform.name.Contains("Tree") && !transform.name.Contains("Canopy") &&
                    !transform.name.Contains("Trunk"))
                    continue;

                Vector3 p = transform.position;
                foreach (Bounds b in footprints)
                {
                    if (p.x > b.min.x - 0.4f && p.x < b.max.x + 0.4f &&
                        p.z > b.min.z - 0.4f && p.z < b.max.z + 0.4f)
                    {
                        Transform top = transform;
                        while (top.parent != null && !top.parent.name.StartsWith("District") &&
                               !top.parent.name.StartsWith("StreetTrees") && top.parent.parent != null)
                            top = top.parent;
                        doomed.Add(top.gameObject);
                        break;
                    }
                }
            }

            foreach (GameObject go in doomed)
            {
                if (go != null)
                    UnityEngine.Object.DestroyImmediate(go);
            }

            return doomed.Count;
        }

        private static int ReportStreetIntrusions(UnityEngine.SceneManagement.Scene scene)
        {
            CommunityRoadNetwork.StreetInfo[] streets = CommunityRoadNetwork.GetStreets();
            int count = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    string name = renderer.gameObject.name;
                    bool isBuilding =
                        name.Contains("Mass") || name.StartsWith("Bar_") || name.Contains("Podium_") ||
                        name.StartsWith("Block") || name.StartsWith("Dept") || name.Contains("Hall") ||
                        name.Contains("Tower");
                    if (!isBuilding || renderer.bounds.size.y < 3f)
                        continue;

                    Bounds bounds = renderer.bounds;
                    foreach (CommunityRoadNetwork.StreetInfo street in streets)
                    {
                        float limit = CommunityRoadNetwork.CorridorLimit(street.Width, street.Grade);
                        float alongMin = street.AlongZ ? bounds.min.z : bounds.min.x;
                        float alongMax = street.AlongZ ? bounds.max.z : bounds.max.x;
                        if (alongMax < street.From || alongMin > street.To)
                            continue;

                        float acrossMin = street.AlongZ ? bounds.min.x : bounds.min.z;
                        float acrossMax = street.AlongZ ? bounds.max.x : bounds.max.z;
                        if (acrossMax <= street.Center - limit || acrossMin >= street.Center + limit)
                            continue;
                        if (acrossMin > street.Center - limit && acrossMax < street.Center + limit)
                            continue;

                        count++;
                        break;
                    }
                }
            }

            return count;
        }

        private static bool WouldViolateAnotherStreet(            Bounds bounds,
            Vector3 shift,
            CommunityRoadNetwork.StreetInfo[] streets)
        {
            foreach (CommunityRoadNetwork.StreetInfo street in streets)
            {
                float limit = CommunityRoadNetwork.CorridorLimit(street.Width, street.Grade);
                float alongMin = (street.AlongZ ? bounds.min.z : bounds.min.x) + (street.AlongZ ? shift.z : shift.x);
                float alongMax = (street.AlongZ ? bounds.max.z : bounds.max.x) + (street.AlongZ ? shift.z : shift.x);
                if (alongMax < street.From || alongMin > street.To)
                    continue;

                float acrossMin = (street.AlongZ ? bounds.min.x : bounds.min.z) + (street.AlongZ ? shift.x : shift.z);
                float acrossMax = (street.AlongZ ? bounds.max.x : bounds.max.z) + (street.AlongZ ? shift.x : shift.z);

                if (acrossMax <= street.Center - limit || acrossMin >= street.Center + limit)
                    continue;

                // 整块落在廊道内的情况已在主循环里排除，这里只要相交就算冲突。
                return true;
            }

            return false;
        }

        private static Bounds AggregateBounds(Transform target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(target.position, Vector3.zero);

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static void ValidateLayout(List<Footprint> footprints)
        {
            Rect verticalCorridor = Rect.MinMaxRect(
                -ClearCorridorHalfWidth, -GroundSize * 0.5f,
                ClearCorridorHalfWidth, GroundSize * 0.5f);
            Rect horizontalCorridor = Rect.MinMaxRect(
                -GroundSize * 0.5f, -ClearCorridorHalfWidth,
                GroundSize * 0.5f, ClearCorridorHalfWidth);

            const float edgeMargin = 1f;
            for (int i = 0; i < footprints.Count; i++)
            {
                Footprint current = footprints[i];
                Rect area = current.Area;

                if (area.xMin < -GroundSize * 0.5f + edgeMargin ||
                    area.xMax > GroundSize * 0.5f - edgeMargin ||
                    area.yMin < -GroundSize * 0.5f + edgeMargin ||
                    area.yMax > GroundSize * 0.5f - edgeMargin)
                {
                    throw new InvalidOperationException(
                        current.Name + " 超出 100x100 地面范围（至少保留 1 米边距）。");
                }

                if (Overlaps(area, verticalCorridor) || Overlaps(area, horizontalCorridor))
                {
                    throw new InvalidOperationException(
                        current.Name + " 压占了道路或人行道，请调整位置。");
                }

                for (int j = i + 1; j < footprints.Count; j++)
                {
                    Footprint other = footprints[j];
                    if (Overlaps(area, other.Area))
                    {
                        throw new InvalidOperationException(
                            current.Name + " 与 " + other.Name + " 重叠，请调整位置或尺寸。");
                    }
                }
            }

            Debug.Log(
                "[BlockoutBuilder] 布局校验通过：共 " + footprints.Count +
                " 个建筑/站点占位，无重叠、未压占道路，且均位于地面范围内。");
        }

        private static bool Overlaps(Rect a, Rect b)
        {
            const float tolerance = 0.001f;
            return a.xMin < b.xMax - tolerance &&
                   a.xMax > b.xMin + tolerance &&
                   a.yMin < b.yMax - tolerance &&
                   a.yMax > b.yMin + tolerance;
        }

        private static void RegisterSceneInBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes =
                new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

            if (scenes.Exists(scene => scene.path == ScenePath))
                return;

            // 仅登记，不默认勾选，避免影响工程现有的构建内容。
            scenes.Add(new EditorBuildSettingsScene(ScenePath, false));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void FrameSceneView()
        {
            SceneView view = SceneView.lastActiveSceneView;
            if (view == null)
                return;

            view.pivot = new Vector3(50f, 0f, 50f);
            view.rotation = Quaternion.Euler(45f, 0f, 0f);
            view.size = 175f;
            view.Repaint();
        }

        private static void MigrateObsoleteMaterials()
        {
            string oldPath = MaterialFolder + "/M_Blockout_Station_Orange.mat";
            string newPath = MaterialFolder + "/M_Blockout_Station_Blue.mat";
            Material oldMaterial = AssetDatabase.LoadAssetAtPath<Material>(oldPath);
            if (oldMaterial == null)
                return;

            if (AssetDatabase.LoadAssetAtPath<Material>(newPath) != null)
                AssetDatabase.DeleteAsset(oldPath);
            else
                AssetDatabase.MoveAsset(oldPath, newPath);
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
                return;

            string[] segments = folderPath.Split('/');
            string current = segments[0];
            for (int i = 1; i < segments.Length; i++)
            {
                string next = current + "/" + segments[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, segments[i]);
                current = next;
            }
        }

        private static GameObject CreatePrimitive(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Material material)
        {
            GameObject gameObject = GameObject.CreatePrimitive(type);
            gameObject.name = name;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            gameObject.transform.localRotation = Quaternion.identity;
            gameObject.transform.localScale = localScale;

            if (material != null)
                gameObject.GetComponent<Renderer>().sharedMaterial = material;

            return gameObject;
        }

        private static MaterialSet CreateMaterials()
        {
            return new MaterialSet
            {
                Ground = GetOrCreateMaterial(
                    "M_Blockout_Grass",
                    new Color(0.30f, 0.37f, 0.29f),
                    0f,
                    0.08f),
                Asphalt = GetOrCreateMaterial(
                    "M_Blockout_Asphalt",
                    new Color(0.20f, 0.21f, 0.23f),
                    0.05f,
                    0.32f),
                Sidewalk = GetOrCreateMaterial(
                    "M_Blockout_Sidewalk",
                    new Color(0.50f, 0.51f, 0.52f),
                    0f,
                    0.14f),
                Marking = GetOrCreateMaterial(
                    "M_Blockout_RoadMarking",
                    new Color(0.92f, 0.92f, 0.88f),
                    0f,
                    0.20f,
                    new Color(1f, 1f, 0.95f),
                    0.08f),
                Plaza = GetOrCreateMaterial(
                    "M_Blockout_Plaza",
                    new Color(0.58f, 0.60f, 0.62f),
                    0.05f,
                    0.22f),
                BuildingPodium = GetOrCreateMaterial(
                    "M_Blockout_Building_Podium",
                    new Color(0.42f, 0.44f, 0.47f),
                    0.10f,
                    0.35f),
                BuildingTrim = GetOrCreateMaterial(
                    "M_Blockout_Building_Trim",
                    new Color(0.28f, 0.30f, 0.33f),
                    0.25f,
                    0.55f),
                Glass = GetOrCreateMaterial(
                    "M_Blockout_Glass",
                    new Color(0.28f, 0.40f, 0.48f),
                    0.35f,
                    0.86f),
                CommercialWall = GetOrCreateMaterial(
                    "M_Blockout_Commercial_Warm",
                    new Color(0.78f, 0.72f, 0.61f),
                    0.05f,
                    0.28f),
                CommercialWallAlt = GetOrCreateMaterial(
                    "M_Blockout_Commercial_Sage",
                    new Color(0.63f, 0.67f, 0.63f),
                    0.05f,
                    0.25f),
                MarketSign = GetOrCreateMaterial(
                    "M_Blockout_Commercial_MarketSign",
                    new Color(0.98f, 0.68f, 0.10f),
                    0.10f,
                    0.55f,
                    new Color(1f, 0.62f, 0.06f),
                    1.2f),
                HospitalSign = GetOrCreateMaterial(
                    "M_Blockout_Commercial_HospitalSign",
                    new Color(0.88f, 0.05f, 0.04f),
                    0.05f,
                    0.50f,
                    new Color(1f, 0.04f, 0.03f),
                    1.5f),
                BuildingMaterials = new[]
                {
                    GetOrCreateMaterial("M_Blockout_Building_White",
                        new Color(0.88f, 0.89f, 0.90f), 0f, 0.28f),
                    GetOrCreateMaterial("M_Blockout_Building_LightGray",
                        new Color(0.73f, 0.75f, 0.77f), 0f, 0.32f),
                    GetOrCreateMaterial("M_Blockout_Building_WarmGray",
                        new Color(0.61f, 0.62f, 0.64f), 0f, 0.30f),
                },
                StationBlue = GetOrCreateMaterial(
                    "M_Blockout_Station_Blue",
                    new Color(0.12f, 0.38f, 0.58f),
                    0.18f,
                    0.62f),
                StationDark = GetOrCreateMaterial(
                    "M_Blockout_Station_Dark",
                    new Color(0.10f, 0.11f, 0.12f),
                    0.35f,
                    0.62f),
                StationSign = GetOrCreateMaterial(
                    "M_Blockout_Station_Sign",
                    new Color(0.04f, 0.72f, 0.86f),
                    0.10f,
                    0.65f,
                    new Color(0.10f, 0.90f, 1f),
                    3.2f),
                Parcel = GetOrCreateMaterial(
                    "M_Blockout_Parcel",
                    new Color(0.62f, 0.46f, 0.29f),
                    0f,
                    0.20f),
                LampHead = GetOrCreateMaterial(
                    "M_Blockout_LampHead",
                    new Color(0.98f, 0.83f, 0.15f),
                    0.10f,
                    0.65f,
                    new Color(1f, 0.78f, 0.08f),
                    2.5f),
                TreeTrunk = GetOrCreateMaterial(
                    "M_Blockout_TreeTrunk",
                    new Color(0.36f, 0.23f, 0.13f),
                    0f,
                    0.08f),
                TreeLeaf = GetOrCreateMaterial(
                    "M_Blockout_TreeLeaf",
                    new Color(0.17f, 0.42f, 0.19f),
                    0f,
                    0.08f),
                BlueGlass = GetOrCreateBlueGlassMaterial(),
                SilverMetal = GetOrCreateMaterial(
                    "M_Blockout_SilverMetal",
                    new Color(0.86f, 0.88f, 0.90f),
                    0.38f,
                    0.72f),
                SilverDark = GetOrCreateMaterial(
                    "M_Blockout_SilverDark",
                    new Color(0.32f, 0.35f, 0.38f),
                    0.45f,
                    0.55f),
                TechGlow = GetOrCreateMaterial(
                    "M_Blockout_TechGlow",
                    new Color(0.05f, 0.85f, 1f),
                    0.10f,
                    0.70f,
                    new Color(0.05f, 0.90f, 1f),
                    3.5f),
            };
        }

        private static Material GetOrCreateMaterial(
            string materialName,
            Color baseColor,
            float metallic,
            float smoothness,
            Color? emission = null,
            float emissionIntensity = 1f)
        {
            string assetPath = MaterialFolder + "/" + materialName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);

            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                    shader = Shader.Find("Standard");
                if (shader == null)
                    throw new InvalidOperationException("找不到 URP Lit / Standard 着色器，无法创建材质。");

                material = new Material(shader) { name = materialName };
                AssetDatabase.CreateAsset(material, assetPath);
            }

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", baseColor);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", baseColor);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", smoothness);

            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor"))
                    material.SetColor("_EmissionColor", emission.Value * emissionIntensity);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor"))
                    material.SetColor("_EmissionColor", Color.black);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material GetOrCreateBlueGlassMaterial()
        {
            Material material = GetOrCreateMaterial(
                "M_Blockout_BlueGlass_Transparent",
                new Color(0.10f, 0.42f, 0.72f, 0.55f),
                0.15f,
                0.92f);

            ConfigureTransparentMaterial(material);
            return material;
        }

        private static void ConfigureTransparentMaterial(Material material)
        {
            material.SetOverrideTag("RenderType", "Transparent");

            if (material.HasProperty("_Surface"))
            {
                // URP Lit 的透明表面参数。
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.SetFloat("_AlphaClip", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.DisableKeyword("_ALPHATEST_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            else if (material.HasProperty("_Mode"))
            {
                // Standard 着色器的兼容路径。
                material.SetFloat("_Mode", 3f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHATEST_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }

            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(material);
        }

        private readonly struct BuildingSpec
        {
            public readonly string Name;
            public readonly float X;
            public readonly float Z;
            public readonly float Width;
            public readonly float Depth;
            public readonly float Height;
            public readonly int MaterialIndex;

            public BuildingSpec(
                string name,
                float x,
                float z,
                float width,
                float depth,
                float height,
                int materialIndex)
            {
                Name = name;
                X = x;
                Z = z;
                Width = width;
                Depth = depth;
                Height = height;
                MaterialIndex = materialIndex;
            }
        }

        private readonly struct TowerSpec
        {
            public readonly string Name;
            public readonly float X;
            public readonly float Z;
            public readonly float Width;
            public readonly float Depth;
            public readonly float Height;

            public TowerSpec(string name, float x, float z, float width, float depth, float height)
            {
                Name = name;
                X = x;
                Z = z;
                Width = width;
                Depth = depth;
                Height = height;
            }
        }

        private readonly struct SkybridgeSpec
        {
            public readonly string Name;
            public readonly float X;
            public readonly float Z;
            public readonly float Length;
            public readonly float Width;
            public readonly float Height;

            public SkybridgeSpec(string name, float x, float z, float length, float width, float height)
            {
                Name = name;
                X = x;
                Z = z;
                Length = length;
                Width = width;
                Height = height;
            }
        }

        private readonly struct MallSpec
        {
            public readonly string Name;
            public readonly float X;
            public readonly float Z;
            public readonly float Width;
            public readonly float Depth;
            public readonly float Height;

            public MallSpec(string name, float x, float z, float width, float depth, float height)
            {
                Name = name;
                X = x;
                Z = z;
                Width = width;
                Depth = depth;
                Height = height;
            }
        }

        private readonly struct CommercialSpec
        {
            public readonly string Name;
            public readonly float X;
            public readonly float Z;
            public readonly float Width;
            public readonly float Depth;
            public readonly float Height;
            public readonly int Style;

            public CommercialSpec(
                string name,
                float x,
                float z,
                float width,
                float depth,
                float height,
                int style)
            {
                Name = name;
                X = x;
                Z = z;
                Width = width;
                Depth = depth;
                Height = height;
                Style = style;
            }
        }

        private readonly struct Footprint
        {
            public readonly string Name;
            public readonly Rect Area;

            public Footprint(string name, float xMin, float zMin, float width, float depth)
            {
                Name = name;
                Area = new Rect(xMin, zMin, width, depth);
            }
        }

        public sealed class MaterialSet
        {
            public Material Ground;
            public Material Asphalt;
            public Material Sidewalk;
            public Material Marking;
            public Material Plaza;
            public Material BuildingPodium;
            public Material BuildingTrim;
            public Material Glass;
            public Material CommercialWall;
            public Material CommercialWallAlt;
            public Material MarketSign;
            public Material HospitalSign;
            public Material[] BuildingMaterials;
            public Material StationBlue;
            public Material StationDark;
            public Material StationSign;
            public Material Parcel;
            public Material LampHead;
            public Material TreeTrunk;
            public Material TreeLeaf;
            public Material BlueGlass;
            public Material SilverMetal;
            public Material SilverDark;
            public Material TechGlow;
        }
    }
}
