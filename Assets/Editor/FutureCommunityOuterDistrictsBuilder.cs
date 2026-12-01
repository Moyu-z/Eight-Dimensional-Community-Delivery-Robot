using UnityEditor;
using UnityEngine;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// District_07「南侧居住组团」与 District_08「东侧研发组团」。
    ///
    /// 这两个片区把社区从"四个中心地块 + 公园"扩到真正的社区规模：
    /// - D07：南环路以南，200 × 90 m，六栋住宅 + 一条东西向支路；
    /// - D08：东环路以东，110 × 210 m，四栋研发/办公体量 + 中央绿轴。
    ///
    /// 两者的道路均与 CommunityRoadNetwork 的既有轴线（X=0/100、东环路 X=154.5）直接对接，
    /// 不再出现"地块各自为政、道路接不上"的问题。
    /// </summary>
    public static class FutureCommunityOuterDistrictsBuilder
    {
        // ------------------------------------------------------------------
        // District_07 南侧居住组团
        // ------------------------------------------------------------------

        public static GameObject BuildSouthResidential(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            GameObject district = new GameObject("District_07_SouthResidential");
            district.transform.SetParent(parent, false);
            district.transform.localPosition = new Vector3(50f, 0f, -105f);

            Materials materials = CreateMaterials();

            CreateGround(district.transform, shared.Ground, "Ground_200x90_District07", 200f, 90f);

            // 东西向支路（世界 Z = -105），东起滨河东路东缘，在主路/次路车行道边缘断开。
            float[][] roadSegments =
            {
                new[] { -92.5f, -57f },
                new[] { -43f, 47f },
                new[] { 53f, 100f }
            };
            foreach (float[] segment in roadSegments)
            {
                float length = segment[1] - segment[0];
                float centre = (segment[0] + segment[1]) * 0.5f;
                Box(district.transform, "Road_EW", centre, 0.0475f, 0f, length, 0.095f, 7f, shared.Asphalt);
            }

            // 人行道在主路/次路廊道处断开，避免 20 cm 高的人行道横穿车行道；
            // 西端从滨河东路东缘（世界 −39）起画，不再压滨河东路。
            float[][] walkSegments =
            {
                new[] { -89f, -61.5f },
                new[] { -38.5f, 43.5f },
                new[] { 56.5f, 100f }
            };
            foreach (float[] segment in walkSegments)
            {
                float length = segment[1] - segment[0];
                float centre = (segment[0] + segment[1]) * 0.5f;
                Box(district.transform, "Sidewalk_North", centre, 0.1f, 4.2f, length, 0.2f, 1.4f, shared.Sidewalk);
                Box(district.transform, "Sidewalk_South", centre, 0.1f, -4.2f, length, 0.2f, 1.4f, shared.Sidewalk);
            }

            // 六栋住宅：三列 × 两排，避开 X=0 / X=100 两条主路。
            // 四个周边式街坊，替代原来的点式塔楼阵列。
            CreateCourtyardBlock(district.transform, "SouthWest_S", -76.8f, -25.5f, 23f, 39f, 28f, materials);
            CreateCourtyardBlock(district.transform, "SouthWest_N", -76.8f, 24f, 23f, 39f, 30f, materials);
            CreateCourtyardBlock(district.transform, "SouthEast_S", 75f, -25.5f, 29f, 39f, 26f, materials);
            CreateCourtyardBlock(district.transform, "SouthEast_N", 75f, 24f, 29f, 39f, 32f, materials);

            // 组团级配套。
            Box(district.transform, "Playground", -78f, 0.12f, -38f, 30f, 0.24f, 8f, materials.Court);

            CreateStreetTrees(district.transform, materials);
            CreateSouthInfrastructure(district.transform);

            Debug.Log("[OuterDistricts] District_07 南侧居住组团完成：4 个围合街坊 + 活动场。");
            return district;
        }

        private static void CreateResidential(
            Transform parent,
            string name,
            float x,
            float z,
            float width,
            float depth,
            float height,
            Materials materials)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(x, 0f, z);

            Box(root.transform, "Podium", 0f, 0.55f, 0f, width + 1.2f, 1.1f, depth + 1.2f, materials.Podium);
            Box(root.transform, "Mass", 0f, 1.1f + height * 0.5f, 0f, width, height, depth, materials.White);
            Box(root.transform, "Crown", 0f, 1.1f + height + 0.2f, 0f, width + 0.6f, 0.4f, depth + 0.6f, materials.White);
            Box(root.transform, "RoofUnit", 1.5f, 1.1f + height + 1.0f, 0f, 4f, 1.6f, 3f, materials.Metal);

            // 立面特征：两条竖向玻璃梯、两道阳台线脚、南向入口雨棚。
            for (int i = 0; i < 2; i++)
            {
                float stripX = -width * 0.25f + i * width * 0.5f;
                Box(root.transform, "WindowStrip", stripX, 1.1f + height * 0.52f, -depth * 0.5f - 0.07f,
                    1.4f, height * 0.72f, 0.14f, materials.Glass);
            }

            Box(root.transform, "BalconyBand_Low", 0f, 1.1f + height * 0.3f, -depth * 0.5f - 0.06f,
                width, 0.28f, 0.12f, materials.Metal);
            Box(root.transform, "BalconyBand_High", 0f, 1.1f + height * 0.72f, -depth * 0.5f - 0.06f,
                width, 0.28f, 0.12f, materials.Metal);
            Box(root.transform, "EntryCanopy", 0f, 3.4f, -depth * 0.5f - 1.4f,
                5.2f, 0.3f, 2.8f, materials.Metal);
        }

        private static void CreateStreetTrees(Transform parent, Materials materials)
        {
            Transform trees = new GameObject("StreetTrees").transform;
            trees.SetParent(parent, false);

            for (float x = -90f; x <= 90f; x += 12f)
            {
                if (Mathf.Abs(x % 100f) < 6f)
                    continue;

                if (CommunityRoadNetwork.CanPlantTree(trees.TransformPoint(new Vector3(x, 0f, 6.4f))))
                    Cyl(trees, "Tree", x, 1.4f, 6.4f, 2.2f, 2.8f, materials.Leaf);
                if (CommunityRoadNetwork.CanPlantTree(trees.TransformPoint(new Vector3(x, 0f, -6.4f))))
                    Cyl(trees, "Tree", x, 1.4f, -6.4f, 2.2f, 2.8f, materials.Leaf);
            }
        }

        private static void CreateSouthInfrastructure(Transform parent)
        {
            Transform infra = new GameObject("Infrastructure").transform;
            infra.SetParent(parent, false);

            for (float x = -85f; x <= 85f; x += 22f)
            {
                CommunityInfrastructureKit.StreetLight(infra, x, 5.4f, 0.18f, 90f);
                CommunityInfrastructureKit.StreetLight(infra, x, -5.4f, 0.18f, -90f);
            }

            for (int i = 0; i < 4; i++)
            {
                float x = -70f + i * 8f;
                if (CommunityRoadNetwork.IsOnCarriageway(parent.TransformPoint(new Vector3(x, 0f, 36f)), 1.2f))
                    continue;

                CommunityInfrastructureKit.Bench(infra, x, 36f, 0.2f, 180f);
            }
        }

        // ------------------------------------------------------------------
        // District_11 北侧居住组团
        // ------------------------------------------------------------------

        public static GameObject BuildNorthHousing(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            // 填补主路 X=0 两侧、医院以西的空白地块，同时提高整体居住密度。
            GameObject district = new GameObject("District_11_NorthResidential");
            district.transform.SetParent(parent, false);
            district.transform.localPosition = new Vector3(0f, 0f, 240f);

            Materials materials = CreateMaterials();
            CreateGround(district.transform, shared.Ground, "Ground_100x100_District11", 100f, 100f);

            // 内部道路取消，由全社区路网统一承担。
            CreateCourtyardBlock(district.transform, "NorthWest", -26.8f, -20f, 24f, 44f, 30f, materials);
            CreateCourtyardBlock(district.transform, "NorthEast", 26.8f, -20f, 24f, 44f, 26f, materials);
            CreateCourtyardBlock(district.transform, "SouthWest", -26.8f, 30f, 24f, 30f, 28f, materials);
            CreateCourtyardBlock(district.transform, "SouthEast", 26.8f, 30f, 24f, 30f, 32f, materials);

            CreateStreetTrees(district.transform, materials);

            Transform infra = new GameObject("Infrastructure").transform;
            infra.SetParent(district.transform, false);
            for (float z = -44f; z <= 44f; z += 22f)
            {
                CommunityInfrastructureKit.StreetLight(infra, -4f, z, 0.16f, 0f);
                CommunityInfrastructureKit.StreetLight(infra, 4f, z, 0.16f, 180f);
            }

            Debug.Log("[OuterDistricts] District_11 北侧居住组团完成：4 个围合街坊。");
            return district;
        }

        /// <summary>
        /// 周边式街坊：沿街先做 10 m 高、6 m 深的连续裙房（保证贴线率与 D/H），
        /// 塔楼退到裙房之后，内部留出庭院。对应城市设计导则"9 m 以上裙房连续界面"。
        /// </summary>
        private static void CreateCourtyardBlock(
            Transform parent,
            string name,
            float x,
            float z,
            float width,
            float depth,
            float height,
            Materials materials)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(x, 0f, z);

            const float podiumHeight = 10f;
            const float podiumDepth = 6f;

            // 沿街裙房：南、东、西三面，形成连续街墙。
            Box(root.transform, "Podium_South", 0f, podiumHeight * 0.5f,
                -depth * 0.5f + podiumDepth * 0.5f, width, podiumHeight, podiumDepth, materials.Podium);
            Box(root.transform, "Podium_South_Band", 0f, 3.2f,
                -depth * 0.5f - 0.06f, width, 2.4f, 0.12f, materials.Glass);

            // 首层商业界面：勒脚 + 落地橱窗 + 三处入口。
            Box(root.transform, "Plinth", 0f, 0.3f,
                -depth * 0.5f - 0.05f, width, 0.6f, 0.14f, materials.Metal);
            Box(root.transform, "Shopfront", 0f, 2.0f,
                -depth * 0.5f - 0.07f, width * 0.92f, 2.2f, 0.1f, materials.Glass);
            for (int d = 0; d < 3; d++)
            {
                Box(root.transform, "ShopDoor", -width * 0.3f + d * width * 0.3f, 1.2f,
                    -depth * 0.5f - 0.14f, 2.2f, 2.4f, 0.08f, materials.Metal);
            }
            Box(root.transform, "Podium_West", -width * 0.5f + podiumDepth * 0.5f, podiumHeight * 0.5f,
                0f, podiumDepth, podiumHeight, depth - podiumDepth, materials.Podium);
            Box(root.transform, "Podium_East", width * 0.5f - podiumDepth * 0.5f, podiumHeight * 0.5f,
                0f, podiumDepth, podiumHeight, depth - podiumDepth, materials.Podium);

            // 裙房商铺雨棚，强化首层界面。
            Box(root.transform, "Podium_Canopy", 0f, 4.6f,
                -depth * 0.5f - 0.9f, width * 0.9f, 0.25f, 1.8f, materials.Metal);

            // 塔楼：退到裙房之后。
            float towerZ = depth * 0.5f - 5f;
            Box(root.transform, "Bar_North", 0f, height * 0.45f, towerZ,
                width - podiumDepth * 2f, height * 0.9f, 10f, materials.White);
            Box(root.transform, "Bar_North_Base", 0f, 0.55f, towerZ,
                width - podiumDepth * 2f + 1f, 1.1f, 11f, materials.White);

            Box(root.transform, "Bar_South_Tower", 0f, height * 0.5f,
                -depth * 0.5f + podiumDepth + 6f, width - podiumDepth * 2f, height, 12f, materials.White);

            // 内部庭院与沿街绿化。
            Box(root.transform, "Courtyard", 0f, 0.12f, 2f,
                width - podiumDepth * 2f - 2f, 0.24f, depth - 26f, materials.Green);

            // 立面细节：玻璃梯、楼层腰线、山墙分缝。
            for (int i = 0; i < 2; i++)
            {
                float offset = -width * 0.22f + i * width * 0.44f;
                Box(root.transform, "WindowStrip", offset, height * 0.5f,
                    -depth * 0.5f + podiumDepth + 0.02f, 2.2f, height * 0.7f, 0.16f, materials.Glass);
            }

            for (float y = podiumHeight + 4f; y < height - 1f; y += 4f)
            {
                Box(root.transform, "TowerFloorBand", 0f, y,
                    -depth * 0.5f + podiumDepth + 0.02f, width - podiumDepth * 2f, 0.12f, 0.10f, materials.Metal);
            }

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -width * 0.5f - 0.05f : width * 0.5f + 0.05f;
                Box(root.transform, "SideSeam", side, height * 0.5f, 0f,
                    0.10f, height * 0.9f, depth * 0.7f, materials.Metal);
            }
        }

        // ------------------------------------------------------------------
        // District_08 东侧研发组团
        // ------------------------------------------------------------------

        public static GameObject BuildEastCampus(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            GameObject district = new GameObject("District_08_EastCampus");
            district.transform.SetParent(parent, false);
            district.transform.localPosition = new Vector3(215f, 0f, 45f);

            Materials materials = CreateMaterials();

            CreateGround(district.transform, shared.Ground, "Ground_110x210_District08", 110f, 210f);

            // 东西向校园街接东环路；南北向只保留中央绿轴（原 CampusStreet_NS 会从两栋
            // 边缘研发楼正中穿过，已删除，车行由东西向校园街承担）。
            Box(district.transform, "CampusStreet_EW", -1f, 0.06f, 0f, 112f, 0.12f, 7f, shared.Asphalt);

            CreateCampusBlock(district.transform, "RAndD_NorthWest", -29f, 55f, 30f, 22f, 22f, materials);
            CreateCampusBlock(district.transform, "RAndD_NorthEast", 29f, 55f, 26f, 20f, 18f, materials);
            CreateCampusBlock(district.transform, "RAndD_SouthWest", -29f, -55f, 28f, 20f, 20f, materials);
            CreateCampusBlock(district.transform, "RAndD_SouthEast", 29f, -55f, 26f, 20f, 16f, materials);
            CreateCampusBlock(district.transform, "RAndD_NorthEdge", 0f, 92f, 40f, 16f, 14f, materials);
            CreateCampusBlock(district.transform, "RAndD_SouthEdge", 0f, -92f, 40f, 16f, 12f, materials);
            Box(district.transform, "CampusParking", 34f, 0.06f, 0f, 24f, 0.12f, 40f, materials.Paving);

            // 中央绿轴与广场。
            // 中央绿轴在校园街处断开，避免草地横穿车行道。
            Box(district.transform, "GreenAxis", 0f, 0.1f, -49.5f, 12f, 0.2f, 91f, materials.Green);
            Box(district.transform, "GreenAxis", 0f, 0.1f, 49.5f, 12f, 0.2f, 91f, materials.Green);
            Box(district.transform, "CampusPlaza", 0f, 0.12f, 72f, 40f, 0.24f, 16f, materials.Paving);
            Box(district.transform, "CampusSign", 0f, 2.6f, 80f, 12f, 1.2f, 0.4f, materials.Glow);

            for (float z = -90f; z <= 90f; z += 18f)
            {
                Cyl(district.transform, "AxisTree", 0f, 1.5f, z, 2.4f, 3f, materials.Leaf);
            }

            Transform infra = new GameObject("Infrastructure").transform;
            infra.SetParent(district.transform, false);
            for (float z = -90f; z <= 90f; z += 24f)
            {
                CommunityInfrastructureKit.StreetLight(infra, 5.4f, z, 0.18f, 180f,
                    CommunityInfrastructureKit.LightVariant.Smart);
                CommunityInfrastructureKit.StreetLight(infra, -5.4f, z, 0.18f, 0f);
            }

            Debug.Log("[OuterDistricts] District_08 东侧研发组团完成：4 栋研发体量 + 中央绿轴。");
            return district;
        }

        private static void CreateCampusBlock(
            Transform parent,
            string name,
            float x,
            float z,
            float width,
            float depth,
            float height,
            Materials materials)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(x, 0f, z);

            Box(root.transform, "Podium", 0f, 0.6f, 0f, width + 1.6f, 1.2f, depth + 1.6f, materials.Podium);
            Box(root.transform, "Mass", 0f, 1.2f + height * 0.5f, 0f, width, height, depth, materials.White);
            Box(root.transform, "GlassBand", 0f, 1.2f + height * 0.55f, 0f, width + 0.1f, 2.4f, depth + 0.1f,
                materials.Glass);
            Box(root.transform, "Crown", 0f, 1.2f + height + 0.2f, 0f, width + 0.8f, 0.4f, depth + 0.8f,
                materials.Metal);
        }

        // ------------------------------------------------------------------
        // 公共构件
        // ------------------------------------------------------------------

        private static void CreateGround(Transform parent, Material groundMaterial, string name, float width, float depth)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = name;
            ground.transform.SetParent(parent, false);
            ground.transform.localPosition = Vector3.zero;
            ground.transform.localScale = new Vector3(width / 10f, 1f, depth / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
        }

        private static Materials CreateMaterials()
        {
            return new Materials
            {
                Podium = GetMaterial("M_Outer_Podium", new Color(0.40f, 0.42f, 0.44f), 0.2f, 0.45f),
                White = GetMaterial("M_Outer_White", new Color(0.87f, 0.87f, 0.84f), 0.02f, 0.3f),
                Glass = GetMaterial("M_Outer_Glass", new Color(0.20f, 0.42f, 0.50f), 0.35f, 0.86f),
                Metal = GetMaterial("M_Outer_Metal", new Color(0.42f, 0.45f, 0.47f), 0.55f, 0.5f),
                Green = GetMaterial("M_Outer_Green", new Color(0.24f, 0.43f, 0.26f), 0f, 0.1f),
                Leaf = GetMaterial("M_Outer_Leaf", new Color(0.15f, 0.34f, 0.18f), 0f, 0.08f),
                Court = GetMaterial("M_Outer_Court", new Color(0.18f, 0.38f, 0.34f), 0.04f, 0.28f),
                Paving = GetMaterial("M_Outer_Paving", new Color(0.66f, 0.64f, 0.58f), 0.02f, 0.22f),
                Glow = GetMaterial("M_Outer_Glow", new Color(0.05f, 0.72f, 0.86f), 0.1f, 0.65f,
                    new Color(0.06f, 0.82f, 0.98f), 2.4f),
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
            public Material Podium;
            public Material White;
            public Material Glass;
            public Material Metal;
            public Material Green;
            public Material Leaf;
            public Material Court;
            public Material Paving;
            public Material Glow;
        }
    }
}
