using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 给“有斑马线但没有信号灯”的过街点补一对行人灯：
    /// 以站点为中心找最近的斑马线群，检查 15 m 内是否已有信号灯，没有才生成灯杆。
    /// 灯名带 _NS / _EW 后缀，主控制器按后缀套用同一套相位。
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
            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (renderer.name.StartsWith("SignalLens_") || renderer.name.StartsWith("PedRed") ||
                    renderer.name.StartsWith("PedGreen"))
                {
                    existingSignals.Add(renderer.transform.position);
                }
            }

            int built = 0;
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

                bool hasSignal = false;
                foreach (Vector3 signal in existingSignals)
                {
                    if (Vector2.Distance(new Vector2(signal.x, signal.z), center) < 15f)
                    {
                        hasSignal = true;
                        break;
                    }
                }

                if (hasSignal)
                {
                    continue;
                }

                if (BuildPoles(parent, stationName, band, pole, dark, red, green))
                {
                    built++;
                }
            }

            Debug.Log("[CrossSignals] 补齐无灯过街点：" + built + " 处");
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

        private static bool BuildPoles(Transform parent, string stationName, Rect band, Material pole, Material dark,
            Material red, Material green)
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

                GameObject root = new GameObject("PedSignal_" + stationName.Replace("RobotStation_", "") + suffix + "_" + side);
                root.transform.SetParent(parent, false);
                root.transform.position = position;

                Cube(root.transform, "Pole", new Vector3(0f, 1.25f, 0f), new Vector3(0.10f, 2.5f, 0.10f), pole);
                Cube(root.transform, "Housing", new Vector3(0f, 2.18f, 0f), new Vector3(0.30f, 0.62f, 0.22f), dark);
                Cube(root.transform, "PedRed" + suffix, new Vector3(0f, 2.34f, 0.12f), new Vector3(0.18f, 0.18f, 0.03f), red);
                Cube(root.transform, "PedGreen" + suffix, new Vector3(0f, 2.04f, 0.12f), new Vector3(0.18f, 0.18f, 0.03f), green);
                built++;
            }

            if (built > 0)
            {
                Debug.Log("[CrossSignals] " + stationName + " 附近补行人灯 " + built + " 根，横道中心 " +
                          band.center.ToString("F1"));
            }

            return built > 0;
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
