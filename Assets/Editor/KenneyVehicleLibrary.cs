using System.Collections.Generic;
using FutureCommunity.Traffic;
using UnityEditor;
using UnityEngine;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// Kenney 车辆模型库：只使用 kenney_car-kit 里的车辆模型（建筑、道路资源不使用）。
    /// 负责把 FBX 模型包成项目里的车辆 prefab：统一缩放、加碰撞体、挂 VehicleMotor。
    /// </summary>
    public static class KenneyVehicleLibrary
    {
        public const string ModelFolder = "Assets/Resources/kenney_car-kit/Models/FBX format/";
        public const string PrefabFolder = "Assets/Prefabs/Traffic/Vehicles";

        public class Entry
        {
            public string Display;
            public string File;
            public float Scale;
            public bool Fleet;
        }

        public static readonly Entry[] Catalog =
        {
            new Entry { Display = "轿车 Sedan", File = "sedan", Scale = 1.60f, Fleet = true },
            new Entry { Display = "运动轿车 Sports Sedan", File = "sedan-sports", Scale = 1.60f, Fleet = true },
            new Entry { Display = "两厢车 Hatchback", File = "hatchback-sports", Scale = 1.60f, Fleet = true },
            new Entry { Display = "SUV", File = "suv", Scale = 1.60f, Fleet = true },
            new Entry { Display = "豪华 SUV Luxury", File = "suv-luxury", Scale = 1.60f, Fleet = true },
            new Entry { Display = "厢式车 Van", File = "van", Scale = 1.60f, Fleet = true },
            new Entry { Display = "配送车 Delivery", File = "delivery", Scale = 1.55f, Fleet = true },
            new Entry { Display = "出租车 Taxi", File = "taxi", Scale = 1.60f, Fleet = true },
            new Entry { Display = "卡车 Truck", File = "truck", Scale = 1.60f, Fleet = false },
            new Entry { Display = "平板卡车 Flatbed", File = "truck-flat", Scale = 1.60f, Fleet = false },
        };

        public static string ModelPath(Entry entry)
        {
            return ModelFolder + entry.File + ".fbx";
        }

        public static string PrefabPath(Entry entry)
        {
            return PrefabFolder + "/Vehicle_" + entry.File + ".prefab";
        }

        /// <summary>把一辆 Kenney 车辆生成为项目 prefab，返回 prefab 资产。</summary>
        public static GameObject CreatePrefab(Entry entry, string customName = null, float? scaleOverride = null)
        {
            EnsureFolder(PrefabFolder);

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(entry));
            if (model == null)
            {
                throw new System.InvalidOperationException("缺少车辆模型：" + ModelPath(entry));
            }

            string name = string.IsNullOrEmpty(customName) ? "Vehicle_" + entry.File : customName;
            GameObject root = new GameObject(name);

            GameObject instance = Object.Instantiate(model);
            instance.name = "Model";
            instance.transform.SetParent(root.transform, false);
            float scale = scaleOverride ?? entry.Scale;
            instance.transform.localScale = Vector3.one * scale;

            // 按模型包围盒生成碰撞体，保证跟车探测、红绿灯停车都按真实车长计算。
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, bounds.size.y * 0.5f, 0f);
            box.size = new Vector3(bounds.size.x * 0.92f, bounds.size.y, bounds.size.z * 0.95f);

            VehicleMotor motor = root.AddComponent<VehicleMotor>();
            motor.maxSpeed = 11f;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(entry));
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return saved;
        }

        /// <summary>生成默认车队（8 种常见车辆），返回 prefab 列表。</summary>
        public static GameObject[] EnsureDefaultFleet()
        {
            var fleet = new List<GameObject>();
            foreach (Entry entry in Catalog)
            {
                if (!entry.Fleet)
                {
                    continue;
                }

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(entry));
                if (prefab == null)
                {
                    prefab = CreatePrefab(entry);
                }

                fleet.Add(prefab);
            }

            return fleet.ToArray();
        }

        public static List<GameObject> LoadExistingPrefabs()
        {
            var list = new List<GameObject>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab != null)
                {
                    list.Add(prefab);
                }
            }

            return list;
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
