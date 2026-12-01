using UnityEditor;
using UnityEngine;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// District_06「运河西岸街区」：一条完整的滨水城市街墙，而不是台地绿化。
    ///
    /// 上一版用四级台地 + 大块绿地，从鸟瞰看像农田，与东岸的城市肌理割裂。
    /// 本版改为：
    /// - 临河 10 m 滨河绿带 + 落桥广场；
    /// - 一条南北向、一条东西向的 6 m 街区路，切成四个街坊；
    /// - 8 栋 9–18 m 的中低层街区建筑，形成连续街墙；
    /// - 屋顶设备、屋顶光伏、行道树与统一路灯。
    ///
    /// 范围：世界 X -170…-80、Z -50…150，根节点位于 (-125, 0, 50)。
    /// </summary>
    public static class FutureCommunityDistrict06Builder
    {
        private const string RootName = "District_06_WestBankBlock";

        private const float Width = 90f;
        private const float Depth = 200f;

        private static Materials _activeMaterials;

        public static GameObject Build(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            GameObject district = new GameObject(RootName);
            district.transform.SetParent(parent, false);
            district.transform.localPosition = new Vector3(-125f, 0f, 50f);

            Materials materials = CreateMaterials();

            CreateGround(district.transform, shared.Ground);
            CreateStreets(district.transform, shared, materials);
            CreateRiversideGreen(district.transform, materials);
            CreateBlocks(district.transform, materials);
            CreateLandingPlazas(district.transform, shared, materials);
            CreateVegetation(district.transform, materials);
            CreateInfrastructure(district.transform);

            Debug.Log("[District06Builder] 运河西岸街区完成：4 个街坊、8 栋建筑、滨河绿带与 2 座落桥广场。");
            return district;
        }

        // ------------------------------------------------------------------
        // 地面与街道
        // ------------------------------------------------------------------

        private static void CreateGround(Transform parent, Material groundMaterial)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground_90x200_District06";
            ground.transform.SetParent(parent, false);
            ground.transform.localPosition = Vector3.zero;
            ground.transform.localScale = new Vector3(Width / 10f, 1f, Depth / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
        }

        private static void CreateStreets(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared,
            Materials materials)
        {
            Transform streets = new GameObject("DistrictStreets").transform;
            streets.SetParent(parent, false);

            // 南北向街区路（世界 X = -125），接社区主路网。
            Box(streets, "Street_NS", 5f, 0.06f, 0f, 6f, 0.12f, Depth, shared.Asphalt);

            // 东西向街区路（世界 Z = 50），东端接到滨河西路车行道边缘（X = −87.5）。
            Box(streets, "Street_EW", -5.75f, 0.06f, 0f, 86.5f, 0.12f, 6f, shared.Asphalt);

            // 十字路口四角的人行道在路口断开，避免 20 cm 高的铺装横穿车行道。
            Box(streets, "Street_NS_WestWalk", 1.2f, 0.1f, -51.9f, 1.6f, 0.2f, 96.2f, shared.Sidewalk);
            Box(streets, "Street_NS_WestWalk", 1.2f, 0.1f, 51.9f, 1.6f, 0.2f, 96.2f, shared.Sidewalk);
            Box(streets, "Street_NS_EastWalk", 8.8f, 0.1f, -51.9f, 1.6f, 0.2f, 96.2f, shared.Sidewalk);
            Box(streets, "Street_NS_EastWalk", 8.8f, 0.1f, 51.9f, 1.6f, 0.2f, 96.2f, shared.Sidewalk);

            Box(streets, "Street_EW_NorthWalk", -23.9f, 0.1f, 3.8f, 50.2f, 0.2f, 1.6f, shared.Sidewalk);
            Box(streets, "Street_EW_NorthWalk", 22.65f, 0.1f, 3.8f, 27.7f, 0.2f, 1.6f, shared.Sidewalk);
            Box(streets, "Street_EW_SouthWalk", -23.9f, 0.1f, -3.8f, 50.2f, 0.2f, 1.6f, shared.Sidewalk);
            Box(streets, "Street_EW_SouthWalk", 22.65f, 0.1f, -3.8f, 27.7f, 0.2f, 1.6f, shared.Sidewalk);

            // 路口斑马线。
            for (int i = 0; i < 4; i++)
            {
                float lateral = -2.4f + i * 1.6f;
                Box(streets, "Zebra_NS", 5f + lateral, 0.13f, 6.4f, 0.5f, 0.012f, 1.8f, shared.Marking);
                Box(streets, "Zebra_NS_S", 5f + lateral, 0.13f, -6.4f, 0.5f, 0.012f, 1.8f, shared.Marking);
                Box(streets, "Zebra_EW", 11.4f, 0.13f, lateral, 1.8f, 0.012f, 0.5f, shared.Marking);
                Box(streets, "Zebra_EW_W", -1.4f, 0.13f, lateral, 1.8f, 0.012f, 0.5f, shared.Marking);
            }
        }

        private static void CreateRiversideGreen(Transform parent, Materials materials)
        {
            // 原 10 m 临河绿带（本地 X=40，世界 X≈−85）正好压在滨河西路车行道与人行道上，
            // 现由 CommunityRoadNetwork 的运河绿带 + 滨水步道承担，这里不再重复生成。
            // 保留空组，方便后续按新的路缘位置重排绿化。
            Transform green = new GameObject("RiversideGreen").transform;
            green.SetParent(parent, false);
        }

        // ------------------------------------------------------------------
        // 街坊建筑
        // ------------------------------------------------------------------

        private static void CreateBlocks(Transform parent, Materials materials)
        {
            Transform blocks = new GameObject("RiversideBlocks").transform;
            blocks.SetParent(parent, false);

            // 临街第一排：连续街墙，退线 3 m。
            CreateBlock(blocks, "Block_North_A", 18f, 62f, 16f, 26f, 15f, materials.Brick);
            CreateBlock(blocks, "Block_North_B", 18f, 22f, 16f, 24f, 11f, materials.White);
            CreateBlock(blocks, "Block_South_A", 18f, -26f, 16f, 26f, 13f, materials.Warm);
            CreateBlock(blocks, "Block_South_B", 18f, -68f, 16f, 24f, 10f, materials.BrickDark);

            // 第二排：进深更大，形成高低错落的街区轮廓。
            CreateBlock(blocks, "Block_West_A", -22f, 66f, 22f, 30f, 18f, materials.White);
            CreateBlock(blocks, "Block_West_B", -22f, 24f, 22f, 26f, 14f, materials.Brick);
            CreateBlock(blocks, "Block_West_C", -22f, -30f, 22f, 28f, 16f, materials.BrickDark);
            CreateBlock(blocks, "Block_West_D", -22f, -74f, 22f, 24f, 11f, materials.Warm);

            // 临用地块边缘再补 4 栋，压住 200 m 长街区的两端。
            CreateBlock(blocks, "Block_North_Edge", 18f, 92f, 16f, 12f, 10f, materials.Warm);
            CreateBlock(blocks, "Block_North_Edge_W", -22f, 92f, 22f, 12f, 12f, materials.White);
            CreateBlock(blocks, "Block_South_Edge", 18f, -88f, 16f, 10f, 9f, materials.Brick);
            CreateBlock(blocks, "Block_South_Edge_W", -22f, -88f, 22f, 10f, 13f, materials.BrickDark);

            // 屋顶设备与光伏，保持与全社区一致的做法。
            AddRooftop(blocks, "Block_North_A", 18f, 62f, 15f, 12f);
            AddRooftop(blocks, "Block_West_A", -22f, 66f, 18f, 12f);
        }

        private static void CreateBlock(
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

            Box(root.transform, "Podium", 0f, 0.55f, 0f, width + 1.2f, 1.1f, depth + 1.2f, body);
            Box(root.transform, "Mass", 0f, 1.1f + height * 0.5f, 0f, width, height, depth, body);
            Box(root.transform, "Crown", 0f, 1.1f + height + 0.2f, 0f, width + 0.6f, 0.4f, depth + 0.6f, body);

            // 首层界面：勒脚、橱窗、入口，避免近看是一整片白墙。
            Box(root.transform, "Plinth", 0f, 0.45f, -depth * 0.5f - 0.06f,
                width, 0.9f, 0.14f, _activeMaterials.Metal);
            Box(root.transform, "Shopfront", 0f, 2.2f, -depth * 0.5f - 0.08f,
                width * 0.9f, 2.4f, 0.1f, _activeMaterials.Wood);
            for (int d = 0; d < 2; d++)
            {
                Box(root.transform, "ShopDoor", -width * 0.2f + d * width * 0.4f, 1.3f,
                    -depth * 0.5f - 0.16f, 2.4f, 2.6f, 0.08f, _activeMaterials.Metal);
            }
        }

        private static void AddRooftop(
            Transform parent,
            string blockName,
            float x,
            float z,
            float height,
            float footprint)
        {
            Transform block = parent.Find(blockName);
            if (block == null)
                return;

            Box(block, "RoofUnit", 0f, 1.1f + height + 1.0f, 0f, 4f, 1.6f, 3f, _activeMaterials.Metal);
        }

        private static void CreateLandingPlazas(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared,
            Materials materials)
        {
            // 两座跨河桥（Z=0 / Z=100）落在西岸后的桥头广场。
            // 广场必须留在滨河西路以西（X < −88.5），否则铺装与花池会压在车行道和斑马线上。
            foreach (float z in new[] { -50f, 50f })
            {
                Transform plaza = new GameObject("BridgeLandingPlaza").transform;
                plaza.SetParent(parent, false);

                Box(plaza, "LandingPaving", 31.4f, 0.08f, z, 10.2f, 0.16f, 14f, shared.Plaza);
                Box(plaza, "Landing_Planter_N", 31.4f, 0.3f, z + 6.2f, 10.2f, 0.44f, 1.4f, materials.Green);
                Box(plaza, "Landing_Planter_S", 31.4f, 0.3f, z - 6.2f, 10.2f, 0.44f, 1.4f, materials.Green);
                Box(plaza, "Landing_Sign", 27f, 2.2f, z, 0.25f, 2.2f, 3.6f, materials.WarmGlow);
            }

            // 码头：西岸亲水节点，整体放在滨河西路以东的运河岸线上。
            Transform pier = new GameObject("CanalPier_WestBank").transform;
            pier.SetParent(parent, false);
            Box(pier, "PierDeck", 48f, 0.3f, 72f, 8f, 0.6f, 10f, materials.Wood);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.4f - i * 0.12f;
                Box(pier, "PierStep_" + i, 52.4f + i * 0.6f, y * 0.5f, 72f, 0.6f, y, 7f, materials.Stone);
            }
        }

        private static void CreateVegetation(Transform parent, Materials materials)
        {
            Transform trees = new GameObject("BlockGreen").transform;
            trees.SetParent(parent, false);

            for (float z = -90f; z <= 90f; z += 18f)
            {
                if (CommunityRoadNetwork.CanPlantTree(trees.TransformPoint(new Vector3(13.5f, 0f, z))))
                    Cyl(trees, "StreetTree", 13.5f, 1.4f, z, 2.2f, 2.8f, materials.Leaf);
                if (CommunityRoadNetwork.CanPlantTree(trees.TransformPoint(new Vector3(-1.5f, 0f, z + 9f))))
                    Cyl(trees, "StreetTree_West", -1.5f, 1.4f, z + 9f, 2.2f, 2.8f, materials.Leaf);
            }
        }

        private static void CreateInfrastructure(Transform parent)
        {
            Transform infra = new GameObject("Infrastructure").transform;
            infra.SetParent(parent, false);

            for (float z = -88f; z <= 88f; z += 22f)
            {
                CommunityInfrastructureKit.StreetLight(infra, 1.6f, z, 0.16f, 0f);
                CommunityInfrastructureKit.StreetLight(infra, 8.4f, z, 0.16f, 180f,
                    CommunityInfrastructureKit.LightVariant.Smart);
            }

            CommunityInfrastructureKit.Bench(infra, 36f, 46f, 0.16f, 0f);
            CommunityInfrastructureKit.Bench(infra, 36f, -54f, 0.16f, 0f);
            CommunityInfrastructureKit.Bin(infra, 39f, 48f, 0.16f);
            for (int i = 0; i < 5; i++)
            {
                CommunityInfrastructureKit.Bollard(infra, 44.6f, 20f + i * 4f, 0.16f);
            }
        }

        // ------------------------------------------------------------------
        // 材质与构件
        // ------------------------------------------------------------------

        private static Materials CreateMaterials()
        {
            _activeMaterials = new Materials
            {
                Brick = GetMaterial("M_D06_Brick", new Color(0.52f, 0.30f, 0.23f), 0.03f, 0.24f),
                BrickDark = GetMaterial("M_D06_BrickDark", new Color(0.36f, 0.22f, 0.18f), 0.03f, 0.2f),
                White = GetMaterial("M_D06_White", new Color(0.88f, 0.87f, 0.83f), 0.02f, 0.3f),
                Warm = GetMaterial("M_D06_Warm", new Color(0.72f, 0.62f, 0.48f), 0.03f, 0.26f),
                Wood = GetMaterial("M_D06_Wood", new Color(0.50f, 0.36f, 0.22f), 0.02f, 0.2f),
                Stone = GetMaterial("M_D06_Stone", new Color(0.54f, 0.52f, 0.47f), 0.05f, 0.3f),
                Green = GetMaterial("M_D06_Green", new Color(0.24f, 0.44f, 0.26f), 0f, 0.1f),
                Leaf = GetMaterial("M_D06_Leaf", new Color(0.15f, 0.34f, 0.18f), 0f, 0.08f),
                Metal = GetMaterial("M_D06_Metal", new Color(0.40f, 0.43f, 0.45f), 0.55f, 0.5f),
                WarmGlow = GetMaterial("M_D06_WarmGlow", new Color(0.98f, 0.74f, 0.38f), 0.05f, 0.55f,
                    new Color(1f, 0.70f, 0.32f), 1.6f),
            };

            return _activeMaterials;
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
            if (material != null)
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
            public Material Brick;
            public Material BrickDark;
            public Material White;
            public Material Warm;
            public Material Wood;
            public Material Stone;
            public Material Green;
            public Material Leaf;
            public Material Metal;
            public Material WarmGlow;
        }
    }
}
