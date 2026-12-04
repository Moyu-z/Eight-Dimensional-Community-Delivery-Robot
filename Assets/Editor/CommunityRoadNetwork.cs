using UnityEditor;
using UnityEngine;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 社区级道路系统：把此前由各地块各自生成的道路，收口成一张连续路网。
    ///
    /// 解决的问题：
    /// - 运河在南端（Z = 50 以南）断头，运河两岸没有道路衔接；
    /// - 公园没有车行入口；
    /// - 各地块道路宽度 8/9 m 不一致，路口错位。
    ///
    /// 现状（世界坐标）：
    ///   纵向道路：滨河西路 X=-84.5、滨河东路 X=-45.5、主路 X=0、次路 X=100、东环路 X=154.5
    ///   横向道路：南环路 Z=-54.5（7 m）、支路 Z=0（6 m）、主路 Z=100（14 m）、北环路 Z=294.5（7 m）
    ///   运河：X -74…-56，Z -59…300，跨河车行桥两座（Z=0、Z=100）
    ///
    /// 约定：道路宽度只有 <see cref="Bands"/> 一处定义，路面、断面、路口、斑马线、
    /// 信号灯、桥梁宽度全部从它派生，避免再次出现"路面宽度与断面宽度不一致"的问题。
    /// </summary>
    public static class CommunityRoadNetwork
    {
        public const float RoadWidth = 9f;

        public static readonly float[] XLines = { -84.5f, -45.5f, 0f, 100f, 154.5f };
        public static readonly float[] ZLines = { -54.5f, 0f, 100f, 294.5f };

        private static readonly float[] XCrossings = { -84.5f, -45.5f, 0f, 100f, 154.5f };
        private static readonly float[] ZCrossings = { -54.5f, 0f, 100f, 294.5f };

        public static GameObject Build(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            GameObject network = new GameObject("CommunityRoadNetwork");
            network.transform.SetParent(parent, false);

            CreateCanalExtension(network.transform, shared);
            CreateBaseGround(network.transform, shared);
            CreateLongitudinalRoads(network.transform, shared);
            CreateLatitudinalRoads(network.transform, shared);
            CreateStreetSections(network.transform, shared);
            CreateCrosswalks(network.transform, shared);
            CreateBridges(network.transform, shared);
            CreateSignals(network.transform);
            CreateBusStops(network.transform, shared);
            CreateParkingBays(network.transform, shared);
            CreateStreetFurniture(network.transform);

            Debug.Log("[RoadNetwork] 路网完成：5 纵 4 横（南环跨河断开为两段）、2 座跨河车行桥、8 个信号灯路口。");
            return network;
        }

        // ------------------------------------------------------------------
        // 运河
        // ------------------------------------------------------------------

        private static void CreateCanalExtension(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            // 运河作为连续的河道：南起南环路水闸，北至半山山脚，全长 359 m。
            Transform canal = new GameObject("Canal_Corridor").transform;
            canal.SetParent(parent, false);

            const float length = 359f;
            const float centerZ = 120.5f;

            Box(canal, "CanalGround", -65f, 0.02f, centerZ, 30f, 0.04f, length, shared.Sidewalk);
            Box(canal, "Embankment_West", -74.6f, 0.3f, centerZ, 1.2f, 0.6f, length, shared.BuildingPodium);
            Box(canal, "Embankment_East", -55.4f, 0.3f, centerZ, 1.2f, 0.6f, length, shared.BuildingPodium);
            // 滨水步道收窄到 4 m（原 6 m），给两岸滨河路的人行道让出净宽。
            Box(canal, "Promenade_East", -54f, 0.14f, centerZ, 4f, 0.28f, length, shared.Plaza);
            Box(canal, "Promenade_West", -76f, 0.14f, centerZ, 4f, 0.28f, length, shared.Ground);

            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "CanalWater";
            water.transform.SetParent(canal, false);
            water.transform.localPosition = new Vector3(-65f, 0.07f, centerZ);
            water.transform.localScale = new Vector3(1.8f, 1f, 35.9f);
            water.GetComponent<Renderer>().sharedMaterial = GetWaterMaterial();

            // 南端水闸：河道以闸口收束，不再凭空截断。
            Box(canal, "CanalSluice_Deck", -65f, 1.6f, -57.5f, 24f, 0.8f, 5f, shared.BuildingPodium);
            Box(canal, "CanalSluice_Pier_W", -76f, 0.9f, -57.5f, 3f, 1.8f, 5f, shared.BuildingPodium);
            Box(canal, "CanalSluice_Pier_E", -54f, 0.9f, -57.5f, 3f, 1.8f, 5f, shared.BuildingPodium);

            // 北端跌水堰，接半山脚下的水面。
            Box(canal, "CanalWeir", -65f, 0.45f, 298f, 24f, 0.9f, 2f, shared.BuildingPodium);
        }

        private static void CreateBaseGround(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            // 社区基底：覆盖全部新片区，避免环路与滨河路悬空在远景地坪之上。
            GameObject baseGround = GameObject.CreatePrimitive(PrimitiveType.Plane);
            baseGround.name = "CommunityBaseGround";
            baseGround.transform.SetParent(parent, false);
            baseGround.transform.localPosition = new Vector3(50f, -0.02f, 150f);
            baseGround.transform.localScale = new Vector3(48f, 1f, 60f);
            baseGround.GetComponent<Renderer>().sharedMaterial = shared.Ground;
        }

        // ------------------------------------------------------------------
        // 道路
        // ------------------------------------------------------------------

        private static void CreateLongitudinalRoads(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            Transform roads = new GameObject("LongitudinalRoads").transform;
            roads.SetParent(parent, false);

            // 滨河西路 / 滨河东路：6 m 支路。
            CreateRoad(roads, "Road_WestBank", true, -84.5f, -150f, 300f, shared, 0.115f, 6f);
            CreateRoad(roads, "Road_EastBank", true, -45.5f, -150f, 300f, shared, 0.115f, 6f);
            // 主路 14 m 车行道：1 m 中央护栏带 + 双向各 2 条 3.25 m 车道。
            CreateRoad(roads, "Road_Main", true, 0f, -150f, 300f, shared, 0.095f, 14f);
            CreateRoad(roads, "Road_Secondary", true, 100f, -150f, 100f, shared, 0.095f, 6f);
            // 东环路：次干路 7 m。
            CreateRoad(roads, "Road_EastRing", true, 154.5f, -59.5f, 300f, shared, 0.095f, 7f);
        }

        private static void CreateLatitudinalRoads(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            Transform roads = new GameObject("LatitudinalRoads").transform;
            roads.SetParent(parent, false);

            // 南环路在东、西两岸断开：运河上只在 Z=0、Z=100 设车行桥，
            // 环路不再以路面直接压过水面，南端水闸、北端跌水堰因此也不再被路压住。
            CreateRoad(roads, "Road_SouthRing_West", false, -54.5f, -170f, -84.5f, shared, 0.095f, 7f);
            CreateRoad(roads, "Road_SouthRing_East", false, -54.5f, -45.5f, 159f, shared, 0.095f, 7f);
            // 东西向主路在 Z=100（14 m），Z=0 是 6 m 支路；两者宽度必须与 Bands 一致。
            CreateRoad(roads, "Road_MainCross", false, 0f, -84.5f, 159f, shared, 0.095f, 6f);
            CreateRoad(roads, "Road_SecondaryCross", false, 100f, -84.5f, 159f, shared, 0.095f, 14f);
            CreateRoad(roads, "Road_NorthRing", false, 294.5f, -45.5f, 159f, shared, 0.095f, 7f);

            CreateCornerFillets(roads, shared);
        }

        /// <summary>
        /// 路口数据：由 <see cref="Bands"/> 自动推导；四条进口道是否存在，由道路实际延伸长度判定。
        /// </summary>
        private struct Intersection
        {
            public float X;
            public float Z;
            public float HalfX;
            public float HalfZ;
            public bool North;
            public bool East;
            public bool South;
            public bool West;
        }

        private static System.Collections.Generic.List<Intersection> _intersections;

        /// <summary>
        /// 扫描全部纵/横道路生成路口。道路必须伸出路口 6 m（一个转角铺装的宽度）
        /// 才算该方向有进口道，因此 T 字路口、断头路不会被当成十字路口。
        /// </summary>
        private static System.Collections.Generic.List<Intersection> GetIntersections()
        {
            if (_intersections != null)
                return _intersections;

            const float legReach = 6f;
            _intersections = new System.Collections.Generic.List<Intersection>();

            foreach (StreetBand vertical in Bands)
            {
                if (!vertical.AlongZ)
                    continue;

                foreach (StreetBand horizontal in Bands)
                {
                    if (horizontal.AlongZ)
                        continue;

                    if (horizontal.Center < vertical.From - 0.01f || horizontal.Center > vertical.To + 0.01f)
                        continue;
                    if (vertical.Center < horizontal.From - 0.01f || vertical.Center > horizontal.To + 0.01f)
                        continue;

                    float halfX = vertical.Width * 0.5f;
                    float halfZ = horizontal.Width * 0.5f;

                    _intersections.Add(new Intersection
                    {
                        X = vertical.Center,
                        Z = horizontal.Center,
                        HalfX = halfX,
                        HalfZ = halfZ,
                        North = vertical.To >= horizontal.Center + halfZ + legReach,
                        South = vertical.From <= horizontal.Center - halfZ - legReach,
                        East = horizontal.To >= vertical.Center + halfX + legReach,
                        West = horizontal.From <= vertical.Center - halfX - legReach
                    });
                }
            }

            _intersections.Sort((a, b) =>
            {
                int byZ = a.Z.CompareTo(b.Z);
                return byZ != 0 ? byZ : a.X.CompareTo(b.X);
            });

            return _intersections;
        }

        private static bool TryFindIntersection(float x, float z, out Intersection result)
        {
            foreach (Intersection it in GetIntersections())
            {
                if (Mathf.Abs(it.X - x) < 0.01f && Mathf.Abs(it.Z - z) < 0.01f)
                {
                    result = it;
                    return true;
                }
            }

            result = default;
            return false;
        }

        /// <summary>
        /// 每个真实存在的转角做 6 × 6 m 铺装（与断面断口半径一致），把人行道在路口接起来；
        /// 没有路的角不铺，避免 T 字路口、断头处凭空多出一块方砖。
        /// </summary>
        private static void CreateCornerFillets(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            const float pad = 6f;

            foreach (Intersection it in GetIntersections())
            {
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        bool legX = sx > 0 ? it.East : it.West;
                        bool legZ = sz > 0 ? it.North : it.South;
                        if (!legX || !legZ)
                            continue;

                        GameObject fillet = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        fillet.name = "CornerPad";
                        fillet.transform.SetParent(parent, false);
                        fillet.transform.localPosition = new Vector3(
                            it.X + sx * (it.HalfX + pad * 0.5f), 0.12f,
                            it.Z + sz * (it.HalfZ + pad * 0.5f));
                        fillet.transform.localScale = new Vector3(pad, 0.16f, pad);
                        fillet.GetComponent<Renderer>().sharedMaterial = shared.Sidewalk;

                        // 铺装上留一小块绿化，避免整片硬质。
                        GameObject islandGreen = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        islandGreen.name = "CornerGreen";
                        islandGreen.transform.SetParent(parent, false);
                        islandGreen.transform.localPosition = fillet.transform.localPosition + Vector3.up * 0.06f;
                        islandGreen.transform.localScale = new Vector3(2.2f, 0.08f, 2.2f);
                        islandGreen.GetComponent<Renderer>().sharedMaterial = shared.Ground;
                    }
                }
            }
        }

        private static void CreateRoad(
            Transform parent,
            string name,
            bool alongZ,
            float center,
            float from,
            float to,
            FutureCommunityBlockoutBuilder.MaterialSet shared,
            float height,
            float width = 9f)
        {
            float length = Mathf.Abs(to - from);
            float mid = (from + to) * 0.5f;
            float halfWidth = width * 0.5f;
            // 中央分隔带、绿化带、人行道等由 CreateStreetSections 统一绘制。
            bool hasMedian = false;
            // 主干路两侧已有 3 m 非机动车道，机动车道由中央分隔带分隔，不再加车道虚线，
            // 否则虚线会落在非机动车道边缘，出现 0.5 m 的碎车道。
            float laneOffset = 0f;

            Transform road = new GameObject(name).transform;
            road.SetParent(parent, false);

            if (alongZ)
            {
                Box(road, "Asphalt", center, height * 0.5f, mid,
                    width, height, length, shared.Asphalt);

            // 人行道、绿化带、非机动车道、路缘石与盲道统一由 CreateStreetSections 按断面生成。

                // 盲道由 CreateStreetSections 统一生成。

                if (hasMedian)
                {
                    // 中央分隔带：0.7 m 窄石带 + 护栏（我国城市道路常见做法），路口处断开。
                    for (float mz = Mathf.Min(from, to) + 2f; mz <= Mathf.Max(from, to) - 2f; mz += 4f)
                    {
                        if (NearCrossing(mz, true))
                            continue;

                        Box(road, "MedianCurb", center, height + 0.16f, mz, 0.7f, 0.32f, 3.9f, shared.BuildingPodium);
                        Box(road, "Guardrail_Top", center, height + 0.96f, mz, 0.12f, 0.08f, 3.9f, shared.BuildingTrim);
                        Box(road, "Guardrail_Mid", center, height + 0.64f, mz, 0.10f, 0.06f, 3.9f, shared.BuildingTrim);
                        Box(road, "Guardrail_Post", center, height + 0.64f, mz + 1.8f, 0.10f, 0.8f, 0.10f, shared.BuildingPodium);
                    }

                    // 绿化带由 CreateStreetSections 统一生成。
                }

                for (float z = Mathf.Min(from, to) + 3f; z <= Mathf.Max(from, to) - 3f; z += 6f)
                {
                    if (NearCrossing(z, true))
                        continue;

                    if (laneOffset > 0.1f)
                    {
                        Box(road, "LaneDash_W", center - laneOffset, height + 0.01f, z, 0.18f, 0.012f, 3f, shared.Marking);
                        Box(road, "LaneDash_E", center + laneOffset, height + 0.01f, z, 0.18f, 0.012f, 3f, shared.Marking);
                    }
                    else
                    {
                        Box(road, "LaneDash", center, height + 0.01f, z, 0.18f, 0.012f, 3f, shared.Marking);
                    }
                }
            }
            else
            {
                Box(road, "Asphalt", mid, height * 0.5f, center,
                    length, height, width, shared.Asphalt);

                // 人行道、绿化带、非机动车道、路缘石与盲道由 CreateStreetSections 统一生成。


                // 盲道由 CreateStreetSections 统一生成。

                if (hasMedian)
                {
                    for (float mx = Mathf.Min(from, to) + 2f; mx <= Mathf.Max(from, to) - 2f; mx += 4f)
                    {
                        if (NearCrossing(mx, false))
                            continue;

                        Box(road, "MedianCurb", mx, height + 0.16f, center, 3.9f, 0.32f, 0.7f, shared.BuildingPodium);
                        Box(road, "Guardrail_Top", mx, height + 0.96f, center, 3.9f, 0.08f, 0.12f, shared.BuildingTrim);
                        Box(road, "Guardrail_Mid", mx, height + 0.64f, center, 3.9f, 0.06f, 0.10f, shared.BuildingTrim);
                        Box(road, "Guardrail_Post", mx + 1.8f, height + 0.64f, center, 0.10f, 0.8f, 0.10f, shared.BuildingPodium);
                    }

                    // 绿化带由 CreateStreetSections 统一生成。
                }

                for (float x = Mathf.Min(from, to) + 3f; x <= Mathf.Max(from, to) - 3f; x += 6f)
                {
                    if (NearCrossing(x, false))
                        continue;

                    if (laneOffset > 0.1f)
                    {
                        Box(road, "LaneDash_N", x, height + 0.01f, center - laneOffset, 3f, 0.012f, 0.18f, shared.Marking);
                        Box(road, "LaneDash_S", x, height + 0.01f, center + laneOffset, 3f, 0.012f, 0.18f, shared.Marking);
                    }
                    else
                    {
                        Box(road, "LaneDash", x, height + 0.01f, center, 3f, 0.012f, 0.18f, shared.Marking);
                    }
                }
            }
        }

        /// <summary>
        /// 按断面绘制每条街的两侧：非机动车道、机非分界线、绿化带、人行道、盲道。
        /// 断面自车行道外缘向外依次为 0.26 路缘石 / 1.5 绿化带 / 3.0 人行道（内含 0.35 盲道）。
        /// </summary>
        private static void CreateStreetSections(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            Transform root = new GameObject("StreetSections").transform;
            root.SetParent(parent, false);

            foreach (StreetBand band in Bands)
            {
                float hw = band.Width * 0.5f;
                GetSideSection(band.Grade, out float vergeWidth, out float bikeWidth, out float walkWidth);

                for (int s = -1; s <= 1; s += 2)
                {
                    int side = s;
                    // 断面（由内向外）：机动车道 → 机非分界线 → 非机动车道 → 绿化带 → 人行道（含盲道）。
                    float bikeCenter = side * (hw - bikeWidth * 0.5f);
                    float lineCenter = side * (hw - bikeWidth);
                    float vergeCenter = side * (hw + vergeWidth * 0.5f);
                    float walkCenter = side * (hw + vergeWidth + walkWidth * 0.5f);
                    float tactileCenter = side * (hw + vergeWidth + 0.45f);

                    foreach (float[] span in RoadSpans(band, side))
                    {
                        float from = span[0];
                        float to = span[1];
                        if (to - from < 2f)
                            continue;

                        // 非机动车道与机非分界线也只画在路段内，不穿过路口。
                        if (bikeWidth > 0.1f)
                        {
                            PlaceBand(root, band, "BikeLane", bikeCenter, 0.112f, 0.02f,
                                bikeWidth, from, to, shared.Asphalt);

                            PlaceBand(root, band, "BikeLine", lineCenter, 0.122f, 0.012f,
                                0.12f, from, to, shared.Marking);
                        }

                        // 路缘石：贴着车行道边缘，同样在路口断开。
                        PlaceBand(root, band, "Curb", side * (hw + 0.13f), 0.2f, 0.2f,
                            0.26f, from, to, shared.BuildingPodium);

                        PlaceBand(root, band, "Verge", vergeCenter, 0.12f, 0.16f,
                            vergeWidth, from, to, shared.Ground);
                        PlaceBand(root, band, "Walk", walkCenter, 0.12f, 0.16f,
                            walkWidth, from, to, shared.Sidewalk);

                        for (float t = from + 1f; t < to - 1f; t += 4f)
                        {
                            float segLength = Mathf.Min(3.7f, to - 1f - t);
                            if (segLength < 1f)
                                break;
                            PlaceBand(root, band, "Tactile", tactileCenter, 0.2f, 0.02f,
                                TactileWidth, t, t + segLength, GetTactileMaterial());
                        }
                    }
                }

                // 中央分隔带（仅主干路）：窄石带 + 护栏。
                if (band.Grade == 0)
                {
                    foreach (float[] span in RoadSpans(band, 0))
                    {
                        for (float t = span[0] + 1f; t < span[1] - 1f; t += 4f)
                        {
                            float segLength = Mathf.Min(3.9f, span[1] - 1f - t);
                            if (segLength < 1.5f)
                                break;

                            PlaceBand(root, band, "MedianCurb", 0f, 0.16f, 0.32f, 0.7f, t, t + segLength,
                                shared.BuildingPodium);
                            PlaceBand(root, band, "GuardrailTop", 0f, 0.96f, 0.08f, 0.12f, t, t + segLength,
                                shared.BuildingTrim);
                            PlaceBand(root, band, "GuardrailMid", 0f, 0.64f, 0.06f, 0.10f, t, t + segLength,
                                shared.BuildingTrim);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 把一条街按路口切成若干段。断口半径 = 相交街道半宽 + 转角铺装 6 m，
        /// 这样人行道正好停在转角铺装边缘，不会留缝。
        /// side = 0 用于中央分隔带与标线：路口一律断开；
        /// side = ±1 用于人行道、绿化带、盲道：只有相交道路真的延伸到这一侧时才断开，
        /// 否则 T 字路口没有路的一侧会被人为切出一个十几米的缺口。
        /// </summary>
        private static System.Collections.Generic.List<float[]> RoadSpans(StreetBand band, int side)
        {
            const float pad = 6f;
            var spans = new System.Collections.Generic.List<float[]>();
            float start = band.From;

            GetSideSection(band.Grade, out float verge, out float bike, out float walk);
            float walkCentre = band.Width * 0.5f + verge + walk * 0.5f;

            var cuts = new System.Collections.Generic.List<float[]>();
            foreach (StreetBand other in Bands)
            {
                if (other.AlongZ == band.AlongZ)
                    continue;

                // 只排除离这条街很远的相交路；端点正好落在相交路中心的情况（T 字路口）
                // 必须参与切割，否则绿化带、盲道会一路穿过对方车行道。
                if (other.Center < band.From - 12f || other.Center > band.To + 12f)
                    continue;

                if (side != 0)
                {
                    float across = band.Center + side * walkCentre;
                    if (other.From > across || other.To < across)
                        continue;
                }

                cuts.Add(new[] { other.Center, other.Width * 0.5f + pad });
            }

            // 分区自建道路的接入点：只切断面，不生成路面。
            foreach (SidewalkOpening opening in Openings)
            {
                if (opening.AlongZ == band.AlongZ)
                    continue;

                if (opening.Center < band.From - 12f || opening.Center > band.To + 12f)
                    continue;

                if (side != 0)
                {
                    float across = band.Center + side * walkCentre;
                    if (opening.From > across || opening.To < across)
                        continue;
                }

                // 中央分隔带的断口要覆盖两侧斑马线（半宽 + 斑马线偏移 + 斑马线深度），
                // 否则护栏会从斑马线中间穿过去。
                float cutHalf = side == 0 ? opening.HalfWidth + 4.1f : opening.HalfWidth + 0.5f;
                cuts.Add(new[] { opening.Center, cutHalf });
            }

            cuts.Sort((a, b) => a[0].CompareTo(b[0]));

            foreach (float[] cut in cuts)
            {
                float end = cut[0] - cut[1];
                if (end > start)
                    spans.Add(new[] { start, end });
                start = Mathf.Max(start, cut[0] + cut[1]);
            }

            if (band.To > start)
                spans.Add(new[] { start, band.To });

            return spans;
        }

        /// <summary>沿街方向的通用摆放：across 为横向偏移，from..to 为纵向范围。</summary>
        private static void PlaceBand(
            Transform parent,
            StreetBand band,
            string name,
            float across,
            float y,
            float thickness,
            float acrossWidth,
            float from,
            float to,
            Material material)
        {
            float length = to - from;
            if (length <= 0f)
                return;

            float mid = (from + to) * 0.5f;

            if (band.AlongZ)
                Box(parent, name, band.Center + across, y, mid, acrossWidth, thickness, length, material);
            else
                Box(parent, name, mid, y, band.Center + across, length, thickness, acrossWidth, material);
        }

        private static Material _bike;

        private static Material GetBikeMaterial()
        {
            if (_bike != null)
                return _bike;

            _bike = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Infrastructure/M_Infra_BikeLane.mat");
            if (_bike == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _bike = new Material(shader) { name = "M_Infra_BikeLane" };
                AssetDatabase.CreateAsset(_bike, "Assets/Materials/Infrastructure/M_Infra_BikeLane.mat");
            }

            // 国内非机动车道常见的暗红色铺装。
            Color color = new Color(0.42f, 0.19f, 0.16f);
            if (_bike.HasProperty("_BaseColor"))
                _bike.SetColor("_BaseColor", color);
            if (_bike.HasProperty("_Metallic"))
                _bike.SetFloat("_Metallic", 0.02f);
            if (_bike.HasProperty("_Smoothness"))
                _bike.SetFloat("_Smoothness", 0.25f);
            EditorUtility.SetDirty(_bike);
            return _bike;
        }

        private static bool NearCrossing(float value, bool alongZ)
        {
            // 用相交街道的实际宽度决定断口范围，而不是固定 8 m。
            foreach (StreetBand band in Bands)
            {
                if (band.AlongZ == alongZ)
                    continue;

                float half = band.Width * 0.5f + 4.6f; // 车行道半宽 + 人行道
                if (Mathf.Abs(value - band.Center) < half)
                    return true;
            }

            // 分区自建道路也要切断中心虚线，否则虚线会穿过 D07 支路路口。
            foreach (SidewalkOpening opening in Openings)
            {
                if (opening.AlongZ == alongZ)
                    continue;

                if (Mathf.Abs(value - opening.Center) < opening.HalfWidth + 4.6f)
                    return true;
            }

            return false;
        }

        // ------------------------------------------------------------------
        // 跨河桥
        // ------------------------------------------------------------------

        private static void CreateBridges(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            Transform bridges = new GameObject("CanalBridges").transform;
            bridges.SetParent(parent, false);

            CreateBridge(bridges, "Bridge_Z0", 0f, shared);
            CreateBridge(bridges, "Bridge_Z100", 100f, shared);
        }

        /// <summary>
        /// 桥宽跟随所在街道断面：车行道 + 两侧人行道，避免桥比路窄（路面悬空）
        /// 或桥比路宽一倍（桥头多出一圈空板）。
        /// </summary>
        private static void CreateBridge(
            Transform parent,
            string name,
            float z,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            StreetBand? band = null;
            foreach (StreetBand candidate in Bands)
            {
                if (!candidate.AlongZ && Mathf.Abs(candidate.Center - z) < 0.1f)
                {
                    band = candidate;
                    break;
                }
            }

            if (band == null)
                return;

            StreetBand street = band.Value;
            GetSideSection(street.Grade, out float verge, out float bike, out float walk);
            float road = street.Width;
            float halfRoad = road * 0.5f;

            Transform bridge = new GameObject(name).transform;
            bridge.SetParent(parent, false);

            // 车行道桥面：顶面 0.66 m，高于运河驳岸 0.60 m，驳岸不再从桥面穿出。
            Box(bridge, "Deck", -65f, 0.5f, z, 30f, 0.32f, road, shared.Asphalt);

            // 两侧人行道桥面：从车行道边缘一直做到栏杆，含绿化带宽度，避免桥面中间露缝。
            float walkWidth = verge + walk;
            float walkCentre = halfRoad + walkWidth * 0.5f;
            Box(bridge, "Walkway_North", -65f, 0.76f, z + walkCentre, 30f, 0.2f, walkWidth, shared.Sidewalk);
            Box(bridge, "Walkway_South", -65f, 0.76f, z - walkCentre, 30f, 0.2f, walkWidth, shared.Sidewalk);

            // 栏杆落在人行道外缘。
            float railOffset = halfRoad + walkWidth + 0.1f;
            Box(bridge, "Rail_North", -65f, 1.18f, z + railOffset, 30f, 0.9f, 0.2f, shared.BuildingTrim);
            Box(bridge, "Rail_South", -65f, 1.18f, z - railOffset, 30f, 0.9f, 0.2f, shared.BuildingTrim);

            // 两端各 5 m 车行道引道：0.10 m 抬到 0.66 m 桥面（约 6.4°）。
            BoxRot(bridge, "Approach_East", -47.5f, 0.251f, z, 5f, 0.26f, road,
                Quaternion.Euler(0f, 0f, -6.4f), shared.Asphalt);
            BoxRot(bridge, "Approach_West", -82.5f, 0.251f, z, 5f, 0.26f, road,
                Quaternion.Euler(0f, 0f, 6.4f), shared.Asphalt);

            Box(bridge, "Pier_East", -59f, 0.2f, z, 1.6f, 0.4f, 1.2f, shared.BuildingPodium);
            Box(bridge, "Pier_West", -71f, 0.2f, z, 1.6f, 0.4f, 1.2f, shared.BuildingPodium);
        }

        // ------------------------------------------------------------------
        // 道路断面参数与净空判定（供全场景的树、家具、建筑退界引用）
        // ------------------------------------------------------------------

        /// <summary>非机动车道宽度（位于车行道两侧）。</summary>
        public const float BikeLaneWidth = 3.0f;

        /// <summary>机非绿化带宽度。</summary>
        public const float VergeWidth = 1.5f;

        /// <summary>人行道宽度。</summary>
        public const float WalkWidth = 3.0f;

        /// <summary>盲道宽度与距绿化带内侧的偏移。</summary>
        public const float TactileWidth = 0.35f;

        /// <summary>建筑退界（距人行道外缘）。</summary>
        public const float BuildingSetback = 0.5f;

        private struct StreetBand
        {
            public bool AlongZ;
            public float Center;
            public float Width;
            public float From;
            public float To;
            public int Grade; // 0=主干路 1=次干路 2=支路
        }

        private static readonly StreetBand[] Bands =
        {
            new StreetBand { AlongZ = true, Center = -84.5f, Width = 6f, From = -150f, To = 300f, Grade = 2 },
            new StreetBand { AlongZ = true, Center = -45.5f, Width = 6f, From = -150f, To = 300f, Grade = 2 },
            new StreetBand { AlongZ = true, Center = 0f, Width = 14f, From = -150f, To = 300f, Grade = 0 },
            new StreetBand { AlongZ = true, Center = 100f, Width = 6f, From = -150f, To = 100f, Grade = 2 },
            new StreetBand { AlongZ = true, Center = 154.5f, Width = 7f, From = -59.5f, To = 300f, Grade = 1 },
            new StreetBand { AlongZ = false, Center = -54.5f, Width = 7f, From = -170f, To = -84.5f, Grade = 1 },
            new StreetBand { AlongZ = false, Center = -54.5f, Width = 7f, From = -45.5f, To = 159f, Grade = 1 },
            new StreetBand { AlongZ = false, Center = 0f, Width = 6f, From = -84.5f, To = 159f, Grade = 2 },
            new StreetBand { AlongZ = false, Center = 100f, Width = 14f, From = -84.5f, To = 159f, Grade = 0 },
            new StreetBand { AlongZ = false, Center = 294.5f, Width = 7f, From = -45.5f, To = 159f, Grade = 1 }
        };

        /// <summary>
        /// 地块级道路接入点：这些街道由各分区自己生成路面，这里只登记范围，
        /// 用于切断路网的人行道/盲道/路缘石与中央分隔带，避免路口被 20 cm 高的铺装挡住。
        /// </summary>
        private struct SidewalkOpening
        {
            public bool AlongZ;
            public float Center;
            public float HalfWidth;
            public float From;
            public float To;
        }

        private static readonly SidewalkOpening[] Openings =
        {
            new SidewalkOpening { AlongZ = false, Center = 50f, HalfWidth = 3f, From = -174f, To = -87f },     // D06 西岸街 → 滨河西路
            new SidewalkOpening { AlongZ = false, Center = 45f, HalfWidth = 3.5f, From = 158f, To = 271f },     // D08 校园街 → 东环路
            new SidewalkOpening { AlongZ = false, Center = 165f, HalfWidth = 4f, From = 158f, To = 301f },      // D09 校门路 → 东环路
            new SidewalkOpening { AlongZ = false, Center = -105f, HalfWidth = 3.5f, From = -50f, To = 150f },   // D07 支路 → 主路/次路
            new SidewalkOpening { AlongZ = true, Center = -105f, HalfWidth = 6f, From = -63f, To = -58f },     // D10 北门 → 南环路
            new SidewalkOpening { AlongZ = true, Center = 78f, HalfWidth = 6f, From = 107f, To = 122f },       // 医院急诊入口 → Z=100 主路
            new SidewalkOpening { AlongZ = true, Center = 130f, HalfWidth = 8f, From = 107f, To = 122f },       // 医院门诊入口 → Z=100 主路
            new SidewalkOpening { AlongZ = false, Center = 244f, HalfWidth = 6f, From = 146f, To = 152f },      // 医院感染门 → 东环路
            new SidewalkOpening { AlongZ = true, Center = 46f, HalfWidth = 6f, From = 282f, To = 292f }         // 医学产业园 → 北环路
        };

        /// <summary>
        /// 道路断面：车行道外的绿化带 / 非机动车道 / 人行道宽度（按等级）。
        /// 非机动车道只做在 14 m 主干路上（3 m 宽，画在车行道两侧）；
        /// 7 m 次干路若也放 3 m 非机动车道，机动车道只剩 1 m，实际不可通行。
        /// </summary>
        public static void GetSideSection(int grade, out float verge, out float bike, out float walk)
        {
            switch (grade)
            {
                case 0:
                    verge = 1.5f; bike = 3.0f; walk = 3.0f;
                    break;
                case 1:
                    verge = 1.5f; bike = 0.0f; walk = 3.0f;
                    break;
                default:
                    verge = 1.0f; bike = 0.0f; walk = 2.5f;
                    break;
            }
        }

        /// <summary>某条道路一侧的完整断面外缘（车行道 + 绿化带 + 人行道）。</summary>
        public static float CorridorHalfWidth(float roadWidth)
        {
            return roadWidth * 0.5f + VergeWidth + WalkWidth;
        }

        public struct StreetInfo
        {
            public bool AlongZ;
            public float Center;
            public float Width;
            public float From;
            public float To;
            public int Grade;
        }

        /// <summary>街道中心线数据，供建筑退界校正使用。</summary>
        public static StreetInfo[] GetStreets()
        {
            var list = new StreetInfo[Bands.Length];
            for (int i = 0; i < Bands.Length; i++)
            {
                list[i] = new StreetInfo
                {
                    AlongZ = Bands[i].AlongZ,
                    Center = Bands[i].Center,
                    Width = Bands[i].Width,
                    From = Bands[i].From,
                    To = Bands[i].To,
                    Grade = Bands[i].Grade
                };
            }

            return list;
        }

        /// <summary>道路廊道外缘（含绿化带、人行道与建筑退界）。非机动车道已并入车行道。</summary>
        public static float CorridorLimit(float roadWidth, int grade)
        {
            GetSideSection(grade, out float verge, out float bike, out float walk);
            return roadWidth * 0.5f + verge + walk + BuildingSetback;
        }

        /// <summary>点在任一车行道（含非机动车道）内则返回 true，用于树、家具、建筑的净空检查。</summary>
        public static bool IsOnCarriageway(Vector3 point, float margin = 1.0f)
        {
            foreach (StreetBand band in Bands)
            {
                float half = band.Width * 0.5f + margin;
                float along = band.AlongZ ? point.z : point.x;
                float across = band.AlongZ ? point.x : point.z;

                if (along < band.From || along > band.To)
                    continue;

                if (Mathf.Abs(across - band.Center) <= half)
                    return true;
            }

            return false;
        }

        /// <summary>点在道路完整廊道（含绿化带与人行道）内则返回 true。</summary>
        public static bool IsInStreetCorridor(Vector3 point, float margin = 0.0f)
        {
            foreach (StreetBand band in Bands)
            {
                float half = band.Width * 0.5f + VergeWidth + WalkWidth + margin;
                float along = band.AlongZ ? point.z : point.x;
                float across = band.AlongZ ? point.x : point.z;

                if (along < band.From || along > band.To)
                    continue;

                if (Mathf.Abs(across - band.Center) <= half)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 树只能种在机非绿化带里（或完全离开道路廊道）。车行道、路缘、人行道上都不允许。
        /// </summary>
        public static bool CanPlantTree(Vector3 point)
        {
            // 路口及斑马线范围内不种树。
            foreach (StreetBand vertical in Bands)
            {
                if (!vertical.AlongZ)
                    continue;

                foreach (StreetBand horizontal in Bands)
                {
                    if (horizontal.AlongZ)
                        continue;

                    bool inX = Mathf.Abs(point.x - vertical.Center) < vertical.Width * 0.5f + 7f;
                    bool inZ = Mathf.Abs(point.z - horizontal.Center) < horizontal.Width * 0.5f + 7f;
                    if (inX && inZ)
                        return false;
                }
            }

            foreach (StreetBand band in Bands)
            {
                float hw = band.Width * 0.5f;
                GetSideSection(band.Grade, out float verge, out float bike, out float walk);
                float along = band.AlongZ ? point.z : point.x;
                float across = Mathf.Abs((band.AlongZ ? point.x : point.z) - band.Center);

                if (along < band.From - 2f || along > band.To + 2f)
                    continue;

                if (across >= hw + 0.25f && across <= hw + verge - 0.15f)
                    return true;

                if (across < hw + verge + bike + walk - 0.2f)
                    return false;
            }

            return true;
        }

        // ------------------------------------------------------------------
        // 街道家具
        // ------------------------------------------------------------------

        private static void CreateStreetFurniture(Transform parent)
        {
            Transform furniture = new GameObject("StreetFurniture").transform;
            furniture.SetParent(parent, false);

            // 主路两侧的长椅与垃圾桶，间距 50–60 m；落在车行道上的直接跳过。
            float[] benchZ = { -44f, 10f, 70f, 128f };
            foreach (float z in benchZ)
            {
                PlaceBench(furniture, 10.6f, z, 90f);
                PlaceBin(furniture, 10.6f, z + 2.2f);
                PlaceBench(furniture, -10.6f, z + 24f, 270f);
            }

            // 东西向主路南侧的长椅。
            float[] benchX = { -30f, 60f, 130f };
            foreach (float x in benchX)
            {
                PlaceBench(furniture, x, 110.6f, 180f);
                PlaceBin(furniture, x + 2.2f, 110.6f);
            }

            // 中心路口四角的人行护栏柱，界定转角空间。
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        float x = sx * (8f + 3.4f + k * 1.8f);
                        float z = sz * (8f + 3.4f);
                        CommunityInfrastructureKit.Bollard(furniture, x, z, 0.18f);
                    }
                }
            }
        }

        private static void PlaceBench(Transform parent, float x, float z, float yaw)
        {
            if (IsOnCarriageway(new Vector3(x, 0f, z), 0.8f))
                return;
            CommunityInfrastructureKit.Bench(parent, x, z, 0.18f, yaw);
        }

        private static void PlaceBin(Transform parent, float x, float z)
        {
            if (IsOnCarriageway(new Vector3(x, 0f, z), 0.8f))
                return;
            CommunityInfrastructureKit.Bin(parent, x, z, 0.18f);
        }

        // ------------------------------------------------------------------
        // 公交站与路侧停车
        // ------------------------------------------------------------------

        private static void CreateBusStops(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            // 主路两侧布置 4 处公交站，500 m 覆盖范围内不重复。
            // 站台整体落在人行道内，并避开车行道/自行车道与路灯、雨水花园。
            // yaw 决定开口朝向：东侧站点朝西（-X）、西侧站点朝东（+X）、
            // 北侧站点朝南（-Z）、南侧站点朝北（+Z），开口一律朝向车行道。
            CreateBusStop(parent, shared, 10.2f, -30f, 270f);
            CreateBusStop(parent, shared, -10.2f, 34f, 90f);
            CreateBusStop(parent, shared, 54f, 110.2f, 180f);
            CreateBusStop(parent, shared, 122f, 90.2f, 0f);
        }

        private static void CreateBusStop(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared,
            float x,
            float z,
            float yaw)
        {
            Transform root = new GameObject("BusStop").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(x, 0.16f, z);
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Box(root, "Platform", 0f, 0.1f, 0f, 8f, 0.2f, 2.4f, shared.Sidewalk);
            Box(root, "Canopy", 0f, 3.0f, -0.2f, 8.4f, 0.25f, 2.8f, shared.BuildingTrim);
            Box(root, "Canopy_Fascia", 0f, 2.81f, -1.52f, 8.4f, 0.32f, 0.14f, shared.BuildingTrim);

            // 背板 + 立柱 + 顶梁：把候车区围合起来，不再只是一块悬空的板
            Box(root, "BackWall", 0f, 1.4f, -1.3f, 7.6f, 2.4f, 0.1f, shared.Glass);
            Box(root, "BackWall_Base", 0f, 0.32f, -1.3f, 7.6f, 0.24f, 0.16f, shared.BuildingPodium);
            Box(root, "Post_A", -3.6f, 1.5f, -1.2f, 0.16f, 3f, 0.16f, shared.BuildingPodium);
            Box(root, "Post_B", 3.6f, 1.5f, -1.2f, 0.16f, 3f, 0.16f, shared.BuildingPodium);
            Box(root, "RoofBeam", 0f, 2.86f, -1.2f, 7.6f, 0.14f, 0.18f, shared.BuildingPodium);

            // 长椅：座面 + 两条腿
            Box(root, "Bench_Seat", -0.9f, 0.62f, -0.55f, 3.2f, 0.1f, 0.5f, shared.BuildingTrim);
            Box(root, "Bench_Leg_A", -2.3f, 0.41f, -0.55f, 0.12f, 0.42f, 0.46f, shared.BuildingPodium);
            Box(root, "Bench_Leg_B", 0.5f, 0.41f, -0.55f, 0.12f, 0.42f, 0.46f, shared.BuildingPodium);

            // 信息屏：挂在背墙前侧，带金属框
            Box(root, "Screen_Frame", 2.9f, 1.65f, -1.16f, 1.5f, 1.9f, 0.14f, shared.BuildingPodium);
            Box(root, "Screen", 2.9f, 1.65f, -1.06f, 1.25f, 1.55f, 0.06f, shared.TechGlow);
        }

        private static void CreateParkingBays(Transform parent, FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            // 主路沿线 6 个路侧停车位，白色边线标出。
            float[] mainZ = { 16f, 22f, 28f };
            foreach (float z in mainZ)
            {
                CreateBay(parent, shared, -6.2f, z, true);
                CreateBay(parent, shared, 6.2f, z + 60f, true);
            }
        }

        private static void CreateBay(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared,
            float x,
            float z,
            bool alongZ)
        {
            Transform bay = new GameObject("ParkingBay").transform;
            bay.SetParent(parent, false);

            if (alongZ)
            {
                Box(bay, "Line_W", x - 1.1f, 0.13f, z, 0.12f, 0.02f, 5.4f, shared.Marking);
                Box(bay, "Line_E", x + 1.1f, 0.13f, z, 0.12f, 0.02f, 5.4f, shared.Marking);
                Box(bay, "Line_S", x, 0.13f, z - 2.7f, 2.4f, 0.02f, 0.12f, shared.Marking);
            }
            else
            {
                Box(bay, "Line_N", x, 0.13f, z + 1.1f, 5.4f, 0.02f, 0.12f, shared.Marking);
                Box(bay, "Line_S", x, 0.13f, z - 1.1f, 5.4f, 0.02f, 0.12f, shared.Marking);
                Box(bay, "Line_W", x - 2.7f, 0.13f, z, 0.12f, 0.02f, 2.4f, shared.Marking);
            }
        }

        // ------------------------------------------------------------------
        // 信号灯
        // ------------------------------------------------------------------

        private static void CreateSignals(Transform parent)
        {
            Transform signals = new GameObject("TrafficSignals").transform;
            signals.SetParent(parent, false);

            // 八个主要路口（需求 FR-10/FR-11），几何全部取自路口数据。
            // 每条进口道一盏灯：灯杆设在来车方向右侧，没有进口道就不放灯。
            float[][] major =
            {
                new[] { 0f, 0f },
                new[] { 100f, 0f },
                new[] { 0f, 100f },
                new[] { 100f, 100f },
                new[] { -45.5f, 0f },
                new[] { -45.5f, 100f },
                new[] { 154.5f, 0f },
                new[] { 154.5f, 100f }
            };

            foreach (float[] point in major)
            {
                if (!TryFindIntersection(point[0], point[1], out Intersection it))
                    continue;

                // NE 管北向（来自南）、NW 管西向（来自东）、SE 管东向（来自西）、SW 管南向（来自北）。
                CommunityInfrastructureKit.IntersectionSignals(
                    signals, it.X, it.Z, it.HalfX, it.HalfZ,
                    it.South, it.East, it.West, it.North);
            }

            // 运行时相位控制器：全场路口共用一套"直行→直行黄→左转→左转黄→全红"循环。
            if (signals.GetComponent<FutureCommunity.CommunityTrafficSignalController>() == null)
                signals.gameObject.AddComponent<FutureCommunity.CommunityTrafficSignalController>();
        }

        // ------------------------------------------------------------------
        // 构件与材质
        // ------------------------------------------------------------------

        /// <summary>
        /// 斑马线：每条进口道一条，条纹方向与车流方向一致；
        /// 没有进口道的一侧（T 字路口、断头）不画，避免斑马线落在绿地/广场上。
        /// </summary>
        private static void CreateCrosswalks(
            Transform parent,
            FutureCommunityBlockoutBuilder.MaterialSet shared)
        {
            Transform marks = new GameObject("Crosswalks").transform;
            marks.SetParent(parent, false);

            const float stripeWidth = 0.45f;
            const float stripeGap = 0.55f;
            const float stripeLength = 3.4f;
            const float offset = 2.2f;

            // 斑马线标高要高于路口铺装（顶面 0.155），否则会被盖住。
            const float zebraY = 0.175f;

            foreach (Intersection it in GetIntersections())
            {
                float cx = it.X;
                float cz = it.Z;
                float hx = it.HalfX;
                float hz = it.HalfZ;

                // 南北向车流的斑马线：条纹沿 Z 向，横向排布在 X 上。
                if (it.North)
                {
                    for (float x = cx - hx + 0.5f; x <= cx + hx - 0.5f; x += stripeWidth + stripeGap)
                        Box(marks, "Zebra_N", x, zebraY, cz + hz + offset, stripeWidth, 0.012f, stripeLength, shared.Marking);
                }

                if (it.South)
                {
                    for (float x = cx - hx + 0.5f; x <= cx + hx - 0.5f; x += stripeWidth + stripeGap)
                        Box(marks, "Zebra_S", x, zebraY, cz - hz - offset, stripeWidth, 0.012f, stripeLength, shared.Marking);
                }

                // 东西向车流的斑马线：条纹沿 X 向，纵向排布在 Z 上。
                // 桥头两侧的斑马线会落在桥面下，不可用，直接跳过。
                if (it.East && !UnderBridgeDeck(cx + hx + offset, cz))
                {
                    for (float z = cz - hz + 0.5f; z <= cz + hz - 0.5f; z += stripeWidth + stripeGap)
                        Box(marks, "Zebra_E", cx + hx + offset, zebraY, z, stripeLength, 0.012f, stripeWidth, shared.Marking);
                }

                if (it.West && !UnderBridgeDeck(cx - hx - offset, cz))
                {
                    for (float z = cz - hz + 0.5f; z <= cz + hz - 0.5f; z += stripeWidth + stripeGap)
                        Box(marks, "Zebra_W", cx - hx - offset, zebraY, z, stripeLength, 0.012f, stripeWidth, shared.Marking);
                }
            }

            // D07 支路与主路/次路的路口不在 Bands 里，按标准十字路口补四条斑马线：
            // 南北两条横穿主路（落在中央护栏加宽后的断口里），东西两条横穿支路本身。
            float[][] districtJunctions =
            {
                new[] { 0f, -105f, 7f, 3.5f },
                new[] { 100f, -105f, 3f, 3.5f }
            };
            foreach (float[] junction in districtJunctions)
            {
                float cx = junction[0];
                float cz = junction[1];
                float hx = junction[2];
                float hz = junction[3];

                for (float x = cx - hx + 0.5f; x <= cx + hx - 0.5f; x += stripeWidth + stripeGap)
                {
                    Box(marks, "Zebra_N", x, zebraY, cz + hz + offset, stripeWidth, 0.012f, stripeLength, shared.Marking);
                    Box(marks, "Zebra_S", x, zebraY, cz - hz - offset, stripeWidth, 0.012f, stripeLength, shared.Marking);
                }

                // 东西两侧：横穿支路本身，补齐十字路口的四条斑马线。
                for (float z = cz - hz + 0.5f; z <= cz + hz - 0.5f; z += stripeWidth + stripeGap)
                {
                    Box(marks, "Zebra_E", cx + hx + offset, zebraY, z, stripeLength, 0.012f, stripeWidth, shared.Marking);
                    Box(marks, "Zebra_W", cx - hx - offset, zebraY, z, stripeLength, 0.012f, stripeWidth, shared.Marking);
                }
            }
        }

        /// <summary>
        /// 判断某个横坐标/纵坐标是否落在跨河桥面投影内（桥面 0.66 m，会把下面的斑马线盖住）。
        /// </summary>
        private static bool UnderBridgeDeck(float x, float z)
        {
            if (x < -80f || x > -50f)
                return false;

            return Mathf.Abs(z) < 14f || Mathf.Abs(z - 100f) < 14f;
        }

        private static Material _water;

        private static Material _tactile;

        private static Material GetTactileMaterial()
        {
            if (_tactile != null)
                return _tactile;

            _tactile = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Materials/Infrastructure/M_Infra_Tactile.mat");
            if (_tactile == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _tactile = new Material(shader) { name = "M_Infra_Tactile" };
                AssetDatabase.CreateAsset(_tactile,
                    "Assets/Materials/Infrastructure/M_Infra_Tactile.mat");
            }

            Color color = new Color(0.88f, 0.74f, 0.22f);
            if (_tactile.HasProperty("_BaseColor"))
                _tactile.SetColor("_BaseColor", color);
            if (_tactile.HasProperty("_Color"))
                _tactile.SetColor("_Color", color);
            if (_tactile.HasProperty("_Metallic"))
                _tactile.SetFloat("_Metallic", 0.05f);
            if (_tactile.HasProperty("_Smoothness"))
                _tactile.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(_tactile);
            return _tactile;
        }

        private static Material GetWaterMaterial()
        {
            if (_water != null)
                return _water;

            string path = "Assets/Materials/Infrastructure/M_Infra_CanalWater.mat";
            _water = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (_water == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _water = new Material(shader) { name = "M_Infra_CanalWater" };
                AssetDatabase.CreateAsset(_water, path);
            }

            Color color = new Color(0.17f, 0.40f, 0.44f);
            if (_water.HasProperty("_BaseColor"))
                _water.SetColor("_BaseColor", color);
            if (_water.HasProperty("_Color"))
                _water.SetColor("_Color", color);
            if (_water.HasProperty("_Metallic"))
                _water.SetFloat("_Metallic", 0.15f);
            if (_water.HasProperty("_Smoothness"))
                _water.SetFloat("_Smoothness", 0.82f);
            EditorUtility.SetDirty(_water);
            return _water;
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

        private static GameObject BoxRot(
            Transform parent,
            string name,
            float x,
            float y,
            float z,
            float width,
            float height,
            float depth,
            Quaternion rotation,
            Material material)
        {
            GameObject go = Box(parent, name, x, y, z, width, height, depth, material);
            go.transform.localRotation = rotation;
            return go;
        }
    }
}
