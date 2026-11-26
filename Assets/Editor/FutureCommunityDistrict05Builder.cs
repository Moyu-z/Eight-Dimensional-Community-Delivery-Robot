using System;
using System.Collections.Generic;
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
        // 高度场让开通往运河的一侧，避免地形盖住水面与滨水步道。
        private const float TerrainWidth = 195f;
        private const float TerrainCenterX = 7.5f;
        private const float TerrainDepth = 110f;
        private const int TerrainResX = 96;
        private const int TerrainResZ = 55;

        // 主峰与次峰的局部坐标，与 HeightAt 中的高斯参数保持一致。
        private static readonly Vector2 MainPeak = new Vector2(45f, 18f);
        private static readonly Vector2 SecondPeak = new Vector2(-35f, 26f);

        public static GameObject Build(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            GameObject district = new GameObject(RootName);
            district.transform.SetParent(parent, false);
            district.transform.localPosition = new Vector3(45f, 0f, 260f);

            Materials materials = CreateMaterials(shared);

            CreateGround(district.transform, shared.Ground);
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
            float u = x - TerrainCenterX;
            float height = 0f;
            height += 24f * Gaussian(u, z, MainPeak.x, MainPeak.y, 62f, 34f);
            height += 14f * Gaussian(u, z, SecondPeak.x, SecondPeak.y, 52f, 30f);
            height += 7f * Gaussian(u, z, -88f, 4f, 34f, 24f);

            float fade = EdgeFade(u, z);
            height *= fade;

            float noise = Mathf.PerlinNoise((u + 512f) * 0.035f, (z + 512f) * 0.035f) - 0.5f;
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
                    float x = TerrainCenterX - TerrainWidth * 0.5f + TerrainWidth * ix / TerrainResX;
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
            // 之字形盘山道：控制点之间按 3 m 加密采样，路面逐段贴合地形起伏，
            // 不再用一根长斜板；护栏为"立柱 + 沿坡扶手"，不再是悬空的横杆。
            Transform trail = new GameObject("MountainTrail").transform;
            trail.SetParent(parent, false);

            Vector2[] plan =
            {
                new Vector2(0f, -44f),
                new Vector2(34f, -38f),
                new Vector2(40f, -28f),
                new Vector2(-4f, -22f),
                new Vector2(-10f, -10f),
                new Vector2(28f, -4f),
                new Vector2(33f, 6f),
                new Vector2(MainPeak.x, MainPeak.y),
            };

            List<Vector3> path = new List<Vector3>();
            for (int i = 0; i < plan.Length - 1; i++)
            {
                Vector2 from = plan[i];
                Vector2 to = plan[i + 1];
                float length = Vector2.Distance(from, to);
                int steps = Mathf.Max(1, Mathf.CeilToInt(length / 3f));

                for (int s = 0; s < steps; s++)
                {
                    Vector2 p = Vector2.Lerp(from, to, s / (float)steps);
                    path.Add(new Vector3(p.x, HeightAt(p.x, p.y) + 0.12f, p.y));
                }
            }

            Vector2 endPoint = plan[plan.Length - 1];
            path.Add(new Vector3(endPoint.x, HeightAt(endPoint.x, endPoint.y) + 0.12f, endPoint.y));

            // 转折点观景平台。
            for (int i = 1; i < plan.Length - 1; i++)
            {
                Vector2 p = plan[i];
                Box(trail, "TrailLanding_" + i, p.x, HeightAt(p.x, p.y) + 0.16f, p.y,
                    4f, 0.32f, 4f, materials.Paving);
            }

            // 路面：逐段倾斜，宽度 2.6 m。
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector3 from = path[i];
                Vector3 to = path[i + 1];
                Vector3 direction = to - from;

                GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ramp.name = "TrailRamp_" + i;
                ramp.transform.SetParent(trail, false);
                ramp.transform.localPosition = (from + to) * 0.5f;
                ramp.transform.localRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                ramp.transform.localScale = new Vector3(2.6f, 0.22f, direction.magnitude + 0.35f);
                ramp.GetComponent<Renderer>().sharedMaterial = materials.Paving;
            }

            // 护栏：每两段一组立柱 + 一根沿坡扶手。
            for (int i = 0; i < path.Count - 2; i += 2)
            {
                Vector3 from = path[i];
                Vector3 to = path[i + 2];
                Vector3 direction = (to - from).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, direction).normalized;

                Vector3 postBase = path[i] + side * 1.4f;
                Box(trail, "TrailPost", postBase.x, postBase.y + 0.55f, postBase.z,
                    0.1f, 1.1f, 0.1f, materials.Metal);

                Vector3 railCenter = postBase + Vector3.up * 1.02f;
                GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = "TrailRail";
                rail.transform.SetParent(trail, false);
                rail.transform.localPosition = railCenter + direction * ((to - from).magnitude * 0.5f);
                rail.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
                rail.transform.localScale = new Vector3(0.07f, 0.07f, (to - from).magnitude);
                rail.GetComponent<Renderer>().sharedMaterial = materials.Metal;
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

            // 登山步道照明：放在两个转折平台上，避免灯杆落在坡面中间。
            CommunityInfrastructureKit.StreetLight(infra, 34f, -38f, HeightAt(34f, -38f) + 0.55f, 0f,
                CommunityInfrastructureKit.LightVariant.Smart);
            CommunityInfrastructureKit.StreetLight(infra, -4f, -22f, HeightAt(-4f, -22f) + 0.55f, 0f,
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
