using FutureCommunity.Demo;
using UnityEditor;
using UnityEngine;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 片区共享货柜群：每个片区一组大型双面柜体 + 充电位，位置在站点外 30–46 m，
    /// 按住宅/餐饮/医疗/冷链的地区特点配置数量与配色。
    /// </summary>
    public static class FutureCommunityCargoHubBuilder
    {
        private sealed class HubSpec
        {
            public string district;
            public string stationRoot;
            public int lockers;
            public string accentPath;
            public string signPath;
            public Color accentColor;
            public Vector3[] offsets;
        }

        private static readonly HubSpec[] Specs =
        {
            new HubSpec
            {
                district = "住宅快递柜群",
                stationRoot = "RobotStation_Parcel",
                lockers = 6,
                accentPath = "Assets/Materials/FutureCommunityBlockout/M_Blockout_Station_Blue.mat",
                signPath = "Assets/Materials/FutureCommunityBlockout/M_Blockout_TechGlow.mat",
                accentColor = new Color(0.10f, 0.85f, 1.00f),
                offsets = new[] { new Vector3(30f, 0f, 0f), new Vector3(36f, 0f, 0f), new Vector3(-20f, 0f, 0f) }
            },
            new HubSpec
            {
                district = "餐饮保温柜群",
                stationRoot = "RobotStation_Meal",
                lockers = 4,
                accentPath = "Assets/Materials/FutureCommunityBlockout/M_Blockout_Commercial_Warm.mat",
                signPath = "Assets/Materials/FutureCommunityBlockout/M_Blockout_Commercial_MarketSign.mat",
                accentColor = new Color(1.00f, 0.62f, 0.18f),
                offsets = new[] { new Vector3(0f, 0f, 30f), new Vector3(0f, 0f, 36f) }
            },
            new HubSpec
            {
                district = "医院医药柜群",
                stationRoot = "RobotStation_Medical",
                lockers = 4,
                accentPath = "Assets/Materials/FutureCommunityBlockout/M_Blockout_Station_Sign.mat",
                signPath = "Assets/Materials/FutureCommunityBlockout/M_Blockout_Commercial_HospitalSign.mat",
                accentColor = new Color(0.95f, 0.24f, 0.22f),
                offsets = new[] { new Vector3(-14f, 0f, -14f), new Vector3(-30f, 0f, 0f), new Vector3(-36f, 0f, 0f) }
            },
            new HubSpec
            {
                district = "冷链中转柜群",
                stationRoot = "RobotStation_Cold",
                lockers = 4,
                accentPath = "Assets/Materials/FutureCommunityBlockout/M_Blockout_SilverMetal.mat",
                signPath = "Assets/Materials/FutureCommunityBlockout/M_Blockout_TechGlow.mat",
                accentColor = new Color(0.70f, 0.78f, 0.82f),
                offsets = new[] { new Vector3(26f, 0f, -15f), new Vector3(-26f, 0f, -15f), new Vector3(-26f, 0f, 15f) }
            }
        };

        public static void Build(Transform parent)
        {
            Material shell = Load("Assets/Materials/FutureCommunityBlockout/M_Blockout_Building_LightGray.mat");
            Material dark = Load("Assets/Materials/FutureCommunityBlockout/M_Blockout_Station_Dark.mat");
            Material concrete = Load("Assets/Materials/FutureCommunityBlockout/M_Civic_Concrete.mat");
            Material metal = Load("Assets/Materials/FutureCommunityBlockout/M_Blockout_SilverMetal.mat");
            GameObject lockerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FutureCommunityLockerBuilder.PrefabPath);

            for (int i = 0; i < Specs.Length; i++)
            {
                BuildHub(parent, Specs[i], shell, dark, concrete, metal, lockerPrefab);
            }
        }

        private static void BuildHub(Transform parent, HubSpec spec, Material shell, Material dark, Material concrete,
            Material metal, GameObject lockerPrefab)
        {
            GameObject station = GameObject.Find(spec.stationRoot);
            if (station == null)
            {
                Debug.LogWarning("[CargoHubs] 找不到站点：" + spec.stationRoot);
                return;
            }

            int perRow = Mathf.CeilToInt(spec.lockers * 0.5f);
            float width = perRow * 2.15f + 1.0f;
            Vector3 footprint = new Vector3(width, 2.4f, 3.6f);

            Vector3 origin = station.transform.position;
            Vector3 spot = Vector3.zero;
            bool found = false;

            for (int i = 0; i < spec.offsets.Length && !found; i++)
            {
                Vector3 candidate = origin + spec.offsets[i];
                candidate.y = 0.16f;
                if (IsClear(candidate, footprint))
                {
                    spot = candidate;
                    found = true;
                }
            }

            if (!found)
            {
                Debug.LogWarning("[CargoHubs] " + spec.district + " 所有候选位置都被占用");
                return;
            }

            Material accent = Load(spec.accentPath);
            Material sign = Load(spec.signPath);

            GameObject root = new GameObject("CargoHub_" + spec.stationRoot.Replace("RobotStation_", ""));
            root.transform.SetParent(parent, false);
            root.transform.position = spot;

            Vector3 toStation = origin - spot;
            toStation.y = 0f;
            root.transform.rotation = toStation.sqrMagnitude > 0.01f
                ? Quaternion.LookRotation(toStation.normalized, Vector3.up)
                : Quaternion.identity;

            AddCube(root.transform, "Pad", new Vector3(0f, 0.08f, 0f), new Vector3(width, 0.16f, 4.0f), concrete);
            AddCube(root.transform, "Canopy", new Vector3(0f, 3.0f, 0f), new Vector3(width + 0.4f, 0.16f, 3.2f), dark);
            AddCube(root.transform, "SignBand", new Vector3(0f, 2.58f, 1.62f), new Vector3(width * 0.55f, 0.42f, 0.08f), sign);

            for (int i = 0; i < spec.lockers; i++)
            {
                int row = i % 2;
                int col = i / 2;
                float x = -(perRow - 1) * 2.15f * 0.5f + col * 2.15f;
                float z = row == 0 ? -0.72f : 0.72f;

                if (lockerPrefab != null)
                {
                    GameObject lockerGo = (GameObject)PrefabUtility.InstantiatePrefab(lockerPrefab, root.transform);
                    lockerGo.name = "Locker_" + (i + 1);
                    lockerGo.transform.localPosition = new Vector3(x, 0.16f, z);
                    lockerGo.transform.localRotation = Quaternion.Euler(0f, row == 0 ? 180f : 0f, 0f);

                    CargoLocker cargoLocker = lockerGo.GetComponent<CargoLocker>();
                    if (cargoLocker != null)
                    {
                        cargoLocker.SetAccent(spec.accentColor);
                    }

                    continue;
                }

                AddCube(root.transform, "Locker", new Vector3(x, 1.12f, z), new Vector3(2.0f, 2.2f, 1.1f), shell);
                AddCube(root.transform, "LockerDoor", new Vector3(x, 1.12f, z + (row == 0 ? -0.6f : 0.6f)),
                    new Vector3(1.75f, 1.8f, 0.04f), dark);
                AddCube(root.transform, "LockerLed", new Vector3(x, 2.06f, z + (row == 0 ? -0.62f : 0.62f)),
                    new Vector3(1.55f, 0.05f, 0.03f), accent);
            }

            // 充电位：每个货柜群都配两根充电桩
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -1f : 1f) * (width * 0.5f + 1.1f);
                AddCube(root.transform, "ChargePost", new Vector3(x, 0.9f, 0.9f), new Vector3(0.3f, 1.8f, 0.3f), metal);
                AddCube(root.transform, "ChargeGlow", new Vector3(x, 1.86f, 0.9f), new Vector3(0.34f, 0.08f, 0.34f), accent);
            }

            GameObject drop = new GameObject("DropPoint");
            drop.transform.SetParent(root.transform, false);
            drop.transform.localPosition = new Vector3(0f, 0.3f, 2.2f);

            CargoHub hub = root.AddComponent<CargoHub>();
            hub.district = spec.district;
            hub.stationRoot = spec.stationRoot;
            hub.dropPoint = drop.transform;
            hub.lockerCount = spec.lockers;

            Debug.Log("[CargoHubs] " + spec.district + " 生成于 " + spot.ToString("F1") + "，距站点 " +
                      Vector3.Distance(new Vector3(spot.x, 0f, spot.z), new Vector3(origin.x, 0f, origin.z)).ToString("F0") + " m");
        }

        private static bool IsClear(Vector3 center, Vector3 size)
        {
            // 四周多留 0.5 m，避免柜体贴进建筑外墙或压在路缘上。
            Bounds box = new Bounds(center + Vector3.up * 1.2f, size + new Vector3(1.0f, 0f, 1.0f));

            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string name = renderer.name;
                Bounds bounds = renderer.bounds;
                bool asphalt = renderer.sharedMaterial != null && renderer.sharedMaterial.name.Contains("Asphalt");

                if (name.Contains("Water"))
                {
                    if (bounds.Intersects(box))
                    {
                        return false;
                    }

                    continue;
                }

                // 地面、人行道、广场可以铺在货柜群下面；道路和高于地面的物体都要让开。
                if (!asphalt && bounds.max.y < 0.45f)
                {
                    continue;
                }

                if (asphalt &&
                    center.x > bounds.min.x - size.x * 0.5f && center.x < bounds.max.x + size.x * 0.5f &&
                    center.z > bounds.min.z - size.z * 0.5f && center.z < bounds.max.z + size.z * 0.5f)
                {
                    return false;
                }

                if (bounds.Intersects(box))
                {
                    return false;
                }
            }

            return true;
        }

        private static Material Load(string path)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            Debug.LogWarning("[CargoHubs] 材质缺失：" + path);
            return new Material(Shader.Find("Universal Render Pipeline/Lit"));
        }

        private static GameObject AddCube(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = size;

            Renderer renderer = cube.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return cube;
        }
    }
}
