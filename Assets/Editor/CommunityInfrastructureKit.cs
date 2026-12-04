using UnityEditor;
using UnityEngine;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 社区基础设施标准件：统一路灯、交通信号灯、护栏与街道家具。
    ///
    /// 全场景所有地块（District_01…06）共用同一套几何与材质定义，
    /// 避免此前"住宅区暖黄球灯 / 商业区青色光球"各做一套的问题。
    /// 菜单入口不单独提供，由各地块生成器调用。
    /// </summary>
    public static class CommunityInfrastructureKit
    {
        public const string MaterialFolder = "Assets/Materials/Infrastructure";

        public enum LightVariant
        {
            /// <summary>标准路灯：单臂、暖白光源。</summary>
            Standard,

            /// <summary>智慧灯杆：同一杆型，附加信息屏与摄像头。</summary>
            Smart
        }

        private static Material _pole;
        private static Material _metal;
        private static Material _lampGlow;
        private static Material _screenGlow;
        private static Material _signalHousing;
        private static Material _signalRed;
        private static Material _signalYellow;
        private static Material _signalGreen;
        private static Material _pedestrianGlow;
        private static Material _wood;
        private static Material _fenceBase;
        private static Material _fenceBar;
        private static Material _fencePost;
        private static bool _materialsReady;

        public static void EnsureMaterials()
        {
            if (_materialsReady)
                return;

            EnsureFolder(MaterialFolder);

            _pole = GetMaterial("M_Infra_Pole", new Color(0.30f, 0.32f, 0.34f), 0.55f, 0.45f);
            _metal = GetMaterial("M_Infra_Metal", new Color(0.52f, 0.54f, 0.56f), 0.65f, 0.55f);
            _lampGlow = GetMaterial("M_Infra_LampGlow", new Color(1f, 0.90f, 0.72f), 0.05f, 0.62f,
                new Color(1f, 0.86f, 0.64f), 2.4f);
            _screenGlow = GetMaterial("M_Infra_ScreenGlow", new Color(0.06f, 0.34f, 0.46f), 0.1f, 0.7f,
                new Color(0.08f, 0.56f, 0.76f), 1.4f);
            _signalHousing = GetMaterial("M_Infra_SignalHousing", new Color(0.10f, 0.11f, 0.12f), 0.35f, 0.35f);
            _signalRed = GetMaterial("M_Infra_SignalRed", new Color(0.75f, 0.08f, 0.06f), 0.05f, 0.6f,
                new Color(1f, 0.08f, 0.05f), 2.6f);
            _signalYellow = GetMaterial("M_Infra_SignalYellow", new Color(0.85f, 0.62f, 0.06f), 0.05f, 0.6f,
                new Color(1f, 0.66f, 0.05f), 2.4f);
            _signalGreen = GetMaterial("M_Infra_SignalGreen", new Color(0.06f, 0.62f, 0.34f), 0.05f, 0.6f,
                new Color(0.05f, 0.85f, 0.42f), 2.4f);
            _pedestrianGlow = GetMaterial("M_Infra_PedestrianGlow", new Color(0.9f, 0.9f, 0.85f), 0f, 0.5f,
                new Color(1f, 0.95f, 0.8f), 1.6f);
            _wood = GetMaterial("M_Infra_Wood", new Color(0.52f, 0.38f, 0.24f), 0.02f, 0.2f);

            // 围墙：石材基座 + 深色金属栏板，高度 2.4 m。
            _fenceBase = GetMaterial("M_Infra_FenceBase", new Color(0.46f, 0.45f, 0.42f), 0.05f, 0.28f);
            _fenceBar = GetMaterial("M_Infra_FenceBar", new Color(0.16f, 0.18f, 0.20f), 0.55f, 0.45f);
            _fencePost = GetMaterial("M_Infra_FencePost", new Color(0.22f, 0.24f, 0.26f), 0.60f, 0.50f);

            _materialsReady = true;
        }

        /// <summary>
        /// 统一路灯。yaw 为灯臂朝向：0 指向 +X，90 指向 -Z。
        /// </summary>
        public static GameObject StreetLight(
            Transform parent,
            float x,
            float z,
            float groundY,
            float yaw,
            LightVariant variant = LightVariant.Standard)
        {
            EnsureMaterials();

            Transform root = new GameObject(
                variant == LightVariant.Smart ? "SmartLight" : "StreetLight").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(x, groundY, z);
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);

            // 基座 + 6.2m 灯杆 + 1.6m 灯臂 + 灯头。
            Box(root, "Base", 0f, 0.10f, 0f, 0.46f, 0.20f, 0.46f, _metal);
            Cyl(root, "Pole", 0f, 3.20f, 0f, 0.16f, 6.20f, _pole);
            Box(root, "Arm", 0.80f, 6.12f, 0f, 1.60f, 0.10f, 0.10f, _pole);
            Box(root, "Head", 1.52f, 6.00f, 0f, 0.72f, 0.14f, 0.30f, _metal);
            Box(root, "Lamp", 1.52f, 5.91f, 0f, 0.60f, 0.04f, 0.22f, _lampGlow);

            if (variant == LightVariant.Smart)
            {
                Box(root, "Screen", 0.20f, 3.60f, 0f, 0.10f, 0.80f, 0.50f, _screenGlow);
                Box(root, "Camera", -0.24f, 5.40f, 0f, 0.30f, 0.16f, 0.16f, _signalHousing);
                Box(root, "SignalBox", 0.20f, 4.60f, 0f, 0.14f, 0.30f, 0.30f, _metal);
            }

            return root.gameObject;
        }

        /// <summary>
        /// 交通信号灯：4.6m 立杆 + 3.2m 横臂 + 三色灯头 + 人行灯。
        /// yaw 为横臂朝向：0 指向 +X，90 指向 -Z。
        /// </summary>
        public static GameObject TrafficLight(
            Transform parent,
            float x,
            float z,
            float groundY,
            float yaw,
            bool flip = false,
            string axis = "NS")
        {
            EnsureMaterials();

            float side = flip ? -1f : 1f;

            Transform root = new GameObject("TrafficLight").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(x, groundY, z);
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Box(root, "Base", 0f, 0.14f, 0f, 0.6f, 0.28f, 0.6f, _metal);
            Cyl(root, "Pole", 0f, 3.25f, 0f, 0.22f, 6.50f, _pole);

            // 悬臂与斑马线平行，横跨本向车道。
            Box(root, "Arm", side * 3.00f, 6.35f, 0f, 6.00f, 0.16f, 0.16f, _pole);
            Box(root, "ArmBrace", side * 0.75f, 5.95f, 0f, 1.50f, 0.10f, 0.10f, _pole);

            // 竖向三灯方向头：上左转、中直行、下右转，灯面为箭头形状。
            float headX = side * 5.55f;
            Box(root, "Housing", headX, 5.42f, 0f, 0.80f, 1.66f, 0.36f, _signalHousing);
            Box(root, "Hanger", headX, 6.38f, 0f, 0.16f, 0.36f, 0.16f, _metal);
            Box(root, "HangerClamp", headX, 6.56f, 0f, 0.30f, 0.12f, 0.24f, _metal);

            // 静态初始状态对齐相位 0：东西向直行/右转绿、左转红，南北向全红。
            bool eastWestGreen = axis == "EW";
            SignalArrow(root, "SignalLens_" + axis + "_Left", headX, 5.92f, "Left", _signalRed);
            SignalArrow(root, "SignalLens_" + axis + "_Straight", headX, 5.42f, "Straight",
                eastWestGreen ? _signalGreen : _signalRed);
            SignalArrow(root, "SignalLens_" + axis + "_Right", headX, 4.92f, "Right",
                eastWestGreen ? _signalGreen : _signalRed);

            // 人行横道信号灯：竖向两灯 + 倒计时屏，装在立柱 2.7 m 处。
            Box(root, "PedHousing", 0f, 2.70f, -0.28f, 0.38f, 1.00f, 0.24f, _signalHousing);
            Disc(root, "PedRed", 0f, 3.04f, -0.41f, 0.26f, 0.04f, _signalRed);
            Disc(root, "PedGreen", 0f, 2.46f, -0.41f, 0.26f, 0.04f, _signalGreen);
            Box(root, "PedCountdown", 0f, 2.74f, -0.43f, 0.26f, 0.24f, 0.03f, _screenGlow);

            return root.gameObject;
        }

        /// <summary>
        /// 一枚方向箭头灯面：深色底板 + 箭头（杆 + 两笔 45° 箭头翼），
        /// 所有条块统一以 lensName 命名，运行时由 CommunityTrafficSignalController 找到并改色。
        /// </summary>
        private static void SignalArrow(
            Transform root,
            string lensName,
            float x,
            float y,
            string move,
            Material material)
        {
            Box(root, "LensBack", x, y, -0.17f, 0.72f, 0.72f, 0.04f, _signalHousing);

            switch (move)
            {
                case "Straight": // ↑
                    Bar(root, lensName, x, y - 0.05f, 0.40f, 0.11f, 90f, material);
                    Bar(root, lensName, x - 0.11f, y + 0.19f, 0.22f, 0.09f, 45f, material);
                    Bar(root, lensName, x + 0.11f, y + 0.19f, 0.22f, 0.09f, -45f, material);
                    break;
                case "Left": // ←
                    Bar(root, lensName, x + 0.04f, y, 0.42f, 0.11f, 0f, material);
                    Bar(root, lensName, x - 0.13f, y + 0.13f, 0.22f, 0.09f, 45f, material);
                    Bar(root, lensName, x - 0.13f, y - 0.13f, 0.22f, 0.09f, -45f, material);
                    break;
                default: // →
                    Bar(root, lensName, x - 0.04f, y, 0.42f, 0.11f, 0f, material);
                    Bar(root, lensName, x + 0.13f, y + 0.13f, 0.22f, 0.09f, -45f, material);
                    Bar(root, lensName, x + 0.13f, y - 0.13f, 0.22f, 0.09f, 45f, material);
                    break;
            }
        }

        /// <summary>灯面上的细长发光条（可绕 Z 轴旋转，用来拼箭头翼）。</summary>
        private static void Bar(
            Transform parent,
            string name,
            float x,
            float y,
            float length,
            float thickness,
            float angle,
            Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, -0.205f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            go.transform.localScale = new Vector3(length, thickness, 0.03f);
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        /// <summary>朝向 -Z 的圆形灯面。</summary>

        /// <summary>朝向 -Z 的圆形灯面。</summary>
        private static GameObject Disc(
            Transform parent,
            string name,
            float x,
            float y,
            float z,
            float diameter,
            float thickness,
            Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(diameter, thickness * 0.5f, diameter);
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>
        /// 十字/T 字路口四角布置信号灯，横臂指向路口中心。
        /// </summary>
        public static void IntersectionSignals(
            Transform parent,
            float centerX,
            float centerZ,
            float halfRoadX,
            float halfRoadZ,
            bool includeNorthEast = true,
            bool includeNorthWest = true,
            bool includeSouthEast = true,
            bool includeSouthWest = true)
        {
            EnsureMaterials();

            float offsetX = halfRoadX + 2.4f;
            float offsetZ = halfRoadZ + 2.4f;

            // 每条进口道一盏灯：杆在远端右侧，悬臂横跨本向车道、与斑马线平行。
            if (includeNorthEast)
            {
                // 北向车流：杆在东北角，悬臂向西伸出。
                TrafficLight(parent, centerX + offsetX, centerZ + offsetZ, 0.16f, 0f, true, "NS");
            }
            if (includeSouthWest)
            {
                // 南向车流：杆在西南角，悬臂向东伸出。
                TrafficLight(parent, centerX - offsetX, centerZ - offsetZ, 0.16f, 180f, true, "NS");
            }
            if (includeSouthEast)
            {
                // 东向车流：杆在东南角，悬臂向北伸出。
                TrafficLight(parent, centerX + offsetX, centerZ - offsetZ, 0.16f, 90f, true, "EW");
            }
            if (includeNorthWest)
            {
                // 西向车流：杆在西北角，悬臂向南伸出。
                TrafficLight(parent, centerX - offsetX, centerZ + offsetZ, 0.16f, 270f, true, "EW");
            }
        }

        /// <summary>统一护柱（人行道/广场边缘防冲撞）。</summary>
        public static void Bollard(Transform parent, float x, float z, float groundY)
        {
            EnsureMaterials();
            Cyl(parent, "Bollard", x, groundY + 0.45f, z, 0.22f, 0.90f, _metal);
            Box(parent, "BollardReflector", x, groundY + 0.72f, z, 0.24f, 0.06f, 0.24f, _lampGlow);
        }

        /// <summary>统一长椅。</summary>
        public static GameObject Bench(Transform parent, float x, float z, float groundY, float yaw)
        {
            EnsureMaterials();

            Transform root = new GameObject("Bench").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(x, groundY, z);
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Box(root, "Seat", 0f, 0.45f, 0f, 1.80f, 0.10f, 0.55f, _wood);
            Box(root, "Back", 0f, 0.78f, 0.24f, 1.80f, 0.45f, 0.08f, _wood);
            Box(root, "LegA", -0.70f, 0.22f, 0f, 0.10f, 0.45f, 0.50f, _pole);
            Box(root, "LegB", 0.70f, 0.22f, 0f, 0.10f, 0.45f, 0.50f, _pole);

            return root.gameObject;
        }

        /// <summary>统一垃圾桶。</summary>
        public static void Bin(Transform parent, float x, float z, float groundY)
        {
            EnsureMaterials();
            Cyl(parent, "Bin", x, groundY + 0.45f, z, 0.48f, 0.90f, _pole);
            Cyl(parent, "BinLid", x, groundY + 0.93f, z, 0.52f, 0.08f, _metal);
        }

        // ------------------------------------------------------------------
        // 围墙（设施边界）
        // ------------------------------------------------------------------

        /// <summary>
        /// 沿两点连线生成一段围墙：0.6 m 石材基座 + 2.4 m 金属栏杆 + 3 m 间距立柱。
        /// 用于医院、学校、体育中心等设施用地的边界围合。
        /// </summary>
        public static void FenceLine(
            Transform parent,
            float x1,
            float z1,
            float x2,
            float z2,
            float groundY = 0.16f,
            float height = 2.4f)
        {
            EnsureMaterials();

            Vector3 from = new Vector3(x1, groundY, z1);
            Vector3 to = new Vector3(x2, groundY, z2);
            float length = Vector3.Distance(from, to);
            if (length < 0.5f)
                return;

            Vector3 direction = (to - from).normalized;
            Vector3 mid = (from + to) * 0.5f;
            Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);

            // 石基座。
            GameObject baseWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseWall.name = "FenceBase";
            baseWall.transform.SetParent(parent, false);
            baseWall.transform.localPosition = mid + Vector3.up * 0.3f;
            baseWall.transform.localRotation = rotation;
            baseWall.transform.localScale = new Vector3(0.36f, 0.6f, length);
            baseWall.GetComponent<Renderer>().sharedMaterial = _fenceBase;

            // 金属栏杆：三道横杆，0.9 m 以上保持通透（城市设计导则要求通透率 ≥80%）。
            float[] railHeights = { 1.0f, 1.5f, 2.0f };
            foreach (float railY in railHeights)
            {
                GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = "FenceRail";
                rail.transform.SetParent(parent, false);
                rail.transform.localPosition = mid + Vector3.up * railY;
                rail.transform.localRotation = rotation;
                rail.transform.localScale = new Vector3(0.08f, 0.08f, length);
                rail.GetComponent<Renderer>().sharedMaterial = _fenceBar;
            }

            // 立柱，每 3 m 一根，形成节奏。
            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 3f));
            for (int i = 0; i <= posts; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (float)posts);
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "FencePost";
                post.transform.SetParent(parent, false);
                post.transform.localPosition = p + Vector3.up * (height * 0.5f);
                post.transform.localRotation = rotation;
                post.transform.localScale = new Vector3(0.18f, height, 0.18f);
                post.GetComponent<Renderer>().sharedMaterial = _fencePost;
            }

            // 顶部压顶。
            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = "FenceCap";
            cap.transform.SetParent(parent, false);
            cap.transform.localPosition = mid + Vector3.up * (height + 0.05f);
            cap.transform.localRotation = rotation;
            cap.transform.localScale = new Vector3(0.24f, 0.1f, length);
            cap.GetComponent<Renderer>().sharedMaterial = _fencePost;
        }

        /// <summary>矩形围墙，可在指定边留出门洞。</summary>
        public static void FenceRect(
            Transform parent,
            float centerX,
            float centerZ,
            float width,
            float depth,
            float groundY = 0.16f,
            bool gateSouth = true,
            float gateWidth = 18f,
            bool gateNorth = false)
        {
            EnsureMaterials();

            float halfW = width * 0.5f;
            float halfD = depth * 0.5f;
            float left = centerX - halfW;
            float right = centerX + halfW;
            float south = centerZ - halfD;
            float north = centerZ + halfD;

            // 南侧：留主入口。
            if (gateSouth)
            {
                float g = Mathf.Min(gateWidth * 0.5f, halfW - 2f);
                FenceLine(parent, left, south, centerX - g, south, groundY);
                FenceLine(parent, centerX + g, south, right, south, groundY);
                GatePosts(parent, centerX - g, south, centerX + g, south, groundY);
            }
            else
            {
                FenceLine(parent, left, south, right, south, groundY);
            }

            // 北侧：可留次入口。
            if (gateNorth)
            {
                float g = Mathf.Min(gateWidth * 0.5f, halfW - 2f);
                FenceLine(parent, left, north, centerX - g, north, groundY);
                FenceLine(parent, centerX + g, north, right, north, groundY);
                GatePosts(parent, centerX - g, north, centerX + g, north, groundY);
            }
            else
            {
                FenceLine(parent, left, north, right, north, groundY);
            }

            FenceLine(parent, left, south, left, north, groundY);
            FenceLine(parent, right, south, right, north, groundY);
        }

        /// <summary>门柱 + 门楣，作为设施主入口。</summary>
        public static void GatePosts(
            Transform parent,
            float x1,
            float z1,
            float x2,
            float z2,
            float groundY = 0.16f)
        {
            EnsureMaterials();

            Vector3 a = new Vector3(x1, groundY, z1);
            Vector3 b = new Vector3(x2, groundY, z2);
            Vector3 mid = (a + b) * 0.5f;
            Vector3 direction = (b - a).normalized;
            Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);

            for (int i = 0; i < 2; i++)
            {
                Vector3 p = i == 0 ? a : b;
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "GatePost";
                post.transform.SetParent(parent, false);
                post.transform.localPosition = p + Vector3.up * 1.6f;
                post.transform.localRotation = rotation;
                post.transform.localScale = new Vector3(0.8f, 3.2f, 0.8f);
                post.GetComponent<Renderer>().sharedMaterial = _fenceBase;
            }

            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "GateBeam";
            beam.transform.SetParent(parent, false);
            beam.transform.localPosition = mid + Vector3.up * 3.0f;
            beam.transform.localRotation = rotation;
            beam.transform.localScale = new Vector3(0.6f, 0.5f, Vector3.Distance(a, b) + 0.8f);
            beam.GetComponent<Renderer>().sharedMaterial = _fencePost;
        }

        // ------------------------------------------------------------------
        // 构件与材质工具
        // ------------------------------------------------------------------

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

        private static Material GetMaterial(
            string materialName,
            Color baseColor,
            float metallic,
            float smoothness,
            Color? emission = null,
            float emissionIntensity = 1f)
        {
            string assetPath = MaterialFolder + "/" + materialName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);

            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                    shader = Shader.Find("Standard");
                if (shader == null)
                    throw new System.InvalidOperationException("找不到 URP Lit / Standard 着色器。");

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
            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", smoothness);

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
    }
}
