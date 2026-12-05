using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 给“有斑马线但没有信号灯”的过街点补信号杆：
    /// 以站点为中心找最近的斑马线群，检查 15 m 内是否已有行人灯、20 m 内是否已有该轴向的机动车灯，
    /// 缺什么补什么。灯名带 _NS / _EW 后缀，主控制器按后缀套用同一套相位。
    /// 机动车灯头必须挂在 TrafficSignals 节点下（控制器只扫描自己的子节点）。
    /// </summary>
    public static class FutureCommunityCrossingSignalBuilder
    {
        private static readonly string[] Stations =
        {
            "RobotStation_Parcel", "RobotStation_Meal", "RobotStation_Medical", "RobotStation_Cold"
        };

        public static void Build(Transform parent)
        {
            Material pole = Load("Assets/Materials/Infrastructure/M_Infra_Pole.mat");
            Material dark = Load("Assets/Materials/FutureCommunityBlockout/M_Blockout_Station_Dark.mat");
            Material red = Load("Assets/Materials/Infrastructure/M_Infra_SignalRed.mat");
            Material green = Load("Assets/Materials/Infrastructure/M_Infra_SignalGreen.mat");

            var strips = new List<Rect>();
            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (renderer.name.Contains("Zebra") || renderer.name.Contains("Crosswalk"))
                {
                    Bounds b = renderer.bounds;
                    strips.Add(new Rect(b.min.x, b.min.z, b.size.x, b.size.z));
                }
            }

            if (strips.Count == 0)
            {
                Debug.LogWarning("[CrossSignals] 场景里没有斑马线，跳过");
                return;
            }

            var existingSignals = new List<Vector3>();
            var vehicleSignals = new List<KeyValuePair<string, Vector3>>();
            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string name = renderer.gameObject.name;
                if (name.StartsWith("PedRed") || name.StartsWith("PedGreen"))
                {
                    existingSignals.Add(renderer.transform.position);
                }
                else if (name.StartsWith("SignalLens_"))
                {
                    string rest = name.Substring("SignalLens_".Length);
                    int split = rest.LastIndexOf('_');
                    if (split > 0)
                    {
                        vehicleSignals.Add(new KeyValuePair<string, Vector3>(rest.Substring(0, split),
                            renderer.transform.position));
                    }
                }
            }

            // 机动车灯头只能挂在相位控制器的节点下，否则运行时不会被收集。
            Transform signalRoot = ResolveSignalRoot(parent);

            int pedPoles = 0;
            int vehicleHeads = 0;
            foreach (string stationName in Stations)
            {
                GameObject station = GameObject.Find(stationName);
                if (station == null)
                {
                    continue;
                }

                Vector2 stationPoint = new Vector2(station.transform.position.x, station.transform.position.z);
                var near = new List<Rect>();
                foreach (Rect strip in strips)
                {
                    if (Vector2.Distance(strip.center, stationPoint) < 38f)
                    {
                        near.Add(strip);
                    }
                }

                if (near.Count < 6)
                {
                    continue;
                }

                Rect band = LargestCluster(near);
                Vector2 center = band.center;
                bool alongX = band.width >= band.height;
                string axis = alongX ? "NS" : "EW";

                bool hasPed = HasPedLightNear(existingSignals, center, 15f);
                bool hasVehicle = HasVehicleLightNear(vehicleSignals, center, axis, 20f);
                if (hasPed && hasVehicle)
                {
                    continue;
                }

                BuildPoles(signalRoot, stationName, band, !hasPed, !hasVehicle, pole, dark, red, green,
                    ref pedPoles, ref vehicleHeads);
            }

            Debug.Log("[CrossSignals] 补齐无灯过街点：行人灯 " + pedPoles + " 根、机动车灯头 " + vehicleHeads + " 组");
        }

        /// <summary>相位控制器所在的 TrafficSignals 节点。</summary>
        private static Transform ResolveSignalRoot(Transform fallback)
        {
            GameObject signals = GameObject.Find("TrafficSignals");
            if (signals != null)
            {
                return signals.transform;
            }

            var controller = Object.FindFirstObjectByType<FutureCommunity.CommunityTrafficSignalController>();
            if (controller != null)
            {
                return controller.transform;
            }

            return fallback;
        }

        private static bool HasPedLightNear(List<Vector3> signals, Vector2 point, float radius)
        {
            foreach (Vector3 signal in signals)
            {
                if (Vector2.Distance(new Vector2(signal.x, signal.z), point) < radius)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasVehicleLightNear(List<KeyValuePair<string, Vector3>> signals, Vector2 point,
            string axis, float radius)
        {
            foreach (KeyValuePair<string, Vector3> signal in signals)
            {
                if (signal.Key != axis)
                {
                    continue;
                }

                if (Vector2.Distance(new Vector2(signal.Value.x, signal.Value.z), point) < radius)
                {
                    return true;
                }
            }

            return false;
        }

        private static Rect LargestCluster(List<Rect> strips)
        {
            var groups = new List<List<Rect>>();

            foreach (Rect strip in strips)
            {
                List<Rect> target = null;
                foreach (List<Rect> group in groups)
                {
                    foreach (Rect member in group)
                    {
                        if (Vector2.Distance(member.center, strip.center) < 2.5f)
                        {
                            target = group;
                            break;
                        }
                    }

                    if (target != null)
                    {
                        break;
                    }
                }

                if (target == null)
                {
                    target = new List<Rect>();
                    groups.Add(target);
                }

                target.Add(strip);
            }

            List<Rect> best = groups[0];
            foreach (List<Rect> group in groups)
            {
                if (group.Count > best.Count)
                {
                    best = group;
                }
            }

            Rect bounds = best[0];
            foreach (Rect strip in best)
            {
                float xMin = Mathf.Min(bounds.xMin, strip.xMin);
                float zMin = Mathf.Min(bounds.yMin, strip.yMin);
                float xMax = Mathf.Max(bounds.xMax, strip.xMax);
                float zMax = Mathf.Max(bounds.yMax, strip.yMax);
                bounds = new Rect(xMin, zMin, xMax - xMin, zMax - zMin);
            }

            return bounds;
        }

        /// <summary>
        /// 在横道两端立杆：缺行人灯时装行人灯，缺机动车灯时装一组灯头（前后各一枚灯面，双向都看得见）。
        /// </summary>
        private static void BuildPoles(Transform parent, string stationName, Rect band, bool needPed, bool needVehicle,
            Material pole, Material dark, Material red, Material green, ref int pedPoles, ref int vehicleHeads)
        {
            bool alongX = band.width >= band.height;
            Vector2 direction = alongX ? Vector2.right : Vector2.up;
            float half = (alongX ? band.width : band.height) * 0.5f + 0.6f;
            string suffix = alongX ? "_NS" : "_EW";

            int built = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 point = band.center + direction * (half * side);
                Vector3 position = new Vector3(point.x, 0.16f, point.y);

                if (Blocked(position))
                {
                    continue;
                }

                GameObject root = new GameObject("CrossSignal_" + stationName.Replace("RobotStation_", "") + suffix + "_" + side);
                root.transform.SetParent(parent, false);
                root.transform.position = position;

                Cube(root.transform, "Base", new Vector3(0f, 0.10f, 0f), new Vector3(0.34f, 0.20f, 0.34f), dark);
                Cube(root.transform, "Pole", new Vector3(0f, 1.95f, 0f), new Vector3(0.10f, 3.90f, 0.10f), pole);

                if (needPed)
                {
                    Cube(root.transform, "Housing", new Vector3(0f, 2.18f, 0f), new Vector3(0.30f, 0.62f, 0.22f), dark);
                    Cube(root.transform, "PedRed" + suffix, new Vector3(0f, 2.34f, 0.12f), new Vector3(0.18f, 0.18f, 0.03f), red);
                    Cube(root.transform, "PedGreen" + suffix, new Vector3(0f, 2.04f, 0.12f), new Vector3(0.18f, 0.18f, 0.03f), green);
                    pedPoles++;
                }

                if (needVehicle)
                {
                    // 灯面法线沿车流方向：横道沿 X（NS 向车流）时灯面朝 ±Z，反过来则整体转 90°。
                    GameObject head = new GameObject("Head");
                    head.transform.SetParent(root.transform, false);
                    head.transform.localPosition = new Vector3(0f, 3.45f, 0f);
                    head.transform.localRotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);

                    Cube(head.transform, "Bracket", new Vector3(0f, -0.36f, 0f), new Vector3(0.10f, 0.30f, 0.10f), pole);
                    Cube(head.transform, "HeadHousing", new Vector3(0f, 0f, 0f), new Vector3(0.46f, 0.78f, 0.30f), dark);
                    Cube(head.transform, "Hood", new Vector3(0f, 0.40f, 0.11f), new Vector3(0.52f, 0.05f, 0.34f), dark);
                    Cube(head.transform, "Hanger", new Vector3(0f, 0.42f, 0f), new Vector3(0.10f, 0.14f, 0.10f), pole);

                    string lensName = "SignalLens" + suffix + "_Straight";
                    Cube(head.transform, lensName, new Vector3(0f, 0f, 0.17f), new Vector3(0.30f, 0.30f, 0.02f), dark);
                    Cube(head.transform, lensName, new Vector3(0f, 0f, -0.17f), new Vector3(0.30f, 0.30f, 0.02f), dark);
                    vehicleHeads++;
                }

                built++;
            }

            if (built > 0)
            {
                Debug.Log("[CrossSignals] " + stationName + " 附近补 " + (needPed ? "行人灯 " : string.Empty) +
                          (needVehicle ? "机动车灯 " : string.Empty) + built + " 根，横道中心 " +
                          band.center.ToString("F1") + "，轴向 " + suffix);
            }
        }

        private static bool Blocked(Vector3 point)
        {
            Bounds box = new Bounds(point + Vector3.up * 1.2f, new Vector3(0.7f, 2.4f, 0.7f));

            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (renderer.name.Contains("Water"))
                {
                    continue;
                }

                if (renderer.name.Contains("Asphalt") || renderer.name.Contains("Zebra") ||
                    renderer.name.Contains("Crosswalk"))
                {
                    continue;
                }

                if (renderer.bounds.max.y >= 0.45f && renderer.bounds.Intersects(box))
                {
                    return true;
                }
            }

            return false;
        }

        private static Material Load(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = size;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            return cube;
        }
    }
}
