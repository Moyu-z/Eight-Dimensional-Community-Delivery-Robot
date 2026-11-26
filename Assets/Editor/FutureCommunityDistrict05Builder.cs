using System;
using UnityEditor;
using UnityEngine;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// District_05「半山生态公园」：社区北侧的山地生态公园。
    ///
    /// 用程序化高度场网格（Perlin 噪声 + 高斯山体）做出真实坡度，
    /// 补齐社区此前只有平地与河道、缺少竖向地形的问题；
    /// 同时把拱墅"半山国家森林公园"的山地意象带入场景。
    ///
    /// 范围：世界 X -75…165、Z 160…280，根节点位于 (45, 0, 220)。
    /// </summary>
    public static class FutureCommunityDistrict05Builder
    {
        private const string RootName = "District_05_BanshanPark";
        private const string MeshFolder = "Assets/Meshes";

        private const float ParkWidth = 240f;
        private const float ParkDepth = 120f;
        private const float TerrainWidth = 210f;
        private const float TerrainDepth = 110f;
        private const int TerrainResX = 105;
        private const int TerrainResZ = 55;

        // 主峰与次峰的局部坐标，与 HeightAt 中的高斯参数保持一致。
        private static readonly Vector2 MainPeak = new Vector2(45f, 18f);
        private static readonly Vector2 SecondPeak = new Vector2(-35f, 26f);

        public static GameObject Build(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            GameObject district = new GameObject(RootName);
            district.transform.SetParent(parent, false);
            district.transform.localPosition = new Vector3(45f, 0f, 220f);

            Materials materials = CreateMaterials(shared);

            CreateGround(district.transform, shared.Ground);
            CreateStream(district.transform, materials);
            CreateTerrain(district.transform, materials);
            CreateEntryPlaza(district.transform, materials);
            CreateTrail(district.transform, materials);
            CreateSummitPavilion(district.transform, materials);
            CreateVegetation(district.transform, materials);
            CreateInfrastructure(district.transform, shared);

            Debug.Log("[District05Builder] 半山生态公园完成：高度场 " +
                      TerrainResX + "x" + TerrainResZ + "，主峰海拔约 " +
                      HeightAt(MainPeak.x, MainPeak.y).ToString("0.0") + " m。");

            return district;
        }

        // ------------------------------------------------------------------
        // 地形
        // ------------------------------------------------------------------

        /// <summary>
        /// 高度场：两座高斯山体叠加细噪声，边缘平滑收口到 0，避免出现断崖。
        /// </summary>
        public static float HeightAt(float x, float z)
        {
            float height = 0f;
            height += 24f * Gaussian(x, z, MainPeak.x, MainPeak.y, 62f, 34f);
            height += 14f * Gaussian(x, z, SecondPeak.x, SecondPeak.y, 52f, 30f);
            height += 7f * Gaussian(x, z, -88f, 4f, 34f, 24f);

            float fade = EdgeFade(x, z);
            height *= fade;

            float noise = Mathf.PerlinNoise((x + 512f) * 0.035f, (z + 512f) * 0.035f) - 0.5f;
            height += noise * 1.6f * fade;

            return Mathf.Max(0f, height);
        }

        private static float Gaussian(
            float x,
            float z,
            float centerX,
            float centerZ,
            float sigmaX,
            float sigmaZ)
        {
            float dx = (x - centerX) / sigmaX;
            float dz = (z - centerZ) / sigmaZ;
            return Mathf.Exp(-(dx * dx + dz * dz));
        }

        private static float EdgeFade(float x, float z)
        {
            float fadeX = Mathf.Clamp01((TerrainWidth * 0.5f - Mathf.Abs(x)) / 20f);
            float fadeZ = Mathf.Clamp01((TerrainDepth * 0.5f - Mathf.Abs(z)) / 16f);
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(fadeX, fadeZ));
        }

        private static void CreateTerrain(Transform parent, Materials materials)
        {
            Mesh mesh = new Mesh { name = "District05_Terrain" };

            Vector3[] vertices = new Vector3[(TerrainResX + 1) * (TerrainResZ + 1)];
            Vector2[] uvs = new Vector2[vertices.Length];

            for (int iz = 0; iz <= TerrainResZ; iz++)
            {
                for (int ix = 0; ix <= TerrainResX; ix++)
                {
                    float x = -TerrainWidth * 0.5f + TerrainWidth * ix / TerrainResX;
                    float z = -TerrainDepth * 0.5f + TerrainDepth * iz / TerrainResZ;
                    int index = iz * (TerrainResX + 1) + ix;
                    vertices[index] = new Vector3(x, HeightAt(x, z), z);
                    uvs[index] = new Vector2(ix / (float)TerrainResX, iz / (float)TerrainResZ);
                }
            }

            int[] triangles = new int[TerrainResX * TerrainResZ * 6];
            int cursor = 0;
            for (int iz = 0; iz < TerrainResZ; iz++)
            {
                for (int ix = 0; ix < TerrainResX; ix++)
                {
                    int a = iz * (TerrainResX + 1) + ix;
                    int b = a + 1;
                    int c = a + (TerrainResX + 1);
                    int d = c + 1;

                    triangles[cursor++] = a;
                    triangles[cursor++] = c;
                    triangles[cursor++] = b;
                    triangles[cursor++] = b;
                    triangles[cursor++] = c;
                    triangles[cursor++] = d;
                }
            }

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            EnsureFolder(MeshFolder);
            string meshPath = MeshFolder + "/District05_Terrain.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null)
                AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);

            GameObject terrain = new GameObject("Terrain_Banshan");
            terrain.transform.SetParent(parent, false);
            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            terrain.AddComponent<MeshRenderer>().sharedMaterial = materials.Terrain;
            terrain.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        // ------------------------------------------------------------------
        // 场地
        // ------------------------------------------------------------------

        private static void CreateGround(Transform parent, Material groundMaterial)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground_240x120_District05";
            ground.transform.SetParent(parent, false);
            ground.transform.localPosition = Vector3.zero;
            ground.transform.localScale = new Vector3(ParkWidth / 10f, 1f, ParkDepth / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
        }

        private static void CreateStream(Transform parent, Materials materials)
        {
            // 运河向北延续的溪流水系，把河道与山体连成一条生态廊道。
            Transform stream = new GameObject("Stream_UpperCanal").transform;
            stream.SetParent(parent, false);

            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "StreamWater";
            water.transform.SetParent(stream, false);
            water.transform.localPosition = new Vector3(-110f, 0.04f, -37f);
            water.transform.localScale = new Vector3(1.8f, 1f, 4.6f);
            water.GetComponent<Renderer>().sharedMaterial = materials.Water;

            Box(stream, "StreamBank_East", -100.6f, 0.28f, -37f, 1.2f, 0.56f, 46f, materials.Stone);
            Box(stream, "StreamBank_West", -119.4f, 0.28f, -37f, 1.2f, 0.56f, 46f, materials.Stone);
        }

        private static void CreateEntryPlaza(Transform parent, Materials materials)
        {
            Transform plaza = new GameObject("EntryPlaza").transform;
            plaza.SetParent(parent, false);

            Box(plaza, "Plaza_Paving", 0f, 0.07f, -50f, 40f, 0.14f, 14f, materials.Paving);
            Box(plaza, "Plaza_GreenEdge_North", 0f, 0.10f, -41.5f, 40f, 0.20f, 3f, materials.Green);
            Box(plaza, "Plaza_GreenEdge_South", 0f, 0.10f, -58.5f, 40f, 0.20f, 3f, materials.Green);

            // 山门：两根石柱 + 木梁，作为从社区进入公园的标识。
            Box(plaza, "GatePillar_West", -6f, 2.0f, -50f, 1.0f, 4.0f, 1.0f, materials.Stone);
            Box(plaza, "GatePillar_East", 6f, 2.0f, -50f, 1.0f, 4.0f, 1.0f, materials.Stone);
            Box(plaza, "GateBeam", 0f, 4.2f, -50f, 13f, 0.5f, 0.7f, materials.Wood);
            Box(plaza, "GateSign", 0f, 3.6f, -50f, 6f, 0.8f, 0.2f, materials.WarmGlow);
        }

        private static void CreateTrail(Transform parent, Materials materials)
        {
            // 三条观景平台 + 缓坡步道，沿南坡逐级抬升到主峰。
            Transform trail = new GameObject("MountainTrail").transform;
            trail.SetParent(parent, false);

            Vector3[] nodes =
            {
                new Vector3(0f, HeightAt(0f, -38f) + 0.3f, -38f),
                new Vector3(12f, HeightAt(12f, -20f) + 0.3f, -20f),
                new Vector3(28f, HeightAt(28f, -4f) + 0.3f, -4f),
                new Vector3(40f, HeightAt(40f, 8f) + 0.3f, 8f),
                new Vector3(MainPeak.x, HeightAt(MainPeak.x, MainPeak.y) + 0.3f, MainPeak.y),
            };

            for (int i = 0; i < nodes.Length; i++)
            {
                Box(trail, "Platform_" + i, nodes[i].x, nodes[i].y, nodes[i].z,
                    7f, 0.5f, 6f, materials.Paving);
            }

            for (int i = 0; i < nodes.Length - 1; i++)
            {
                Vector3 from = nodes[i];
                Vector3 to = nodes[i + 1];
                Vector3 direction = to - from;
                float length = direction.magnitude;

                GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ramp.name = "Ramp_" + i;
                ramp.transform.SetParent(trail, false);
                ramp.transform.localPosition = (from + to) * 0.5f;
                ramp.transform.localRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                ramp.transform.localScale = new Vector3(3.2f, 0.4f, length);
                ramp.GetComponent<Renderer>().sharedMaterial = materials.Paving;
            }

            // 观景平台护栏。
            for (int i = 1; i < nodes.Length; i++)
            {
                Box(trail, "Railing_" + i, nodes[i].x, nodes[i].y + 0.75f, nodes[i].z - 2.8f,
                    7f, 0.12f, 0.12f, materials.Metal);
            }
        }

        private static void CreateSummitPavilion(Transform parent, Materials materials)
        {
            Transform pavilion = new GameObject("SummitPavilion").transform;
            pavilion.SetParent(parent, false);

            float y = HeightAt(MainPeak.x, MainPeak.y);
            pavilion.localPosition = new Vector3(MainPeak.x, y, MainPeak.y);

            for (int i = 0; i < 4; i++)
            {
                float dx = i % 2 == 0 ? -2.4f : 2.4f;
                float dz = i < 2 ? -2.4f : 2.4f;
                Box(pavilion, "Post_" + i, dx, 1.9f, dz, 0.28f, 3.8f, 0.28f, materials.Wood);
            }

            Box(pavilion, "Roof", 0f, 4.0f, 0f, 7.4f, 0.35f, 7.4f, materials.Wood);
            Box(pavilion, "RoofCrown", 0f, 4.35f, 0f, 4.2f, 0.5f, 4.2f, materials.Stone);
            Box(pavilion, "Deck", 0f, 0.15f, 0f, 7f, 0.3f, 7f, materials.Paving);

            // 观景台朝向社区的发光标识。
            Box(pavilion, "LookoutSign", 0f, 3.6f, -2.55f, 3.2f, 0.5f, 0.16f, materials.WarmGlow);
        }

        private static void CreateVegetation(Transform parent, Materials materials)
        {
            Transform trees = new GameObject("MountainTrees").transform;
            trees.SetParent(parent, false);

            System.Random random = new System.Random(20261126);
            int placed = 0;
            int attempts = 0;

            while (placed < 90 && attempts < 900)
            {
                attempts++;
                float x = Mathf.Lerp(-100f, 108f, (float)random.NextDouble());
                float z = Mathf.Lerp(-52f, 52f, (float)random.NextDouble());

                float height = HeightAt(x, z);
                if (height < 1.2f)
                    continue;

                // 坡度太大的位置不长树，避免树悬空。
                float slope = Mathf.Abs(HeightAt(x + 2f, z) - height) + Mathf.Abs(HeightAt(x, z + 2f) - height);
                if (slope > 2.2f)
                    continue;

                float scale = 0.8f + (float)random.NextDouble() * 0.7f;
                Cyl(trees, "TreeTrunk", x, height + 1.2f * scale, z, 0.55f * scale, 2.4f * scale, materials.Trunk);
                Cyl(trees, "TreeCrown", x, height + 3.4f * scale, z, 3.2f * scale, 3.4f * scale, materials.Leaf);
                placed++;
            }

            // 山脚灌木带。
            for (int i = 0; i < 24; i++)
            {
                float x = -96f + i * 8.4f;
                Cyl(trees, "Shrub", x, HeightAt(x, -46f) + 0.5f, -46f, 2.0f, 1.0f, materials.LeafDark);
            }
        }

        private static void CreateInfrastructure(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            Transform infra = new GameObject("Infrastructure").transform;
            infra.SetParent(parent, false);

            // 入口广场路灯（统一杆型）。
            for (int i = 0; i < 4; i++)
            {
                float x = -15f + i * 10f;
                CommunityInfrastructureKit.StreetLight(infra, x, -56.5f, 0.14f, 0f);
                CommunityInfrastructureKit.StreetLight(infra, x, -43.5f, 0.14f, 90f);
            }

            // 登山步道照明：沿三个平台布置智慧灯杆。
            CommunityInfrastructureKit.StreetLight(infra, 10f, -20f, HeightAt(10f, -20f) + 0.55f, 0f,
                CommunityInfrastructureKit.LightVariant.Smart);
            CommunityInfrastructureKit.StreetLight(infra, 27f, -4f, HeightAt(27f, -4f) + 0.55f, 0f,
                CommunityInfrastructureKit.LightVariant.Smart);

            // 广场街道家具。
            CommunityInfrastructureKit.Bench(infra, -8f, -52f, 0.14f, 0f);
            CommunityInfrastructureKit.Bench(infra, 8f, -52f, 0.14f, 0f);
            CommunityInfrastructureKit.Bin(infra, -11f, -52f, 0.14f);
            CommunityInfrastructureKit.Bin(infra, 11f, -52f, 0.14f);

            for (int i = 0; i < 6; i++)
            {
                CommunityInfrastructureKit.Bollard(infra, -7.5f + i * 3f, -58.6f, 0.14f);
            }
        }

        // ------------------------------------------------------------------
        // 材质与构件
        // ------------------------------------------------------------------

        private static Materials CreateMaterials(FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            return new Materials
            {
                Terrain = GetMaterial("M_D05_TerrainGrass", new Color(0.26f, 0.38f, 0.24f), 0f, 0.12f),
                Green = GetMaterial("M_D05_Green", new Color(0.24f, 0.44f, 0.26f), 0f, 0.1f),
                Paving = GetMaterial("M_D05_Paving", new Color(0.72f, 0.70f, 0.64f), 0.02f, 0.22f),
                Stone = GetMaterial("M_D05_Stone", new Color(0.56f, 0.54f, 0.49f), 0.05f, 0.3f),
                Wood = GetMaterial("M_D05_Wood", new Color(0.50f, 0.36f, 0.22f), 0.02f, 0.2f),
                Water = GetMaterial("M_D05_StreamWater", new Color(0.16f, 0.38f, 0.42f), 0.15f, 0.84f),
                Metal = GetMaterial("M_D05_Metal", new Color(0.42f, 0.45f, 0.47f), 0.55f, 0.5f),
                Trunk = GetMaterial("M_D05_Trunk", new Color(0.33f, 0.22f, 0.13f), 0f, 0.1f),
                Leaf = GetMaterial("M_D05_Leaf", new Color(0.16f, 0.36f, 0.19f), 0f, 0.08f),
                LeafDark = GetMaterial("M_D05_LeafDark", new Color(0.12f, 0.28f, 0.15f), 0f, 0.08f),
                WarmGlow = GetMaterial("M_D05_WarmGlow", new Color(0.98f, 0.74f, 0.38f), 0.05f, 0.55f,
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

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
                return;

            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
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
            public Material Terrain;
            public Material Green;
            public Material Paving;
            public Material Stone;
            public Material Wood;
            public Material Water;
            public Material Metal;
            public Material Trunk;
            public Material Leaf;
            public Material LeafDark;
            public Material WarmGlow;
        }
    }
}
