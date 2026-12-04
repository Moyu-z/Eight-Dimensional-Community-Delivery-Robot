using System.IO;
using FutureCommunity.Robots;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 小车 + 无人机协作配送机器人的程序化生成器。
    /// 全部用 Unity 内置 Cube 拼装，不依赖任何外部模型：
    ///   · 车体：低重心宽体货柜（五面留后开口）、内藏式车轮、前脸传感器带、车顶停机平台；
    ///   · 无人机：机身、四臂、四桨、起落架；
    ///   · 动画：由 DeliveryRobotController / DeliveryDroneController 在运行时驱动。
    /// 生成结果保存为 Assets/Prefabs/DeliveryRobot.prefab，
    /// 并在空白工作场景 Assets/Scenes/RobotWorkbench.unity 中摆一台用于观察。
    /// 重新执行会覆盖 prefab 与工作场景（主场景不受影响）。
    /// </summary>
    public static class DeliveryRobotBuilder
    {
        private const string MaterialFolder = "Assets/Materials/DeliveryRobot";
        private const string PrefabPath = "Assets/Prefabs/DeliveryRobot.prefab";
        private const string ScenePath = "Assets/Scenes/RobotWorkbench.unity";
        private const string CaptureFolder = "Assets/Screenshots/Robot";

        private sealed class Mats
        {
            public Material Shell;
            public Material Dark;
            public Material Metal;
            public Material Rubber;
            public Material Cyan;
            public Material Orange;
            public Material Red;
            public Material Lamp;
            public Material Parcel;
            public Material Tape;
            public Material Ground;
            public Material Stage;
            public Material Deck;
        }

        [MenuItem("Tools/Future Community/Build Delivery Robot", false, 21)]
        public static void BuildAll()
        {
            CreateFolder("Assets/Materials/DeliveryRobot");
            CreateFolder("Assets/Screenshots/Robot");

            Mats mats = CreateMaterials();

            // 空白工作场景：不碰主场景，避免重建白模时把机器人清掉
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            SetupEnvironment(mats);
            GameObject root = BuildRobot(mats);
            DeliveryRobotController controller = root.GetComponent<DeliveryRobotController>();

            // 存 prefab，并让场景里的对象保持 prefab 实例连接
            GameObject prefabAsset = PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.AutomatedAction);
            if (prefabAsset == null)
            {
                Debug.LogError("[DeliveryRobot] prefab 保存失败。");
                return;
            }

            // 演示流程只挂在场景实例上，不写进 prefab
            DeliveryRobotDemo demo = root.AddComponent<DeliveryRobotDemo>();
            demo.robot = controller;
            demo.playOnStart = true;

            // 先把白模主场景关掉，截图背景才干净，也不会误用主场景相机
            CloseOtherScenes(scene);

            CaptureShowcase(scene, prefabAsset, controller);
            controller.EditorPreview(false, false);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[DeliveryRobot] 完成：prefab={PrefabPath}，场景={ScenePath}，截图={CaptureFolder}");
        }

        [MenuItem("Tools/Future Community/Capture Robot Showcase", false, 22)]
        public static void CaptureMenu()
        {
            Scene scene = SceneManager.GetActiveScene();
            GameObject root = GameObject.Find("DeliveryRobot");
            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

            if (root == null || prefabAsset == null)
            {
                Debug.LogWarning("[DeliveryRobot] 请先打开 Assets/Scenes/RobotWorkbench.unity。");
                return;
            }

            CaptureShowcase(scene, prefabAsset, root.GetComponent<DeliveryRobotController>());
            Debug.Log("[DeliveryRobot] 截图已更新。");
        }

        // ------------------------------------------------------------------ 场景

        private static void SetupEnvironment(Mats mats)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(6f, 1f, 6f);
            ground.transform.position = new Vector3(0f, -0.02f, 0f);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            ApplyMaterial(ground, mats.Ground);

            GameObject stage = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stage.name = "Stage";
            stage.transform.localScale = new Vector3(24f, 0.03f, 24f);
            stage.transform.position = new Vector3(0f, -0.03f, 0f);
            Object.DestroyImmediate(stage.GetComponent<Collider>());
            ApplyMaterial(stage, mats.Stage);

            GameObject key = new GameObject("KeyLight", typeof(Light));
            Light keyLight = key.GetComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1f, 0.96f, 0.90f);
            keyLight.intensity = 1.5f;
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = 0.85f;
            key.transform.rotation = Quaternion.Euler(48f, -150f, 0f);

            GameObject fill = new GameObject("FillLight", typeof(Light));
            Light fillLight = fill.GetComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.70f, 0.76f, 0.88f);
            fillLight.intensity = 0.30f;
            fillLight.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(12f, 20f, 0f);

            GameObject rim = new GameObject("RimLight", typeof(Light));
            Light rimLight = rim.GetComponent<Light>();
            rimLight.type = LightType.Point;
            rimLight.color = new Color(0.35f, 0.85f, 1f);
            rimLight.intensity = 3f;
            rimLight.range = 9f;
            rim.transform.position = new Vector3(-2.6f, 2.3f, -2.4f);

            GameObject cameraObject = new GameObject("WorkbenchCamera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 30f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 500f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.062f, 0.075f);
            camera.allowHDR = true;
            cameraObject.transform.position = new Vector3(2.05f, 1.45f, 2.75f);
            cameraObject.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0.50f, 0f) - cameraObject.transform.position);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.33f, 0.35f, 0.38f);
            RenderSettings.fog = false;
        }

        private static void CloseOtherScenes(Scene keep)
        {
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene == keep || !scene.isLoaded || scene.isDirty)
                {
                    continue;
                }

                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ------------------------------------------------------------------ 车体

        private static GameObject BuildRobot(Mats mats)
        {
            GameObject root = new GameObject("DeliveryRobot");
            DeliveryRobotController controller = root.AddComponent<DeliveryRobotController>();

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.47f, -0.02f);
            box.size = new Vector3(1.06f, 0.94f, 1.32f);

            // 预留导航接管：NavMesh 烘焙完成后再启用
            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.62f;
            agent.height = 0.95f;
            agent.speed = 2.2f;
            agent.angularSpeed = 180f;
            agent.acceleration = 8f;
            agent.stoppingDistance = 0.2f;
            agent.autoBraking = true;
            agent.enabled = false;

            Transform body = Pivot(root.transform, "Body", Vector3.zero);

            // 底盘：中央纵梁 + 前后轮轴，车轮上缘藏在车身里
            AddCube(body, "ChassisBeam", new Vector3(0f, 0.19f, 0f), new Vector3(0.68f, 0.10f, 1.20f), mats.Dark);
            AddCube(body, "Axle_F", new Vector3(0f, 0.17f, 0.42f), new Vector3(0.92f, 0.05f, 0.05f), mats.Dark);
            AddCube(body, "Axle_R", new Vector3(0f, 0.17f, -0.42f), new Vector3(0.92f, 0.05f, 0.05f), mats.Dark);

            Transform flSpin = BuildWheel(body, mats, "Wheel_FL", new Vector3(-0.44f, 0.17f, 0.42f), true);
            Transform frSpin = BuildWheel(body, mats, "Wheel_FR", new Vector3(0.44f, 0.17f, 0.42f), true);
            Transform rlSpin = BuildWheel(body, mats, "Wheel_RL", new Vector3(-0.44f, 0.17f, -0.42f), false);
            Transform rrSpin = BuildWheel(body, mats, "Wheel_RR", new Vector3(0.44f, 0.17f, -0.42f), false);

            BuildShell(body, mats, out Transform doorLeft, out Transform doorRight, out Transform parcel,
                out Transform clampLeft, out Transform clampRight, out DeliveryDroneController drone,
                out Renderer[] statusLamps, out Transform[] propellers, out Renderer[] beacons);

            controller.spinWheels = new[] { flSpin, frSpin, rlSpin, rrSpin };
            controller.steerWheels = new[] { flSpin.parent, frSpin.parent };
            controller.cargoDoorLeft = doorLeft;
            controller.cargoDoorRight = doorRight;
            controller.parcel = parcel;
            controller.clampLeft = clampLeft;
            controller.clampRight = clampRight;
            controller.drone = drone;
            controller.statusLamps = statusLamps;

            drone.propellers = propellers;
            drone.beacons = beacons;

            return root;
        }

        private static Transform BuildWheel(Transform parent, Mats mats, string name, Vector3 position, bool steerable)
        {
            Transform outer = Pivot(parent, steerable ? name + "_Steer" : name + "_Spin", position);
            Transform spin = steerable ? Pivot(outer, name + "_Spin", Vector3.zero) : outer;

            // 轮胎是全场唯一的非 Cube 部件：圆柱体绕 Z 转 90°，滚动轴沿本地 X
            Quaternion axis = Quaternion.Euler(0f, 0f, 90f);
            AddCylinder(spin, "Tire", Vector3.zero, new Vector3(0.34f, 0.07f, 0.34f), axis, mats.Rubber);
            AddCylinder(spin, "Hub", Vector3.zero, new Vector3(0.16f, 0.078f, 0.16f), axis, mats.Metal);
            AddCylinder(spin, "Cap", Vector3.zero, new Vector3(0.07f, 0.082f, 0.07f), axis, mats.Dark);
            AddCube(spin, "Bolt", new Vector3(0.086f, 0.05f, 0.01f), new Vector3(0.012f, 0.02f, 0.02f), mats.Cyan);

            return spin;
        }

        private static void BuildShell(
            Transform body,
            Mats mats,
            out Transform doorLeft,
            out Transform doorRight,
            out Transform parcel,
            out Transform clampLeft,
            out Transform clampRight,
            out DeliveryDroneController drone,
            out Renderer[] statusLamps,
            out Transform[] propellers,
            out Renderer[] beacons)
        {
            // ---- 五面货柜：顶 / 底 / 左 / 右 / 前，后部留开口装门 ----
            AddCube(body, "CargoTop", new Vector3(0f, 0.86f, -0.02f), new Vector3(1.06f, 0.04f, 1.24f), mats.Shell);
            AddCube(body, "CargoBottom", new Vector3(0f, 0.26f, -0.02f), new Vector3(1.06f, 0.04f, 1.24f), mats.Shell);
            AddCube(body, "CargoLeft", new Vector3(-0.51f, 0.56f, 0.02f), new Vector3(0.04f, 0.56f, 1.12f), mats.Shell);
            AddCube(body, "CargoRight", new Vector3(0.51f, 0.56f, 0.02f), new Vector3(0.04f, 0.56f, 1.12f), mats.Shell);
            AddCube(body, "CargoFront", new Vector3(0f, 0.56f, 0.60f), new Vector3(1.06f, 0.56f, 0.04f), mats.Shell);

            // ---- 腰线、侧灯与轮眉线 ----
            AddCube(body, "SideSeam_L", new Vector3(-0.531f, 0.74f, -0.02f), new Vector3(0.012f, 0.012f, 1.22f), mats.Dark);
            AddCube(body, "SideSeam_R", new Vector3(0.531f, 0.74f, -0.02f), new Vector3(0.012f, 0.012f, 1.22f), mats.Dark);
            AddCube(body, "SideSkirt_L", new Vector3(-0.532f, 0.29f, -0.02f), new Vector3(0.02f, 0.10f, 1.24f), mats.Dark);
            AddCube(body, "SideSkirt_R", new Vector3(0.532f, 0.29f, -0.02f), new Vector3(0.02f, 0.10f, 1.24f), mats.Dark);
            AddCube(body, "SideStrip_L", new Vector3(-0.532f, 0.62f, 0f), new Vector3(0.012f, 0.025f, 0.46f), mats.Cyan);
            AddCube(body, "SideStrip_R", new Vector3(0.532f, 0.62f, 0f), new Vector3(0.012f, 0.025f, 0.46f), mats.Cyan);
            // 侧舱盖轮廓（左右各一组细线，避免大白面过于空）
            foreach (float side in new[] { -1f, 1f })
            {
                float x = 0.531f * side;
                AddCube(body, "HatchV_A", new Vector3(x, 0.57f, 0.28f), new Vector3(0.012f, 0.34f, 0.018f), mats.Dark);
                AddCube(body, "HatchV_B", new Vector3(x, 0.57f, -0.28f), new Vector3(0.012f, 0.34f, 0.018f), mats.Dark);
                AddCube(body, "HatchH_A", new Vector3(x, 0.40f, 0f), new Vector3(0.012f, 0.018f, 0.58f), mats.Dark);
                AddCube(body, "HatchH_B", new Vector3(x, 0.74f, 0f), new Vector3(0.012f, 0.018f, 0.58f), mats.Dark);
                AddCube(body, "HatchHandle", new Vector3(x + 0.004f * side, 0.56f, 0.20f), new Vector3(0.014f, 0.09f, 0.022f), mats.Dark);
            }

            // ---- 后部开口边框 ----
            AddCube(body, "RearFrameTop", new Vector3(0f, 0.80f, -0.59f), new Vector3(1.06f, 0.04f, 0.10f), mats.Dark);
            AddCube(body, "RearFrameBottom", new Vector3(0f, 0.32f, -0.59f), new Vector3(1.06f, 0.04f, 0.10f), mats.Dark);
            AddCube(body, "RearFrameLeft", new Vector3(-0.505f, 0.56f, -0.59f), new Vector3(0.05f, 0.44f, 0.10f), mats.Dark);
            AddCube(body, "RearFrameRight", new Vector3(0.505f, 0.56f, -0.59f), new Vector3(0.05f, 0.44f, 0.10f), mats.Dark);

            // ---- 货柜内衬 ----
            AddCube(body, "CargoFloorMat", new Vector3(0f, 0.30f, -0.12f), new Vector3(0.94f, 0.02f, 0.98f), mats.Dark);
            AddCube(body, "CargoLinerLeft", new Vector3(-0.475f, 0.55f, -0.10f), new Vector3(0.012f, 0.44f, 0.96f), mats.Dark);
            AddCube(body, "CargoLinerRight", new Vector3(0.475f, 0.55f, -0.10f), new Vector3(0.012f, 0.44f, 0.96f), mats.Dark);
            AddCube(body, "CargoCeiling", new Vector3(0f, 0.81f, -0.10f), new Vector3(0.94f, 0.012f, 0.96f), mats.Dark);

            // ---- 包裹 ----
            Transform parcelRoot = Pivot(body, "Parcel", new Vector3(0.04f, 0.39f, -0.18f));
            AddCube(parcelRoot, "ParcelBox_A", Vector3.zero, new Vector3(0.26f, 0.15f, 0.20f), mats.Parcel);
            AddCube(parcelRoot, "ParcelTape_A", new Vector3(0f, 0f, 0.002f), new Vector3(0.05f, 0.155f, 0.205f), mats.Tape);
            AddCube(parcelRoot, "ParcelBox_B", new Vector3(-0.22f, -0.015f, -0.16f), new Vector3(0.18f, 0.12f, 0.16f), mats.Parcel);
            parcel = parcelRoot;

            // ---- 双开门（铰链在开口两侧） ----
            doorLeft = Pivot(body, "CargoDoor_L", new Vector3(-0.48f, 0.56f, -0.655f));
            AddCube(doorLeft, "Panel", new Vector3(0.24f, 0f, 0f), new Vector3(0.48f, 0.44f, 0.035f), mats.Shell);
            AddCube(doorLeft, "Window", new Vector3(0.24f, 0.10f, -0.021f), new Vector3(0.30f, 0.09f, 0.006f), mats.Dark);
            AddCube(doorLeft, "Trim", new Vector3(0.24f, -0.12f, -0.021f), new Vector3(0.32f, 0.02f, 0.006f), mats.Cyan);
            AddCube(doorLeft, "Handle", new Vector3(0.43f, -0.02f, -0.035f), new Vector3(0.022f, 0.15f, 0.02f), mats.Dark);

            doorRight = Pivot(body, "CargoDoor_R", new Vector3(0.48f, 0.56f, -0.655f));
            AddCube(doorRight, "Panel", new Vector3(-0.24f, 0f, 0f), new Vector3(0.48f, 0.44f, 0.035f), mats.Shell);
            AddCube(doorRight, "Window", new Vector3(-0.24f, 0.10f, -0.021f), new Vector3(0.30f, 0.09f, 0.006f), mats.Dark);
            AddCube(doorRight, "Trim", new Vector3(-0.24f, -0.12f, -0.021f), new Vector3(0.32f, 0.02f, 0.006f), mats.Cyan);
            AddCube(doorRight, "Handle", new Vector3(-0.43f, -0.02f, -0.035f), new Vector3(0.022f, 0.15f, 0.02f), mats.Dark);

            // ---- 前脸：传感器带 + 灯组 + 保险杠 ----
            AddCube(body, "Visor", new Vector3(0f, 0.75f, 0.615f), new Vector3(0.92f, 0.15f, 0.03f), mats.Dark);
            AddCube(body, "Lens_L", new Vector3(-0.24f, 0.75f, 0.638f), new Vector3(0.07f, 0.07f, 0.012f), mats.Lamp);
            AddCube(body, "Lens_R", new Vector3(0.24f, 0.75f, 0.638f), new Vector3(0.07f, 0.07f, 0.012f), mats.Lamp);
            AddCube(body, "Lens_C", new Vector3(0f, 0.75f, 0.638f), new Vector3(0.08f, 0.05f, 0.012f), mats.Cyan);
            AddCube(body, "WarningBar", new Vector3(0f, 0.64f, 0.626f), new Vector3(0.50f, 0.025f, 0.012f), mats.Orange);
            AddCube(body, "Headlight_L", new Vector3(-0.35f, 0.50f, 0.626f), new Vector3(0.16f, 0.04f, 0.015f), mats.Lamp);
            AddCube(body, "Headlight_R", new Vector3(0.35f, 0.50f, 0.626f), new Vector3(0.16f, 0.04f, 0.015f), mats.Lamp);
            AddCube(body, "StatusLamp_L", new Vector3(-0.48f, 0.70f, 0.606f), new Vector3(0.022f, 0.09f, 0.015f), mats.Lamp);
            AddCube(body, "StatusLamp_R", new Vector3(0.48f, 0.70f, 0.606f), new Vector3(0.022f, 0.09f, 0.015f), mats.Lamp);

            AddCube(body, "FrontBumper", new Vector3(0f, 0.29f, 0.625f), new Vector3(1.00f, 0.10f, 0.06f), mats.Dark);
            AddCube(body, "RearBumper", new Vector3(0f, 0.275f, -0.665f), new Vector3(0.98f, 0.07f, 0.05f), mats.Dark);
            AddCube(body, "RearLight_L", new Vector3(-0.38f, 0.36f, -0.668f), new Vector3(0.08f, 0.03f, 0.015f), mats.Red);
            AddCube(body, "RearLight_R", new Vector3(0.38f, 0.36f, -0.668f), new Vector3(0.08f, 0.03f, 0.015f), mats.Red);

            statusLamps = new[]
            {
                body.Find("StatusLamp_L").GetComponent<Renderer>(),
                body.Find("StatusLamp_R").GetComponent<Renderer>()
            };

            // ---- 车顶雷达与短天线（避开桨盘） ----
            AddCube(body, "RoofPuck", new Vector3(0f, 0.95f, 0.40f), new Vector3(0.12f, 0.05f, 0.12f), mats.Dark);
            AddCube(body, "PuckBand", new Vector3(0f, 0.978f, 0.40f), new Vector3(0.13f, 0.012f, 0.13f), mats.Cyan);
            AddCube(body, "AntennaRod", new Vector3(-0.47f, 0.94f, -0.42f), new Vector3(0.012f, 0.12f, 0.012f), mats.Metal);
            AddCube(body, "AntennaTip", new Vector3(-0.47f, 1.01f, -0.42f), new Vector3(0.03f, 0.03f, 0.03f), mats.Cyan);

            // ---- 车顶停机平台 ----
            AddCube(body, "DeckTrim", new Vector3(0f, 0.875f, 0.02f), new Vector3(0.90f, 0.02f, 0.86f), mats.Dark);
            AddCube(body, "DeckPlate", new Vector3(0f, 0.905f, 0.02f), new Vector3(0.86f, 0.04f, 0.82f), mats.Deck);
            AddCube(body, "DockRing_Front", new Vector3(0f, 0.928f, 0.30f), new Vector3(0.60f, 0.01f, 0.02f), mats.Metal);
            AddCube(body, "DockRing_Back", new Vector3(0f, 0.928f, -0.26f), new Vector3(0.60f, 0.01f, 0.02f), mats.Metal);
            AddCube(body, "DockRing_Left", new Vector3(-0.30f, 0.928f, 0.02f), new Vector3(0.02f, 0.01f, 0.58f), mats.Metal);
            AddCube(body, "DockRing_Right", new Vector3(0.30f, 0.928f, 0.02f), new Vector3(0.02f, 0.01f, 0.58f), mats.Metal);
            AddCube(body, "DockMark_L", new Vector3(-0.37f, 0.928f, 0.02f), new Vector3(0.05f, 0.01f, 0.05f), mats.Cyan);
            AddCube(body, "DockMark_R", new Vector3(0.37f, 0.928f, 0.02f), new Vector3(0.05f, 0.01f, 0.05f), mats.Cyan);

            // 夹爪：起飞前向外张开
            clampLeft = Pivot(body, "DockClamp_L", new Vector3(-0.42f, 0.935f, 0.02f));
            AddCube(clampLeft, "Arm", new Vector3(0.06f, 0.02f, 0f), new Vector3(0.12f, 0.03f, 0.06f), mats.Dark);
            AddCube(clampLeft, "Pad", new Vector3(0.11f, 0.035f, 0f), new Vector3(0.03f, 0.012f, 0.05f), mats.Cyan);

            clampRight = Pivot(body, "DockClamp_R", new Vector3(0.42f, 0.935f, 0.02f));
            AddCube(clampRight, "Arm", new Vector3(-0.06f, 0.02f, 0f), new Vector3(0.12f, 0.03f, 0.06f), mats.Dark);
            AddCube(clampRight, "Pad", new Vector3(-0.11f, 0.035f, 0f), new Vector3(0.03f, 0.012f, 0.05f), mats.Cyan);

            // ---- 无人机 ----
            drone = BuildDrone(body, mats, out propellers, out beacons);
        }

        private static DeliveryDroneController BuildDrone(Transform parent, Mats mats, out Transform[] propellers, out Renderer[] beacons)
        {
            GameObject droneRoot = new GameObject("Drone");
            droneRoot.transform.SetParent(parent, false);
            droneRoot.transform.localPosition = new Vector3(0f, 0.93f, 0.02f);

            DeliveryDroneController drone = droneRoot.AddComponent<DeliveryDroneController>();
            Transform tilt = Pivot(droneRoot.transform, "Tilt", Vector3.zero);
            drone.tiltRoot = tilt;

            AddCube(tilt, "DroneBody", new Vector3(0f, 0.13f, 0f), new Vector3(0.32f, 0.10f, 0.32f), mats.Shell);
            AddCube(tilt, "DroneBelly", new Vector3(0f, 0.075f, 0f), new Vector3(0.24f, 0.03f, 0.24f), mats.Dark);
            AddCube(tilt, "DroneTop", new Vector3(0f, 0.19f, 0f), new Vector3(0.22f, 0.02f, 0.22f), mats.Dark);
            AddCube(tilt, "DroneStripe", new Vector3(0f, 0.203f, 0f), new Vector3(0.14f, 0.01f, 0.03f), mats.Cyan);

            Transform[] propPivots = new Transform[4];
            int index = 0;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float x = 0.25f * sx;
                    float z = 0.25f * sz;
                    float yaw = Mathf.Atan2(sx, sz) * Mathf.Rad2Deg;

                    GameObject arm = AddCube(tilt, "Arm", new Vector3(x * 0.66f, 0.135f, z * 0.66f), new Vector3(0.035f, 0.025f, 0.21f), mats.Dark);
                    arm.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

                    AddCube(tilt, "Motor", new Vector3(x, 0.15f, z), new Vector3(0.05f, 0.04f, 0.05f), mats.Metal);

                    Transform prop = Pivot(tilt, "Propeller", new Vector3(x, 0.18f, z));
                    AddCube(prop, "BladeA", new Vector3(0.052f, 0f, 0f), new Vector3(0.104f, 0.006f, 0.02f), mats.Dark);
                    AddCube(prop, "BladeB", new Vector3(-0.052f, 0f, 0f), new Vector3(0.104f, 0.006f, 0.02f), mats.Dark);
                    AddCube(prop, "TipA", new Vector3(0.098f, 0f, 0f), new Vector3(0.016f, 0.008f, 0.02f), mats.Cyan);
                    AddCube(prop, "TipB", new Vector3(-0.098f, 0f, 0f), new Vector3(0.016f, 0.008f, 0.02f), mats.Cyan);
                    AddCube(prop, "Hub", Vector3.zero, new Vector3(0.032f, 0.014f, 0.032f), mats.Metal);
                    propPivots[index++] = prop;
                }
            }

            // 起落架
            AddCube(tilt, "Skid_Front", new Vector3(0f, 0.008f, 0.10f), new Vector3(0.28f, 0.015f, 0.025f), mats.Dark);
            AddCube(tilt, "Skid_Back", new Vector3(0f, 0.008f, -0.10f), new Vector3(0.28f, 0.015f, 0.025f), mats.Dark);
            foreach (float sx in new[] { -0.08f, 0.08f })
            {
                foreach (float sz in new[] { -0.10f, 0.10f })
                {
                    AddCube(tilt, "Leg", new Vector3(sx, 0.055f, sz), new Vector3(0.015f, 0.08f, 0.015f), mats.Metal);
                }
            }

            GameObject beacon = AddCube(tilt, "Beacon", new Vector3(0f, 0.203f, -0.12f), new Vector3(0.10f, 0.012f, 0.012f), mats.Cyan);
            AddCube(tilt, "Sensor", new Vector3(0f, 0.07f, 0.15f), new Vector3(0.06f, 0.035f, 0.03f), mats.Dark);

            propellers = propPivots;
            beacons = new[] { beacon.GetComponent<Renderer>() };
            return drone;
        }

        // ------------------------------------------------------------------ 截图

        private static void CaptureShowcase(Scene scene, GameObject prefabAsset, DeliveryRobotController mainController)
        {
            GameObject cameraObject = GameObject.Find("WorkbenchCamera");
            Camera camera = cameraObject != null ? cameraObject.GetComponent<Camera>() : null;
            if (camera == null)
            {
                Debug.LogWarning("[DeliveryRobot] 找不到 WorkbenchCamera，跳过截图。");
                return;
            }

            if (mainController != null)
            {
                mainController.gameObject.SetActive(false);
            }

            GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, scene);
            temp.transform.position = Vector3.zero;
            DeliveryRobotController controller = temp.GetComponent<DeliveryRobotController>();

            controller.EditorPreview(false, false);
            Capture(camera, Path.Combine(CaptureFolder, "01_Robot_Front.png"),
                new Vector3(2.05f, 1.45f, 2.75f), new Vector3(0f, 0.50f, 0f), 30f);

            controller.EditorPreview(true, false);
            Capture(camera, Path.Combine(CaptureFolder, "02_Robot_CargoOpen.png"),
                new Vector3(1.80f, 1.40f, -2.50f), new Vector3(0f, 0.52f, -0.15f), 32f);

            controller.EditorPreview(false, true);
            Capture(camera, Path.Combine(CaptureFolder, "03_Robot_DroneHover.png"),
                new Vector3(2.90f, 2.00f, 3.10f), new Vector3(0f, 1.15f, 0.02f), 40f);

            controller.EditorPreview(true, true);
            Capture(camera, Path.Combine(CaptureFolder, "04_Robot_RearDetail.png"),
                new Vector3(2.30f, 1.25f, -2.60f), new Vector3(0f, 0.55f, -0.35f), 36f);

            controller.EditorPreview(false, false);
            Capture(camera, Path.Combine(CaptureFolder, "05_Robot_Side.png"),
                new Vector3(3.40f, 0.85f, 0.60f), new Vector3(0f, 0.52f, 0f), 30f);

            Object.DestroyImmediate(temp);

            if (mainController != null)
            {
                mainController.gameObject.SetActive(true);
            }
        }

        private static void Capture(Camera camera, string path, Vector3 position, Vector3 target, float fieldOfView)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? CaptureFolder);

            camera.transform.position = position;
            camera.transform.rotation = Quaternion.LookRotation(target - position);
            camera.fieldOfView = fieldOfView;

            const int width = 1600;
            const int height = 1000;
            RenderTexture targetTexture = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = camera.targetTexture;
            float previousAspect = camera.aspect;

            camera.targetTexture = targetTexture;
            camera.aspect = width / (float)height;
            camera.Render();

            RenderTexture.active = targetTexture;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            texture.Apply();

            File.WriteAllBytes(path, texture.EncodeToPNG());

            Object.DestroyImmediate(texture);
            camera.targetTexture = previous;
            camera.aspect = previousAspect;
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(targetTexture);

            AssetDatabase.ImportAsset(path);
        }

        // ------------------------------------------------------------------ 材质与工具

        private static Mats CreateMaterials()
        {
            return new Mats
            {
                Shell = GetMaterial("M_Robot_Shell", new Color(0.88f, 0.89f, 0.90f), 0.05f, 0.55f),
                Dark = GetMaterial("M_Robot_Dark", new Color(0.09f, 0.10f, 0.12f), 0.25f, 0.35f),
                Metal = GetMaterial("M_Robot_Metal", new Color(0.66f, 0.69f, 0.74f), 0.45f, 0.55f),
                Rubber = GetMaterial("M_Robot_Rubber", new Color(0.045f, 0.045f, 0.05f), 0f, 0.15f),
                Cyan = GetMaterial("M_Robot_Cyan", new Color(0.02f, 0.10f, 0.12f), 0f, 0.65f, new Color(0.05f, 0.80f, 1f), 3f),
                Orange = GetMaterial("M_Robot_Orange", new Color(0.12f, 0.05f, 0.01f), 0f, 0.6f, new Color(1f, 0.42f, 0.03f), 2.5f),
                Red = GetMaterial("M_Robot_Red", new Color(0.12f, 0.02f, 0.02f), 0f, 0.6f, new Color(0.9f, 0.05f, 0.04f), 2f),
                Lamp = GetMaterial("M_Robot_Lamp", new Color(0.04f, 0.04f, 0.045f), 0f, 0.8f, new Color(1f, 1f, 1f), 2f),
                Parcel = GetMaterial("M_Robot_Parcel", new Color(0.55f, 0.40f, 0.24f), 0f, 0.15f),
                Tape = GetMaterial("M_Robot_ParcelTape", new Color(0.80f, 0.62f, 0.30f), 0f, 0.3f),
                Ground = GetMaterial("M_Robot_Ground", new Color(0.13f, 0.14f, 0.16f), 0f, 0.25f),
                Stage = GetMaterial("M_Robot_Stage", new Color(0.24f, 0.25f, 0.27f), 0.05f, 0.30f),
                Deck = GetMaterial("M_Robot_Deck", new Color(0.46f, 0.48f, 0.51f), 0.20f, 0.30f),
            };
        }

        private static Material GetMaterial(string name, Color color, float metallic, float smoothness, Color? emission = null, float emissionIntensity = 1f)
        {
            string path = Path.Combine(MaterialFolder, name + ".mat");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (shader != null && material.shader != shader)
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);

            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value * emissionIntensity);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject AddCube(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = size;
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            ApplyMaterial(cube, material);
            return cube;
        }

        private static GameObject AddCylinder(Transform parent, string name, Vector3 position, Vector3 size, Quaternion rotation, Material material)
        {
            GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = name;
            cylinder.transform.SetParent(parent, false);
            cylinder.transform.localPosition = position;
            cylinder.transform.localRotation = rotation;
            cylinder.transform.localScale = size;
            Object.DestroyImmediate(cylinder.GetComponent<Collider>());
            ApplyMaterial(cylinder, material);
            return cylinder;
        }

        private static void ApplyMaterial(GameObject target, Material material)
        {
            MeshRenderer renderer = target.GetComponent<MeshRenderer>();
            if (renderer == null)
            {
                return;
            }

            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        private static Transform Pivot(Transform parent, string name, Vector3 position)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = position;
            return pivot.transform;
        }

        private static void CreateFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                CreateFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
