using System.Collections.Generic;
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
    /// 配送机器人系列的程序化生成器（全部用 Unity 内置几何体，只有车轮用圆柱）。
    /// 按功能分为五款：
    ///   D1 标准快递（双开门 + 无人机）、D2 冷链生鲜（保温箱 + 制冷机组）、
    ///   D3 餐饮热食（上下双温舱）、D4 医疗物资（密封抽屉 + 无人机）、
    ///   D5 重载大件（六轮 + 尾板 + 双开门）。
    /// 五款共用 DeliveryRobotController / DeliveryDroneController 的机构动画框架。
    /// 菜单：Tools → Future Community → Build Delivery Robots
    /// 会重新生成 5 个 prefab、Workbench 演示场景、Showroom 对比场景与展示截图。
    /// </summary>
    public static class DeliveryRobotBuilder
    {
        private const string MaterialFolder = "Assets/Materials/DeliveryRobot";
        private const string PrefabFolder = "Assets/Prefabs";
        private const string WorkbenchPath = "Assets/Scenes/RobotWorkbench.unity";
        private const string ShowroomPath = "Assets/Scenes/RobotShowroom.unity";
        private const string CaptureFolder = "Assets/Screenshots/Robot";

        private enum CargoStyle
        {
            DoubleDoor,
            SingleDoor,
            DualBay,
            Drawer
        }

        private enum AccentKind
        {
            Cyan,
            Blue,
            Orange,
            Red,
            Yellow
        }

        private sealed class Spec
        {
            public string Id;
            public string Label;
            public string PrefabPath;
            public float Width;
            public float Length;
            public float Height;
            public float WheelRadius;
            public int RearAxles;
            public bool HasDrone;
            public bool HasCooling;
            public bool HasCross;
            public bool HasTailLift;
            public CargoStyle Cargo;
            public AccentKind Accent;
            public float MaxSpeed;
        }

        private sealed class Mats
        {
            public Material Shell;
            public Material Dark;
            public Material Metal;
            public Material Rubber;
            public Material Deck;
            public Material Ground;
            public Material Stage;
            public Material Lamp;
            public Material Parcel;
            public Material Tape;
            public Material RedSolid;
            public Material YellowSolid;
            public Material AccentCyan;
            public Material AccentBlue;
            public Material AccentOrange;
            public Material AccentRed;
            public Material AccentYellow;
        }

        private static readonly Spec[] Specs =
        {
            new Spec
            {
                Id = "Standard", Label = "标准快递", PrefabPath = PrefabFolder + "/DeliveryRobot.prefab",
                Width = 1.06f, Length = 1.32f, Height = 0.64f, WheelRadius = 0.17f, RearAxles = 1,
                HasDrone = true, Cargo = CargoStyle.DoubleDoor, Accent = AccentKind.Cyan, MaxSpeed = 2.4f
            },
            new Spec
            {
                Id = "ColdChain", Label = "冷链生鲜", PrefabPath = PrefabFolder + "/DeliveryRobot_ColdChain.prefab",
                Width = 1.10f, Length = 1.44f, Height = 0.78f, WheelRadius = 0.17f, RearAxles = 1,
                HasCooling = true, Cargo = CargoStyle.SingleDoor, Accent = AccentKind.Blue, MaxSpeed = 2.2f
            },
            new Spec
            {
                Id = "Meal", Label = "餐饮热食", PrefabPath = PrefabFolder + "/DeliveryRobot_Meal.prefab",
                Width = 0.94f, Length = 1.16f, Height = 0.62f, WheelRadius = 0.15f, RearAxles = 1,
                Cargo = CargoStyle.DualBay, Accent = AccentKind.Orange, MaxSpeed = 2.0f
            },
            new Spec
            {
                Id = "Medical", Label = "医疗物资", PrefabPath = PrefabFolder + "/DeliveryRobot_Medical.prefab",
                Width = 1.00f, Length = 1.26f, Height = 0.66f, WheelRadius = 0.16f, RearAxles = 1,
                HasDrone = true, HasCross = true, Cargo = CargoStyle.Drawer, Accent = AccentKind.Red, MaxSpeed = 2.6f
            },
            new Spec
            {
                Id = "Heavy", Label = "重载大件", PrefabPath = PrefabFolder + "/DeliveryRobot_Heavy.prefab",
                Width = 1.24f, Length = 1.92f, Height = 0.86f, WheelRadius = 0.20f, RearAxles = 2,
                HasTailLift = true, Cargo = CargoStyle.DoubleDoor, Accent = AccentKind.Yellow, MaxSpeed = 1.4f
            },
        };

        [MenuItem("Tools/Future Community/Build Delivery Robots", false, 21)]
        public static void BuildAll()
        {
            CreateFolder(MaterialFolder);
            CreateFolder("Assets/Screenshots/Robot");

            // 清掉上一轮截图，避免旧图残留
            foreach (string oldFile in Directory.GetFiles(CaptureFolder, "*.png"))
            {
                AssetDatabase.DeleteAsset(oldFile.Replace('\\', '/'));
            }

            Mats mats = CreateMaterials();
            PrepareCleanScene();

            // 生成用场景；生成完先当 Workbench 用，再另开一个 Showroom
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(scene);

            var prefabs = new List<GameObject>();
            foreach (Spec spec in Specs)
            {
                GameObject root = BuildRobot(spec, mats);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, spec.PrefabPath);
                if (prefab == null)
                {
                    Debug.LogError("[DeliveryRobots] prefab 保存失败：" + spec.PrefabPath);
                    return;
                }

                prefabs.Add(prefab);
                Object.DestroyImmediate(root);
            }

            ClearScene(scene);
            BuildWorkbench(mats, prefabs[0], scene);
            CaptureWorkbench();
            EditorSceneManager.SaveScene(scene);

            Scene showroom = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            BuildShowroom(mats, prefabs, showroom);
            CaptureShowroom();
            EditorSceneManager.SaveScene(showroom);
            EditorSceneManager.CloseScene(showroom, true);

            Scene workbench = SceneManager.GetSceneByPath(WorkbenchPath);
            if (workbench.isLoaded)
            {
                EditorSceneManager.SaveScene(workbench);
                SceneManager.SetActiveScene(workbench);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[DeliveryRobots] 完成：5 个 prefab、Workbench/Showroom 场景与展示截图已生成。");
        }

        /// <summary>关闭遗留场景，保证后面 NewScene 不会因为"未保存的空场景"报错或弹窗。</summary>
        private static void PrepareCleanScene()
        {
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene open = SceneManager.GetSceneAt(i);
                if (open.path != WorkbenchPath && open.path != ShowroomPath)
                {
                    continue;
                }

                if (open.isDirty)
                {
                    EditorSceneManager.SaveScene(open);
                }

                EditorSceneManager.CloseScene(open, true);
            }

            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene open = SceneManager.GetSceneAt(i);
                if (!string.IsNullOrEmpty(open.path))
                {
                    continue;
                }

                if (open.isDirty)
                {
                    const string tempPath = "Assets/Scenes/__RobotBuildTemp.unity";
                    EditorSceneManager.SaveScene(open, tempPath);
                    AssetDatabase.DeleteAsset(tempPath);
                }

                if (SceneManager.sceneCount > 1)
                {
                    EditorSceneManager.CloseScene(open, true);
                }
            }
        }

        private static void ClearScene(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Object.DestroyImmediate(root);
            }
        }

        // ------------------------------------------------------------------ 场景

        private static void BuildWorkbench(Mats mats, GameObject standardPrefab, Scene scene)
        {
            SceneManager.SetActiveScene(scene);
            BuildEnvironment(mats, 24f, new Vector3(2.05f, 1.45f, 2.75f), new Vector3(0f, 0.50f, 0f), 30f);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(standardPrefab, scene);
            instance.transform.position = Vector3.zero;
            instance.name = "DeliveryRobot_Standard";
            DeliveryRobotDemo demo = instance.AddComponent<DeliveryRobotDemo>();
            demo.robot = instance.GetComponent<DeliveryRobotController>();
            demo.playOnStart = true;

            EditorSceneManager.SaveScene(scene, WorkbenchPath);
        }

        private static void BuildShowroom(Mats mats, List<GameObject> prefabs, Scene scene)
        {
            SceneManager.SetActiveScene(scene);
            BuildEnvironment(mats, 34f, new Vector3(0f, 3.30f, 10.60f), new Vector3(0f, 0.55f, 0f), 42f);

            float spacing = 2.50f;
            float start = -spacing * (prefabs.Count - 1) * 0.5f;
            for (int i = 0; i < prefabs.Count; i++)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i], scene);
                instance.transform.position = new Vector3(start + spacing * i, 0f, 0f);
                instance.transform.rotation = Quaternion.identity;
                instance.name = "Robot_" + Specs[i].Id;
            }

            EditorSceneManager.SaveScene(scene, ShowroomPath);
        }

        private static void BuildEnvironment(Mats mats, float stageScale, Vector3 cameraPosition, Vector3 cameraTarget, float fieldOfView)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(8f, 1f, 8f);
            ground.transform.position = new Vector3(0f, -0.02f, 0f);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            ApplyMaterial(ground, mats.Ground);

            GameObject stage = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stage.name = "Stage";
            stage.transform.localScale = new Vector3(stageScale, 0.03f, stageScale);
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

            GameObject fill2 = new GameObject("FillLight2", typeof(Light));
            Light fill2Light = fill2.GetComponent<Light>();
            fill2Light.type = LightType.Directional;
            fill2Light.color = new Color(0.78f, 0.82f, 0.92f);
            fill2Light.intensity = 0.38f;
            fill2Light.shadows = LightShadows.None;
            fill2.transform.rotation = Quaternion.Euler(16f, 38f, 0f);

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
            camera.fieldOfView = fieldOfView;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 500f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.062f, 0.075f);
            camera.allowHDR = true;
            cameraObject.transform.position = cameraPosition;
            cameraObject.transform.rotation = Quaternion.LookRotation(cameraTarget - cameraPosition);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.33f, 0.35f, 0.38f);
            RenderSettings.fog = false;
        }

        // ------------------------------------------------------------------ 车体

        private static GameObject BuildRobot(Spec spec, Mats mats)
        {
            float bottom = spec.WheelRadius + 0.07f;
            float top = bottom + spec.Height;
            float middle = (top + bottom) * 0.5f;
            float halfWidth = spec.Width * 0.5f;
            float halfLength = spec.Length * 0.5f;
            const float skin = 0.04f;

            GameObject root = new GameObject("DeliveryRobot_" + spec.Id);
            DeliveryRobotController controller = root.AddComponent<DeliveryRobotController>();
            controller.wheelRadius = spec.WheelRadius;
            controller.maxSpeed = spec.MaxSpeed;

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, middle, 0f);
            box.size = new Vector3(spec.Width, top - bottom + 0.30f, spec.Length + 0.10f);

            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.radius = spec.Width * 0.52f;
            agent.height = top - bottom + 0.2f;
            agent.speed = spec.MaxSpeed;
            agent.angularSpeed = 180f;
            agent.acceleration = 8f;
            agent.stoppingDistance = 0.2f;
            agent.autoBraking = true;
            agent.enabled = false;

            Transform body = Pivot(root.transform, "Body", Vector3.zero);

            AddCube(body, "ChassisBeam", new Vector3(0f, bottom - 0.07f, 0f), new Vector3(spec.Width * 0.62f, 0.10f, spec.Length * 0.88f), mats.Dark);

            // ---- 车轮：前轴转向，其余滚动 ----
            var spinWheels = new List<Transform>();
            var steerWheels = new List<Transform>();

            float frontZ = halfLength - 0.36f;
            float rearZ = -(halfLength - 0.40f);
            var axleZ = new List<float> { frontZ, rearZ };
            if (spec.RearAxles > 1)
            {
                axleZ.Add(rearZ - 0.36f);
            }

            for (int i = 0; i < axleZ.Count; i++)
            {
                bool steerable = i == 0;
                float z = axleZ[i];
                AddCube(body, "Axle_" + i, new Vector3(0f, spec.WheelRadius, z), new Vector3(spec.Width * 0.86f, 0.05f, 0.05f), mats.Dark);

                Transform left = BuildWheel(body, mats, "Wheel_" + i + "_L", new Vector3(-(halfWidth - 0.085f), spec.WheelRadius, z), steerable, spec.WheelRadius);
                Transform right = BuildWheel(body, mats, "Wheel_" + i + "_R", new Vector3(halfWidth - 0.085f, spec.WheelRadius, z), steerable, spec.WheelRadius);
                spinWheels.Add(left);
                spinWheels.Add(right);
                if (steerable)
                {
                    steerWheels.Add(left.parent);
                    steerWheels.Add(right.parent);
                }
            }

            // ---- 货柜壳体 ----
            AddCube(body, "CargoTop", new Vector3(0f, top - skin * 0.5f, 0f), new Vector3(spec.Width, skin, spec.Length), mats.Shell);
            AddCube(body, "CargoBottom", new Vector3(0f, bottom + skin * 0.5f, 0f), new Vector3(spec.Width, skin, spec.Length), mats.Shell);
            AddCube(body, "CargoLeft", new Vector3(-(halfWidth - skin * 0.5f), middle, 0.05f), new Vector3(skin, top - bottom - skin * 2f, spec.Length - 0.10f), mats.Shell);
            AddCube(body, "CargoRight", new Vector3(halfWidth - skin * 0.5f, middle, 0.05f), new Vector3(skin, top - bottom - skin * 2f, spec.Length - 0.10f), mats.Shell);
            AddCube(body, "CargoFront", new Vector3(0f, middle, halfLength - skin * 0.5f), new Vector3(spec.Width, top - bottom - skin * 2f, skin), mats.Shell);

            // ---- 后部开口与边框 ----
            float openingWidth = spec.Width - 0.12f;
            float openingHeight = (top - bottom) - 0.16f;
            float openingBottom = bottom + 0.08f;
            float openingTop = openingBottom + openingHeight;
            float rearFace = -halfLength;

            AddCube(body, "RearFrameTop", new Vector3(0f, openingTop + 0.02f, rearFace + 0.05f), new Vector3(spec.Width, 0.04f, 0.10f), mats.Dark);
            AddCube(body, "RearFrameBottom", new Vector3(0f, openingBottom - 0.02f, rearFace + 0.05f), new Vector3(spec.Width, 0.04f, 0.10f), mats.Dark);
            AddCube(body, "RearFrameLeft", new Vector3(-(openingWidth * 0.5f + 0.005f), middle, rearFace + 0.05f), new Vector3(0.05f, openingHeight + 0.04f, 0.10f), mats.Dark);
            AddCube(body, "RearFrameRight", new Vector3(openingWidth * 0.5f + 0.005f, middle, rearFace + 0.05f), new Vector3(0.05f, openingHeight + 0.04f, 0.10f), mats.Dark);

            // ---- 货舱内衬 ----
            AddCube(body, "CargoFloorMat", new Vector3(0f, bottom + 0.035f, 0.05f), new Vector3(openingWidth - 0.02f, 0.02f, spec.Length - 0.24f), mats.Dark);
            AddCube(body, "CargoLinerLeft", new Vector3(-(openingWidth * 0.5f), middle, 0.05f), new Vector3(0.012f, openingHeight, spec.Length - 0.24f), mats.Dark);
            AddCube(body, "CargoLinerRight", new Vector3(openingWidth * 0.5f, middle, 0.05f), new Vector3(0.012f, openingHeight, spec.Length - 0.24f), mats.Dark);

            // ---- 前脸 ----
            BuildFrontFace(body, spec, mats, bottom, top, halfLength);

            // ---- 侧身涂装与细节 ----
            BuildLivery(body, spec, mats, bottom, top, halfWidth, halfLength, openingWidth);

            // ---- 车顶 ----
            var mechanisms = new List<RobotMechanism>();
            Transform parcel = null;
            Transform deckTop = null;
            Transform clampLeft = null;
            Transform clampRight = null;
            DeliveryDroneController drone = null;
            var coolingFans = new List<Transform>();

            if (spec.HasDrone)
            {
                deckTop = BuildDroneDeck(body, spec, mats, top, out clampLeft, out clampRight);
                float droneScale = spec.Id == "Medical" ? 0.85f : 1f;
                drone = BuildDrone(body, mats, GetAccent(mats, spec.Accent), deckTop.localPosition.y + 0.01f, droneScale, out Transform[] propellers, out Renderer[] beacons);
                drone.propellers = propellers;
                drone.beacons = beacons;
                drone.launchHeight = 1.30f;
            }

            if (spec.HasCooling)
            {
                BuildCoolingUnit(body, spec, mats, top, coolingFans);
            }

            if (spec.Id == "Heavy")
            {
                BuildHeavyRoof(body, spec, mats, top, halfWidth, halfLength);
            }

            if (spec.Id == "Meal")
            {
                AddCube(body, "RoofLid", new Vector3(0f, top + 0.035f, -0.05f), new Vector3(spec.Width * 0.7f, 0.07f, spec.Length * 0.55f), mats.Shell);
                AddCube(body, "RoofRim", new Vector3(0f, top + 0.075f, -0.05f), new Vector3(spec.Width * 0.62f, 0.015f, spec.Length * 0.48f), mats.Dark);
                AddCube(body, "RoofVent", new Vector3(0f, top + 0.085f, -spec.Length * 0.2f), new Vector3(0.28f, 0.02f, 0.18f), mats.Dark);
            }

            // ---- 后部货舱机构 ----
            BuildCargoMechanisms(body, spec, mats, openingWidth, openingHeight, openingBottom, openingTop, rearFace,
                mechanisms, ref parcel, out Transform tailLift, out Transform lipHinge);

            // ---- 传感器 ----
            AddCube(body, "RadarBase", new Vector3(0f, top + 0.01f, spec.Length * 0.34f), new Vector3(0.12f, 0.03f, 0.12f), mats.Dark);
            AddCube(body, "RadarHead", new Vector3(0f, top + 0.06f, spec.Length * 0.34f), new Vector3(0.13f, 0.07f, 0.13f), mats.Dark);
            AddCube(body, "RadarBand", new Vector3(0f, top + 0.105f, spec.Length * 0.34f), new Vector3(0.14f, 0.012f, 0.14f), GetAccent(mats, spec.Accent));
            AddCube(body, "AntennaRod", new Vector3(-(halfWidth - 0.05f), top + 0.09f, -halfLength + 0.12f), new Vector3(0.012f, 0.18f, 0.012f), mats.Metal);
            AddCube(body, "AntennaTip", new Vector3(-(halfWidth - 0.05f), top + 0.19f, -halfLength + 0.12f), new Vector3(0.03f, 0.03f, 0.03f), GetAccent(mats, spec.Accent));

            // ---- 控制器接线 ----
            controller.spinWheels = spinWheels.ToArray();
            controller.steerWheels = steerWheels.ToArray();
            controller.cargoMechanisms = mechanisms.ToArray();
            controller.parcel = parcel;
            controller.coolingFans = coolingFans.ToArray();
            controller.clampLeft = clampLeft;
            controller.clampRight = clampRight;
            controller.drone = drone;
            controller.statusLamps = new[]
            {
                body.Find("StatusLamp_L").GetComponent<Renderer>(),
                body.Find("StatusLamp_R").GetComponent<Renderer>()
            };

            // 重载车尾板：滑出 → 落地 → 放平舌板的完整动作。
            if (tailLift != null)
            {
                RobotTailLift lift = root.AddComponent<RobotTailLift>();
                lift.platform = tailLift;
                lift.lipHinge = lipHinge;
                lift.robot = controller;
            }

            return root;
        }

        private static Transform BuildWheel(Transform parent, Mats mats, string name, Vector3 position, bool steerable, float radius)
        {
            Transform outer = Pivot(parent, steerable ? name + "_Steer" : name + "_Spin", position);
            Transform spin = steerable ? Pivot(outer, name + "_Spin", Vector3.zero) : outer;

            float diameter = radius * 2f;
            float width = Mathf.Max(0.12f, radius * 0.78f);
            Quaternion axis = Quaternion.Euler(0f, 0f, 90f);

            AddCylinder(spin, "Tire", Vector3.zero, new Vector3(diameter, width * 0.5f, diameter), axis, mats.Rubber);
            AddCylinder(spin, "Hub", Vector3.zero, new Vector3(diameter * 0.47f, width * 0.56f, diameter * 0.47f), axis, mats.Metal);
            AddCylinder(spin, "Cap", Vector3.zero, new Vector3(diameter * 0.20f, width * 0.59f, diameter * 0.20f), axis, mats.Dark);
            AddCube(spin, "Bolt", new Vector3(width * 0.30f, diameter * 0.15f, 0.01f), new Vector3(0.012f, 0.02f, 0.02f), mats.AccentCyan);

            return spin;
        }

        private static void BuildFrontFace(Transform body, Spec spec, Mats mats, float bottom, float top, float halfLength)
        {
            float width = spec.Width;
            float frontZ = halfLength;
            Material accent = GetAccent(mats, spec.Accent);

            float visorY = top - 0.11f;
            AddCube(body, "Visor", new Vector3(0f, visorY, frontZ + 0.015f), new Vector3(width * 0.85f, 0.14f, 0.03f), mats.Dark);
            AddCube(body, "Lens_L", new Vector3(-width * 0.22f, visorY, frontZ + 0.038f), new Vector3(0.065f, 0.065f, 0.012f), mats.Lamp);
            AddCube(body, "Lens_R", new Vector3(width * 0.22f, visorY, frontZ + 0.038f), new Vector3(0.065f, 0.065f, 0.012f), mats.Lamp);
            AddCube(body, "Lens_C", new Vector3(0f, visorY, frontZ + 0.038f), new Vector3(0.075f, 0.05f, 0.012f), accent);

            AddCube(body, "WarningBar", new Vector3(0f, top - 0.22f, frontZ + 0.026f), new Vector3(width * 0.42f, 0.025f, 0.012f), mats.AccentOrange);
            AddCube(body, "Headlight_L", new Vector3(-width * 0.31f, bottom + 0.27f, frontZ + 0.026f), new Vector3(0.15f, 0.04f, 0.015f), mats.Lamp);
            AddCube(body, "Headlight_R", new Vector3(width * 0.31f, bottom + 0.27f, frontZ + 0.026f), new Vector3(0.15f, 0.04f, 0.015f), mats.Lamp);

            AddCube(body, "StatusLamp_L", new Vector3(-(width * 0.5f - 0.05f), top - 0.16f, frontZ + 0.006f), new Vector3(0.022f, 0.09f, 0.015f), mats.Lamp);
            AddCube(body, "StatusLamp_R", new Vector3(width * 0.5f - 0.05f, top - 0.16f, frontZ + 0.006f), new Vector3(0.022f, 0.09f, 0.015f), mats.Lamp);

            AddCube(body, "FrontBumper", new Vector3(0f, bottom - 0.02f, frontZ + 0.03f), new Vector3(width * 0.94f, 0.10f, 0.06f), mats.Dark);
            AddCube(body, "RearBumper", new Vector3(0f, bottom - 0.04f, -halfLength - 0.03f), new Vector3(width * 0.92f, 0.07f, 0.05f), mats.Dark);
            AddCube(body, "RearLight_L", new Vector3(-width * 0.36f, bottom + 0.05f, -halfLength - 0.055f), new Vector3(0.08f, 0.03f, 0.015f), mats.AccentRed);
            AddCube(body, "RearLight_R", new Vector3(width * 0.36f, bottom + 0.05f, -halfLength - 0.055f), new Vector3(0.08f, 0.03f, 0.015f), mats.AccentRed);

            if (spec.Id == "Heavy")
            {
                AddCube(body, "FrontGrille", new Vector3(0f, bottom + 0.10f, frontZ + 0.032f), new Vector3(width * 0.62f, 0.10f, 0.02f), mats.Dark);
                AddCube(body, "TowHook_L", new Vector3(-width * 0.30f, bottom + 0.02f, frontZ + 0.06f), new Vector3(0.10f, 0.08f, 0.08f), mats.Metal);
                AddCube(body, "TowHook_R", new Vector3(width * 0.30f, bottom + 0.02f, frontZ + 0.06f), new Vector3(0.10f, 0.08f, 0.08f), mats.Metal);
            }
        }

        private static void BuildLivery(Transform body, Spec spec, Mats mats, float bottom, float top, float halfWidth, float halfLength, float openingWidth)
        {
            Material accent = GetAccent(mats, spec.Accent);

            // 侧裙与腰线
            AddCube(body, "SideSkirt_L", new Vector3(-(halfWidth - 0.008f), bottom + 0.05f, 0.02f), new Vector3(0.02f, 0.10f, spec.Length - 0.10f), mats.Dark);
            AddCube(body, "SideSkirt_R", new Vector3(halfWidth - 0.008f, bottom + 0.05f, 0.02f), new Vector3(0.02f, 0.10f, spec.Length - 0.10f), mats.Dark);
            AddCube(body, "SideSeam_L", new Vector3(-(halfWidth + 0.002f), top - 0.14f, 0.02f), new Vector3(0.012f, 0.012f, spec.Length - 0.12f), mats.Dark);
            AddCube(body, "SideSeam_R", new Vector3(halfWidth + 0.002f, top - 0.14f, 0.02f), new Vector3(0.012f, 0.012f, spec.Length - 0.12f), mats.Dark);

            if (spec.Cargo == CargoStyle.Drawer)
            {
                // 医疗：侧面红十字 + 红色灯带
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * (halfWidth + 0.004f);
                    AddCube(body, "CrossV", new Vector3(x, bottom + 0.34f, 0.10f), new Vector3(0.012f, 0.26f, 0.08f), mats.RedSolid);
                    AddCube(body, "CrossH", new Vector3(x, bottom + 0.34f, 0.10f), new Vector3(0.012f, 0.08f, 0.26f), mats.RedSolid);
                    AddCube(body, "MedStrip", new Vector3(x, bottom + 0.58f, -0.12f), new Vector3(0.012f, 0.025f, 0.44f), mats.AccentRed);
                }
            }
            else if (spec.HasCooling)
            {
                // 冷链：侧面散热格栅 + 蓝色灯带
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * (halfWidth + 0.003f);
                    for (int i = 0; i < 4; i++)
                    {
                        AddCube(body, "Vent", new Vector3(x, bottom + 0.26f + i * 0.055f, -0.10f), new Vector3(0.012f, 0.02f, 0.52f), mats.Metal);
                    }

                    AddCube(body, "ColdStrip", new Vector3(x, top - 0.10f, 0.10f), new Vector3(0.012f, 0.025f, 0.46f), accent);
                    AddCube(body, "SealBand", new Vector3(x, bottom + 0.16f, 0.02f), new Vector3(0.014f, 0.05f, spec.Length - 0.14f), mats.Dark);
                }
            }
            else if (spec.Cargo == CargoStyle.DualBay)
            {
                // 餐饮：上下两层撞色带
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * (halfWidth + 0.003f);
                    AddCube(body, "MealBandTop", new Vector3(x, bottom + 0.46f, 0.06f), new Vector3(0.012f, 0.05f, 0.52f), accent);
                    AddCube(body, "MealBandBottom", new Vector3(x, bottom + 0.20f, 0.06f), new Vector3(0.012f, 0.05f, 0.52f), mats.AccentBlue);
                }
            }
            else if (spec.Id == "Heavy")
            {
                // 重载：侧裙黄黑警示条
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * (halfWidth + 0.006f);
                    for (int i = 0; i < 6; i++)
                    {
                        AddCube(body, "Hazard", new Vector3(x, bottom + 0.05f, -0.55f + i * 0.22f), new Vector3(0.014f, 0.08f, 0.11f), i % 2 == 0 ? mats.YellowSolid : mats.Dark);
                    }
                }

                AddCube(body, "HeavyRail_L", new Vector3(-(halfWidth - 0.10f), top + 0.05f, 0f), new Vector3(0.04f, 0.06f, spec.Length * 0.62f), mats.Metal);
                AddCube(body, "HeavyRail_R", new Vector3(halfWidth - 0.10f, top + 0.05f, 0f), new Vector3(0.04f, 0.06f, spec.Length * 0.62f), mats.Metal);

                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * (halfWidth + 0.004f);
                    AddCube(body, "HeavySeam_A", new Vector3(x, bottom + 0.34f, 0.34f), new Vector3(0.012f, 0.42f, 0.012f), mats.Dark);
                    AddCube(body, "HeavySeam_B", new Vector3(x, bottom + 0.34f, -0.34f), new Vector3(0.012f, 0.42f, 0.012f), mats.Dark);
                    AddCube(body, "HeavySeam_H", new Vector3(x, bottom + 0.55f, 0f), new Vector3(0.012f, 0.012f, spec.Length * 0.52f), mats.Dark);
                    AddCube(body, "HeavyMarker", new Vector3(x, bottom + 0.68f, 0.48f), new Vector3(0.014f, 0.035f, 0.12f), accent);
                }
            }
            else
            {
                // 标准：腰线灯带 + 侧舱盖轮廓
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * (halfWidth + 0.003f);
                    AddCube(body, "SideStrip", new Vector3(x, bottom + 0.38f, 0.02f), new Vector3(0.012f, 0.025f, spec.Length * 0.42f), accent);
                    AddCube(body, "HatchV_A", new Vector3(x, bottom + 0.36f, 0.28f), new Vector3(0.012f, 0.30f, 0.018f), mats.Dark);
                    AddCube(body, "HatchV_B", new Vector3(x, bottom + 0.36f, -0.26f), new Vector3(0.012f, 0.30f, 0.018f), mats.Dark);
                    AddCube(body, "HatchH_A", new Vector3(x, bottom + 0.21f, 0.01f), new Vector3(0.012f, 0.018f, 0.56f), mats.Dark);
                    AddCube(body, "HatchH_B", new Vector3(x, bottom + 0.51f, 0.01f), new Vector3(0.012f, 0.018f, 0.56f), mats.Dark);
                }
            }
        }

        private static Transform BuildDroneDeck(Transform body, Spec spec, Mats mats, float top, out Transform clampLeft, out Transform clampRight)
        {
            float deckWidth = Mathf.Min(spec.Width * 0.78f, spec.Length * 0.66f);
            Material accent = GetAccent(mats, spec.Accent);

            AddCube(body, "DeckTrim", new Vector3(0f, top + 0.005f, 0.02f), new Vector3(deckWidth + 0.06f, 0.02f, deckWidth + 0.02f), mats.Dark);
            GameObject plate = AddCube(body, "DeckPlate", new Vector3(0f, top + 0.03f, 0.02f), new Vector3(deckWidth, 0.04f, deckWidth - 0.04f), mats.Deck);

            float half = deckWidth * 0.36f;
            AddCube(body, "DockRing_Front", new Vector3(0f, top + 0.052f, 0.02f + half), new Vector3(half * 1.8f, 0.01f, 0.02f), mats.Metal);
            AddCube(body, "DockRing_Back", new Vector3(0f, top + 0.052f, 0.02f - half), new Vector3(half * 1.8f, 0.01f, 0.02f), mats.Metal);
            AddCube(body, "DockRing_Left", new Vector3(-half, top + 0.052f, 0.02f), new Vector3(0.02f, 0.01f, half * 1.8f), mats.Metal);
            AddCube(body, "DockRing_Right", new Vector3(half, top + 0.052f, 0.02f), new Vector3(0.02f, 0.01f, half * 1.8f), mats.Metal);
            AddCube(body, "DockMark_L", new Vector3(-half - 0.06f, top + 0.052f, 0.02f), new Vector3(0.05f, 0.01f, 0.05f), accent);
            AddCube(body, "DockMark_R", new Vector3(half + 0.06f, top + 0.052f, 0.02f), new Vector3(0.05f, 0.01f, 0.05f), accent);

            clampLeft = Pivot(body, "DockClamp_L", new Vector3(-(deckWidth * 0.5f + 0.01f), top + 0.055f, 0.02f));
            AddCube(clampLeft, "Arm", new Vector3(0.06f, 0.02f, 0f), new Vector3(0.12f, 0.03f, 0.06f), mats.Dark);
            AddCube(clampLeft, "Pad", new Vector3(0.11f, 0.035f, 0f), new Vector3(0.03f, 0.012f, 0.05f), accent);

            clampRight = Pivot(body, "DockClamp_R", new Vector3(deckWidth * 0.5f + 0.01f, top + 0.055f, 0.02f));
            AddCube(clampRight, "Arm", new Vector3(-0.06f, 0.02f, 0f), new Vector3(0.12f, 0.03f, 0.06f), mats.Dark);
            AddCube(clampRight, "Pad", new Vector3(-0.11f, 0.035f, 0f), new Vector3(0.03f, 0.012f, 0.05f), accent);

            return plate.transform;
        }

        private static void BuildCoolingUnit(Transform body, Spec spec, Mats mats, float top, List<Transform> fans)
        {
            float unitWidth = spec.Width * 0.58f;
            float unitLength = spec.Length * 0.34f;
            float unitY = top + 0.12f;

            AddCube(body, "CoolingBase", new Vector3(0f, top + 0.03f, -0.06f), new Vector3(unitWidth + 0.08f, 0.06f, unitLength + 0.08f), mats.Dark);
            AddCube(body, "CoolingUnit", new Vector3(0f, unitY, -0.06f), new Vector3(unitWidth, 0.20f, unitLength), mats.Shell);
            AddCube(body, "CoolingTop", new Vector3(0f, unitY + 0.11f, -0.06f), new Vector3(unitWidth * 0.9f, 0.02f, unitLength * 0.9f), mats.Metal);

            for (int i = 0; i < 4; i++)
            {
                AddCube(body, "CoolingFin", new Vector3(0f, unitY - 0.06f + i * 0.045f, -0.06f - unitLength * 0.5f - 0.005f), new Vector3(unitWidth * 0.8f, 0.012f, 0.012f), mats.Metal);
            }

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float x = side * (unitWidth * 0.5f + 0.015f);
                Transform mount = Pivot(body, "CoolingFanMount", new Vector3(x, unitY + 0.01f, -0.06f));
                mount.localRotation = Quaternion.Euler(0f, side * 90f, 0f);

                Transform fan = Pivot(mount, "CoolingFan", Vector3.zero);
                AddCube(fan, "FanHub", Vector3.zero, new Vector3(0.035f, 0.035f, 0.02f), mats.Dark);
                for (int b = 0; b < 4; b++)
                {
                    GameObject blade = AddCube(fan, "FanBlade", Vector3.zero, new Vector3(0.075f, 0.012f, 0.006f), mats.Metal);
                    blade.transform.localRotation = Quaternion.Euler(0f, 0f, b * 90f);
                    blade.transform.localPosition = Quaternion.Euler(0f, 0f, b * 90f) * new Vector3(0.045f, 0f, 0f);
                }

                fans.Add(fan);
            }

            for (int i = 0; i < 3; i++)
            {
                AddCube(body, "CoolingGrille", new Vector3(0f, unitY - 0.05f + i * 0.05f, -0.06f + unitLength * 0.5f + 0.006f), new Vector3(unitWidth * 0.7f, 0.02f, 0.012f), mats.Metal);
            }
        }

        private static void BuildHeavyRoof(Transform body, Spec spec, Mats mats, float top, float halfWidth, float halfLength)
        {
            AddCube(body, "RoofBeaconBase", new Vector3(0f, top + 0.03f, halfLength * 0.55f), new Vector3(0.16f, 0.06f, 0.10f), mats.Dark);
            AddCube(body, "RoofBeacon", new Vector3(0f, top + 0.08f, halfLength * 0.55f), new Vector3(0.10f, 0.04f, 0.06f), mats.AccentYellow);
        }

        private static void BuildCargoMechanisms(
            Transform body, Spec spec, Mats mats,
            float openingWidth, float openingHeight, float openingBottom, float openingTop, float rearFace,
            List<RobotMechanism> mechanisms, ref Transform parcel, out Transform tailLift, out Transform lipHinge)
        {
            tailLift = null;
            lipHinge = null;

            switch (spec.Cargo)
            {
                case CargoStyle.DoubleDoor:
                    BuildDoubleDoors(body, spec, mats, openingWidth, openingHeight, openingBottom, openingTop, rearFace, mechanisms);
                    break;
                case CargoStyle.SingleDoor:
                    BuildSingleDoor(body, spec, mats, openingWidth, openingHeight, openingBottom, openingTop, rearFace, mechanisms);
                    break;
                case CargoStyle.DualBay:
                    BuildDualBay(body, spec, mats, openingWidth, openingHeight, openingBottom, openingTop, rearFace, mechanisms);
                    break;
                case CargoStyle.Drawer:
                    BuildDrawer(body, spec, mats, openingWidth, openingHeight, openingBottom, openingTop, rearFace, mechanisms);
                    break;
            }

            if (spec.HasTailLift)
            {
                // 尾板交给 RobotTailLift 做“滑出 → 落地 → 放平舌板”的完整动作，
                // 不再塞进 cargoMechanisms，避免两套动画抢同一个枢轴。
                tailLift = Pivot(body, "TailLift", new Vector3(0f, openingBottom - 0.05f, rearFace - 0.03f));
                AddCube(tailLift, "LiftPlatform", new Vector3(0f, 0f, -0.28f), new Vector3(spec.Width - 0.20f, 0.05f, 0.55f), mats.Metal);
                lipHinge = Pivot(tailLift, "LiftHinge", new Vector3(0f, 0f, -0.555f));
                AddCube(lipHinge, "LiftLip", new Vector3(0f, 0.02f, 0f), new Vector3(spec.Width - 0.20f, 0.04f, 0.16f), mats.Dark);
            }

            // 包裹 / 托盘
            if (spec.Id == "Heavy")
            {
                parcel = Pivot(body, "Parcel", new Vector3(0.05f, openingBottom + 0.12f, -0.05f));
                AddCube(parcel, "Pallet", Vector3.zero, new Vector3(0.74f, 0.08f, 0.60f), mats.Parcel);
                AddCube(parcel, "CrateA", new Vector3(-0.12f, 0.20f, 0f), new Vector3(0.44f, 0.32f, 0.48f), mats.Parcel);
                AddCube(parcel, "CrateB", new Vector3(0.22f, 0.13f, 0.02f), new Vector3(0.22f, 0.18f, 0.30f), mats.Tape);
            }
            else if (spec.Cargo != CargoStyle.Drawer)
            {
                float y = openingBottom + 0.09f;
                parcel = Pivot(body, "Parcel", new Vector3(0.02f, y, -0.10f));
                AddCube(parcel, "ParcelBox_A", Vector3.zero, new Vector3(0.26f, 0.15f, 0.20f), mats.Parcel);
                AddCube(parcel, "ParcelTape_A", new Vector3(0f, 0f, 0.002f), new Vector3(0.05f, 0.155f, 0.205f), mats.Tape);
                AddCube(parcel, "ParcelBox_B", new Vector3(-0.22f, -0.015f, -0.16f), new Vector3(0.18f, 0.12f, 0.16f), mats.Parcel);
            }
        }

        private static void BuildDoubleDoors(
            Transform body, Spec spec, Mats mats,
            float openingWidth, float openingHeight, float openingBottom, float openingTop, float rearFace,
            List<RobotMechanism> mechanisms)
        {
            float mid = (openingBottom + openingTop) * 0.5f;
            float doorWidth = openingWidth * 0.5f;
            float hingeX = openingWidth * 0.5f + 0.005f;
            float hingeZ = rearFace - 0.005f;

            Transform left = Pivot(body, "CargoDoor_L", new Vector3(-hingeX, mid, hingeZ));
            AddCube(left, "Panel", new Vector3(doorWidth * 0.5f - 0.005f, 0f, 0f), new Vector3(doorWidth, openingHeight, 0.035f), mats.Shell);
            AddCube(left, "Window", new Vector3(doorWidth * 0.5f - 0.005f, openingHeight * 0.22f, -0.021f), new Vector3(doorWidth * 0.6f, openingHeight * 0.18f, 0.006f), mats.Dark);
            AddCube(left, "Trim", new Vector3(doorWidth * 0.5f - 0.005f, -openingHeight * 0.28f, -0.021f), new Vector3(doorWidth * 0.66f, 0.02f, 0.006f), GetAccent(mats, spec.Accent));
            AddCube(left, "Handle", new Vector3(doorWidth - 0.04f, -0.02f, -0.035f), new Vector3(0.022f, 0.15f, 0.02f), mats.Dark);
            mechanisms.Add(new RobotMechanism { label = "左门", pivot = left, openEuler = new Vector3(0f, 105f, 0f) });

            Transform right = Pivot(body, "CargoDoor_R", new Vector3(hingeX, mid, hingeZ));
            AddCube(right, "Panel", new Vector3(-doorWidth * 0.5f + 0.005f, 0f, 0f), new Vector3(doorWidth, openingHeight, 0.035f), mats.Shell);
            AddCube(right, "Window", new Vector3(-doorWidth * 0.5f + 0.005f, openingHeight * 0.22f, -0.021f), new Vector3(doorWidth * 0.6f, openingHeight * 0.18f, 0.006f), mats.Dark);
            AddCube(right, "Trim", new Vector3(-doorWidth * 0.5f + 0.005f, -openingHeight * 0.28f, -0.021f), new Vector3(doorWidth * 0.66f, 0.02f, 0.006f), GetAccent(mats, spec.Accent));
            AddCube(right, "Handle", new Vector3(-(doorWidth - 0.04f), -0.02f, -0.035f), new Vector3(0.022f, 0.15f, 0.02f), mats.Dark);
            mechanisms.Add(new RobotMechanism { label = "右门", pivot = right, openEuler = new Vector3(0f, -105f, 0f) });
        }

        private static void BuildSingleDoor(
            Transform body, Spec spec, Mats mats,
            float openingWidth, float openingHeight, float openingBottom, float openingTop, float rearFace,
            List<RobotMechanism> mechanisms)
        {
            float mid = (openingBottom + openingTop) * 0.5f;
            float hingeX = openingWidth * 0.5f + 0.005f;

            // 密封胶条
            AddCube(body, "SealTop", new Vector3(0f, openingTop - 0.01f, rearFace - 0.002f), new Vector3(openingWidth, 0.03f, 0.02f), mats.Rubber);
            AddCube(body, "SealBottom", new Vector3(0f, openingBottom + 0.01f, rearFace - 0.002f), new Vector3(openingWidth, 0.03f, 0.02f), mats.Rubber);
            AddCube(body, "SealLeft", new Vector3(-openingWidth * 0.5f + 0.01f, mid, rearFace - 0.002f), new Vector3(0.03f, openingHeight, 0.02f), mats.Rubber);
            AddCube(body, "SealRight", new Vector3(openingWidth * 0.5f - 0.01f, mid, rearFace - 0.002f), new Vector3(0.03f, openingHeight, 0.02f), mats.Rubber);

            Transform door = Pivot(body, "CargoDoor", new Vector3(hingeX, mid, rearFace - 0.012f));
            float width = openingWidth + 0.02f;
            AddCube(door, "Panel", new Vector3(-width * 0.5f, 0f, 0f), new Vector3(width, openingHeight + 0.02f, 0.05f), mats.Shell);
            AddCube(door, "Inset", new Vector3(-width * 0.5f, 0.02f, -0.03f), new Vector3(width * 0.72f, openingHeight * 0.62f, 0.012f), mats.Dark);
            AddCube(door, "Strip", new Vector3(-width * 0.5f, openingHeight * 0.38f, -0.031f), new Vector3(width * 0.6f, 0.025f, 0.008f), GetAccent(mats, spec.Accent));
            AddCube(door, "Handle", new Vector3(-(width - 0.06f), -0.05f, -0.05f), new Vector3(0.03f, 0.18f, 0.035f), mats.Dark);

            mechanisms.Add(new RobotMechanism { label = "保温门", pivot = door, openEuler = new Vector3(0f, -100f, 0f) });
        }

        private static void BuildDualBay(
            Transform body, Spec spec, Mats mats,
            float openingWidth, float openingHeight, float openingBottom, float openingTop, float rearFace,
            List<RobotMechanism> mechanisms)
        {
            float divider = openingBottom + openingHeight * 0.46f;
            AddCube(body, "BayDivider", new Vector3(0f, divider, rearFace + 0.22f), new Vector3(openingWidth, 0.03f, 0.44f), mats.Metal);

            BuildDropDoor(body, mats, "BayDoor_Lower", openingWidth, openingBottom, divider - 0.02f, rearFace, GetAccent(mats, spec.Accent), "下层舱门", mechanisms);
            BuildDropDoor(body, mats, "BayDoor_Upper", openingWidth, divider + 0.02f, openingTop, rearFace, mats.AccentBlue, "上层舱门", mechanisms);
        }

        private static void BuildDropDoor(
            Transform body, Mats mats, string name, float width, float bottom, float top, float rearFace,
            Material accent, string label, List<RobotMechanism> mechanisms)
        {
            float height = top - bottom;
            Transform door = Pivot(body, name, new Vector3(0f, bottom, rearFace - 0.012f));
            AddCube(door, "Panel", new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, 0.035f), mats.Shell);
            AddCube(door, "Strip", new Vector3(0f, height * 0.5f, -0.021f), new Vector3(width * 0.7f, 0.02f, 0.006f), accent);
            AddCube(door, "Handle", new Vector3(0f, height - 0.05f, -0.035f), new Vector3(0.16f, 0.02f, 0.02f), mats.Dark);

            mechanisms.Add(new RobotMechanism { label = label, pivot = door, openEuler = new Vector3(95f, 0f, 0f) });
        }

        private static void BuildDrawer(
            Transform body, Spec spec, Mats mats,
            float openingWidth, float openingHeight, float openingBottom, float openingTop, float rearFace,
            List<RobotMechanism> mechanisms)
        {
            float drawerHeight = openingHeight * 0.42f;
            float drawerCenter = openingBottom + drawerHeight * 0.5f + 0.04f;

            Transform drawer = Pivot(body, "CargoDrawer", new Vector3(0f, drawerCenter, rearFace + 0.26f));
            AddCube(drawer, "Body", Vector3.zero, new Vector3(openingWidth - 0.03f, drawerHeight, 0.48f), mats.Metal);
            AddCube(drawer, "Front", new Vector3(0f, 0f, -0.245f), new Vector3(openingWidth, drawerHeight + 0.02f, 0.035f), mats.Shell);
            AddCube(drawer, "Handle", new Vector3(0f, 0.02f, -0.27f), new Vector3(0.26f, 0.028f, 0.025f), mats.Dark);
            AddCube(drawer, "CrossV", new Vector3(0f, 0.02f, -0.266f), new Vector3(0.05f, 0.14f, 0.012f), mats.RedSolid);
            AddCube(drawer, "CrossH", new Vector3(0f, 0.02f, -0.266f), new Vector3(0.14f, 0.05f, 0.012f), mats.RedSolid);

            mechanisms.Add(new RobotMechanism
            {
                label = "密封抽屉",
                pivot = drawer,
                openOffset = new Vector3(0f, 0f, -0.42f)
            });

            // 抽屉上方的密封观察窗
            AddCube(body, "MedWindow", new Vector3(0f, openingTop - 0.12f, rearFace - 0.012f), new Vector3(openingWidth * 0.8f, 0.10f, 0.02f), mats.Dark);
            AddCube(body, "MedSeal", new Vector3(0f, openingBottom + 0.02f, rearFace - 0.006f), new Vector3(openingWidth, 0.03f, 0.02f), mats.Rubber);
        }

        private static DeliveryDroneController BuildDrone(
            Transform parent, Mats mats, Material accent, float deckY, float scale,
            out Transform[] propellers, out Renderer[] beacons)
        {
            GameObject droneRoot = new GameObject("Drone");
            droneRoot.transform.SetParent(parent, false);
            droneRoot.transform.localPosition = new Vector3(0f, deckY, 0.02f);
            droneRoot.transform.localScale = Vector3.one * scale;

            DeliveryDroneController drone = droneRoot.AddComponent<DeliveryDroneController>();
            Transform tilt = Pivot(droneRoot.transform, "Tilt", Vector3.zero);
            drone.tiltRoot = tilt;

            AddCube(tilt, "DroneBody", new Vector3(0f, 0.13f, 0f), new Vector3(0.32f, 0.10f, 0.32f), mats.Shell);
            AddCube(tilt, "DroneBelly", new Vector3(0f, 0.075f, 0f), new Vector3(0.24f, 0.03f, 0.24f), mats.Dark);
            AddCube(tilt, "DroneTop", new Vector3(0f, 0.19f, 0f), new Vector3(0.22f, 0.02f, 0.22f), mats.Dark);
            AddCube(tilt, "DroneStripe", new Vector3(0f, 0.203f, 0f), new Vector3(0.14f, 0.01f, 0.03f), accent);

            var propPivots = new Transform[4];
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
                    AddCube(prop, "TipA", new Vector3(0.098f, 0f, 0f), new Vector3(0.016f, 0.008f, 0.02f), accent);
                    AddCube(prop, "TipB", new Vector3(-0.098f, 0f, 0f), new Vector3(0.016f, 0.008f, 0.02f), accent);
                    AddCube(prop, "Hub", Vector3.zero, new Vector3(0.032f, 0.014f, 0.032f), mats.Metal);
                    propPivots[index++] = prop;
                }
            }

            AddCube(tilt, "Skid_Front", new Vector3(0f, 0.008f, 0.10f), new Vector3(0.28f, 0.015f, 0.025f), mats.Dark);
            AddCube(tilt, "Skid_Back", new Vector3(0f, 0.008f, -0.10f), new Vector3(0.28f, 0.015f, 0.025f), mats.Dark);
            foreach (float sx in new[] { -0.08f, 0.08f })
            {
                foreach (float sz in new[] { -0.10f, 0.10f })
                {
                    AddCube(tilt, "Leg", new Vector3(sx, 0.055f, sz), new Vector3(0.015f, 0.08f, 0.015f), mats.Metal);
                }
            }

            GameObject beacon = AddCube(tilt, "Beacon", new Vector3(0f, 0.203f, -0.12f), new Vector3(0.10f, 0.012f, 0.012f), accent);
            AddCube(tilt, "Sensor", new Vector3(0f, 0.07f, 0.15f), new Vector3(0.06f, 0.035f, 0.03f), mats.Dark);

            propellers = propPivots;
            beacons = new[] { beacon.GetComponent<Renderer>() };
            return drone;
        }

        // ------------------------------------------------------------------ 截图

        private static void CaptureShowcase(List<GameObject> prefabs)
        {
            CaptureWorkbench();
            CaptureShowroom();
        }

        private static void CaptureWorkbench()
        {
            Scene scene = SceneManager.GetSceneByPath(WorkbenchPath);
            if (!scene.isLoaded)
            {
                return;
            }

            SceneManager.SetActiveScene(scene);
            Camera camera = FindCamera(scene);
            GameObject robot = GameObject.Find("DeliveryRobot_Standard");
            if (camera == null || robot == null)
            {
                Debug.LogWarning("[DeliveryRobots] Workbench 截图表未就绪。");
                return;
            }

            DeliveryRobotController controller = robot.GetComponent<DeliveryRobotController>();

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
        }

        private static void CaptureShowroom()
        {
            Scene scene = SceneManager.GetSceneByPath(ShowroomPath);
            if (!scene.isLoaded)
            {
                return;
            }

            SceneManager.SetActiveScene(scene);
            Camera camera = FindCamera(scene);
            if (camera == null)
            {
                return;
            }

            // Showroom 截图时先把 Workbench 场景整体隐藏，避免两组机器人同屏互相入镜
            Scene workbench = SceneManager.GetSceneByPath(WorkbenchPath);
            GameObject[] workbenchRoots = workbench.isLoaded ? workbench.GetRootGameObjects() : new GameObject[0];
            foreach (GameObject root in workbenchRoots)
            {
                root.SetActive(false);
            }

            var robots = new List<GameObject>();
            var specs = new List<Spec>();
            foreach (Spec spec in Specs)
            {
                GameObject go = GameObject.Find("Robot_" + spec.Id);
                if (go != null)
                {
                    robots.Add(go);
                    specs.Add(spec);
                }
            }

            // 全员列队（关门）
            foreach (GameObject robot in robots)
            {
                robot.GetComponent<DeliveryRobotController>().EditorPreview(false, false);
            }

            Capture(camera, Path.Combine(CaptureFolder, "10_Lineup.png"),
                new Vector3(0f, 2.40f, 9.20f), new Vector3(0f, 0.55f, 0f), 38f, 1920, 900);

            // 全员列队（开舱）
            foreach (GameObject robot in robots)
            {
                robot.GetComponent<DeliveryRobotController>().EditorPreview(true, false);
            }

            Capture(camera, Path.Combine(CaptureFolder, "10b_Lineup_Open.png"),
                new Vector3(0f, 2.40f, 9.20f), new Vector3(0f, 0.55f, 0f), 38f, 1920, 900);

            // 单台特写：前 3/4 关门 + 后 3/4 开舱
            for (int i = 0; i < robots.Count; i++)
            {
                for (int j = 0; j < robots.Count; j++)
                {
                    robots[j].SetActive(j == i);
                }

                GameObject robot = robots[i];
                Vector3 position = robot.transform.position;
                DeliveryRobotController controller = robot.GetComponent<DeliveryRobotController>();
                string prefix = "1" + (i + 1);

                controller.EditorPreview(false, false);
                Capture(camera, Path.Combine(CaptureFolder, prefix + "_" + specs[i].Id + ".png"),
                    position + new Vector3(2.35f, 1.55f, 2.75f),
                    position + new Vector3(0f, 0.55f, 0f), 32f);

                controller.EditorPreview(true, false);
                Capture(camera, Path.Combine(CaptureFolder, prefix + "b_" + specs[i].Id + "_Open.png"),
                    position + new Vector3(-2.35f, 1.55f, -2.85f),
                    position + new Vector3(0f, 0.55f, -0.15f), 34f);

                if (specs[i].HasDrone)
                {
                    controller.EditorPreview(false, true);
                    Capture(camera, Path.Combine(CaptureFolder, prefix + "c_" + specs[i].Id + "_Drone.png"),
                        position + new Vector3(3.10f, 2.30f, 3.20f),
                        position + new Vector3(0f, 1.05f, 0f), 42f);
                }

                controller.EditorPreview(false, false);
            }

            foreach (GameObject robot in robots)
            {
                robot.SetActive(true);
            }

            foreach (GameObject root in workbenchRoots)
            {
                if (root != null)
                {
                    root.SetActive(true);
                }
            }
        }

        private static Camera FindCamera(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Camera camera = root.GetComponentInChildren<Camera>(true);
                if (camera != null)
                {
                    return camera;
                }
            }

            return null;
        }

        private static void Capture(Camera camera, string path, Vector3 position, Vector3 target, float fieldOfView, int width = 1600, int height = 1000)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? CaptureFolder);

            camera.transform.position = position;
            camera.transform.rotation = Quaternion.LookRotation(target - position);
            camera.fieldOfView = fieldOfView;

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
                Deck = GetMaterial("M_Robot_Deck", new Color(0.46f, 0.48f, 0.51f), 0.20f, 0.30f),
                Ground = GetMaterial("M_Robot_Ground", new Color(0.13f, 0.14f, 0.16f), 0f, 0.25f),
                Stage = GetMaterial("M_Robot_Stage", new Color(0.24f, 0.25f, 0.27f), 0.05f, 0.30f),
                Lamp = GetMaterial("M_Robot_Lamp", new Color(0.04f, 0.04f, 0.045f), 0f, 0.8f, new Color(1f, 1f, 1f), 2f),
                Parcel = GetMaterial("M_Robot_Parcel", new Color(0.55f, 0.40f, 0.24f), 0f, 0.15f),
                Tape = GetMaterial("M_Robot_ParcelTape", new Color(0.80f, 0.62f, 0.30f), 0f, 0.3f),
                RedSolid = GetMaterial("M_Robot_RedSolid", new Color(0.62f, 0.06f, 0.06f), 0f, 0.4f),
                YellowSolid = GetMaterial("M_Robot_YellowSolid", new Color(0.85f, 0.64f, 0.05f), 0f, 0.4f),
                AccentCyan = GetMaterial("M_Robot_Cyan", new Color(0.02f, 0.10f, 0.12f), 0f, 0.65f, new Color(0.05f, 0.80f, 1f), 3f),
                AccentBlue = GetMaterial("M_Robot_Blue", new Color(0.02f, 0.05f, 0.12f), 0f, 0.65f, new Color(0.10f, 0.45f, 1f), 2.6f),
                AccentOrange = GetMaterial("M_Robot_Orange", new Color(0.12f, 0.05f, 0.01f), 0f, 0.6f, new Color(1f, 0.42f, 0.03f), 2.5f),
                AccentRed = GetMaterial("M_Robot_Red", new Color(0.12f, 0.02f, 0.02f), 0f, 0.6f, new Color(0.9f, 0.05f, 0.04f), 2f),
                AccentYellow = GetMaterial("M_Robot_Yellow", new Color(0.12f, 0.09f, 0.01f), 0f, 0.6f, new Color(1f, 0.72f, 0.05f), 2.2f),
            };
        }

        private static Material GetAccent(Mats mats, AccentKind kind)
        {
            switch (kind)
            {
                case AccentKind.Blue:
                    return mats.AccentBlue;
                case AccentKind.Orange:
                    return mats.AccentOrange;
                case AccentKind.Red:
                    return mats.AccentRed;
                case AccentKind.Yellow:
                    return mats.AccentYellow;
                default:
                    return mats.AccentCyan;
            }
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
