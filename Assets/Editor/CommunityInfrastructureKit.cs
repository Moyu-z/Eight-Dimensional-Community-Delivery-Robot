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
            float yaw)
        {
            EnsureMaterials();

            Transform root = new GameObject("TrafficLight").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(x, groundY, z);
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Box(root, "Base", 0f, 0.12f, 0f, 0.5f, 0.24f, 0.5f, _metal);
            Cyl(root, "Pole", 0f, 2.30f, 0f, 0.20f, 4.60f, _pole);
            Box(root, "Arm", 1.60f, 4.50f, 0f, 3.20f, 0.12f, 0.12f, _pole);

            // 三色灯头悬挂在横臂末端，灯面朝 -Z（由 yaw 统一转向路口）。
            Box(root, "Housing", 3.00f, 4.00f, 0f, 0.34f, 1.10f, 0.32f, _signalHousing);
            Box(root, "LensRed", 3.00f, 4.38f, -0.20f, 0.22f, 0.22f, 0.05f, _signalRed);
            Box(root, "LensYellow", 3.00f, 4.00f, -0.20f, 0.22f, 0.22f, 0.05f, _signalYellow);
            Box(root, "LensGreen", 3.00f, 3.62f, -0.20f, 0.22f, 0.22f, 0.05f, _signalGreen);

            // 人行信号灯与按钮箱。
            Box(root, "PedestrianHousing", 0f, 2.80f, -0.28f, 0.32f, 0.62f, 0.14f, _signalHousing);
            Box(root, "PedestrianLens", 0f, 2.80f, -0.37f, 0.20f, 0.32f, 0.04f, _pedestrianGlow);

            return root.gameObject;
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

            float offsetX = halfRoadX + 1.6f;
            float offsetZ = halfRoadZ + 1.6f;

            PlaceSignal(parent, centerX, centerZ, offsetX, offsetZ, includeNorthEast);
            PlaceSignal(parent, centerX, centerZ, -offsetX, offsetZ, includeNorthWest);
            PlaceSignal(parent, centerX, centerZ, offsetX, -offsetZ, includeSouthEast);
            PlaceSignal(parent, centerX, centerZ, -offsetX, -offsetZ, includeSouthWest);
        }

        private static void PlaceSignal(
            Transform parent,
            float centerX,
            float centerZ,
            float dx,
            float dz,
            bool enabled)
        {
            if (!enabled)
                return;

            Vector2 direction = new Vector2(centerX - (centerX + dx), centerZ - (centerZ + dz)).normalized;
            float yaw = Mathf.Atan2(-direction.y, direction.x) * Mathf.Rad2Deg;
            TrafficLight(parent, centerX + dx, centerZ + dz, 0.16f, yaw);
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
