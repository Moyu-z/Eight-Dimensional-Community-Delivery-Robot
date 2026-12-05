using UnityEngine;
using FutureCommunity.EditorTools;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 运河东岸餐饮街：把原有住宅体量清掉后，沿一条 6.4 m 步行街做两排餐饮店铺。
    /// 店铺按类型区分高度、材质、屋顶、雨棚和招牌，形成有节奏的街景；
    /// 位置固定、体量规整，构建时还会清掉落在店位里的树池灯杆，保证不穿模。
    /// </summary>
    public static class FutureCommunityFoodStreetBuilder
    {
        private const float LaneCenterX = -26f;
        private const float ShopDepth = 7.5f;
        private const float ShopWidth = 9.4f;
        private const float SlotStep = 10.6f;
        private const int Slots = 7;
        private const float StartZ = 121.5f;

        public static GameObject Build(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            GameObject root = new GameObject("FoodStreet");
            root.transform.SetParent(parent, false);
            Transform t = root.transform;

            ClearStrip(t, shared);

            // 步行街铺装。
            Box(t, "FoodStreet_Lane", LaneCenterX, 0.10f, 158f, 6.4f, 0.2f, 82f, shared.Sidewalk);

            int count = 0;
            for (int i = 0; i < Slots; i++)
            {
                float z = StartZ + i * SlotStep;
                BuildShop(t, shared, -33f, z, (i * 2) % 6, 1, count++);
                BuildShop(t, shared, -19f, z, (i * 2 + 3) % 6, -1, count++);
            }

            BuildGate(t, shared, new Vector3(LaneCenterX, 0f, StartZ - 6.6f));
            BuildGate(t, shared, new Vector3(LaneCenterX, 0f, StartZ + (Slots - 1) * SlotStep + 6.6f));

            Debug.Log("[FoodStreet] 餐饮街完成：" + count + " 间店铺（两排各 " + Slots + " 间），步行街宽 6.4 m。");
            return root;
        }

        /// <summary>清掉餐饮街范围内的小构件（树、灯、坐凳、广告牌等），保留建筑与道路。</summary>
        private static void ClearStrip(Transform root, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            var scene = root.gameObject.scene;
            var doomed = new System.Collections.Generic.List<GameObject>();
            foreach (var go in scene.GetRootGameObjects())
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name;
                bool prop = n.Contains("Tree") || n.Contains("Light") || n.Contains("Bench") || n.Contains("Planter") ||
                            n.Contains("Bollard") || n.Contains("Sign") || n.Contains("Parasol") || n.Contains("Table") ||
                            n.Contains("StreetLamp");
                if (!prop) continue;

                Vector3 c = r.bounds.center;
                if (c.x < -38f || c.x > -13f || c.z < 112f || c.z > 200f) continue;
                doomed.Add(r.gameObject);
            }

            foreach (GameObject go in doomed)
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void BuildShop(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared,
            float x,
            float z,
            int type,
            int side,
            int index)
        {
            // side = +1：西排，店面朝东；side = -1：东排，店面朝西。
            float faceX = x + side * (ShopDepth * 0.5f);
            float height;
            Material wall;
            string kind;

            switch (type)
            {
                case 0: height = 7.0f; wall = shared.BuildingMaterials[1]; kind = "火锅"; break;
                case 1: height = 4.4f; wall = shared.CommercialWallAlt; kind = "面馆"; break;
                case 2: height = 4.0f; wall = shared.BuildingMaterials[0]; kind = "甜品"; break;
                case 3: height = 5.4f; wall = shared.BuildingMaterials[2]; kind = "茶楼"; break;
                case 4: height = 3.9f; wall = shared.CommercialWallAlt; kind = "烧烤"; break;
                default: height = 4.6f; wall = shared.StationDark; kind = "咖啡"; break;
            }

            GameObject shop = new GameObject("FoodShop_" + index + "_" + kind);
            shop.transform.SetParent(parent, false);
            Transform s = shop.transform;

            // 台基 + 主体 + 女儿墙。
            Box(s, "Shop_Base", x, 0.15f, z, ShopDepth + 0.4f, 0.3f, ShopWidth + 0.2f, shared.BuildingTrim);
            Box(s, "Shop_Body", x, height * 0.5f + 0.3f, z, ShopDepth, height, ShopWidth, wall);

            // 屋顶色块：不同业态用不同屋面，俯视也能一眼区分店铺。
            Material roofMaterial;
            switch (type)
            {
                case 0: roofMaterial = shared.MarketSign; break;
                case 1: roofMaterial = shared.StationBlue; break;
                case 2: roofMaterial = shared.Glass; break;
                case 3: roofMaterial = shared.BuildingTrim; break;
                case 4: roofMaterial = shared.TreeLeaf; break;
                default: roofMaterial = shared.StationDark; break;
            }

            Box(s, "Shop_Roof", x, height + 0.32f, z, ShopDepth - 0.6f, 0.12f, ShopWidth - 0.8f, roofMaterial);

            // 店面玻璃与售卖台。
            Box(s, "Shop_Glass", faceX + side * 0.06f, 1.55f, z, 0.12f, 2.4f, ShopWidth - 1.2f, shared.Glass);
            Box(s, "Shop_Counter", faceX + side * 0.25f, 0.95f, z, 0.5f, 0.22f, ShopWidth - 1.4f, shared.BuildingTrim);

            // 雨棚 + 招牌 + 发光字条。
            Box(s, "Shop_Awning", faceX + side * 0.65f, 3.35f, z, 1.3f, 0.14f, ShopWidth - 0.2f, shared.MarketSign);
            Box(s, "Shop_AwningEdge", faceX + side * 1.28f, 3.08f, z, 0.1f, 0.45f, ShopWidth - 0.2f, shared.BuildingTrim);
            Box(s, "Shop_Sign", faceX + side * 0.18f, height * 0.72f, z, 0.22f, 1.0f, ShopWidth - 1.8f, shared.MarketSign);
            Box(s, "Shop_SignGlow", faceX + side * 0.30f, height * 0.72f, z, 0.08f, 0.36f, ShopWidth - 2.4f, shared.TechGlow);

            // 类型特征：屋顶、露台、灯笼或高窗。
            switch (type)
            {
                case 0: // 火锅：二层高窗 + 两层灯笼
                    Box(s, "Shop_UpperGlass", faceX - side * 0.02f, height - 1.6f, z, 0.12f, 1.6f, ShopWidth - 1.6f, shared.Glass);
                    Box(s, "Shop_Lantern_A", faceX + side * 0.9f, 3.9f, z - 2.6f, 0.38f, 0.5f, 0.38f, shared.MarketSign);
                    Box(s, "Shop_Lantern_B", faceX + side * 0.9f, 3.9f, z + 2.6f, 0.38f, 0.5f, 0.38f, shared.MarketSign);
                    break;
                case 3: // 茶楼：退台 + 坡屋顶意象
                    Box(s, "Shop_Attic", x, height + 1.25f, z, ShopDepth - 1.8f, 1.3f, ShopWidth - 2.0f, wall);
                    Box(s, "Shop_RoofLow", x, height + 1.95f, z, ShopDepth - 1.2f, 0.22f, ShopWidth - 1.4f, shared.BuildingTrim);
                    Box(s, "Shop_RoofHigh", x, height + 2.5f, z, ShopDepth - 3.4f, 0.22f, ShopWidth - 3.2f, shared.BuildingTrim);
                    break;
                case 4: // 烧烤：开敞露台 + 排烟罩
                    Box(s, "Shop_Terrace", faceX + side * 0.9f, 0.12f, z, 2.0f, 0.18f, ShopWidth - 0.6f, shared.Plaza);
                    Box(s, "Shop_GrillHood", faceX + side * 0.5f, 2.15f, z, 1.4f, 0.5f, 3.4f, shared.SilverMetal);
                    break;
                case 5: // 咖啡：竖向木格栅 + 宽玻璃
                    Box(s, "Shop_Grille", faceX + side * 0.4f, height * 0.55f, z, 0.12f, height * 0.7f, 1.4f, shared.BuildingTrim);
                    break;
            }

            // 店前坐凳与花箱。
            for (int k = -1; k <= 1; k += 2)
            {
                Box(s, "Shop_Stool", faceX + side * 1.35f, 0.32f, z + k * 2.4f, 0.5f, 0.62f, 0.5f, shared.Plaza);
                Box(s, "Shop_Planter", faceX + side * 1.45f, 0.35f, z + k * 3.4f, 0.7f, 0.7f, 0.7f, shared.TreeLeaf);
            }
        }

        private static void BuildGate(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared, Vector3 position)
        {
            const float half = 3.2f;
            Box(parent, "Street_GatePost_A", position.x - half, 2.9f, position.z, 0.36f, 5.8f, 0.36f, shared.MarketSign);
            Box(parent, "Street_GatePost_B", position.x + half, 2.9f, position.z, 0.36f, 5.8f, 0.36f, shared.MarketSign);
            Box(parent, "Street_GateBeam", position.x, 5.55f, position.z, half * 2f + 0.6f, 0.5f, 0.4f, shared.BuildingTrim);
            Box(parent, "Street_GateGlow", position.x, 5.55f, position.z + 0.22f, half * 2f - 0.4f, 0.22f, 0.06f, shared.TechGlow);
        }

        private static void Box(Transform parent, string name, float x, float y, float z, float sx, float sy, float sz, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(sx, sy, sz);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
        }
    }
}
