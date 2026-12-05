using System.IO;
using FutureCommunity.Demo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 精细货柜：先在独立原型场景里生成/调整 prefab，再被主场景的片区货柜群引用。
    /// </summary>
    public static class FutureCommunityLockerBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/Props/CargoLocker.prefab";
        private const string MaterialFolder = "Assets/Materials/Locker";
        private const string PrototypeScenePath = "Assets/Scenes/LockerPrototype.unity";
        private const string MainScenePath = "Assets/Scenes/FutureCommunity_Blockout.unity";

        [MenuItem("Tools/Future Community/货柜/重建精细货柜 Prefab")]
        public static void BuildPrefabMenu()
        {
            BuildPrefab();
        }

        [MenuItem("Tools/Future Community/货柜/生成货柜原型场景")]
        public static void BuildPrototypeSceneMenu()
        {
            BuildPrototypeScene();
        }

        public static void BuildPrefab()
        {
            EnsureFolder(MaterialFolder);

            Material shell = Material("LockerShell", new Color(0.74f, 0.76f, 0.74f), 0.35f, 0.45f);
            Material panel = Material("LockerPanel", new Color(0.60f, 0.63f, 0.62f), 0.45f, 0.40f);
            Material dark = Material("LockerDark", new Color(0.08f, 0.09f, 0.10f), 0.55f, 0.55f);
            Material metal = Material("LockerMetal", new Color(0.52f, 0.55f, 0.56f), 0.85f, 0.65f);
            Material glow = Emissive("LockerGlow", new Color(0.10f, 0.90f, 1.00f), 2.2f);
            Material screen = Emissive("LockerScreen", new Color(0.05f, 0.34f, 0.44f), 0.9f);
            Material accent = Emissive("LockerAccent", new Color(0.18f, 0.78f, 0.90f), 0.8f);

            GameObject root = new GameObject("CargoLocker");

            // 底座 / 柜体 / 顶盖
            Cube(root.transform, "Base", new Vector3(0f, 0.05f, 0f), new Vector3(1.14f, 0.10f, 0.78f), metal);
            GameObject body = Cube(root.transform, "Body", new Vector3(0f, 1.00f, 0f), new Vector3(1.08f, 1.84f, 0.70f), shell);
            Cube(root.transform, "Roof", new Vector3(0f, 1.95f, 0f), new Vector3(1.18f, 0.06f, 0.80f), panel);
            Cube(root.transform, "RoofTrim", new Vector3(0f, 1.99f, 0f), new Vector3(1.20f, 0.02f, 0.82f), accent);

            // 门框
            Cube(root.transform, "FrameTop", new Vector3(0f, 1.80f, 0.365f), new Vector3(1.00f, 0.05f, 0.06f), metal);
            Cube(root.transform, "FrameBottom", new Vector3(0f, 0.30f, 0.365f), new Vector3(1.00f, 0.05f, 0.06f), metal);
            Cube(root.transform, "FrameLeft", new Vector3(-0.505f, 1.05f, 0.365f), new Vector3(0.05f, 1.55f, 0.06f), metal);
            Cube(root.transform, "FrameRight", new Vector3(0.505f, 1.05f, 0.365f), new Vector3(0.05f, 1.55f, 0.06f), metal);

            // 柜门（绕左侧铰链开合）
            GameObject pivot = new GameObject("DoorPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(-0.475f, 0f, 0.40f);

            GameObject door = Cube(pivot.transform, "Door", new Vector3(0.465f, 1.05f, 0f), new Vector3(0.93f, 1.45f, 0.05f), panel);
            Cube(door.transform, "DoorInset", new Vector3(0f, 0f, 0.032f), new Vector3(0.80f, 1.31f, 0.02f), shell);
            Cube(door.transform, "HandleMount", new Vector3(0.395f, 0f, 0.05f), new Vector3(0.05f, 0.24f, 0.05f), dark);
            Cube(door.transform, "Handle", new Vector3(0.435f, 0f, 0.075f), new Vector3(0.025f, 0.30f, 0.05f), metal);
            Cube(door.transform, "Label", new Vector3(0f, -0.50f, 0.045f), new Vector3(0.20f, 0.07f, 0.01f), dark);

            // 顶部灯带 / 屏幕：装在柜门上，关门时也能看到
            GameObject led = Cube(door.transform, "LedStrip", new Vector3(0f, 0.66f, 0.07f), new Vector3(0.72f, 0.03f, 0.02f), glow);
            Cube(door.transform, "ScreenBezel", new Vector3(0f, 0.40f, 0.06f), new Vector3(0.36f, 0.26f, 0.03f), dark);
            GameObject screenGo = Cube(door.transform, "Screen", new Vector3(0f, 0.40f, 0.078f), new Vector3(0.30f, 0.19f, 0.012f), screen);

            // 底部散热格栅
            for (int i = 0; i < 5; i++)
            {
                Cube(root.transform, "Vent", new Vector3(0f, 0.14f + i * 0.028f, 0.356f),
                    new Vector3(0.52f, 0.012f, 0.02f), dark);
            }

            // 侧面装饰条和脚垫
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.545f : 0.545f;
                Cube(root.transform, "AccentBar", new Vector3(x, 1.05f, 0.15f), new Vector3(0.02f, 1.62f, 0.04f), accent);
            }

            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * 0.48f;
                float z = (i < 2 ? -1f : 1f) * 0.31f;
                Cube(root.transform, "Foot", new Vector3(x, 0.01f, z), new Vector3(0.08f, 0.04f, 0.08f), dark);
            }

            // 柜体作为唯一实体碰撞
            foreach (Collider collider in root.GetComponentsInChildren<Collider>())
            {
                Object.DestroyImmediate(collider);
            }

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.98f, 0f);
            box.size = new Vector3(1.08f, 1.90f, 0.74f);

            CargoLocker locker = root.AddComponent<CargoLocker>();
            locker.doorPivot = pivot.transform;
            locker.led = led.GetComponent<Renderer>();
            locker.screen = screenGo.GetComponent<Renderer>();
            locker.accentBar = root.transform.Find("AccentBar")?.GetComponent<Renderer>();

            EnsureFolder("Assets/Prefabs/Props");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Locker] 精细货柜 prefab 已生成：" + PrefabPath);
        }

        public static void BuildPrototypeScene()
        {
            BuildPrefab();

            Scene current = SceneManager.GetActiveScene();
            if (current.path == MainScenePath)
            {
                EditorSceneManager.SaveScene(current);
            }

            Scene prototype = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject lightGo = new GameObject("Directional Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(1f, 0.96f, 0.90f);
            lightGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "PrototypeGround";
            ground.transform.localScale = new Vector3(2.4f, 1f, 2.4f);
            ground.GetComponent<Renderer>().sharedMaterial =
                Material("LockerPrototypeGround", new Color(0.35f, 0.36f, 0.35f), 0f, 0.25f);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Color[] accents =
            {
                new Color(0.10f, 0.85f, 1.00f),
                new Color(1.00f, 0.62f, 0.18f),
                new Color(0.95f, 0.24f, 0.22f),
                new Color(0.70f, 0.78f, 0.82f)
            };

            for (int i = 0; i < accents.Length; i++)
            {
                if (prefab == null)
                {
                    break;
                }

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.transform.position = new Vector3(-3.25f + i * 2.15f, 0f, 0f);
                instance.name = "CargoLocker_Prototype_" + (i + 1);
                CargoLocker locker = instance.GetComponent<CargoLocker>();
                if (locker != null)
                {
                    locker.SetAccent(accents[i]);
                }
            }

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            camGo.transform.position = new Vector3(0f, 2.35f, 5.8f);
            camGo.transform.LookAt(new Vector3(0f, 1.05f, 0f));

            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(prototype, PrototypeScenePath);
            Debug.Log("[Locker] 原型场景已保存：" + PrototypeScenePath);

            // 回到主场景，避免后续构建落到原型场景里
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        }

        private static GameObject Cube(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = size;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            return cube;
        }

        private static Material Material(string name, Color color, float metallic, float smoothness)
        {
            string path = MaterialFolder + "/M_" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Emissive(string name, Color color, float intensity)
        {
            Material material = Material(name, color, 0.1f, 0.6f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * intensity);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
