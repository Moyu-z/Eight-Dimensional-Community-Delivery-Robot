using UnityEngine;
using UnityEditor;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// District_13 科技园：位于主路、北横街、东环路与南环路围合的超级街区内（X 12…150，Z −52…98）。
    /// 街区被 X=100 支路与 Z=0 横街切成四个象限，每个象限一组"抬高基座 + 玻璃塔"的紧凑组团：
    ///   NW：双子塔 + 实验楼；NE：超高主塔 + 副塔（跨街天桥在本象限内）；
    ///   SW：配送中心 + 数据中心；SE：独塔 + 裙房。
    /// 玻璃为深色不透明反射玻璃，避免透视看到空腔。
    /// </summary>
    public static class FutureCommunityTechParkBuilder
    {
        private const float PlinthHeight = 0.9f;

        private sealed class Materials
        {
            public Material Glass;
            public Material Mullion;
            public Material Podium;
            public Material Plinth;
            public Material Dark;
            public Material Plaza;
            public Material Asphalt;
            public Material Green;
            public Material Glow;
            public Material White;
        }

        public static GameObject Build(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            Materials m = CreateMaterials();

            GameObject root = new GameObject("District_13_TechPark");
            root.transform.SetParent(parent, false);
            Transform t = root.transform;

            BuildNorthWest(t, m);
            BuildNorthEast(t, m);
            BuildSouthWest(t, m);
            BuildSouthEast(t, m);
            BuildCrossroadsPlaza(t, m);

            Debug.Log("[TechPark] 科技园完成：4 个抬高基座组团、5 栋玻璃塔、2 座园区天桥、1 座配送中心。");
            return root;
        }

        // ------------------------------------------------------------------
        // 四个象限
        // ------------------------------------------------------------------

        private static void BuildNorthWest(Transform parent, Materials m)
        {
            Transform q = Group(parent, "Quadrant_NW");

            Plinth(q, m, 54f, 33f, 78f, 48f);
            Box(q, "Podium_A", 54f, PlinthHeight + 5f, 33f, 70f, 10f, 40f, m.Podium);
            Box(q, "Podium_A_Glass", 54f, PlinthHeight + 5f, 13.2f, 64f, 7f, 0.4f, m.Glass);
            Box(q, "Podium_A_RoofGarden", 54f, PlinthHeight + 10.4f, 33f, 66f, 0.8f, 36f, m.Green);

            Tower(q, m, "Tower_A", 32f, 31f, 22f, 22f, 82f, PlinthHeight + 10f);
            Tower(q, m, "Tower_B", 60f, 30f, 18f, 18f, 62f, PlinthHeight + 10f);
            Lab(q, m, "Lab_A", 80f, 32f, 16f, 24f, 24f, PlinthHeight + 10f);

            Bridge(q, m, "Bridge_AB", 43f, 51f, 26f, 36f, 40f);

            // 北侧补满：会议 / 孵化楼，与 D04 社区礼堂之间留 1 m 缝
            Plinth(q, m, 71.5f, 72f, 43f, 20f);
            Box(q, "Conference_Body", 71f, PlinthHeight + 8f, 72f, 38f, 16f, 16f, m.Podium);
            Box(q, "Conference_Glass", 71f, PlinthHeight + 8f, 63.8f, 34f, 12f, 0.4f, m.Glass);
            Box(q, "Conference_Roof", 71f, PlinthHeight + 16.4f, 72f, 40f, 0.9f, 18f, m.Mullion);
            Box(q, "Conference_Glow", 71f, PlinthHeight + 17f, 72f, 30f, 0.35f, 0.6f, m.Glow);
            Box(q, "Conference_RoofGarden", 71f, PlinthHeight + 17f, 76f, 34f, 0.6f, 5f, m.Green);

            TreeRow(q, m, 18f, 90f, 59f, 59f);
        }

        private static void BuildNorthEast(Transform parent, Materials m)
        {
            Transform q = Group(parent, "Quadrant_NE");

            Plinth(q, m, 126.5f, 47f, 37f, 78f);
            Box(q, "Podium_C", 126.5f, PlinthHeight + 5f, 47f, 31f, 10f, 70f, m.Podium);
            Box(q, "Podium_C_Glass", 126.5f, PlinthHeight + 5f, 12.2f, 27f, 7f, 0.4f, m.Glass);
            Box(q, "Podium_C_RoofGarden", 126.5f, PlinthHeight + 10.4f, 47f, 27f, 0.8f, 66f, m.Green);

            Tower(q, m, "Tower_C", 126f, 30f, 24f, 24f, 92f, PlinthHeight + 10f);
            Tower(q, m, "Tower_D", 126f, 64f, 20f, 20f, 70f, PlinthHeight + 10f);
            Bridge(q, m, "Bridge_CD", 120f, 132f, 42f, 54f, 45f);

            // 裙房北端补一栋低层研发附楼
            Box(q, "Annex_NE", 126f, PlinthHeight + 15f, 77f, 22f, 10f, 6f, m.Podium);
            Box(q, "Annex_NE_Glass", 126f, PlinthHeight + 15f, 74.2f, 18f, 7f, 0.4f, m.Glass);

            TreeRow(q, m, 110f, 141f, -40f, 40f);
        }

        private static void BuildSouthWest(Transform parent, Materials m)
        {
            Transform q = Group(parent, "Quadrant_SW");

            Plinth(q, m, 54f, -27f, 78f, 38f);

            // 配送中心：独立落在基座西侧，不与裙房体量相交。
            Transform hub = Group(q, "DeliveryHub");
            Box(hub, "Hub_Hall", 30f, PlinthHeight + 4.5f, -36f, 30f, 9f, 16f, m.White);
            Box(hub, "Hub_Roof", 30f, PlinthHeight + 9.3f, -36f, 32f, 0.6f, 18f, m.Mullion);
            Box(hub, "Hub_Canopy", 30f, PlinthHeight + 5.6f, -27.4f, 28f, 0.4f, 4.2f, m.Dark);
            for (int i = 0; i < 4; i++)
            {
                Box(hub, "Dock_" + i, 19.4f + i * 6.8f, PlinthHeight + 2.2f, -27.8f, 4.6f, 4.4f, 0.4f, m.Dark);
            }

            for (int i = 0; i < 3; i++)
            {
                Box(hub, "Van_" + i, 19f + i * 6.6f, PlinthHeight + 1.1f, -23.6f, 5.2f, 2.2f, 2.2f, m.White);
                Box(hub, "Van_Wheel_" + i, 19f + i * 6.6f, PlinthHeight + 0.45f, -23.6f, 5.4f, 0.9f, 2.0f, m.Dark);
            }

            // 东侧裙房 + 数据中心
            Box(q, "Podium_S", 68f, PlinthHeight + 4f, -27f, 42f, 8f, 30f, m.Podium);
            Box(q, "Podium_S_RoofGarden", 68f, PlinthHeight + 8.4f, -27f, 38f, 0.8f, 26f, m.Green);

            Box(q, "DataHall", 66f, PlinthHeight + 16f, -28f, 20f, 32f, 20f, m.Dark);
            for (int i = 0; i < 4; i++)
            {
                Box(q, "DataHall_Band_" + i, 66f, PlinthHeight + 8f + i * 7f, -28f, 20.4f, 0.5f, 20.4f, m.Mullion);
            }
            Box(q, "DataHall_Crown", 66f, PlinthHeight + 32.6f, -28f, 9f, 1.0f, 9f, m.Glow);

            // 裙房顶的研发附楼
            Box(q, "Annex_SW", 82f, PlinthHeight + 14f, -16f, 12f, 12f, 8f, m.Podium);
            Box(q, "Annex_SW_Glass", 82f, PlinthHeight + 14f, -20.2f, 9f, 8f, 0.4f, m.Glass);

            TreeRow(q, m, 20f, 88f, -46.5f, -46.5f);

            // 东南角补一栋小体量研发楼
            Box(q, "Annex_SW", 84f, PlinthHeight + 6f, -14f, 14f, 12f, 8f, m.Podium);
            Box(q, "Annex_SW_Glass", 84f, PlinthHeight + 6f, -17.8f, 10f, 8f, 0.4f, m.Glass);

            TreeRow(q, m, 20f, 88f, -46.5f, -46.5f);
        }

        private static void BuildSouthEast(Transform parent, Materials m)
        {
            Transform q = Group(parent, "Quadrant_SE");

            Plinth(q, m, 126.5f, -27f, 37f, 38f);
            Box(q, "Podium_E", 126.5f, PlinthHeight + 5f, -27f, 31f, 10f, 30f, m.Podium);
            Box(q, "Podium_E_Glass", 126.5f, PlinthHeight + 5f, -12.2f, 27f, 7f, 0.4f, m.Glass);
            Box(q, "Podium_E_RoofGarden", 126.5f, PlinthHeight + 10.4f, -27f, 27f, 0.8f, 26f, m.Green);

            Tower(q, m, "Tower_E", 126f, -26f, 24f, 24f, 76f, PlinthHeight + 10f);

            // 基座南端补一栋低层孵化附楼（放在裙房外的基座条带上）
            Box(q, "Annex_SE", 126f, PlinthHeight + 5f, -44f, 24f, 10f, 3.6f, m.Podium);
            Box(q, "Annex_SE_Glass", 126f, PlinthHeight + 5f, -45.9f, 20f, 7f, 0.3f, m.Glass);

            TreeRow(q, m, 110f, 141f, -44f, -44f);
        }

        /// <summary>路口两侧的园区门户标识（不铺广场，避免与抬高基座重叠）。</summary>
        private static void BuildCrossroadsPlaza(Transform parent, Materials m)
        {
            Transform q = Group(parent, "ParkGateway");
            Box(q, "ParkSign_A", 24f, 3.4f, 8.5f, 12f, 5f, 0.6f, m.Glow);
            Box(q, "ParkSign_B", 132f, 3.4f, -8.5f, 12f, 5f, 0.6f, m.Glow);
        }

        // ------------------------------------------------------------------
        // 构件
        // ------------------------------------------------------------------

        private static Transform Group(Transform parent, string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static void Plinth(Transform parent, Materials m, float cx, float cz, float w, float d)
        {
            Transform p = Group(parent, "Plinth");
            Box(p, "Plinth_Body", cx, PlinthHeight * 0.5f, cz, w, PlinthHeight, d, m.Plinth);
            Box(p, "Plinth_Edge", cx, PlinthHeight + 0.06f, cz, w + 0.6f, 0.12f, d + 0.6f, m.Mullion);

            // 面向道路一侧的三级台阶
            for (int i = 0; i < 3; i++)
            {
                float h = PlinthHeight * (i + 1) / 3f;
                Box(p, "Step_" + i, cx, h * 0.5f, cz - d * 0.5f - 1.6f + i * 0.5f,
                    Mathf.Min(18f, w * 0.4f), h, 0.5f, m.Plinth);
            }
        }

        private static void Tower(
            Transform parent,
            Materials m,
            string name,
            float x,
            float z,
            float w,
            float d,
            float h,
            float baseY)
        {
            Transform t = Group(parent, name);

            Box(t, "Shaft", x, baseY + h * 0.5f, z, w, h, d, m.Glass);

            // 不透明核心筒：即使玻璃有反射也看不到空腔
            Box(t, "Core", x, baseY + h * 0.5f, z, w * 0.42f, h + 0.4f, d * 0.42f, m.Dark);

            // 横向幕墙分格：四面各一段、端头留 0.9 m，避开四角竖翼（不再整圈穿插）
            const float inset = 0.9f;
            for (float y = baseY + 3.6f; y < baseY + h - 1f; y += 3.6f)
            {
                Box(t, "Mullion_F", x, y, z + d * 0.5f, w - inset * 2f, 0.22f, 0.26f, m.Mullion);
                Box(t, "Mullion_B", x, y, z - d * 0.5f, w - inset * 2f, 0.22f, 0.26f, m.Mullion);
                Box(t, "Mullion_L", x - w * 0.5f, y, z, 0.26f, 0.22f, d - inset * 2f, m.Mullion);
                Box(t, "Mullion_R", x + w * 0.5f, y, z, 0.26f, 0.22f, d - inset * 2f, m.Mullion);
            }

            // 四角竖向装饰翼，强化"科技感"的竖向线条
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Box(t, "Fin", x + sx * w * 0.5f, baseY + h * 0.5f, z + sz * d * 0.5f,
                    0.7f, h, 0.7f, m.Mullion);
            }

            // 顶部冠部 + 发光线
            Box(t, "Crown", x, baseY + h + 1.2f, z, w * 0.86f, 2.4f, d * 0.86f, m.White);
            Box(t, "Crown_Light", x, baseY + h + 2.7f, z, w * 0.6f, 0.5f, d * 0.6f, m.Glow);

            // 首层大堂与雨棚
            Box(t, "Lobby", x, baseY + 4.5f, z, w + 1.6f, 9f, d + 1.6f, m.White);
            Box(t, "Lobby_Canopy", x, baseY + 9.2f, z - d * 0.5f - 2.4f, w * 0.7f, 0.4f, 4.8f, m.Mullion);
        }

        private static void Lab(
            Transform parent,
            Materials m,
            string name,
            float x,
            float z,
            float w,
            float d,
            float h,
            float baseY)
        {
            Transform t = Group(parent, name);
            Box(t, "Body", x, baseY + h * 0.5f, z, w, h, d, m.Podium);
            for (int i = 0; i < 3; i++)
            {
                Box(t, "GlassBand_" + i, x, baseY + 5f + i * 7f, z, w + 0.5f, 2.2f, d + 0.5f, m.Glass);
            }
            Box(t, "Roof", x, baseY + h + 0.5f, z, w + 1f, 1f, d + 1f, m.Mullion);
        }

        private static void Bridge(
            Transform parent,
            Materials m,
            string name,
            float x0,
            float x1,
            float z0,
            float z1,
            float y)
        {
            Transform t = Group(parent, name);
            float cx = (x0 + x1) * 0.5f;
            float cz = (z0 + z1) * 0.5f;
            Box(t, "Bridge_Body", cx, y, cz, Mathf.Abs(x1 - x0), 3.2f, Mathf.Abs(z1 - z0), m.Glass);
            Box(t, "Bridge_Deck", cx, y - 1.7f, cz, Mathf.Abs(x1 - x0) + 0.6f, 0.4f, Mathf.Abs(z1 - z0) + 0.6f, m.Mullion);
            Box(t, "Bridge_Roof", cx, y + 1.7f, cz, Mathf.Abs(x1 - x0) + 0.6f, 0.3f, Mathf.Abs(z1 - z0) + 0.6f, m.Mullion);
        }

        private static void TreeRow(Transform parent, Materials m, float x0, float x1, float z0, float z1)
        {
            int count = Mathf.Max(2, Mathf.RoundToInt(Mathf.Abs(x1 - x0) / 8f));
            for (int i = 0; i <= count; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)count);
                Box(parent, "Tree_Trunk", x, 1.4f, z0, 0.5f, 2.8f, 0.5f, m.Dark);
                Box(parent, "Tree_Canopy", x, 3.6f, z0, 3.2f, 2.6f, 3.2f, m.Green);
            }
        }

        private static void Box(
            Transform parent,
            string name,
            float x,
            float y,
            float z,
            float w,
            float h,
            float d,
            Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(w, h, d);
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        // ------------------------------------------------------------------
        // 材质：深色不透明反射玻璃
        // ------------------------------------------------------------------

        private static Materials CreateMaterials()
        {
            return new Materials
            {
                Glass = GetMaterial("M_Tech_DarkGlass", new Color(0.26f, 0.35f, 0.38f), 0.28f, 0.86f),
                Mullion = GetMaterial("M_Tech_Mullion", new Color(0.62f, 0.66f, 0.70f), 0.85f, 0.65f),
                Podium = GetMaterial("M_Tech_Podium", new Color(0.80f, 0.80f, 0.78f), 0.05f, 0.35f),
                Plinth = GetMaterial("M_Tech_Plinth", new Color(0.58f, 0.58f, 0.55f), 0.03f, 0.28f),
                Dark = GetMaterial("M_Tech_Dark", new Color(0.16f, 0.17f, 0.18f), 0.35f, 0.35f),
                Plaza = GetMaterial("M_Tech_Plaza", new Color(0.66f, 0.65f, 0.62f), 0.03f, 0.3f),
                Asphalt = GetMaterial("M_Tech_Asphalt", new Color(0.26f, 0.27f, 0.29f), 0.03f, 0.2f),
                Green = GetMaterial("M_Tech_Green", new Color(0.24f, 0.42f, 0.26f), 0f, 0.1f),
                Glow = GetMaterial("M_Tech_Glow", new Color(0.35f, 0.85f, 0.92f), 0.2f, 0.7f,
                    new Color(0.30f, 0.85f, 0.95f), 2.2f),
                White = GetMaterial("M_Tech_White", new Color(0.90f, 0.90f, 0.88f), 0.03f, 0.4f),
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
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                material = new Material(shader) { name = materialName };
                AssetDatabase.CreateAsset(material, assetPath);
            }

            material.SetColor("_BaseColor", baseColor);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.renderQueue = -1;

            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value * emissionIntensity);
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
