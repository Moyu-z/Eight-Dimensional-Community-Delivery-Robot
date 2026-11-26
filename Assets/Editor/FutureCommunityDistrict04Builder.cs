using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// District_04「拱墅运河未来社区」程序化搭建器。
    ///
    /// 空间原型取自杭州市拱墅区未来社区：
    /// - 京杭大运河南北向主河道 + 驳岸、码头、亲水台阶、步行桥；
    /// - 工业遗存（门式龙门吊、双坡顶旧仓库、铁锈红钢构）；
    /// - 小街区密路网（主街 9m、横街 8m、滨江慢行路 6m）；
    /// - 九大场景落位（邻里中心、社区礼堂、康养、托育、双创、运动场、公交站）；
    /// - 未来感要素（光伏连廊、屋顶光伏、无人配送带、机器人驿站、智慧灯杆、
    ///   数字驾驶舱大屏、无人机停机坪、光储充车棚、雨水花园）。
    ///
    /// 地块位于世界坐标 X -50..50、Z 50..150，根节点平移到 (0,0,100)；
    /// 主街 X = 0 与 District_01 南北向道路同轴衔接。
    /// </summary>
    public static class FutureCommunityDistrict04Builder
    {
        private const string RootName = "District_04_CanalCommunity";
        private const string MaterialFolder = "Assets/Materials/FutureCommunityBlockout";
        private const float DistrictSize = 100f;
        private const float Half = DistrictSize * 0.5f;

        // 运河带向地块西侧外扩 30m：水面 18m、步道 6m、西岸绿带 6m。
        private const float CanalCenterX = -65f;
        private const float CanalWaterWidth = 18f;
        private const float PromenadeCenterX = -53f;
        private const float PromenadeWidth = 6f;
        private const float WestBankCenterX = -77f;

        // 道路断面与 District_01 保持一致（主街 9m + 两侧 2.5m 人行道）。
        private const float MainRoadWidth = 9f;
        private const float SideRoadWidth = 8f;
        private const float RiversideRoadWidth = 6f;
        private const float SidewalkWidth = 2.5f;
        private const float MainHalf = MainRoadWidth * 0.5f;
        private const float SideHalf = SideRoadWidth * 0.5f;
        private const float SidewalkCenter = MainHalf + SidewalkWidth * 0.5f;
        private const float RiversideRoadCenterX = -47f;

        private static readonly List<Footprint> Footprints = new List<Footprint>();

        // 当前构建使用的材质集，供 CreateMass 等通用构件读取。
        private static Materials ActiveMaterials;

        /// <summary>
        /// 构建 District_04，并挂到场景根节点下。返回地块根对象。
        /// </summary>
        public static GameObject Build(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            Footprints.Clear();

            GameObject district = new GameObject(RootName);
            district.transform.SetParent(parent, false);
            district.transform.localPosition = new Vector3(0f, 0f, 100f);

            Materials materials = CreateMaterials();
            ActiveMaterials = materials;

            CreateGround(district.transform, shared.Ground);
            CreateCanal(district.transform, materials);
            CreateCanalBridge(district.transform, materials);
            CreateRoadGrid(district.transform, shared, materials);
            CreateIndustrialHeritage(district.transform, materials);
            CreateNeighborhoodCenter(district.transform, materials);
            CreateCommunityHall(district.transform, materials);
            CreateWellnessAndNursery(district.transform, materials);
            CreateStartupBlocks(district.transform, materials);
            CreateResidentialGroup(district.transform, materials);
            CreatePlazaAndCourt(district.transform, materials, shared);
            CreateBusStop(district.transform, materials);
            CreateEnergyCanopy(district.transform, materials);
            CreateDeliveryLane(district.transform, materials);
            CreateRobotDock(district.transform, materials);
            CreateParcelLocker(district.transform, materials);
            CreateSmartPoles(district.transform, materials);
            CreateGreenAndCanopy(district.transform, materials);
            CreateEntranceGate(district.transform, materials);

            ValidateDistrict();

            Debug.Log(
                "[District04Builder] 拱墅运河未来社区完成：地块中心 (0,0,100)，运河水体 " +
                CanalWaterWidth + "m 宽，建筑 " + Footprints.Count +
                " 组，主街与 District_01 在 X=0 同轴衔接。");

            return district;
        }

        // ------------------------------------------------------------------
        // 地面与道路
        // ------------------------------------------------------------------

        private static void CreateGround(Transform parent, Material groundMaterial)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground_100x100_District04";
            ground.transform.SetParent(parent, false);
            ground.transform.localPosition = Vector3.zero;
            ground.transform.localScale = new Vector3(DistrictSize / 10f, 1f, DistrictSize / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
        }

        private static void CreateRoadGrid(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared,
            Materials materials)
        {
            Transform roads = new GameObject("Roads").transform;
            roads.SetParent(parent, false);

            // 主街：与 District_01 南北向道路同轴，顶面 0.12m。
            Box(roads, "Road_Main_NorthSouth", 0f, 0.06f, 0f, MainRoadWidth, 0.12f, DistrictSize, shared.Asphalt);

            // 横街：东西贯通，顶面 0.10m，交叉口由主街压住避免共面。
            Box(roads, "Road_Cross_EastWest", 0f, 0.05f, 0f, DistrictSize, 0.10f, SideRoadWidth, shared.Asphalt);

            // 滨江慢行路：贴运河步道，供无人车与慢行分流，顶面 0.11m。
            Box(roads, "Road_Riverside_Slow", RiversideRoadCenterX, 0.055f, 0f,
                RiversideRoadWidth, 0.11f, DistrictSize, shared.Asphalt);

            Transform sidewalks = new GameObject("Sidewalks").transform;
            sidewalks.SetParent(parent, false);

            foreach (float zCenter in new[] { 27f, -27f })
            {
                Box(sidewalks, "Sidewalk_Main_East", SidewalkCenter, 0.08f, zCenter,
                    SidewalkWidth, 0.16f, 46f, shared.Sidewalk);
                Box(sidewalks, "Sidewalk_Main_West", -SidewalkCenter, 0.08f, zCenter,
                    SidewalkWidth, 0.16f, 46f, shared.Sidewalk);
            }

            float crossSidewalkZ = SideHalf + SidewalkWidth * 0.5f;
            foreach (float zCenter in new[] { crossSidewalkZ, -crossSidewalkZ })
            {
                Box(sidewalks, "Sidewalk_Cross_East", 27.25f, 0.08f, zCenter,
                    45.5f, 0.16f, SidewalkWidth, shared.Sidewalk);
                Box(sidewalks, "Sidewalk_Cross_West", -23.75f, 0.08f, zCenter,
                    38.5f, 0.16f, SidewalkWidth, shared.Sidewalk);
            }

            Transform markings = new GameObject("RoadMarkings").transform;
            markings.SetParent(parent, false);

            for (float offset = -46f; offset <= 46f; offset += 6f)
            {
                if (Mathf.Abs(offset) < 7f)
                    continue;

                Box(markings, "LaneDash_Main", 0f, 0.125f, offset, 0.18f, 0.012f, 3f, shared.Marking);
                Box(markings, "LaneDash_Cross", offset, 0.106f, 0f, 3f, 0.012f, 0.18f, shared.Marking);
            }

            for (int i = 0; i < 5; i++)
            {
                float lateral = -3.6f + i * 1.8f;
                Box(markings, "Crosswalk_N", lateral, 0.125f, 7.3f, 0.55f, 0.012f, 2.2f, shared.Marking);
                Box(markings, "Crosswalk_S", lateral, 0.125f, -7.3f, 0.55f, 0.012f, 2.2f, shared.Marking);
                Box(markings, "Crosswalk_E", 7.3f, 0.106f, lateral, 2.2f, 0.012f, 0.55f, shared.Marking);
                Box(markings, "Crosswalk_W", -7.3f, 0.106f, lateral, 2.2f, 0.012f, 0.55f, shared.Marking);
            }
        }

        // ------------------------------------------------------------------
        // 运河、步行桥与工业遗存
        // ------------------------------------------------------------------

        private static void CreateCanal(Transform parent, Materials materials)
        {
            Transform canal = new GameObject("Canal_XiaojiaYang").transform;
            canal.SetParent(parent, false);

            Box(canal, "CanalGround_Pervious", CanalCenterX, 0.02f, 0f, 30f, 0.04f, DistrictSize, materials.Pervious);

            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "CanalWater_Surface";
            water.transform.SetParent(canal, false);
            water.transform.localPosition = new Vector3(CanalCenterX, 0.05f, 0f);
            water.transform.localScale = new Vector3(CanalWaterWidth / 10f, 1f, DistrictSize / 10f);
            water.GetComponent<Renderer>().sharedMaterial = materials.Water;

            Box(canal, "Embankment_West", -74.6f, 0.3f, 0f, 1.2f, 0.6f, DistrictSize, materials.Stone);
            Box(canal, "Embankment_East", -55.4f, 0.3f, 0f, 1.2f, 0.6f, DistrictSize, materials.Stone);

            Box(canal, "Promenade_Paving", PromenadeCenterX, 0.14f, 0f, PromenadeWidth, 0.28f, DistrictSize, materials.Paving);
            Box(canal, "WestBank_Greenway", WestBankCenterX, 0.03f, 0f, 6f, 0.06f, DistrictSize, materials.Green);

            // 码头：木平台 + 三级亲水台阶 + 系船柱。
            Box(canal, "Dock_Platform", PromenadeCenterX, 0.35f, 16f, PromenadeWidth, 0.70f, 8f, materials.Wood);
            for (int i = 0; i < 3; i++)
            {
                float height = 0.45f - i * 0.13f;
                Box(canal, "Dock_Step_" + i, -56.2f - i * 0.6f, height * 0.5f, 16f, 0.6f, height, 6f, materials.Stone);
            }

            for (int i = 0; i < 2; i++)
            {
                Cyl(canal, "Dock_Bollard_" + i, -55.2f, 1.0f, 13.2f + i * 5.6f, 0.5f, 0.7f, materials.SteelRed);
            }
        }

        private static void CreateCanalBridge(Transform parent, Materials materials)
        {
            // 运河步行桥：钢结构缓拱，回应拱宸桥的城市记忆。
            Transform bridge = new GameObject("Canal_Footbridge").transform;
            bridge.SetParent(parent, false);

            Box(bridge, "BridgeDeck", -65f, 2.0f, 34f, 20f, 0.35f, 3.6f, materials.Wood);

            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? 32.2f : 35.8f;
                BoxRot(bridge, "BridgeArch_Left", -68.5f, 1.35f, z, 8.2f, 0.35f, 0.3f,
                    Quaternion.Euler(0f, 0f, 9f), materials.SteelRed);
                BoxRot(bridge, "BridgeArch_Right", -61.5f, 1.35f, z, 8.2f, 0.35f, 0.3f,
                    Quaternion.Euler(0f, 0f, -9f), materials.SteelRed);
                Box(bridge, "BridgeRail_" + side, -65f, 3.15f, z, 20f, 0.18f, 0.16f, materials.SteelDeck);
            }

            for (int i = 0; i < 4; i++)
            {
                float y = 0.28f + i * 0.42f;
                Box(bridge, "BridgeStep_East_" + i, -55.6f + i * 1.1f, y * 0.5f, 34f, 1.1f, y, 3.6f, materials.Stone);
                Box(bridge, "BridgeStep_West_" + i, -74.4f - i * 1.1f, y * 0.5f, 34f, 1.1f, y, 3.6f, materials.Stone);
            }
        }

        private static void CreateIndustrialHeritage(Transform parent, Materials materials)
        {
            Transform industry = new GameObject("IndustrialHeritage").transform;
            industry.SetParent(parent, false);

            // 门式龙门吊：两腿 + 顶部主梁 + 小车 + 吊索。
            const float gantryX = -22f;
            const float gantryZ = -16f;
            Box(industry, "Gantry_Leg_North", gantryX, 6f, gantryZ + 4f, 0.8f, 12f, 0.8f, materials.SteelRed);
            Box(industry, "Gantry_Leg_South", gantryX, 6f, gantryZ - 4f, 0.8f, 12f, 0.8f, materials.SteelRed);
            Box(industry, "Gantry_Beam", gantryX, 11.6f, gantryZ, 1.0f, 1.0f, 9.6f, materials.SteelRed);
            Box(industry, "Gantry_Trolley", gantryX, 10.6f, gantryZ, 1.4f, 0.8f, 1.8f, materials.SteelDeck);
            Cyl(industry, "Gantry_Hook", gantryX, 8.2f, gantryZ, 0.25f, 4.2f, materials.SteelDeck);

            // 旧仓库：砖红体量 + 双坡屋顶。
            GameObject warehouse = CreateMass(industry, "Warehouse_Old",
                -23f, -44f, 12f, 10f, 7f, materials.Brick);
            BoxRot(warehouse.transform, "Warehouse_Roof_A", 0f, 7.9f, -2.7f, 12.6f, 0.35f, 5.6f,
                Quaternion.Euler(-18f, 0f, 0f), materials.BrickDark);
            BoxRot(warehouse.transform, "Warehouse_Roof_B", 0f, 7.9f, 2.7f, 12.6f, 0.35f, 5.6f,
                Quaternion.Euler(18f, 0f, 0f), materials.BrickDark);

            // 工业遗存小广场：铁锈色铺装 + 保留钢门架。
            Box(industry, "Heritage_Plaza", -22f, 0.12f, -16f, 16f, 0.24f, 14f, materials.Paving);
            for (int i = 0; i < 3; i++)
            {
                Box(industry, "Heritage_Portal_" + i, -28f + i * 1.4f, 1.8f, -23f, 0.5f, 3.6f, 0.5f, materials.SteelRed);
            }
        }

        // ------------------------------------------------------------------
        // 公建
        // ------------------------------------------------------------------

        private static void CreateNeighborhoodCenter(Transform parent, Materials materials)
        {
            Transform group = new GameObject("NeighborhoodCenter").transform;
            group.SetParent(parent, false);

            GameObject center = CreateMass(group, "NeighborhoodCenter_Main", 24f, -25f, 18f, 18f, 22f, materials.White);
            Box(center.transform, "NC_Crown", 0f, 22.2f, 0f, 18.6f, 0.4f, 18.6f, materials.LightGray);
            Box(center.transform, "NC_GlassBand_Low", 0f, 5.5f, 0f, 18.1f, 3.2f, 18.1f, materials.GlassTeal);
            Box(center.transform, "NC_GlassBand_High", 0f, 15f, 0f, 18.1f, 2.6f, 18.1f, materials.GlassTeal);

            // 一层灰空间入口：向广场挑出的雨棚 + 大台阶。
            Box(group, "NC_Canopy", 12.5f, 6.2f, -25f, 5f, 0.4f, 16f, materials.LightGray);
            for (int i = 0; i < 3; i++)
            {
                float h = 0.45f + i * 0.45f;
                Box(group, "NC_Step_" + i, 13.2f + i * 0.9f, h * 0.5f, -27f, 0.9f, h, 10f, materials.Paving);
            }

            // 数字驾驶舱大屏，朝向主街与南入口。
            Box(group, "NC_DigitalScreen", 24f, 12f, -34.3f, 10f, 5f, 0.3f, materials.ScreenGlow);
            Box(group, "NC_ScreenFrame", 24f, 12f, -34.12f, 10.8f, 5.8f, 0.2f, materials.SteelDeck);

            // 屋顶光伏 + 无人机停机坪。
            CreateRoofPanels(center.transform, 0f, 0f, 14f, 14f, 22.4f, 3, 3, materials.Solar);
            Cyl(group, "NC_DronePad", 18f, 22.6f, -19f, 4f, 0.18f, materials.LightGray);
            Box(group, "NC_DronePad_H_A", 18f, 22.75f, -19f, 2.2f, 0.06f, 0.34f, materials.Marking);
            Box(group, "NC_DronePad_H_B", 18f, 22.75f, -19f, 0.34f, 0.06f, 2.2f, materials.Marking);

            Footprints.Add(new Footprint("NeighborhoodCenter", 24f, -25f, 20f, 20f));
        }

        private static void CreateCommunityHall(Transform parent, Materials materials)
        {
            GameObject hall = CreateMass(parent, "CommunityHall", 42f, -26f, 14f, 10f, 12f, materials.WarmFacade);
            Box(hall.transform, "Hall_Crown", 0f, 12.2f, 0f, 14.6f, 0.4f, 10.6f, materials.LightGray);
            Box(hall.transform, "Hall_RoofUnit", 0f, 13.0f, 0f, 3.2f, 1.2f, 2.4f, materials.SteelDeck);
            Box(hall.transform, "Hall_Portal", 0f, 4.2f, -5.2f, 5f, 6f, 0.5f, materials.GlassTeal);
            Box(hall.transform, "Hall_Sign", 0f, 10.2f, -5.25f, 8f, 1.4f, 0.25f, materials.WarmGlow);

            Footprints.Add(new Footprint("CommunityHall", 42f, -26f, 15.2f, 11.2f));
        }

        private static void CreateWellnessAndNursery(Transform parent, Materials materials)
        {
            GameObject wellness = CreateMass(parent, "WellnessCenter", 20f, 22f, 18f, 12f, 10f, materials.LightGray);
            Box(wellness.transform, "Wellness_Crown", 0f, 10.2f, 0f, 18.6f, 0.4f, 12.6f, materials.LightGray);
            Box(wellness.transform, "Wellness_TimberBand", 0f, 4.2f, 0f, 18.1f, 2.4f, 12.1f, materials.Wood);
            CreateRoofPanels(wellness.transform, 0f, 0f, 14f, 9f, 10.4f, 2, 3, materials.Solar);

            GameObject nursery = CreateMass(parent, "NurseryCenter", 40f, 20f, 12f, 10f, 9f, materials.WarmFacade);
            Box(nursery.transform, "Nursery_RoofGarden", 0f, 9.3f, 0f, 12.6f, 0.5f, 10.6f, materials.Green);
            Box(nursery.transform, "Nursery_Screen", 0f, 4.6f, -5.22f, 6f, 2.4f, 0.25f, materials.WarmGlow);

            Footprints.Add(new Footprint("WellnessCenter", 20f, 22f, 19f, 13f));
            Footprints.Add(new Footprint("NurseryCenter", 40f, 20f, 12.6f, 10.6f));
        }

        private static void CreateStartupBlocks(Transform parent, Materials materials)
        {
            Transform group = new GameObject("StartupBlocks").transform;
            group.SetParent(parent, false);

            GameObject blockA = CreateMass(group, "StartupBlock_A", -22f, -30f, 20f, 12f, 16f, materials.Brick);
            Box(blockA.transform, "StartupA_Glass", 0f, 8f, -6.12f, 20.1f, 9f, 0.4f, materials.GlassTeal);
            Box(blockA.transform, "StartupA_Crown", 0f, 16.2f, 0f, 20.6f, 0.4f, 12.6f, materials.LightGray);
            CreateRoofPanels(blockA.transform, 0f, 0f, 16f, 9f, 16.4f, 2, 3, materials.Solar);

            GameObject blockB = CreateMass(group, "StartupBlock_B", -38f, -30f, 10f, 10f, 12f, materials.LightGray);
            Box(blockB.transform, "StartupB_Glass", 0f, 6f, -5.12f, 10.1f, 7f, 0.4f, materials.GlassTeal);

            // 沿街商业：15 分钟生活圈的底层商业界面。
            GameObject retail = CreateMass(group, "StreetRetail", -38f, -12f, 10f, 6f, 6f, materials.WarmFacade);
            Box(retail.transform, "Retail_Awning", 0f, 4.2f, -3.5f, 10.4f, 0.3f, 1.6f, materials.SteelRed);
            Box(retail.transform, "Retail_Sign", 0f, 5.2f, -3.3f, 7f, 1f, 0.2f, materials.WarmGlow);

            Footprints.Add(new Footprint("StartupBlock_A", -22f, -30f, 21f, 13f));
            Footprints.Add(new Footprint("StartupBlock_B", -38f, -30f, 10.5f, 10.5f));
            Footprints.Add(new Footprint("StreetRetail", -38f, -12f, 10.5f, 6.5f));
        }

        private static void CreateResidentialGroup(Transform parent, Materials materials)
        {
            Transform group = new GameObject("ResidentialGroup").transform;
            group.SetParent(parent, false);

            GameObject tower1 = CreateMass(group, "Residential_NW1", -23f, 16f, 14f, 12f, 32f, materials.White);
            Box(tower1.transform, "NW1_Crown", 0f, 32.2f, 0f, 14.6f, 0.4f, 12.6f, materials.LightGray);
            CreateVerticalGreenery(tower1.transform, 14f, 32f, 12f, materials.Green);
            CreateRoofPanels(tower1.transform, 0f, 0f, 11f, 9f, 32.4f, 2, 3, materials.Solar);

            GameObject tower2 = CreateMass(group, "Residential_NW2", -38f, 16f, 12f, 12f, 26f, materials.LightGray);
            Box(tower2.transform, "NW2_Crown", 0f, 26.2f, 0f, 12.6f, 0.4f, 12.6f, materials.LightGray);
            Box(tower2.transform, "NW2_RoofUnit", 0f, 27.3f, 0f, 4f, 1.4f, 3f, materials.SteelDeck);
            CreateVerticalGreenery(tower2.transform, 12f, 26f, 12f, materials.Green);

            GameObject tower3 = CreateMass(group, "Residential_NW3", -26f, 40f, 18f, 10f, 22f, materials.WarmGray);
            Box(tower3.transform, "NW3_Crown", 0f, 22.2f, 0f, 18.6f, 0.4f, 10.6f, materials.LightGray);
            Box(tower3.transform, "NW3_RoofUnit", 0f, 23.3f, 0f, 5f, 1.4f, 3f, materials.SteelDeck);

            // 口袋公园：住宅组团之间的公共绿地。
            Box(group, "PocketPark", -20f, 0.06f, 30f, 8f, 0.12f, 6f, materials.Green);
            Cyl(group, "PocketPark_Tree", -20f, 1.4f, 30f, 2.4f, 2.8f, materials.GreenDark);

            Footprints.Add(new Footprint("Residential_NW1", -23f, 16f, 15f, 13f));
            Footprints.Add(new Footprint("Residential_NW2", -38f, 16f, 13f, 13f));
            Footprints.Add(new Footprint("Residential_NW3", -26f, 40f, 19f, 11f));
        }

        // ------------------------------------------------------------------
        // 场地与设施
        // ------------------------------------------------------------------

        private static void CreatePlazaAndCourt(
            Transform parent,
            Materials materials,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            Transform plaza = new GameObject("CommunityPlaza").transform;
            plaza.SetParent(parent, false);

            Box(plaza, "Plaza_Paving", 9.5f, 0.07f, -27f, 10f, 0.14f, 30f, shared.Plaza);
            Cyl(plaza, "Plaza_Tree_01", 7f, 1.5f, -34f, 3f, 3f, materials.GreenDark);
            Cyl(plaza, "Plaza_Tree_02", 12f, 1.5f, -21f, 3f, 3f, materials.GreenDark);
            Box(plaza, "Plaza_Seat", 7.2f, 0.45f, -27f, 1.2f, 0.5f, 6f, materials.Wood);

            // 运动场：社区运动中心，服务未来健康场景。
            Box(plaza, "SportsCourt_Surface", 32f, 0.08f, 42f, 22f, 0.16f, 12f, materials.Court);
            for (int i = 0; i < 2; i++)
            {
                Box(plaza, "Court_Hoop_" + i, 22f + i * 20f, 1.9f, 42f, 0.25f, 0.25f, 4.2f, materials.SteelDeck);
            }

            // 雨水花园：横街北侧的下沉绿带。
            Box(plaza, "RainGarden_West", -24f, 0.28f, 6.4f, 34f, 0.56f, 1.6f, materials.Green);
            Box(plaza, "RainGarden_East", 34f, 0.28f, 6.4f, 26f, 0.56f, 1.6f, materials.Green);
        }

        private static void CreateBusStop(Transform parent, Materials materials)
        {
            Transform stop = new GameObject("SmartBusStop").transform;
            stop.SetParent(parent, false);

            Box(stop, "BusStop_Roof", 9f, 3f, -44.5f, 6f, 0.22f, 2.6f, materials.SteelDeck);
            Box(stop, "BusStop_RoofPanel", 9f, 3.13f, -44.5f, 5.6f, 0.06f, 2.2f, materials.Solar);
            Box(stop, "BusStop_Post_A", 6.3f, 1.5f, -44.5f, 0.18f, 3f, 0.18f, materials.SteelRed);
            Box(stop, "BusStop_Post_B", 11.7f, 1.5f, -44.5f, 0.18f, 3f, 0.18f, materials.SteelRed);
            Box(stop, "BusStop_Screen", 11.2f, 1.9f, -44.5f, 0.12f, 1.2f, 2.2f, materials.ScreenGlow);
            Box(stop, "BusStop_Bench", 9f, 0.5f, -43.7f, 3.4f, 0.12f, 0.6f, materials.Wood);
        }

        private static void CreateEnergyCanopy(Transform parent, Materials materials)
        {
            // 光储充一体车棚：光伏顶 + 充电桩，对应"新建车位 100% 预留充电条件"。
            Transform canopy = new GameObject("SolarParkingCanopy").transform;
            canopy.SetParent(parent, false);

            Box(canopy, "Parking_Apron", 40f, 0.06f, -42f, 14f, 0.12f, 10f, materials.Pervious);
            Box(canopy, "Parking_Roof", 40f, 3.1f, -42f, 14f, 0.25f, 10f, materials.SteelDeck);
            CreateRoofPanels(canopy, 40f, -42f, 13f, 9f, 3.225f, 3, 2, materials.Solar);

            for (int i = 0; i < 4; i++)
            {
                float x = 34.5f + i * 3.6f;
                Box(canopy, "Parking_Charger_" + i, x, 0.9f, -46f, 0.4f, 1.8f, 0.5f, materials.LightGray);
                Box(canopy, "Parking_ChargerGlow_" + i, x, 1.6f, -45.72f, 0.3f, 0.3f, 0.1f, materials.Glow);
            }
        }

        private static void CreateDeliveryLane(Transform parent, Materials materials)
        {
            // 无人配送带：沿横街南侧路缘，串联主街、广场与运河方向。
            Transform lane = new GameObject("RobotDeliveryLane").transform;
            lane.SetParent(parent, false);

            const float laneZ = -5.9f;
            Box(lane, "DeliveryLane_Surface", 0.5f, 0.18f, laneZ, 88f, 0.03f, 1.8f, materials.LaneGlow);

            for (float x = -40f; x <= 44f; x += 6f)
            {
                Box(lane, "DeliveryLane_Tick", x, 0.196f, laneZ, 0.45f, 0.02f, 1.8f, materials.SteelDeck);
            }

            Box(lane, "DeliveryLane_Arrow_Start", 41f, 0.205f, laneZ, 1.6f, 0.02f, 0.3f, materials.Marking);
            Box(lane, "DeliveryLane_Arrow_End", -39f, 0.205f, laneZ, 1.6f, 0.02f, 0.3f, materials.Marking);
        }

        private static void CreateRobotDock(Transform parent, Materials materials)
        {
            // 机器人驿站：无人配送车的停靠、换电与取件节点。
            Transform dock = new GameObject("RobotDock").transform;
            dock.SetParent(parent, false);

            Box(dock, "Dock_Platform", 10f, 0.2f, -7.5f, 5f, 0.4f, 3.6f, materials.Paving);
            Box(dock, "Dock_Roof", 10f, 2.8f, -7.5f, 5.6f, 0.25f, 4.2f, materials.SteelDeck);
            Box(dock, "Dock_SolarRoof", 10f, 2.98f, -7.5f, 5.2f, 0.06f, 3.8f, materials.Solar);

            foreach (float dx in new[] { -2.2f, 2.2f })
            {
                Box(dock, "Dock_Post_Front", 10f + dx, 1.4f, -8.8f, 0.18f, 2.8f, 0.18f, materials.SteelRed);
                Box(dock, "Dock_Post_Back", 10f + dx, 1.4f, -6.2f, 0.18f, 2.8f, 0.18f, materials.SteelRed);
            }

            Box(dock, "Dock_Sign", 10f, 2.2f, -9.4f, 3.2f, 0.9f, 0.18f, materials.Glow);
            Box(dock, "Dock_ChargeBollard", 12.2f, 0.85f, -9.1f, 0.35f, 1.7f, 0.35f, materials.LightGray);
        }

        private static void CreateParcelLocker(Transform parent, Materials materials)
        {
            Transform locker = new GameObject("SmartParcelLocker").transform;
            locker.SetParent(parent, false);

            Box(locker, "Locker_Body", 8f, 1.0f, -9.5f, 2.6f, 2.0f, 1.2f, materials.LightGray);
            Box(locker, "Locker_Screen", 8f, 1.5f, -10.12f, 0.9f, 0.7f, 0.08f, materials.Glow);
            Box(locker, "Locker_Canopy", 8f, 2.2f, -9.5f, 3.0f, 0.15f, 1.5f, materials.SteelDeck);
        }

        private static void CreateSmartPoles(Transform parent, Materials materials)
        {
            Transform poles = new GameObject("SmartPoles").transform;
            poles.SetParent(parent, false);

            float[] mainZ = { -40f, -28f, -16f, 16f, 28f, 40f };
            foreach (float z in mainZ)
            {
                CreateSmartPole(poles, materials, SidewalkCenter, z);
                CreateSmartPole(poles, materials, -SidewalkCenter, z);
            }

            float[] crossX = { -32f, -14f, 20f, 36f };
            foreach (float x in crossX)
            {
                CreateSmartPole(poles, materials, x, SideHalf + 1.4f);
            }
        }

        private static void CreateSmartPole(Transform parent, Materials materials, float x, float z)
        {
            Cyl(parent, "SmartPole_Shaft", x, 3.6f, z, 0.26f, 7.2f, materials.SteelDeck);
            Box(parent, "SmartPole_Head", x, 7.1f, z, 1.4f, 0.16f, 0.42f, materials.LightGray);
            Box(parent, "SmartPole_Lamp", x, 7.02f, z, 1.1f, 0.06f, 0.3f, materials.LampGlow);
            Box(parent, "SmartPole_Screen", x + 0.24f, 4.6f, z, 0.12f, 1.0f, 0.62f, materials.Glow);
            Box(parent, "SmartPole_Camera", x - 0.3f, 6.2f, z, 0.34f, 0.18f, 0.18f, materials.SteelDeck);
        }

        private static void CreateGreenAndCanopy(Transform parent, Materials materials)
        {
            Transform green = new GameObject("StreetGreen").transform;
            green.SetParent(parent, false);

            // 滨水步道行道树。
            for (float z = -44f; z <= 44f; z += 8f)
            {
                Cyl(green, "Promenade_Tree", -52.4f, 1.6f, z, 2.6f, 3.2f, materials.GreenDark);
            }

            // 西岸绿带树阵。
            for (float z = -40f; z <= 40f; z += 10f)
            {
                Cyl(green, "WestBank_Tree", -77.5f, 1.8f, z, 3.4f, 3.6f, materials.GreenDark);
            }

            // 主街行道树（避开路口与体育场）。
            for (float z = -42f; z <= 42f; z += 12f)
            {
                if (Mathf.Abs(z) < 8f)
                    continue;

                Cyl(green, "MainStreet_Tree_E", 8.6f, 1.4f, z, 2.2f, 2.8f, materials.GreenDark);
                Cyl(green, "MainStreet_Tree_W", -8.6f, 1.4f, z, 2.2f, 2.8f, materials.GreenDark);
            }

            // 光伏连廊：跨越主街与横街，连接滨江慢行路与康养中心。
            Transform canopy = new GameObject("SolarCorridor").transform;
            canopy.SetParent(parent, false);

            Box(canopy, "Corridor_Deck", 0f, 5.6f, 0f, 40f, 0.3f, 6f, materials.LightGray);
            for (float x = -18f; x <= 18f; x += 6f)
            {
                Box(canopy, "Corridor_Post_Front", x, 2.8f, -3.2f, 0.26f, 5.6f, 0.26f, materials.SteelRed);
                Box(canopy, "Corridor_Post_Back", x, 2.8f, 3.2f, 0.26f, 5.6f, 0.26f, materials.SteelRed);
            }

            CreateRoofPanels(canopy, 0f, 0f, 38f, 5.6f, 5.75f, 6, 1, materials.Solar);
        }

        private static void CreateEntranceGate(Transform parent, Materials materials)
        {
            // 社区南入口门架：从 District_01 进入本社区的识别性节点。
            Transform gate = new GameObject("CommunityGate_South").transform;
            gate.SetParent(parent, false);

            Box(gate, "Gate_Pylon_West", -7.5f, 4f, -47f, 0.9f, 8f, 0.9f, materials.SteelRed);
            Box(gate, "Gate_Pylon_East", 7.5f, 4f, -47f, 0.9f, 8f, 0.9f, materials.SteelRed);
            Box(gate, "Gate_Beam", 0f, 8.2f, -47f, 16.2f, 0.6f, 0.7f, materials.SteelDeck);
            Box(gate, "Gate_LightStrip", 0f, 7.78f, -47f, 14f, 0.18f, 0.5f, materials.Glow);
        }

        // ------------------------------------------------------------------
        // 构件工厂
        // ------------------------------------------------------------------

        private static GameObject CreateMass(
            Transform parent,
            string name,
            float x,
            float z,
            float width,
            float depth,
            float height,
            Material body)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(x, 0f, z);

            // 基座半埋入地面，形成可读的落地关系；主体顶面严格等于 height。
            Material podium = ActiveMaterials != null ? ActiveMaterials.SteelDeck : body;
            Box(root.transform, "Podium", 0f, 0.45f, 0f, width + 1.6f, 1.5f, depth + 1.6f, podium);
            Box(root.transform, "Mass", 0f, height * 0.5f, 0f, width, height, depth, body);

            return root;
        }

        private static void CreateRoofPanels(
            Transform parent,
            float x,
            float z,
            float width,
            float depth,
            float baseY,
            int columns,
            int rows,
            Material panelMaterial)
        {
            float stepX = width / columns;
            float stepZ = depth / rows;

            for (int c = 0; c < columns; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    float px = x - width * 0.5f + stepX * (c + 0.5f);
                    float pz = z - depth * 0.5f + stepZ * (r + 0.5f);
                    BoxRot(parent, "PV_Panel", px, baseY + 0.18f, pz,
                        stepX * 0.86f, 0.08f, stepZ * 0.72f,
                        Quaternion.Euler(-14f, 0f, 0f), panelMaterial);
                }
            }
        }

        private static void CreateVerticalGreenery(
            Transform parent,
            float width,
            float height,
            float depth,
            Material greenMaterial)
        {
            for (int i = 0; i < 3; i++)
            {
                float z = -depth * 0.32f + i * depth * 0.32f;
                Box(parent, "VerticalGreen", -width * 0.5f - 0.12f, height * 0.45f, z,
                    0.22f, height * 0.58f, 1.4f, greenMaterial);
            }
        }

        private static GameObject Box(
            Transform parent,
            string name,
            float x,
            float y,
            float z,
            float width,
            float height,
            float depth,
            Material material)
        {
            return CreatePrimitive(PrimitiveType.Cube, name, parent, new Vector3(x, y, z),
                new Vector3(width, height, depth), Quaternion.identity, material);
        }

        private static GameObject BoxRot(
            Transform parent,
            string name,
            float x,
            float y,
            float z,
            float width,
            float height,
            float depth,
            Quaternion rotation,
            Material material)
        {
            return CreatePrimitive(PrimitiveType.Cube, name, parent, new Vector3(x, y, z),
                new Vector3(width, height, depth), rotation, material);
        }

        private static GameObject Cyl(
            Transform parent,
            string name,
            float x,
            float y,
            float z,
            float diameter,
            float height,
            Material material)
        {
            return CreatePrimitive(PrimitiveType.Cylinder, name, parent, new Vector3(x, y, z),
                new Vector3(diameter, height * 0.5f, diameter), Quaternion.identity, material);
        }

        private static GameObject CreatePrimitive(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Quaternion localRotation,
            Material material)
        {
            GameObject gameObject = GameObject.CreatePrimitive(type);
            gameObject.name = name;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            gameObject.transform.localRotation = localRotation;
            gameObject.transform.localScale = localScale;

            if (material != null)
                gameObject.GetComponent<Renderer>().sharedMaterial = material;

            return gameObject;
        }

        // ------------------------------------------------------------------
        // 校验
        // ------------------------------------------------------------------

        private static void ValidateDistrict()
        {
            foreach (Footprint footprint in Footprints)
            {
                if (footprint.MinX < -Half || footprint.MaxX > Half ||
                    footprint.MinZ < -Half || footprint.MaxZ > Half)
                {
                    throw new InvalidOperationException(
                        "[District04Builder] 建筑超出地块范围：" + footprint.Name);
                }
            }

            for (int i = 0; i < Footprints.Count; i++)
            {
                for (int j = i + 1; j < Footprints.Count; j++)
                {
                    if (Footprints[i].Overlaps(Footprints[j]))
                    {
                        throw new InvalidOperationException(
                            "[District04Builder] 建筑占位重叠：" +
                            Footprints[i].Name + " / " + Footprints[j].Name);
                    }
                }
            }
        }

        // ------------------------------------------------------------------
        // 材质
        // ------------------------------------------------------------------

        private static Materials CreateMaterials()
        {
            return new Materials
            {
                Pervious = GetMaterial("M_D04_PerviousPaving", new Color(0.62f, 0.63f, 0.61f), 0.02f, 0.18f),
                Paving = GetMaterial("M_D04_PromenadePaving", new Color(0.74f, 0.71f, 0.64f), 0.02f, 0.22f),
                Water = GetMaterial("M_D04_CanalWater", new Color(0.17f, 0.40f, 0.44f), 0.15f, 0.82f),
                Stone = GetMaterial("M_D04_Stone", new Color(0.56f, 0.54f, 0.49f), 0.05f, 0.30f),
                Wood = GetMaterial("M_D04_Wood", new Color(0.52f, 0.38f, 0.24f), 0.02f, 0.20f),
                Brick = GetMaterial("M_D04_BrickRed", new Color(0.55f, 0.27f, 0.21f), 0.03f, 0.24f),
                BrickDark = GetMaterial("M_D04_BrickDark", new Color(0.38f, 0.20f, 0.16f), 0.03f, 0.20f),
                SteelRed = GetMaterial("M_D04_SteelRed", new Color(0.62f, 0.17f, 0.13f), 0.35f, 0.45f),
                SteelDeck = GetMaterial("M_D04_SteelDeck", new Color(0.34f, 0.37f, 0.40f), 0.45f, 0.55f),
                LightGray = GetMaterial("M_D04_LightGray", new Color(0.72f, 0.74f, 0.75f), 0.05f, 0.35f),
                White = GetMaterial("M_D04_White", new Color(0.90f, 0.90f, 0.88f), 0.02f, 0.30f),
                WarmGray = GetMaterial("M_D04_WarmGray", new Color(0.62f, 0.60f, 0.56f), 0.03f, 0.28f),
                WarmFacade = GetMaterial("M_D04_WarmFacade", new Color(0.78f, 0.66f, 0.50f), 0.03f, 0.26f),
                GlassTeal = GetMaterial("M_D04_GlassTeal", new Color(0.16f, 0.44f, 0.46f), 0.30f, 0.88f),
                Green = GetMaterial("M_D04_Green", new Color(0.24f, 0.44f, 0.26f), 0f, 0.10f),
                GreenDark = GetMaterial("M_D04_GreenDark", new Color(0.14f, 0.34f, 0.18f), 0f, 0.08f),
                Court = GetMaterial("M_D04_SportsCourt", new Color(0.16f, 0.40f, 0.34f), 0.04f, 0.28f),
                Marking = GetMaterial("M_D04_Marking", new Color(0.93f, 0.93f, 0.90f), 0f, 0.30f),
                Solar = GetMaterial("M_D04_SolarPanel", new Color(0.07f, 0.11f, 0.22f), 0.70f, 0.72f),
                LaneGlow = GetMaterial("M_D04_DeliveryLane", new Color(0.05f, 0.55f, 0.62f), 0.10f, 0.60f,
                    new Color(0.05f, 0.62f, 0.70f), 1.6f),
                Glow = GetMaterial("M_D04_TechGlow", new Color(0.04f, 0.78f, 0.92f), 0.10f, 0.65f,
                    new Color(0.05f, 0.88f, 1f), 2.6f),
                WarmGlow = GetMaterial("M_D04_WarmGlow", new Color(0.98f, 0.74f, 0.38f), 0.05f, 0.55f,
                    new Color(1f, 0.70f, 0.32f), 1.8f),
                LampGlow = GetMaterial("M_D04_LampGlow", new Color(1f, 0.90f, 0.68f), 0.05f, 0.60f,
                    new Color(1f, 0.86f, 0.62f), 2.2f),
                ScreenGlow = GetMaterial("M_D04_ScreenGlow", new Color(0.06f, 0.30f, 0.42f), 0.10f, 0.70f,
                    new Color(0.08f, 0.52f, 0.72f), 1.4f),
            };
        }

        private static Material GetMaterial(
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
                    throw new InvalidOperationException("找不到 URP Lit / Standard 着色器。");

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

        // ------------------------------------------------------------------
        // 数据结构
        // ------------------------------------------------------------------

        private sealed class Materials
        {
            public Material Pervious;
            public Material Paving;
            public Material Water;
            public Material Stone;
            public Material Wood;
            public Material Brick;
            public Material BrickDark;
            public Material SteelRed;
            public Material SteelDeck;
            public Material LightGray;
            public Material White;
            public Material WarmGray;
            public Material WarmFacade;
            public Material GlassTeal;
            public Material Green;
            public Material GreenDark;
            public Material Court;
            public Material Marking;
            public Material Solar;
            public Material LaneGlow;
            public Material Glow;
            public Material WarmGlow;
            public Material LampGlow;
            public Material ScreenGlow;
        }

        private readonly struct Footprint
        {
            public readonly string Name;
            public readonly float MinX;
            public readonly float MinZ;
            public readonly float MaxX;
            public readonly float MaxZ;

            public Footprint(string name, float centerX, float centerZ, float width, float depth)
            {
                Name = name;
                MinX = centerX - width * 0.5f;
                MinZ = centerZ - depth * 0.5f;
                MaxX = centerX + width * 0.5f;
                MaxZ = centerZ + depth * 0.5f;
            }

            public bool Overlaps(Footprint other)
            {
                // 允许 0.2m 的贴边，其余视为冲突。
                return MinX < other.MaxX - 0.2f && MaxX > other.MinX + 0.2f &&
                       MinZ < other.MaxZ - 0.2f && MaxZ > other.MinZ + 0.2f;
            }
        }
    }
}
