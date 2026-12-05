using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using FutureCommunity.Traffic;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 在主场景里搭一套道路车辆演示：程序化轿车 prefab + 四条直行车道 +
    /// 停车线数据 + 信号桥 + 车队生成器。车辆只在 Play Mode 生成。
    /// </summary>
    public static class TrafficDemoBuilder
    {
        private const string PrefabFolder = "Assets/Prefabs/Traffic";
        private const string PrefabPath = PrefabFolder + "/TrafficCar.prefab";

        public static void Build(Transform parent)
        {
            EnsureFolder(PrefabFolder);

            // 使用 Kenney 车辆模型生成的车队 prefab（8 种车型随机出现）。
            GameObject[] fleet = KenneyVehicleLibrary.EnsureDefaultFleet();

            GameObject demo = new GameObject("TrafficDemo");
            demo.transform.SetParent(parent, false);
            demo.transform.localPosition = Vector3.zero;

            // 车道偏移按道路实际断面：南北机动车道中心 2.1 m，东西 1.5 m。
            float nsOffset = LaneOffset(true);
            float ewOffset = LaneOffset(false);

            var routes = new System.Collections.Generic.List<LaneRoute>();

            // 直行
            routes.Add(BuildRoute(demo.transform, "Lane_Northbound", nsOffset, -70f, 70f, true, 62f));
            routes.Add(BuildRoute(demo.transform, "Lane_Southbound", -nsOffset, 70f, -70f, true, 62f));
            routes.Add(BuildRoute(demo.transform, "Lane_Eastbound", -ewOffset, -70f, 70f, false, 58f));
            routes.Add(BuildRoute(demo.transform, "Lane_Westbound", ewOffset, 70f, -70f, false, 58f));

            // 右转：与直行同相位（直行绿灯时右转放行）
            routes.Add(BuildTurnRoute(demo.transform, "Turn_North_Right",
                new Vector3(nsOffset, 0.2f, -70f), new Vector3(nsOffset, 0.2f, -9f),
                new Vector3(nsOffset, 0.2f, -ewOffset), new Vector3(14f, 0.2f, -ewOffset),
                new Vector3(70f, 0.2f, -ewOffset), 62f, TrafficAxis.NorthSouth, TrafficMovement.Right));
            routes.Add(BuildTurnRoute(demo.transform, "Turn_South_Right",
                new Vector3(-nsOffset, 0.2f, 70f), new Vector3(-nsOffset, 0.2f, 9f),
                new Vector3(-nsOffset, 0.2f, ewOffset), new Vector3(-14f, 0.2f, ewOffset),
                new Vector3(-70f, 0.2f, ewOffset), 62f, TrafficAxis.NorthSouth, TrafficMovement.Right));
            routes.Add(BuildTurnRoute(demo.transform, "Turn_East_Right",
                new Vector3(-70f, 0.2f, -ewOffset), new Vector3(-10f, 0.2f, -ewOffset),
                new Vector3(-nsOffset, 0.2f, -ewOffset), new Vector3(-nsOffset, 0.2f, -14f),
                new Vector3(-nsOffset, 0.2f, -70f), 58f, TrafficAxis.EastWest, TrafficMovement.Right));
            routes.Add(BuildTurnRoute(demo.transform, "Turn_West_Right",
                new Vector3(70f, 0.2f, ewOffset), new Vector3(10f, 0.2f, ewOffset),
                new Vector3(nsOffset, 0.2f, ewOffset), new Vector3(nsOffset, 0.2f, 14f),
                new Vector3(nsOffset, 0.2f, 70f), 58f, TrafficAxis.EastWest, TrafficMovement.Right));

            // 左转：优先使用左转专用相位；没有专用道，直行绿灯且对向有空隙时也可借道左转。
            routes.Add(BuildTurnRoute(demo.transform, "Turn_North_Left",
                new Vector3(nsOffset, 0.2f, -70f), new Vector3(nsOffset, 0.2f, -9f),
                new Vector3(nsOffset, 0.2f, ewOffset), new Vector3(-14f, 0.2f, ewOffset),
                new Vector3(-70f, 0.2f, ewOffset), 62f, TrafficAxis.NorthSouth, TrafficMovement.Left));
            routes.Add(BuildTurnRoute(demo.transform, "Turn_South_Left",
                new Vector3(-nsOffset, 0.2f, 70f), new Vector3(-nsOffset, 0.2f, 9f),
                new Vector3(-nsOffset, 0.2f, -ewOffset), new Vector3(14f, 0.2f, -ewOffset),
                new Vector3(70f, 0.2f, -ewOffset), 62f, TrafficAxis.NorthSouth, TrafficMovement.Left));
            routes.Add(BuildTurnRoute(demo.transform, "Turn_East_Left",
                new Vector3(-70f, 0.2f, -ewOffset), new Vector3(-10f, 0.2f, -ewOffset),
                new Vector3(nsOffset, 0.2f, -ewOffset), new Vector3(nsOffset, 0.2f, 14f),
                new Vector3(nsOffset, 0.2f, 70f), 58f, TrafficAxis.EastWest, TrafficMovement.Left));
            routes.Add(BuildTurnRoute(demo.transform, "Turn_West_Left",
                new Vector3(70f, 0.2f, ewOffset), new Vector3(10f, 0.2f, ewOffset),
                new Vector3(-nsOffset, 0.2f, ewOffset), new Vector3(-nsOffset, 0.2f, -14f),
                new Vector3(-nsOffset, 0.2f, -70f), 58f, TrafficAxis.EastWest, TrafficMovement.Left));

            CommunityTrafficSignalController signalController = Object.FindFirstObjectByType<CommunityTrafficSignalController>();
            GameObject bridgeObject = new GameObject("SignalBridge");
            bridgeObject.transform.SetParent(demo.transform, false);
            TrafficSignalBridge bridge = bridgeObject.AddComponent<TrafficSignalBridge>();
            bridge.controller = signalController;

            GameObject spawnerObject = new GameObject("FleetSpawner");
            spawnerObject.transform.SetParent(demo.transform, false);
            TrafficFleetSpawner spawner = spawnerObject.AddComponent<TrafficFleetSpawner>();
            spawner.vehiclePrefabs = fleet;
            spawner.vehiclePrefab = fleet.Length > 0 ? fleet[0] : null;
            spawner.routes = routes.ToArray();
            spawner.signals = bridge;
            spawner.vehiclesPerRoute = 1;
            spawner.spacing = 32f;
            spawner.jitter = 5f;

            if (signalController == null)
            {
                Debug.LogWarning("[TrafficDemo] 场景里没有找到 CommunityTrafficSignalController，车辆将使用兜底绿灯。");
            }
        }

        /// <summary>
        /// 车道偏移：南北主路断面为“中央隔离带 0.7 m + 机动车道 3.65 m + 非机动车道 3.0 m”，
        /// 机动车道中心在 2.1 m；东西向 6 m 道路取右半幅中心 1.5 m。
        /// 不能再按道路宽度 1/4 取 3.5 m，否则车身会压到非机动车道分界线。
        /// </summary>
        private static float LaneOffset(bool alongZ)
        {
            foreach (CommunityRoadNetwork.StreetInfo street in CommunityRoadNetwork.GetStreets())
            {
                if (street.AlongZ == alongZ && Mathf.Abs(street.Center) < 0.5f)
                {
                    return street.Width >= 12f ? 2.1f : street.Width * 0.25f;
                }
            }

            return alongZ ? 2.1f : 1.5f;
        }

        private static LaneRoute BuildRoute(
            Transform parent, string name, float laneOffset, float from, float to, bool alongZ, float stopDistance)
        {
            GameObject routeObject = new GameObject(name);
            routeObject.transform.SetParent(parent, false);
            LaneRoute route = routeObject.AddComponent<LaneRoute>();

            if (alongZ)
            {
                route.points = new[]
                {
                    new Vector3(laneOffset, 0.20f, from),
                    new Vector3(laneOffset, 0.20f, to)
                };
                route.stops = new[] { new RouteStop(stopDistance, TrafficAxis.NorthSouth) };
            }
            else
            {
                route.points = new[]
                {
                    new Vector3(from, 0.20f, laneOffset),
                    new Vector3(to, 0.20f, laneOffset)
                };
                route.stops = new[] { new RouteStop(stopDistance, TrafficAxis.EastWest) };
            }

            route.speedLimit = 9f;
            route.loopRoute = true;
            route.Rebuild();
            return route;
        }

        /// <summary>
        /// 转弯路线：直线进场 → 二次贝塞尔曲线过弯 → 直线驶出。
        /// 转弯限速降到 7 m/s，避免高速甩尾感。
        /// </summary>
        private static LaneRoute BuildTurnRoute(
            Transform parent,
            string name,
            Vector3 start,
            Vector3 cornerEntry,
            Vector3 cornerControl,
            Vector3 cornerExit,
            Vector3 end,
            float stopDistance,
            TrafficAxis axis,
            TrafficMovement movement)
        {
            GameObject routeObject = new GameObject(name);
            routeObject.transform.SetParent(parent, false);
            LaneRoute route = routeObject.AddComponent<LaneRoute>();

            var points = new System.Collections.Generic.List<Vector3> { start, cornerEntry };
            for (int i = 1; i < 8; i++)
            {
                float t = i / 8f;
                float u = 1f - t;
                points.Add(u * u * cornerEntry + 2f * u * t * cornerControl + t * t * cornerExit);
            }

            points.Add(cornerExit);
            points.Add(end);

            route.points = points.ToArray();
            route.stops = new[] { new RouteStop(stopDistance, axis, movement) };
            route.speedLimit = 7f;
            route.loopRoute = true;
            route.Rebuild();
            return route;
        }

        private static GameObject BuildCarPrefab()
        {
            GameObject root = new GameObject("TrafficCar");

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.7f, 0f);
            box.size = new Vector3(4.2f, 1.4f, 1.8f);

            root.AddComponent<VehicleMotor>();

            Transform body = root.transform;
            Material shell = LoadMaterial("M_Robot_Shell");
            Material dark = LoadMaterial("M_Robot_Dark");
            Material metal = LoadMaterial("M_Robot_Metal");
            Material rubber = LoadMaterial("M_Robot_Rubber");
            Material lamp = LoadMaterial("M_Robot_Lamp");
            Material red = LoadMaterial("M_Robot_Red");

            AddCube(body, "Body", new Vector3(0f, 0.55f, 0f), new Vector3(4.2f, 0.55f, 1.8f), shell);
            AddCube(body, "Hood", new Vector3(0f, 0.83f, 1.35f), new Vector3(3.2f, 0.10f, 1.6f), shell);
            AddCube(body, "Cabin", new Vector3(0f, 1.03f, -0.15f), new Vector3(2.05f, 0.5f, 1.55f), dark);
            AddCube(body, "Roof", new Vector3(0f, 1.30f, -0.15f), new Vector3(1.90f, 0.06f, 1.45f), shell);
            AddCube(body, "BumperFront", new Vector3(0f, 0.30f, 2.12f), new Vector3(1.8f, 0.22f, 0.16f), metal);
            AddCube(body, "BumperRear", new Vector3(0f, 0.30f, -2.12f), new Vector3(1.8f, 0.22f, 0.16f), metal);

            AddCube(body, "Headlight_L", new Vector3(-0.62f, 0.62f, 2.10f), new Vector3(0.42f, 0.16f, 0.06f), lamp);
            AddCube(body, "Headlight_R", new Vector3(0.62f, 0.62f, 2.10f), new Vector3(0.42f, 0.16f, 0.06f), lamp);
            AddCube(body, "Taillight_L", new Vector3(-0.62f, 0.62f, -2.10f), new Vector3(0.42f, 0.14f, 0.06f), red);
            AddCube(body, "Taillight_R", new Vector3(0.62f, 0.62f, -2.10f), new Vector3(0.42f, 0.14f, 0.06f), red);

            foreach (float sx in new[] { -0.82f, 0.82f })
            {
                foreach (float sz in new[] { -1.35f, 1.35f })
                {
                    AddCylinder(body, "Wheel", new Vector3(sx, 0.32f, sz),
                        new Vector3(0.64f, 0.12f, 0.64f), Quaternion.Euler(0f, 0f, 90f), rubber);
                    AddCylinder(body, "Hub", new Vector3(sx, 0.32f, sz),
                        new Vector3(0.30f, 0.13f, 0.30f), Quaternion.Euler(0f, 0f, 90f), metal);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        }

        private static GameObject AddCube(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = size;
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            MeshRenderer renderer = cube.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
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
            MeshRenderer renderer = cylinder.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            return cylinder;
        }

        private static Material LoadMaterial(string name)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/DeliveryRobot/" + name + ".mat");
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            }

            return material;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
