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
        /// District_03 综合医院：91 × 170 m 院区（X 55…146、Z 117…287），
        /// 参照国内三甲综合医院的"门诊—医技—住院"纵向轴，急诊 / 感染 / 后勤各自独立出入口：
        ///   南侧：20 m 门诊主入口 + 12 m 急诊入口；
        ///   北侧：12 m 后勤/污物出口；
        ///   东侧：12 m 感染楼专用出口。
        /// 内部 6 m 消防环路，建筑全部退到环路以内。
        /// </summary>
        public static GameObject BuildHospital(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            const float cx = 100.5f;
            const float cz = 201.5f;
            const float halfW = 45.5f;   // X 55…146
            const float halfD = 84.5f;   // Z 117…286

            GameObject root = new GameObject("District_03_Medical");
            root.transform.SetParent(parent, false);
            root.transform.position = Vector3.zero;

            Transform t = root.transform;

            // 院区以绿地为主（绿色基底），道路、广场与引道单独铺装。
            Box(t, "MedicalGround", cx, 0.06f, cz, halfW * 2f, 0.12f, halfD * 2f, shared.Ground);

            // 围墙与出入口：南侧 12 m 急诊门（X 72…84）+ 16 m 门诊门（X 122…138，避开 T 字路口），东侧 12 m 感染门。
            CommunityInfrastructureKit.FenceLine(t, 55f, 117f, 72f, 117f, 0.14f);
            CommunityInfrastructureKit.FenceLine(t, 84f, 117f, 122f, 117f, 0.14f);
            CommunityInfrastructureKit.FenceLine(t, 138f, 117f, 146f, 117f, 0.14f);
            CommunityInfrastructureKit.GatePosts(t, 72f, 117f, 84f, 117f, 0.14f);
            CommunityInfrastructureKit.GatePosts(t, 122f, 117f, 138f, 117f, 0.14f);
            CommunityInfrastructureKit.FenceLine(t, 55f, 286f, 146f, 286f, 0.14f);
            CommunityInfrastructureKit.FenceLine(t, 55f, 117f, 55f, 286f, 0.14f);
            CommunityInfrastructureKit.FenceLine(t, 146f, 117f, 146f, 238f, 0.14f);
            CommunityInfrastructureKit.FenceLine(t, 146f, 250f, 146f, 286f, 0.14f);
            CommunityInfrastructureKit.GatePosts(t, 146f, 238f, 146f, 250f, 0.14f);

            // 院区 6 m 消防环路（X 61…67 / 134…140，Z 121…127 / 279…285）。
            Box(t, "Ring_South", 100.5f, 0.1f, 124f, 79f, 0.14f, 6f, shared.Asphalt);
            Box(t, "Ring_North", 100.5f, 0.1f, 282f, 79f, 0.14f, 6f, shared.Asphalt);
            Box(t, "Ring_West", 64f, 0.1f, 203f, 6f, 0.14f, 164f, shared.Asphalt);
            Box(t, "Ring_East", 137f, 0.1f, 203f, 6f, 0.14f, 164f, shared.Asphalt);

            // 出入口引道：急诊门与门诊门各自从 Z=100 主路引进，门内接院区环路。
            Box(t, "Drive_Emergency", 78f, 0.1f, 114f, 12f, 0.14f, 14f, shared.Asphalt);
            Box(t, "Drive_Main", 130f, 0.1f, 114f, 16f, 0.14f, 14f, shared.Asphalt);
            Box(t, "Drive_Infectious", 148.5f, 0.1f, 244f, 5f, 0.14f, 12f, shared.Asphalt);

            // 医疗功能分区：门诊—医技—住院一条轴，急诊在西、感染在东、后勤在北。
            CreateDepartment(t, shared, "Outpatient", 112f, 146f, 32f, 24f, 20f, true);
            CreateDepartment(t, shared, "Emergency", 81f, 144f, 22f, 20f, 12f, false);
            CreateDepartment(t, shared, "MedicalTech", 105f, 177f, 38f, 26f, 30f, false);
            CreateDepartment(t, shared, "Inpatient_A", 88f, 213f, 20f, 26f, 48f, true);
            CreateDepartment(t, shared, "Inpatient_B", 116f, 213f, 20f, 26f, 48f, true);
            CreateDepartment(t, shared, "Research", 80f, 246f, 20f, 20f, 24f, false);
            CreateDepartment(t, shared, "Infectious", 124f, 244f, 16f, 16f, 10f, false);
            CreateDepartment(t, shared, "Logistics", 81f, 270f, 22f, 16f, 10f, false);

            // 连廊：门诊—医技、医技—住院、两栋住院之间。
            Box(t, "Corridor_A", 108f, 6.0f, 161f, 14f, 0.5f, 8f, shared.Glass);
            Box(t, "Corridor_B", 108f, 8.0f, 195f, 14f, 0.5f, 12f, shared.Glass);
            Box(t, "Corridor_AB", 102f, 12.0f, 213f, 8f, 0.5f, 8f, shared.Glass);

            // 入口广场与落客区。
            Box(t, "Plaza_Main", 112f, 0.14f, 130.5f, 32f, 0.2f, 7f, shared.Plaza);
            Box(t, "Plaza_Emergency", 81f, 0.14f, 130.5f, 22f, 0.2f, 7f, shared.Plaza);

            // 停车与绿化。
            Box(t, "ParkingLot", 115f, 0.08f, 269f, 30f, 0.16f, 18f, shared.Plaza);
            Box(t, "Green_West", 57.5f, 0.1f, 203f, 4f, 0.2f, 160f, shared.Ground);
            Box(t, "Green_East", 143f, 0.1f, 170f, 4f, 0.2f, 96f, shared.Ground);
            Box(t, "Green_Court", 128.5f, 0.1f, 177f, 7f, 0.2f, 26f, shared.Ground);
            Box(t, "Green_South", 91f, 0.1f, 119f, 10f, 0.2f, 3.4f, shared.Ground);

            // 屋顶直升机坪（住院 A 屋顶）。
            Box(t, "Helipad", 88f, 48.9f, 213f, 14f, 0.12f, 14f, shared.Plaza);
            Box(t, "Helipad_H_L", 85f, 49.0f, 213f, 0.6f, 0.1f, 6f, shared.BuildingTrim);
            Box(t, "Helipad_H_R", 91f, 49.0f, 213f, 0.6f, 0.1f, 6f, shared.BuildingTrim);
            Box(t, "Helipad_H_M", 88f, 49.0f, 213f, 5.4f, 0.1f, 0.6f, shared.BuildingTrim);

            for (float z = 130f; z <= 276f; z += 12f)
            {
                Box(t, "Tree", 59f, 2.0f, z, 2.4f, 4f, 2.4f, shared.Ground);
            }

            Debug.Log("[Zoning] 医院院区完成：91 × 170 m，门诊—医技—住院轴 + 急诊/感染/后勤独立出入口 + 6 m 环路 + 屋顶直升机坪。");
            return root;
        }

        /// <summary>
        /// 医学产业园 / 科研孵化（医院西侧 X 12…52、Z 160…286）：
        /// 两栋研发孵化楼 + 检验检测中心 + 展示服务中心，
        /// 与东侧综合医院形成"临床—研发—转化"的产业链，不再布置住宅。
        /// </summary>
        public static GameObject BuildMedicalPark(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            GameObject root = new GameObject("District_12_MedicalIndustryPark");
            root.transform.SetParent(parent, false);
            Transform t = root.transform;

            Box(t, "ParkGround", 32f, 0.06f, 223f, 40f, 0.12f, 126f, shared.Ground);

            CreateDepartment(t, shared, "Incubator_A", 29f, 177f, 30f, 30f, 24f, true);
            CreateDepartment(t, shared, "Incubator_B", 29f, 213f, 30f, 26f, 30f, true);
            CreateDepartment(t, shared, "TestingCenter", 27f, 245f, 26f, 22f, 18f, false);
            CreateDepartment(t, shared, "ExhibitionCenter", 29f, 272f, 30f, 20f, 15f, false);

            // 内部通道 + 北侧接入北环路的车行道。
            Box(t, "ServiceLane", 46f, 0.08f, 223f, 4f, 0.16f, 126f, shared.Asphalt);
            Box(t, "NorthDrive", 46f, 0.08f, 286.5f, 12f, 0.16f, 9f, shared.Asphalt);

            // 建筑之间的小广场、西侧绿带与园区入口标识。
            Box(t, "ParkPlaza", 29f, 0.12f, 196f, 30f, 0.2f, 10f, shared.Plaza);
            Box(t, "ParkPlaza", 29f, 0.12f, 260f, 30f, 0.2f, 4f, shared.Plaza);
            Box(t, "Green_West", 13f, 0.1f, 223f, 2f, 0.2f, 120f, shared.Ground);
            Box(t, "ParkSign", 40f, 2.6f, 160f, 10f, 1.2f, 0.4f, shared.TechGlow);

            Debug.Log("[Zoning] 医学产业园完成：2 栋研发孵化楼 + 检验检测中心 + 展示服务中心。");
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

            // 层间线脚：读出楼层数（每 4 m 一道）。
            for (float y = 6f; y < height - 1.5f; y += 4f)
            {
                Box(t, "FloorBand", x, y, z - depth * 0.5f - 0.06f,
                    width, 0.16f, 0.12f, shared.BuildingTrim);
            }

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
