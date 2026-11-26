using UnityEngine;
using FutureCommunity.EditorTools;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 中央区块的分区实施：红色区块做医院、运河东岸做餐饮小吃街。
    /// 所有尺寸都以路网廊道为界（主干路 29 m、支路 13 m），建筑不越过人行道外缘。
    /// </summary>
    public static class FutureCommunityZoningBuilder
    {
        private const float MainCorridor = 15.0f;   // 主干路：7 车行 + 1.5 绿化 + 3 非机 + 3 人行 + 0.5 退界
        private const float BranchCorridor = 7.0f;  // 支路：3 车行 + 1 绿化 + 2.5 人行 + 0.5 退界

        /// <summary>
        /// 红色区块医院：x 0–100 / z 0–100，扣除廊道后可建 78 × 78 m 的院区。
        /// </summary>
        public static GameObject BuildHospital(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            float cx = 54f;
            float cz = 197f;
            const float halfW = 39f;
            const float halfD = 80f;

            GameObject root = new GameObject("District_03_Medical");
            root.transform.SetParent(parent, false);
            root.transform.position = Vector3.zero;

            Transform t = root.transform;

            // 院区地坪与围墙（南侧主入口 18 m、北侧后勤出入口 10 m）。
            Box(t, "MedicalGround", cx, 0.06f, cz, halfW * 2f, 0.12f, halfD * 2f, shared.Sidewalk);
            CommunityInfrastructureKit.FenceRect(t, cx, cz, halfW * 2f, halfD * 2f, 0.14f, true, 18f, true);

            // 门诊、急诊：面向南侧主入口。
            CreateDepartment(t, shared, "Outpatient", cx, cz - 65f, 40f, 18f, 18f, true);
            CreateDepartment(t, shared, "Emergency", cx + 26f, cz - 66f, 14f, 14f, 12f, false);

            // 医技楼：门诊与住院之间。
            CreateDepartment(t, shared, "MedicalTech", cx, cz - 39f, 34f, 16f, 22f, false);

            // 住院部双塔：中部并排。
            CreateDepartment(t, shared, "Inpatient_A", cx - 22f, cz - 7f, 20f, 18f, 38f, true);
            CreateDepartment(t, shared, "Inpatient_B", cx + 14f, cz - 7f, 20f, 18f, 38f, true);

            // 后勤与感染楼：北端两侧。
            CreateDepartment(t, shared, "Logistics", cx - 26f, cz + 23f, 16f, 12f, 10f, false);
            CreateDepartment(t, shared, "Infectious", cx + 20f, cz + 23f, 14f, 12f, 9f, false);

            // 院区广场、连廊与行道树。
            Box(t, "Plaza_Outpatient", cx, 0.14f, cz - 51f, 40f, 0.2f, 6f, shared.Plaza);
            Box(t, "Plaza_Inpatient", cx, 0.14f, cz - 24f, 44f, 0.2f, 6f, shared.Plaza);
            Box(t, "Plaza_North", cx, 0.14f, cz + 7f, 40f, 0.2f, 8f, shared.Plaza);
            Box(t, "SkyCorridor", cx - 4f, 6f, cz - 24f, 8f, 0.4f, 14f, shared.Glass);

            for (int i = 0; i < 7; i++)
            {
                float x = cx - 33f + i * 11f;
                Box(t, "Tree", x, 2.0f, cz - 73f, 2.4f, 4f, 2.4f, shared.Ground);
            }

            Debug.Log("[Zoning] 医院院区完成：78 × 160 m（Z=100–294 北侧大块），7 栋分栋 + 南主入口 / 北后勤门。");
            return root;
        }

        private static void CreateDepartment(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared,
            string name,
            float x,
            float z,
            float width,
            float depth,
            float height,
            bool landmark)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);

            Box(t, "Mass", x, height * 0.5f + 0.3f, z, width, height, depth,
                shared.BuildingMaterials[Mathf.Abs(name.GetHashCode()) % shared.BuildingMaterials.Length]);
            Box(t, "Plinth", x, 0.45f, z, width + 1.0f, 0.9f, depth + 1.0f, shared.BuildingPodium);
            Box(t, "Crown", x, height + 0.55f, z, width + 0.8f, 0.5f, depth + 0.8f, shared.BuildingTrim);

            // 玻璃带与入口。
            Box(t, "GlassBand", x, 3.0f, z - depth * 0.5f - 0.07f,
                width * 0.86f, 3.4f, 0.12f, shared.Glass);
            Box(t, "Entrance", x, 1.6f, z - depth * 0.5f - 0.16f,
                4.2f, 3.2f, 0.1f, shared.BuildingTrim);

            // 住院部做立面上的红十字，门诊做门头色带。
            if (landmark && height >= 30f)
            {
                float crossY = height * 0.72f;
                Box(t, "Cross_V", x, crossY, z - depth * 0.5f - 0.14f, 1.0f, 3.6f, 0.08f, GetCrossMaterial(shared));
                Box(t, "Cross_H", x, crossY, z - depth * 0.5f - 0.14f, 3.6f, 1.0f, 0.08f, GetCrossMaterial(shared));
            }
            else if (landmark)
            {
                Box(t, "SignBand", x, height * 0.62f, z - depth * 0.5f - 0.1f,
                    width * 0.9f, 2.2f, 0.1f, GetCrossMaterial(shared));
            }
        }

        private static Material _cross;

        private static Material GetCrossMaterial(FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            if (_cross == null)
            {
                _cross = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    name = "M_Zoning_HospitalRed"
                };
                Color c = new Color(0.72f, 0.12f, 0.10f);
                _cross.SetColor("_BaseColor", c);
                _cross.SetFloat("_Smoothness", 0.4f);
            }

            return _cross;
        }

        /// <summary>
        /// 运河东岸餐饮小吃街：三段连续低层商铺 + 雨棚 + 外摆。
        /// </summary>
        public static GameObject BuildFoodStreet(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            GameObject root = new GameObject("FoodStreet");
            root.transform.SetParent(parent, false);
            Transform t = root.transform;

            // 可建带：东岸支路廊道外到主干路廊道内。
            float west = -45.5f + BranchCorridor;   // -38.5
            float east = 0f - MainCorridor;         // -15
            float centerX = (west + east) * 0.5f;

            // 三段：北段（运河社区）、中段、南段，均避开路口廊道。
            BuildSegment(t, shared, centerX, 118f, 278f);
            BuildSegment(t, shared, centerX, 10f, 88f);
            BuildSegment(t, shared, centerX, -42f, -10f);

            Debug.Log("[Zoning] 餐饮小吃街完成：三段共 " +
                      (Mathf.RoundToInt((278f - 118f) / 9f) + Mathf.RoundToInt((88f - 10f) / 9f) +
                       Mathf.RoundToInt((-10f + 42f) / 9f)) + " 个铺面。");
            return root;
        }

        private static void BuildSegment(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared,
            float centerX, float from, float to)
        {
            const float unit = 9f;       // 每个铺面沿街 9 m
            const float depth = 9f;      // 进深 9 m
            const float height = 9.5f;   // 两层半

            float length = to - from;
            int count = Mathf.Max(1, Mathf.FloorToInt(length / unit));
            float start = from + (length - count * unit) * 0.5f;

            for (int i = 0; i < count; i++)
            {
                float z = start + unit * (i + 0.5f);
                float h = height + (i % 3 == 0 ? 1.6f : 0f);

                // 主体与坡屋顶意象（上层退台）。
                Box(parent, "Shop", centerX - 1.5f, h * 0.5f + 0.2f, z, depth, h, unit - 0.5f,
                    i % 2 == 0 ? shared.BuildingMaterials[0] : shared.BuildingMaterials[1]);
                Box(parent, "ShopUpper", centerX - 2.2f, h + 0.9f, z, depth - 2.4f, 1.8f, unit - 1.6f,
                    shared.BuildingTrim);

                // 首层落地玻璃与入口。
                Box(parent, "ShopFront", centerX + 2.6f, 2.0f, z, 0.12f, 3.4f, unit - 1.4f, shared.Glass);

                // 雨棚：向街面挑出。
                Box(parent, "Awning", centerX + 3.6f, 4.4f, z, 2.0f, 0.16f, unit - 0.8f, shared.BuildingTrim);

                // 外摆：两张桌子 + 遮阳伞。
                for (int k = 0; k < 2; k++)
                {
                    float tz = z - 2.0f + k * 4.0f;
                    Box(parent, "Table", centerX + 5.2f, 0.75f, tz, 1.2f, 0.1f, 1.2f, shared.BuildingTrim);
                    Box(parent, "TableLeg", centerX + 5.2f, 0.35f, tz, 0.12f, 0.7f, 0.12f, shared.BuildingTrim);
                    Box(parent, "Parasol", centerX + 5.2f, 2.5f, tz, 2.2f, 0.12f, 2.2f, shared.Plaza);
                    Box(parent, "ParasolPole", centerX + 5.2f, 1.3f, tz, 0.1f, 2.4f, 0.1f, shared.BuildingTrim);
                }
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
    }
}
