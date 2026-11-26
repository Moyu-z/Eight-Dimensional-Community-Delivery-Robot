using UnityEditor;
using UnityEngine;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// District_06「运河西岸文创街区」：运河水岸的台地式文创街区。
    ///
    /// 通过四级台地（滨河步道 → 文创街 → 第二台地 → 山麓台地）制造高差变化，
    /// 与东岸的 District_04 共同构成"一河两岸"的社区结构。
    ///
    /// 范围：世界 X -170…-80、Z -50…150，根节点位于 (-125, 0, 50)。
    /// </summary>
    public static class FutureCommunityDistrict06Builder
    {
        private const string RootName = "District_06_WestBankCreative";

        private const float Width = 90f;
        private const float Depth = 200f;

        // 四级台地标高与西侧边界（局部 X）。
        private static readonly float[] TerraceHeights = { 0.14f, 0.95f, 1.75f, 2.55f };
        private static readonly float[] TerraceEdges = { 33f, 12f, -12f, -45f };

        public static GameObject Build(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            GameObject district = new GameObject(RootName);
            district.transform.SetParent(parent, false);
            district.transform.localPosition = new Vector3(-125f, 0f, 50f);

            Materials materials = CreateMaterials();

            CreateGround(district.transform, shared.Ground);
            CreateTerraces(district.transform, materials);
            CreateCreativeBlocks(district.transform, materials);
            CreateLandingPlaza(district.transform, materials);
            CreatePier(district.transform, materials);
            CreateVegetation(district.transform, materials);
            CreateInfrastructure(district.transform);

            Debug.Log("[District06Builder] 运河西岸文创街区完成：四级台地、3 组文创建筑、码头与滨河步道。");
            return district;
        }

        // ------------------------------------------------------------------
        // 台地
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

        private static void CreateTerraces(Transform parent, Materials materials)
        {
            Transform terraces = new GameObject("Terraces").transform;
            terraces.SetParent(parent, false);

            // 台地顶面：从东（河岸）到西逐级抬高。
            float[] widths = { 12f, 21f, 24f, 33f };
            for (int i = 0; i < 4; i++)
            {
                float edge = TerraceEdges[i];
                float width = widths[i];
                float centerX = edge - width * 0.5f;
                Box(terraces, "Terrace_" + i, centerX, TerraceHeights[i] * 0.5f, 0f,
                    width, TerraceHeights[i], Depth,
                    i == 0 ? materials.Paving : materials.TerraceGreen);
            }

            // 台地之间的挡土墙，顶部略高于上一级台地。
            for (int i = 0; i < 3; i++)
            {
                float height = TerraceHeights[i + 1] - TerraceHeights[i] + 0.35f;
                Box(terraces, "RetainingWall_" + i, TerraceEdges[i], TerraceHeights[i + 1] + 0.05f, 0f,
                    0.9f, height, Depth, materials.Stone);
            }

            // 三组台阶，从滨河步道上到山麓台地。
            float[] stairZ = { -60f, 0f, 60f };
            foreach (float z in stairZ)
            {
                for (int level = 0; level < 3; level++)
                {
                    float fromY = TerraceHeights[level];
                    float toY = TerraceHeights[level + 1];
                    float x0 = TerraceEdges[level];
                    int steps = 3;
                    for (int s = 0; s < steps; s++)
                    {
                        float t = (s + 1f) / steps;
                        float y = Mathf.Lerp(fromY, toY, t);
                        Box(terraces, "Stair_" + level + "_" + s,
                            x0 - 0.45f - s * 0.9f, y * 0.5f, z,
                            0.9f, y, 4.2f, materials.Stone);
                    }
                }
            }

            // 横向步道与绿化，打断 200 m 长的台地条带，避免看起来像四条大斜坡。
            float[] crossZ = { -80f, -30f, 30f, 80f };
            foreach (float z in crossZ)
            {
                for (int i = 0; i < 4; i++)
                {
                    float centerX = TerraceEdges[i] - widths[i] * 0.5f;
                    Box(terraces, "CrossPath", centerX, TerraceHeights[i] + 0.04f, z,
                        widths[i], 0.08f, 5f, materials.Stone);
                }
            }

            // 台地边缘的绿带与花池。
            for (int i = 1; i < 4; i++)
            {
                for (float z = -92f; z <= 92f; z += 14f)
                {
                    Box(terraces, "TerraceGreen", TerraceEdges[i] + 1.4f,
                        TerraceHeights[i] + 0.18f, z, 2.0f, 0.36f, 6f, materials.Green);
                }
            }

            // 滨河栏杆。
            for (float z = -96f; z <= 96f; z += 8f)
            {
                Box(terraces, "Railing_Post", 44.4f, 0.95f, z, 0.14f, 1.6f, 0.14f, materials.Metal);
            }
            Box(terraces, "Railing_Top", 44.4f, 1.72f, 0f, 0.12f, 0.12f, Depth - 4f, materials.Metal);
        }

        // ------------------------------------------------------------------
        // 建筑与场地
        // ------------------------------------------------------------------

        private static void CreateCreativeBlocks(Transform parent, Materials materials)
        {
            Transform blocks = new GameObject("CreativeBlocks").transform;
            blocks.SetParent(parent, false);

            // 文创 A：砖红体量 + 玻璃带，落在第二台地。
            CreateMass(blocks, "CreativeBlock_A", -2f, 5f, 24f, 16f, 12f, TerraceHeights[2], materials.Brick);
            // 文创 B：白色体量 + 木色格栅，落在山麓台地。
            CreateMass(blocks, "CreativeBlock_B", -27f, 58f, 20f, 14f, 9f, TerraceHeights[3], materials.White);
            // 文创 C：钢结构厂房改造，保留大跨度屋面。
            GameObject blockC = CreateMass(blocks, "CreativeBlock_C", -27f, -62f, 22f, 14f, 8f, TerraceHeights[3], materials.BrickDark);
            Box(blockC.transform, "SawtoothRoof_A", 0f, 8.6f, -3.4f, 22.5f, 0.35f, 7.2f, materials.Metal);
            Box(blockC.transform, "SawtoothRoof_B", 0f, 8.6f, 3.4f, 22.5f, 0.35f, 7.2f, materials.Metal);

            // 补充体量：让 200 m 长的滨水带保持连续街墙，而不是空台地。
            CreateMass(blocks, "CreativeBlock_D", -2f, -40f, 16f, 12f, 8f, TerraceHeights[2], materials.BrickDark);
            CreateMass(blocks, "CreativeBlock_E", -27f, 20f, 18f, 12f, 10f, TerraceHeights[3], materials.Wood);
            CreateMass(blocks, "CreativeBlock_F", -2f, 62f, 14f, 10f, 7f, TerraceHeights[2], materials.White);

            // 小体量商业：滨河第一排的咖啡/书店盒子。
            for (int i = 0; i < 3; i++)
            {
                CreateMass(blocks, "RiversideKiosk_" + i, 30f, -50f + i * 44f, 8f, 6f, 4.5f, TerraceHeights[0], materials.Wood);
            }
        }

        private static GameObject CreateMass(
            Transform parent,
            string name,
            float x,
            float z,
            float width,
            float depth,
            float height,
            float ground,
            Material body)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(x, 0f, z);

            Box(root.transform, "Podium", 0f, ground + 0.35f, 0f, width + 1.4f, 0.7f, depth + 1.4f, body);
            Box(root.transform, "Mass", 0f, ground + 0.7f + height * 0.5f, 0f, width, height, depth, body);
            Box(root.transform, "Crown", 0f, ground + 0.7f + height + 0.2f, 0f, width + 0.5f, 0.4f, depth + 0.5f, body);

            return root;
        }

        private static void CreateLandingPlaza(Transform parent, Materials materials)
        {
            // 运河桥落桥广场：从 District_04 过桥后进入的第一处公共空间。
            Transform plaza = new GameObject("BridgeLandingPlaza").transform;
            plaza.SetParent(parent, false);

            Box(plaza, "Landing_Paving", 37f, TerraceHeights[0] + 0.02f, 50f, 16f, 0.12f, 18f, materials.Paving);
            Box(plaza, "Landing_Planter_North", 37f, TerraceHeights[0] + 0.35f, 41f, 16f, 0.7f, 1.6f, materials.Green);
            Box(plaza, "Landing_Planter_South", 37f, TerraceHeights[0] + 0.35f, 59f, 16f, 0.7f, 1.6f, materials.Green);
            Box(plaza, "Landing_Sign", 44.2f, 2.4f, 50f, 0.3f, 2.4f, 4f, materials.WarmGlow);
        }

        private static void CreatePier(Transform parent, Materials materials)
        {
            Transform pier = new GameObject("CanalPier_WestBank").transform;
            pier.SetParent(parent, false);

            Box(pier, "Pier_Deck", 41f, 0.35f, -20f, 9f, 0.7f, 12f, materials.Wood);
            for (int i = 0; i < 2; i++)
            {
                Box(pier, "Pier_Bollard_" + i, 45.2f, 1.0f, -24f + i * 8f, 0.4f, 0.7f, 0.4f, materials.Metal);
            }
            // 亲水台阶。
            for (int i = 0; i < 3; i++)
            {
                float y = 0.45f - i * 0.13f;
                Box(pier, "Pier_Step_" + i, 45.6f + i * 0.6f, y * 0.5f, -20f, 0.6f, y, 8f, materials.Stone);
            }
        }

        private static void CreateVegetation(Transform parent, Materials materials)
        {
            Transform green = new GameObject("WestBankGreen").transform;
            green.SetParent(parent, false);

            // 滨河行道树。
            for (float z = -92f; z <= 92f; z += 12f)
            {
                Cyl(green, "RiversideTree", 40f, TerraceHeights[0] + 1.4f, z, 2.2f, 2.8f, materials.Leaf);
            }

            // 台地绿化带。
            for (float z = -88f; z <= 88f; z += 16f)
            {
                Cyl(green, "TerraceTree", -36f, TerraceHeights[3] + 1.6f, z, 2.8f, 3.2f, materials.Leaf);
                Cyl(green, "TerraceTree_Mid", 20f, TerraceHeights[1] + 1.6f, z + 8f, 2.4f, 3.0f, materials.Leaf);
                Cyl(green, "TerraceTree_Upper", -5f, TerraceHeights[2] + 1.6f, z + 4f, 2.4f, 3.0f, materials.Leaf);
            }
        }

        private static void CreateInfrastructure(Transform parent)
        {
            Transform infra = new GameObject("Infrastructure").transform;
            infra.SetParent(parent, false);

            // 台地路灯：统一杆型，灯臂朝向河岸。
            for (float z = -80f; z <= 80f; z += 20f)
            {
                CommunityInfrastructureKit.StreetLight(infra, 13.5f, z, TerraceHeights[1], 180f);
                CommunityInfrastructureKit.StreetLight(infra, -10.5f, z, TerraceHeights[2], 180f,
                    CommunityInfrastructureKit.LightVariant.Smart);
            }

            // 落桥广场人流节点。
            for (int i = 0; i < 2; i++)
            {
                CommunityInfrastructureKit.StreetLight(infra, 36f, 42f + i * 16f, TerraceHeights[0], 90f);
                CommunityInfrastructureKit.Bench(infra, 33f, 46f + i * 10f, TerraceHeights[0], 90f);
            }

            CommunityInfrastructureKit.Bin(infra, 40f, 44f, TerraceHeights[0]);
            for (int i = 0; i < 5; i++)
            {
                CommunityInfrastructureKit.Bollard(infra, 45.4f, 30f + i * 4f, TerraceHeights[0]);
            }
        }

        // ------------------------------------------------------------------
        // 材质与构件
        // ------------------------------------------------------------------

        private static Materials CreateMaterials()
        {
            return new Materials
            {
                Paving = GetMaterial("M_D06_Paving", new Color(0.60f, 0.58f, 0.53f), 0.02f, 0.22f),
                TerraceGreen = GetMaterial("M_D06_TerraceGreen", new Color(0.27f, 0.43f, 0.25f), 0f, 0.1f),
                Stone = GetMaterial("M_D06_Stone", new Color(0.54f, 0.52f, 0.47f), 0.05f, 0.3f),
                Brick = GetMaterial("M_D06_Brick", new Color(0.52f, 0.30f, 0.23f), 0.03f, 0.24f),
                BrickDark = GetMaterial("M_D06_BrickDark", new Color(0.36f, 0.22f, 0.18f), 0.03f, 0.2f),
                White = GetMaterial("M_D06_White", new Color(0.88f, 0.87f, 0.83f), 0.02f, 0.3f),
                Wood = GetMaterial("M_D06_Wood", new Color(0.50f, 0.36f, 0.22f), 0.02f, 0.2f),
                Metal = GetMaterial("M_D06_Metal", new Color(0.40f, 0.43f, 0.45f), 0.55f, 0.5f),
                Green = GetMaterial("M_D06_Green", new Color(0.24f, 0.44f, 0.26f), 0f, 0.1f),
                Leaf = GetMaterial("M_D06_Leaf", new Color(0.15f, 0.34f, 0.18f), 0f, 0.08f),
                WarmGlow = GetMaterial("M_D06_WarmGlow", new Color(0.98f, 0.74f, 0.38f), 0.05f, 0.55f,
                    new Color(1f, 0.70f, 0.32f), 1.6f),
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
            public Material Paving;
            public Material TerraceGreen;
            public Material Stone;
            public Material Brick;
            public Material BrickDark;
            public Material White;
            public Material Wood;
            public Material Metal;
            public Material Green;
            public Material Leaf;
            public Material WarmGlow;
        }
    }
}
