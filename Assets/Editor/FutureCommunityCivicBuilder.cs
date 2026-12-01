using UnityEditor;
using UnityEngine;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 社区级公共服务设施：District_09 教育园区与 District_10 体育中心。
    ///
    /// 补齐未来社区"教育 + 健康 + 体育"三大场景的大地块：
    /// - 学校：120 × 120 m，教学楼、实验楼、报告厅、食堂、200 m 田径场；
    /// - 体育中心：110 × 90 m，体育馆、训练馆、室外球场与健身广场。
    ///
    /// 两处均通过新增的支路接入社区主路网（东环路 / 滨河东路）。
    /// </summary>
    public static class FutureCommunityCivicBuilder
    {
        // ------------------------------------------------------------------
        // District_09 教育园区
        // ------------------------------------------------------------------

        public static GameObject BuildSchool(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            GameObject district = new GameObject("District_09_SchoolCampus");
            district.transform.SetParent(parent, false);
            district.transform.localPosition = new Vector3(230f, 0f, 240f);

            Materials materials = CreateMaterials();

            CreateGround(district.transform, shared.Ground, "Ground_140x170_District09", 140f, 170f);
            // 校门路向西接到东环路（X=158），从西侧围墙的车行门进入校园。
            CreateAccessRoad(district.transform, shared, -1.5f, -75f, 140f, 8f, true);

            // 校园围墙：南侧 24 m 人行校门，西侧 8 m 车行门（对应校门路）。
            // 西侧退到 X = 163（本地 −67），给东环路东侧人行道让出净宽。
            float gateHalf = 12f;
            CommunityInfrastructureKit.FenceLine(district.transform, -67f, -84f, -gateHalf, -84f, 0.16f);
            CommunityInfrastructureKit.FenceLine(district.transform, gateHalf, -84f, 69f, -84f, 0.16f);
            CommunityInfrastructureKit.GatePosts(district.transform, -gateHalf, -84f, gateHalf, -84f, 0.16f);
            CommunityInfrastructureKit.FenceLine(district.transform, -67f, 84f, 69f, 84f, 0.16f);
            CommunityInfrastructureKit.FenceLine(district.transform, 69f, -84f, 69f, 84f, 0.16f);
            // 西侧：在 z = -79…-71（校门路范围内）留 8 m 车行门。
            CommunityInfrastructureKit.FenceLine(district.transform, -67f, -84f, -67f, -79f, 0.16f);
            CommunityInfrastructureKit.FenceLine(district.transform, -67f, -71f, -67f, 84f, 0.16f);
            CommunityInfrastructureKit.GatePosts(district.transform, -67f, -79f, -67f, -71f, 0.16f);

            // 教学区：两栋教学楼呈 L 形围合入口广场。
            CreateBlock(district.transform, "TeachingBuilding_A", -14f, 26f, 62f, 16f, 16f, materials, shared);
            CreateBlock(district.transform, "TeachingBuilding_B", 30f, 40f, 18f, 42f, 14f, materials, shared);
            // 实验楼与报告厅。
            CreateBlock(district.transform, "Laboratory", -40f, 6f, 22f, 20f, 14f, materials, shared);
            CreateBlock(district.transform, "LectureHall", 6f, 4f, 26f, 18f, 12f, materials, shared);
            // 食堂与风雨操场。
            CreateBlock(district.transform, "Canteen", 40f, 4f, 20f, 18f, 10f, materials, shared);
            // 图书馆、宿舍与风雨操场，补齐校园功能。
            CreateBlock(district.transform, "Library", -46f, 45f, 18f, 12f, 12f, materials, shared);
            CreateBlock(district.transform, "Dormitory", 48f, 22f, 16f, 14f, 16f, materials, shared);
            CreateBlock(district.transform, "CoveredSportsHall", 40f, -30f, 22f, 18f, 12f, materials, shared);
            // 北侧补充艺术楼与第二宿舍，把 170 m 进深的校园填满。
            CreateBlock(district.transform, "ArtsBuilding", 16f, 72f, 26f, 12f, 14f, materials, shared);
            CreateBlock(district.transform, "Dormitory_B", -30f, 70f, 40f, 14f, 16f, materials, shared);

            // 200 m 田径场（南移，避开实验楼、报告厅与风雨操场）。
            CreateTrack(district.transform, -18f, -38f, 88f, 52f, materials);

            // 入口广场与校门（贴近南侧围墙）。
            Box(district.transform, "EntryPlaza", 0f, 0.1f, -81.25f, 44f, 0.2f, 4.5f, shared.Plaza);
            Box(district.transform, "GatePillar_W", -8f, 2.2f, -83f, 1.2f, 4.4f, 1.2f, materials.Brick);
            Box(district.transform, "GatePillar_E", 8f, 2.2f, -83f, 1.2f, 4.4f, 1.2f, materials.Brick);
            Box(district.transform, "GateBeam", 0f, 4.6f, -83f, 18f, 0.6f, 0.8f, materials.Metal);

            // 室外球场（避开食堂与前广场）。
            Box(district.transform, "OutdoorCourt", 44f, 0.12f, -12f, 14f, 0.24f, 10f, materials.Court);

            CreateTrees(district.transform, materials);
            CreateInfrastructure(district.transform, shared);

            Debug.Log("[Civic] District_09 教育园区完成：教学/实验/报告厅/食堂 + 200 m 田径场。");
            return district;
        }

        private static void CreateTrack(
            Transform parent,
            float x,
            float z,
            float width,
            float depth,
            Materials materials)
        {
            Transform track = new GameObject("AthleticField").transform;
            track.SetParent(parent, false);

            // 标准 200 m 环形跑道：直道 42.5 m × 2，半圆半径 18.3 m，6 条道。
            // 沿跑道中心线均匀取样后逐段连接，保证环道闭合、无错缝。
            const float straight = 42.5f;
            const float radius = 18.3f;
            const float laneWidth = 7.2f;

            System.Collections.Generic.List<Vector2> ring = new System.Collections.Generic.List<Vector2>();
            int straightSteps = 8;
            int arcSteps = 8;

            // 北直道：从左到右。
            for (int i = 0; i < straightSteps; i++)
            {
                float t = i / (float)straightSteps;
                ring.Add(new Vector2(-straight * 0.5f + straight * t, radius));
            }
            // 东半圆：90° → -90°。
            for (int i = 0; i <= arcSteps; i++)
            {
                float a = Mathf.PI * 0.5f - Mathf.PI * i / arcSteps;
                ring.Add(new Vector2(straight * 0.5f + Mathf.Cos(a) * radius, Mathf.Sin(a) * radius));
            }
            // 南直道：从右到左。
            for (int i = 0; i < straightSteps; i++)
            {
                float t = i / (float)straightSteps;
                ring.Add(new Vector2(straight * 0.5f - straight * t, -radius));
            }
            // 西半圆：-90° → -270°。
            for (int i = 0; i <= arcSteps; i++)
            {
                float a = -Mathf.PI * 0.5f - Mathf.PI * i / arcSteps;
                ring.Add(new Vector2(-straight * 0.5f + Mathf.Cos(a) * radius, Mathf.Sin(a) * radius));
            }

            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 p0 = ring[i];
                Vector2 p1 = ring[(i + 1) % ring.Count];
                Vector2 mid = (p0 + p1) * 0.5f;
                Vector2 dir = p1 - p0;
                float length = dir.magnitude;

                GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seg.name = "Track_Segment";
                seg.transform.SetParent(track, false);
                seg.transform.localPosition = new Vector3(x + mid.x, 0.08f, z + mid.y);
                seg.transform.localRotation = Quaternion.LookRotation(
                    new Vector3(dir.x, 0f, dir.y).normalized, Vector3.up);
                seg.transform.localScale = new Vector3(laneWidth, 0.16f, length + 0.25f);
                seg.GetComponent<Renderer>().sharedMaterial = materials.Track;
            }

            // 内场草坪与足球场（内场按跑道内缘收进）。
            float infieldRadius = radius - laneWidth * 0.5f;
            Box(track, "Track_Infield", x, 0.1f, z, straight, 0.2f, infieldRadius * 2f, materials.Green);
            Box(track, "FootballPitch", x, 0.14f, z, straight - 2f, 0.28f, 26f, materials.GreenDark);
            Box(track, "FootballLine_N", x, 0.29f, z + 9f, straight - 5f, 0.02f, 0.2f, materials.Line);
            Box(track, "FootballLine_S", x, 0.29f, z - 9f, straight - 5f, 0.02f, 0.2f, materials.Line);

            // 看台（南侧，位于跑道外缘之外）。
            Box(track, "Grandstand", x, 1.2f, z - radius - laneWidth * 0.5f - 3.2f,
                width * 0.55f, 2.4f, 5f, materials.Concrete);
        }

        // ------------------------------------------------------------------
        // District_10 体育中心
        // ------------------------------------------------------------------

        public static GameObject BuildSportsCenter(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            GameObject district = new GameObject("District_10_SportsCenter");
            district.transform.SetParent(parent, false);
            district.transform.localPosition = new Vector3(-105f, 0f, -105f);

            Materials materials = CreateMaterials();

            CreateGround(district.transform, shared.Ground, "Ground_110x90_District10", 110f, 90f);
            // 接入路只做到北门外的南环路，不再向北穿过 D06 街区与体育馆。
            CreateAccessRoad(district.transform, shared, 0f, 43.5f, 7f, 9f, false);

            // 体育中心围墙：北侧留 12 m 主入口，并在滨河西路穿过处再留 8 m 缺口（原围墙横跨车道）。
            float north = 44f;
            CommunityInfrastructureKit.FenceLine(district.transform, -54f, -north, 16.5f, -north, 0.16f);
            CommunityInfrastructureKit.FenceLine(district.transform, 24.5f, -north, 54f, -north, 0.16f);
            CommunityInfrastructureKit.FenceLine(district.transform, -54f, north, -6f, north, 0.16f);
            CommunityInfrastructureKit.FenceLine(district.transform, 6f, north, 16.5f, north, 0.16f);
            CommunityInfrastructureKit.FenceLine(district.transform, 24.5f, north, 54f, north, 0.16f);
            CommunityInfrastructureKit.GatePosts(district.transform, -6f, north, 6f, north, 0.16f);
            CommunityInfrastructureKit.FenceLine(district.transform, -54f, -north, -54f, north, 0.16f);
            CommunityInfrastructureKit.FenceLine(district.transform, 54f, -north, 54f, north, 0.16f);

            // 主体育馆：大跨度方盒 + 弧形（三段折面）屋面 + 入口雨棚。
            GameObject arena = CreateBlock(district.transform, "IndoorArena", -16f, 12f, 56f, 40f, 22f, materials, shared);
            Box(arena.transform, "ArenaRoof_A", 0f, 23f, -9f, 58f, 0.6f, 22f,
                materials.Metal);
            Box(arena.transform, "ArenaRoof_B", 0f, 23f, 10f, 58f, 0.6f, 20f, materials.Metal);
            Box(arena.transform, "ArenaCanopy", 0f, 7f, -21f, 30f, 0.5f, 6f, materials.Metal);
            Box(arena.transform, "ArenaSign", 0f, 18f, -20.6f, 22f, 3f, 0.3f, materials.Glow);

            // 训练馆。
            CreateBlock(district.transform, "TrainingHall", 40f, 24f, 24f, 20f, 12f, materials, shared);
            // 室外球场群：整体放在滨河西路以东，避免压占车行道。
            Box(district.transform, "OutdoorCourt_A", 40f, 0.12f, -12f, 20f, 0.24f, 18f, materials.Court);
            Box(district.transform, "OutdoorCourt_B", 40f, 0.12f, -32f, 20f, 0.24f, 18f, materials.Court);
            // 健身广场与停车。
            Box(district.transform, "FitnessPlaza", -16f, 0.1f, -36f, 48f, 0.2f, 20f, shared.Plaza);
            Box(district.transform, "ParkingLot", -40f, 0.08f, 30f, 24f, 0.16f, 20f, materials.Concrete);

            CreateTrees(district.transform, materials);
            CreateInfrastructure(district.transform, shared);

            Debug.Log("[Civic] District_10 体育中心完成：体育馆 56×40×22、训练馆、室外球场。");
            return district;
        }

        // ------------------------------------------------------------------
        // 公共构件
        // ------------------------------------------------------------------

        private static GameObject CreateBlock(
            Transform parent,
            string name,
            float x,
            float z,
            float width,
            float depth,
            float height,
            Materials materials,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(x, 0f, z);

            Box(root.transform, "Podium", 0f, 0.6f, 0f, width + 1.6f, 1.2f, depth + 1.6f, materials.Concrete);
            Box(root.transform, "Mass", 0f, 1.2f + height * 0.5f, 0f, width, height, depth, materials.White);
            Box(root.transform, "GlassBand", 0f, 1.2f + height * 0.55f, 0f, width + 0.12f, 2.8f, depth + 0.12f,
                materials.Glass);
            Box(root.transform, "Crown", 0f, 1.2f + height + 0.25f, 0f, width + 0.8f, 0.5f, depth + 0.8f,
                materials.Metal);
            return root;
        }

        private static void CreateAccessRoad(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared,
            float x,
            float z,
            float length,
            float width,
            bool alongX)
        {
            // 每个片区自带一条接入主路网的支路，避免"设施没有车行入口"。
            if (alongX)
            {
                Box(parent, "AccessRoad", x, 0.06f, z, length, 0.12f, width, shared.Asphalt);
                Box(parent, "AccessWalk_N", x, 0.1f, z + width * 0.5f + 0.9f, length, 0.2f, 1.6f, shared.Sidewalk);
                Box(parent, "AccessWalk_S", x, 0.1f, z - width * 0.5f - 0.9f, length, 0.2f, 1.6f, shared.Sidewalk);
            }
            else
            {
                Box(parent, "AccessRoad", x, 0.06f, z, width, 0.12f, length, shared.Asphalt);
                Box(parent, "AccessWalk_W", x - width * 0.5f - 0.9f, 0.1f, z, 1.6f, 0.2f, length, shared.Sidewalk);
                Box(parent, "AccessWalk_E", x + width * 0.5f + 0.9f, 0.1f, z, 1.6f, 0.2f, length, shared.Sidewalk);
            }
        }

        private static void CreateTrees(Transform parent, Materials materials)
        {
            Transform trees = new GameObject("CampusGreen").transform;
            trees.SetParent(parent, false);

            // 北侧行道树。
            for (float x = -60f; x <= 60f; x += 12f)
            {
                if (CommunityRoadNetwork.CanPlantTree(trees.TransformPoint(new Vector3(x, 0f, 52f))))
                    Cyl(trees, "Tree", x, 1.5f, 52f, 2.6f, 3f, materials.Leaf);
            }

            // 东西两侧树列，避开田径场与建筑。
            for (float z = -70f; z <= 40f; z += 14f)
            {
                if (CommunityRoadNetwork.CanPlantTree(trees.TransformPoint(new Vector3(-64f, 0f, z))))
                    Cyl(trees, "Tree", -64f, 1.5f, z, 2.6f, 3f, materials.Leaf);
                if (CommunityRoadNetwork.CanPlantTree(trees.TransformPoint(new Vector3(64f, 0f, z))))
                    Cyl(trees, "Tree", 64f, 1.5f, z, 2.6f, 3f, materials.Leaf);
            }
        }

        private static void CreateInfrastructure(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            Transform infra = new GameObject("Infrastructure").transform;
            infra.SetParent(parent, false);

            for (float x = -44f; x <= 44f; x += 22f)
            {
                CommunityInfrastructureKit.StreetLight(infra, x, 44f, 0.16f, 90f);
                CommunityInfrastructureKit.StreetLight(infra, x, -44f, 0.16f, -90f);
            }

            CommunityInfrastructureKit.Bench(infra, -6f, 44f, 0.16f, 180f);
            CommunityInfrastructureKit.Bin(infra, 2f, 44f, 0.16f);
        }

        // ------------------------------------------------------------------
        // 材质与构件
        // ------------------------------------------------------------------

        private static Materials CreateMaterials()
        {
            return new Materials
            {
                White = GetMaterial("M_Civic_White", new Color(0.89f, 0.89f, 0.86f), 0.02f, 0.3f),
                Glass = GetMaterial("M_Civic_Glass", new Color(0.18f, 0.40f, 0.48f), 0.35f, 0.86f),
                Metal = GetMaterial("M_Civic_Metal", new Color(0.55f, 0.58f, 0.60f), 0.55f, 0.5f),
                Concrete = GetMaterial("M_Civic_Concrete", new Color(0.62f, 0.62f, 0.60f), 0.05f, 0.35f),
                Brick = GetMaterial("M_Civic_Brick", new Color(0.55f, 0.30f, 0.24f), 0.03f, 0.24f),
                Green = GetMaterial("M_Civic_Green", new Color(0.26f, 0.45f, 0.27f), 0f, 0.1f),
                GreenDark = GetMaterial("M_Civic_GreenDark", new Color(0.16f, 0.36f, 0.20f), 0f, 0.1f),
                Track = GetMaterial("M_Civic_Track", new Color(0.55f, 0.22f, 0.18f), 0.02f, 0.3f),
                Line = GetMaterial("M_Civic_Line", new Color(0.92f, 0.92f, 0.88f), 0f, 0.3f),
                Court = GetMaterial("M_Civic_Court", new Color(0.16f, 0.40f, 0.36f), 0.04f, 0.28f),
                Leaf = GetMaterial("M_Civic_Leaf", new Color(0.15f, 0.34f, 0.18f), 0f, 0.08f),
                Glow = GetMaterial("M_Civic_Glow", new Color(0.05f, 0.72f, 0.86f), 0.1f, 0.65f,
                    new Color(0.06f, 0.82f, 0.98f), 2.2f),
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
            string assetPath = FutureCommunityBlockoutBuilder.MaterialFolder + "/" + materialName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);

            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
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

        private static void CreateGround(
            Transform parent,
            Material groundMaterial,
            string name,
            float width,
            float depth)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = name;
            ground.transform.SetParent(parent, false);
            ground.transform.localPosition = Vector3.zero;
            ground.transform.localScale = new Vector3(width / 10f, 1f, depth / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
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
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(width, height, depth);
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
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
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        private sealed class Materials
        {
            public Material White;
            public Material Glass;
            public Material Metal;
            public Material Concrete;
            public Material Brick;
            public Material Green;
            public Material GreenDark;
            public Material Track;
            public Material Line;
            public Material Court;
            public Material Leaf;
            public Material Glow;
        }
    }
}
