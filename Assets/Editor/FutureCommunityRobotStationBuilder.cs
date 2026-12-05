using System.Collections.Generic;
using System.IO;
using FutureCommunity.Robots;
using FutureCommunity.Demo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 配送机器人功能站点：按车型配一个取件/换电小站，并把对应型号的机器人停在站台上。
    /// 站点由主场景生成器在最后调用，因此重新执行 Build Blockout Scene 不会丢失。
    /// </summary>
    public static class FutureCommunityRobotStationBuilder
    {
        private const string MaterialFolder = "Assets/Materials/RobotStations";
        private const string CaptureFolder = "Assets/Screenshots/Stations";
        private const string PrefabFolder = "Assets/Prefabs";

        /// <summary>站台宽度：一站多机，两个停机位 + 两侧通道。</summary>
        private const float StationWidth = 5.6f;
        private const float StationHalfWidth = StationWidth * 0.5f;

        private enum StationKind
        {
            Parcel,
            Cold,
            Meal,
            Medical,
            Heavy
        }

        private sealed class StationSpec
        {
            public StationKind Kind;
            public string Id;
            public string Label;
            public string PrefabName;
            public Vector3 Anchor;
            public float Yaw;
            public Color Accent;
            public float RobotLength;
        }

        private sealed class Mats
        {
            public Material Shell;
            public Material Dark;
            public Material Metal;
            public Material Deck;
            public Material Concrete;
            public Material Cyan;
            public Material Blue;
            public Material Orange;
            public Material Red;
            public Material Yellow;
            public Material RedSolid;
        }

        // 站点锚点：都选在既有功能建筑前的空地，朝向 +Z（本地空间），Y 由地面射线决定。
        private static readonly StationSpec[] Specs =
        {
            new StationSpec
            {
                Kind = StationKind.Parcel, Id = "Parcel", Label = "标准快递站",
                PrefabName = "DeliveryRobot.prefab", Anchor = new Vector3(10f, 0f, 85.2f), Yaw = 0f,
                Accent = new Color(0.05f, 0.80f, 1f), RobotLength = 1.44f
            },
            new StationSpec
            {
                Kind = StationKind.Cold, Id = "Cold", Label = "冷链生鲜站",
                PrefabName = "DeliveryRobot_ColdChain.prefab", Anchor = new Vector3(-37f, 0f, -50f), Yaw = 180f,
                Accent = new Color(0.10f, 0.45f, 1f), RobotLength = 1.58f
            },
            new StationSpec
            {
                Kind = StationKind.Meal, Id = "Meal", Label = "餐饮热食站",
                PrefabName = "DeliveryRobot_Meal.prefab", Anchor = new Vector3(-10f, 0f, 126f), Yaw = 270f,
                Accent = new Color(1f, 0.42f, 0.03f), RobotLength = 1.28f
            },
            new StationSpec
            {
                Kind = StationKind.Medical, Id = "Medical", Label = "医疗物资站",
                PrefabName = "DeliveryRobot_Medical.prefab", Anchor = new Vector3(81f, 0f, 124f), Yaw = 0f,
                Accent = new Color(0.90f, 0.05f, 0.04f), RobotLength = 1.38f
            },
            new StationSpec
            {
                Kind = StationKind.Heavy, Id = "Heavy", Label = "重载大件站",
                PrefabName = "DeliveryRobot_Heavy.prefab", Anchor = new Vector3(44f, 0f, -18f), Yaw = 180f,
                Accent = new Color(1f, 0.72f, 0.05f), RobotLength = 2.58f
            },
        };

        public static void Build(Transform parent)
        {
            Mats mats = CreateMaterials();
            CreateFolder(CaptureFolder);

            foreach (StationSpec spec in Specs)
            {
                BuildStation(parent, spec, mats);
            }
        }

        public static void CaptureAll()
        {
            Scene scene = SceneManager.GetActiveScene();
            foreach (StationSpec spec in Specs)
            {
                GameObject root = GameObject.Find("RobotStation_" + spec.Id);
                if (root == null)
                {
                    continue;
                }

                CaptureStation(scene, root, spec);
            }
        }

        private static void BuildStation(Transform parent, StationSpec spec, Mats mats)
        {
            float baseY = SampleGround(spec.Anchor);
            GameObject root = new GameObject("RobotStation_" + spec.Id);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(spec.Anchor.x, baseY, spec.Anchor.z);
            root.transform.rotation = Quaternion.Euler(0f, spec.Yaw, 0f);

            // 一站多机：站台加宽到 5.6 m、进深 +0.4 m，容纳两个停机位（Heavy 只放一台，单宽却仍需更大回旋）。
            float depth = Mathf.Max(2.6f, spec.RobotLength + 0.9f) + 0.4f;
            float width = StationWidth;
            float padHeight = 0.12f;
            Material accent = GetAccent(mats, spec.Accent);

            // 站台
            AddCube(root.transform, "Pad", new Vector3(0f, padHeight * 0.5f, 0f), new Vector3(width, padHeight, depth), mats.Concrete);
            AddCube(root.transform, "PadEdge_L", new Vector3(-width * 0.5f, padHeight * 0.5f, 0f), new Vector3(0.06f, padHeight + 0.02f, depth), accent);
            AddCube(root.transform, "PadEdge_R", new Vector3(width * 0.5f, padHeight * 0.5f, 0f), new Vector3(0.06f, padHeight + 0.02f, depth), accent);

            // 背板 + 顶棚
            float backZ = -depth * 0.5f + 0.06f;
            AddCube(root.transform, "BackPanel", new Vector3(0f, 1.0f, backZ), new Vector3(width - 0.2f, 1.75f, 0.1f), mats.Shell);
            AddCube(root.transform, "SignBand", new Vector3(0f, 2.05f, backZ + 0.02f), new Vector3(2.3f, 0.30f, 0.06f), accent);
            AddCube(root.transform, "Canopy", new Vector3(0f, 2.55f, 0f), new Vector3(width + 0.5f, 0.12f, depth + 0.4f), mats.Dark);
            AddCube(root.transform, "CanopyTrim", new Vector3(0f, 2.62f, 0f), new Vector3(width + 0.3f, 0.04f, depth + 0.2f), accent);

            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float sz in new[] { -1f, 1f })
                {
                    AddCube(root.transform, "Post", new Vector3(sx * (width * 0.5f - 0.08f), 1.3f, sz * (depth * 0.5f - 0.08f)), new Vector3(0.12f, 2.6f, 0.12f), mats.Metal);
                }
            }

            // 交互终端
            AddCube(root.transform, "Terminal", new Vector3(width * 0.5f - 0.30f, 0.75f, backZ + 0.35f), new Vector3(0.42f, 1.30f, 0.35f), mats.Dark);
            AddCube(root.transform, "TerminalScreen", new Vector3(width * 0.5f - 0.30f, 1.15f, backZ + 0.53f), new Vector3(0.28f, 0.36f, 0.02f), accent);

            BuildThemeProps(root.transform, spec, mats, accent, depth, width, backZ);

            // 充电桩
            AddCube(root.transform, "Charger", new Vector3(-width * 0.5f + 0.28f, 0.65f, 0.2f), new Vector3(0.22f, 1.30f, 0.22f), mats.Metal);
            AddCube(root.transform, "ChargerTip", new Vector3(-width * 0.5f + 0.28f, 1.34f, 0.2f), new Vector3(0.24f, 0.06f, 0.24f), accent);

            // 停机位：Parcel/Cold/Meal/Medical 双位，Heavy 单位（车长 1.92 m，双位会互相挡道）。
            bool dual = spec.Kind != StationKind.Heavy;
            float[] slotX = dual ? new[] { -1.15f, 1.15f } : new[] { 0f };
            float bayWidth = dual ? 1.55f : 1.95f;
            float bayDepth = Mathf.Min(spec.RobotLength + 0.55f, depth - 0.50f);

            var slots = new List<RobotParkingSlot>(slotX.Length);
            for (int i = 0; i < slotX.Length; i++)
            {
                slots.Add(BuildParkingSlot(root.transform, "ParkingSlot_" + (i + 1), i + 1,
                    slotX[i], padHeight, bayWidth, bayDepth, mats, accent, root.name));
            }

            // 停放机器人：每位一台
            string prefabPath = PrefabFolder + "/" + spec.PrefabName;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null)
            {
                var placed = new List<GameObject>(slotX.Length);
                for (int i = 0; i < slotX.Length; i++)
                {
                    GameObject robot = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                    robot.name = i == 0 ? "Robot_" + spec.Id + "_Station" : "Robot_" + spec.Id + "_Station_" + (i + 1);
                    robot.transform.localPosition = new Vector3(slots[i].transform.localPosition.x, padHeight, 0.12f);
                    robot.transform.localRotation = Quaternion.identity;
                    NudgeRobotClearOfProps(root.transform, robot);
                    placed.Add(robot);
                }

                // 各车避让结果可能差几厘米，统一到最靠前的位置，保证两车位对齐、包围盒一致。
                float alignedZ = 0.12f;
                foreach (GameObject robot in placed)
                {
                    alignedZ = Mathf.Max(alignedZ, robot.transform.localPosition.z);
                }

                foreach (GameObject robot in placed)
                {
                    Vector3 local = robot.transform.localPosition;
                    robot.transform.localPosition = new Vector3(local.x, local.y, alignedZ);
                }

                for (int i = 0; i < slots.Count && i < placed.Count; i++)
                {
                    slots[i].occupant = placed[i].GetComponent<DeliveryRobotController>();
                }
            }
            else
            {
                Debug.LogWarning("[RobotStations] 找不到 prefab：" + prefabPath);
            }

            BuildCargoBanks(root.transform, spec, mats, accent);

            // 简单避让检查：站台范围内是否压到其它物体
            Vector3 center = root.transform.position + Vector3.up * 1.0f;
            Collider[] hits = Physics.OverlapBox(center, new Vector3(width * 0.5f, 1.0f, depth * 0.5f), root.transform.rotation);
            int blockers = 0;
            foreach (Collider hit in hits)
            {
                if (hit.GetComponentInParent<FutureCommunity.Robots.DeliveryRobotController>() != null)
                {
                    continue;
                }

                if (hit.transform.IsChildOf(root.transform))
                {
                    continue;
                }

                blockers++;
            }

            if (blockers > 0)
            {
                Debug.LogWarning("[RobotStations] " + spec.Label + " 站台可能与 " + blockers + " 个既有物体相交，位置需复核。");
            }
        }

        /// <summary>
        /// 停机位：地面画线 + 深色底板 + 位号条，给出“这一格是几号位”的视觉标识，
        /// 机器人按位号停放，调度层也按位号错峰出车。
        /// </summary>
        private static RobotParkingSlot BuildParkingSlot(Transform station, string name, int index, float localX,
            float padHeight, float bayWidth, float bayDepth, Mats mats, Material accent, string stationRoot)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(station, false);
            go.transform.localPosition = new Vector3(localX, 0f, 0f);

            float lineY = padHeight;
            float halfW = bayWidth * 0.5f;
            float centerZ = 0.12f;
            float backZ = centerZ - bayDepth * 0.5f;

            AddDecal(go.transform, "FloorPlate", new Vector3(0f, lineY + 0.002f, centerZ),
                new Vector3(bayWidth - 0.14f, 0.006f, bayDepth - 0.12f), mats.Deck);
            AddDecal(go.transform, "Line_L", new Vector3(-halfW, lineY + 0.006f, centerZ),
                new Vector3(0.05f, 0.010f, bayDepth), accent);
            AddDecal(go.transform, "Line_R", new Vector3(halfW, lineY + 0.006f, centerZ),
                new Vector3(0.05f, 0.010f, bayDepth), accent);
            AddDecal(go.transform, "Line_Back", new Vector3(0f, lineY + 0.006f, backZ),
                new Vector3(bayWidth, 0.010f, 0.05f), accent);

            // 位号条：1 号一位一条，2 号两位两条，远看就能分清泊位。
            for (int i = 0; i < index; i++)
            {
                float offset = (i - (index - 1) * 0.5f) * 0.20f;
                AddDecal(go.transform, "Index_" + (i + 1), new Vector3(offset, lineY + 0.008f, backZ + 0.20f),
                    new Vector3(0.09f, 0.012f, 0.14f), accent);
            }

            RobotParkingSlot slot = go.AddComponent<RobotParkingSlot>();
            slot.index = index;
            slot.stationRoot = stationRoot;
            return slot;
        }

        /// <summary>机器人如果和站台构件（背板、冷柜、快递柜、终端）包围盒相交，就沿站台正前方微调让开。</summary>
        private static void NudgeRobotClearOfProps(Transform station, GameObject robot)
        {
            for (int iteration = 0; iteration < 14; iteration++)
            {
                Bounds robotBounds = BoundsOf(robot);
                bool overlapping = false;

                foreach (Renderer renderer in station.GetComponentsInChildren<Renderer>())
                {
                    // 机器人自身、同站其它机器人都不算“站台构件”。
                    if (renderer.GetComponentInParent<DeliveryRobotController>() != null)
                    {
                        continue;
                    }

                    // 站台板、地面标线这类贴地薄片与机器人底部接触是正常的，不算穿模。
                    if (renderer.bounds.size.y < 0.05f)
                    {
                        continue;
                    }

                    if (renderer.name.StartsWith("Pad") || renderer.name == "Approach")
                    {
                        continue;
                    }

                    if (renderer.bounds.Intersects(robotBounds))
                    {
                        overlapping = true;
                        break;
                    }
                }

                if (!overlapping)
                {
                    return;
                }

                robot.transform.position += station.forward * 0.06f;
            }
        }

        private static Bounds BoundsOf(GameObject target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }

        /// <summary>站点货柜：取件柜 / 送件柜，机器人只服务本站的这两个柜子。</summary>
        /// <summary>
        /// 每个站点两组货柜（取件 / 送件），每组两台，放在铺装上；
        /// 逐个候选位置检查是否压到道路、斑马线、建筑或围栏，找不到就跳过。
        /// </summary>
        private static void BuildCargoBanks(Transform station, StationSpec spec, Mats mats, Material accent)
        {
            BuildCargoBank(station, CargoDockKind.Pickup, -1f, mats, accent);
            BuildCargoBank(station, CargoDockKind.Delivery, 1f, mats, accent);
        }

        private static void BuildCargoBank(Transform station, CargoDockKind kind, float side, Mats mats, Material accent)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FutureCommunityLockerBuilder.PrefabPath);
            if (prefab == null)
            {
                return;
            }

            // 站台加宽后柜组依然放在站台前侧、避开两个停机位（柜子 z ≥ 2.1，站台前沿 z ≈ 1.5）。
            // 这些距离是从旧站台沿用下来的、验证过不压路不靠墙的落点；按半宽推算，站台再变宽也不用重排。
            const float half = StationHalfWidth;
            Vector3[] candidates =
            {
                new Vector3(side * (half + 1.10f), 0f, 2.1f),
                new Vector3(side * (half + 2.40f), 0f, 1.4f),
                new Vector3(side * (half + 0.00f), 0f, 3.2f),
                new Vector3(side * (half + 1.80f), 0f, -1.8f),
                new Vector3(side * (half - 0.30f), 0f, 2.7f),
                new Vector3(side * (half + 1.10f), 0f, 3.6f)
            };

            Vector3 chosen = Vector3.zero;
            bool found = false;
            bool single = false;

            for (int i = 0; i < candidates.Length && !found; i++)
            {
                if (PlacementClear(station, candidates[i], new Vector3(2.9f, 2.2f, 1.1f)))
                {
                    chosen = candidates[i];
                    found = true;
                }
            }

            // 站前铺装太窄时退回单柜，至少保证有取件/送件点。
            if (!found)
            {
                Vector3[] narrow =
                {
                    new Vector3(side * (half + 0.60f), 0f, 2.6f),
                    new Vector3(side * (half + 1.60f), 0f, 3.4f),
                    new Vector3(side * (half - 0.20f), 0f, 4.2f),
                    new Vector3(side * (half + 0.60f), 0f, 4.6f),
                    new Vector3(0f, 0f, 5.0f)
                };

                for (int i = 0; i < narrow.Length && !found; i++)
                {
                    if (PlacementClear(station, narrow[i], new Vector3(1.6f, 2.2f, 1.1f)))
                    {
                        chosen = narrow[i];
                        found = true;
                        single = true;
                    }
                }
            }

            if (!found)
            {
                Debug.LogWarning("[RobotStations] " + station.name + " 的 " + kind + " 货柜找不到不压路/不靠墙的位置，已跳过");
                return;
            }

            GameObject bank = new GameObject("CargoBank_" + kind);
            bank.transform.SetParent(station, false);
            bank.transform.localPosition = chosen;

            int count = single ? 1 : 2;
            for (int i = 0; i < count; i++)
            {
                GameObject lockerGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, bank.transform);
                lockerGo.name = "Locker_" + kind + "_" + (i + 1);
                lockerGo.transform.localPosition = new Vector3(count == 1 ? 0f : (i == 0 ? -0.62f : 0.62f), 0f, 0f);
                lockerGo.transform.localRotation = Quaternion.identity;

                CargoLocker locker = lockerGo.GetComponent<CargoLocker>();
                if (locker != null)
                {
                    locker.SetAccent(accent != null ? accent.GetColor("_BaseColor") : new Color(0.1f, 0.85f, 0.95f));
                }
            }

            GameObject approach = new GameObject("Approach");
            approach.transform.SetParent(station, false);
            approach.transform.localPosition = chosen + new Vector3(0f, 0.25f, 1.15f);

            RobotCargoDock component = bank.AddComponent<RobotCargoDock>();
            component.kind = kind;
            component.approach = approach.transform;
            component.stationRoot = station.name;
        }

        private static bool PlacementClear(Transform station, Vector3 localCenter, Vector3 size)
        {
            Vector3 center = station.TransformPoint(localCenter);
            if (!IsPavedPoint(center))
            {
                return false;
            }

            Bounds box = new Bounds(center + Vector3.up * 1.1f, size);

            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (renderer.transform.IsChildOf(station))
                {
                    continue;
                }

                string name = renderer.name;
                string material = renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "";
                Bounds bounds = renderer.bounds;

                if (name.Contains("Water"))
                {
                    if (bounds.Intersects(box))
                    {
                        return false;
                    }

                    continue;
                }

                bool road = material.Contains("Asphalt") || material.Contains("Marking") ||
                            name.Contains("Zebra") || name.Contains("Crosswalk") ||
                            name.Contains("LaneDash") || name.Contains("BikeLine");
                if (road && bounds.Intersects(box))
                {
                    return false;
                }

                if (bounds.max.y >= 0.45f && bounds.Intersects(box))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsPavedPoint(Vector3 point)
        {
            string best = "";
            float bestY = -1f;

            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                Bounds bounds = renderer.bounds;
                if (point.x < bounds.min.x || point.x > bounds.max.x ||
                    point.z < bounds.min.z || point.z > bounds.max.z)
                {
                    continue;
                }

                if (bounds.max.y > 0.6f || bounds.max.y <= bestY)
                {
                    continue;
                }

                bestY = bounds.max.y;
                best = renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "";
            }

            return best.Contains("Sidewalk") || best.Contains("Plaza") || best.Contains("Paving") ||
                   best.Contains("Concrete") || best.Contains("DeliveryLane");
        }

        private static void BuildThemeProps(Transform root, StationSpec spec, Mats mats, Material accent, float depth, float width, float backZ)
        {
            switch (spec.Kind)
            {
                case StationKind.Parcel:
                    AddCube(root, "LockerBank", new Vector3(-0.95f, 0.95f, backZ + 0.34f), new Vector3(1.30f, 1.70f, 0.45f), mats.Metal);
                    for (int row = 0; row < 4; row++)
                    {
                        for (int col = 0; col < 2; col++)
                        {
                            AddCube(root, "LockerDoor", new Vector3(-1.25f + col * 0.42f, 0.35f + row * 0.40f, backZ + 0.575f), new Vector3(0.38f, 0.34f, 0.02f), mats.Dark);
                            AddCube(root, "LockerLed", new Vector3(-1.25f + col * 0.42f, 0.30f + row * 0.40f, backZ + 0.59f), new Vector3(0.05f, 0.03f, 0.012f), accent);
                        }
                    }

                    break;

                case StationKind.Cold:
                    AddCube(root, "Freezer", new Vector3(-0.95f, 0.55f, backZ + 0.45f), new Vector3(1.25f, 0.90f, 0.85f), mats.Shell);
                    AddCube(root, "FreezerLid", new Vector3(-0.95f, 1.03f, backZ + 0.45f), new Vector3(1.20f, 0.06f, 0.80f), mats.Dark);
                    for (int i = 0; i < 3; i++)
                    {
                        AddCube(root, "FreezerVent", new Vector3(-0.95f, 0.30f + i * 0.16f, backZ + 0.89f), new Vector3(0.80f, 0.03f, 0.02f), mats.Metal);
                    }

                    AddCube(root, "ColdBin", new Vector3(-0.95f, 0.35f, backZ + 0.45f), new Vector3(1.10f, 0.10f, 0.70f), accent);
                    break;

                case StationKind.Meal:
                    AddCube(root, "HeatBin", new Vector3(-0.95f, 0.52f, backZ + 0.42f), new Vector3(1.20f, 0.85f, 0.60f), mats.Shell);
                    AddCube(root, "HeatBinLid", new Vector3(-0.95f, 0.97f, backZ + 0.42f), new Vector3(1.16f, 0.05f, 0.58f), mats.Dark);
                    AddCube(root, "MenuBoard", new Vector3(-0.95f, 1.60f, backZ + 0.06f), new Vector3(1.10f, 0.55f, 0.05f), mats.Dark);
                    AddCube(root, "MenuLine", new Vector3(-0.95f, 1.72f, backZ + 0.09f), new Vector3(0.80f, 0.04f, 0.01f), accent);
                    AddCube(root, "MenuLine2", new Vector3(-0.95f, 1.58f, backZ + 0.09f), new Vector3(0.60f, 0.03f, 0.01f), mats.Metal);
                    break;

                case StationKind.Medical:
                    AddCube(root, "SpecimenCabinet", new Vector3(-0.95f, 0.90f, backZ + 0.32f), new Vector3(1.15f, 1.60f, 0.40f), mats.Shell);
                    AddCube(root, "CabinetCrossV", new Vector3(-0.95f, 1.30f, backZ + 0.53f), new Vector3(0.10f, 0.42f, 0.015f), mats.RedSolid);
                    AddCube(root, "CabinetCrossH", new Vector3(-0.95f, 1.30f, backZ + 0.53f), new Vector3(0.42f, 0.10f, 0.015f), mats.RedSolid);
                    AddCube(root, "CabinetLabel", new Vector3(-0.95f, 0.95f, backZ + 0.53f), new Vector3(0.70f, 0.16f, 0.015f), mats.Dark);
                    break;

                case StationKind.Heavy:
                    // 重载站只停一台车，但车宽 1.24 m 且居中，地磅/托盘/货箱全部往左让出停机位，
                    // 立柱挪到站台两角，避免机器人被挤得往前挪出站台。
                    AddCube(root, "Scale", new Vector3(-1.85f, 0.16f, backZ + 0.75f), new Vector3(1.80f, 0.08f, 1.30f), mats.Deck);
                    AddCube(root, "ScaleEdge", new Vector3(-1.85f, 0.20f, backZ + 1.40f), new Vector3(1.80f, 0.04f, 0.05f), mats.Yellow);
                    AddCube(root, "Pallet", new Vector3(-1.85f, 0.30f, backZ + 0.75f), new Vector3(1.20f, 0.14f, 0.95f), mats.Dark);
                    AddCube(root, "CargoBox", new Vector3(-1.85f, 0.62f, backZ + 0.75f), new Vector3(0.95f, 0.55f, 0.80f), mats.Metal);
                    foreach (float bx in new[] { -2.42f, 2.42f })
                    {
                        AddCube(root, "Bollard", new Vector3(bx, 0.55f, 0.15f), new Vector3(0.12f, 0.90f, 0.12f), mats.Yellow);
                    }

                    break;
            }
        }

        private static void CaptureStation(Scene scene, GameObject root, StationSpec spec)
        {
            Camera camera = CreateCamera();
            if (camera == null)
            {
                return;
            }

            Vector3 position = root.transform.position;
            Vector3 target = position + new Vector3(0f, 0.9f, 0f);

            // 站台加宽到 5.6 m、两个停机位，机位退远一点，把两台车和两组柜子一起拍进来。
            Vector3 cameraPosition = position + root.transform.rotation * new Vector3(6.4f, 3.0f, 7.6f);
            camera.transform.position = cameraPosition;
            camera.transform.rotation = Quaternion.LookRotation(target - cameraPosition);
            camera.fieldOfView = 40f;

            RenderCamera(camera, Path.Combine(CaptureFolder, "S" + (System.Array.IndexOf(Specs, spec) + 1) + "_" + spec.Id + ".png"));
            Object.DestroyImmediate(camera.gameObject);
        }

        private static Camera CreateCamera()
        {
            GameObject cameraObject = new GameObject("StationCaptureCamera", typeof(Camera));
            return cameraObject.GetComponent<Camera>();
        }

        private static void RenderCamera(Camera camera, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? CaptureFolder);
            const int width = 1600;
            const int height = 1000;

            RenderTexture targetTexture = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = targetTexture;
            camera.aspect = width / (float)height;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.Render();

            RenderTexture.active = targetTexture;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());

            Object.DestroyImmediate(texture);
            camera.targetTexture = null;
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(targetTexture);
            AssetDatabase.ImportAsset(path);
        }

        private static float SampleGround(Vector3 anchor)
        {
            // 用渲染包围盒找锚点处最高的可行走表面（地面、铺装、抬升基座），
            // 场景里的体块大多已去掉碰撞体，射线检测不可靠。
            float best = 0f;
            Scene scene = SceneManager.GetActiveScene();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    Bounds bounds = renderer.bounds;
                    if (bounds.size.x > 300f || bounds.size.z > 300f)
                    {
                        continue;
                    }

                    if (anchor.x < bounds.min.x || anchor.x > bounds.max.x || anchor.z < bounds.min.z || anchor.z > bounds.max.z)
                    {
                        continue;
                    }

                    if (bounds.max.y > 6f || bounds.size.y > 3f)
                    {
                        continue;
                    }

                    if (bounds.max.y > best)
                    {
                        best = bounds.max.y;
                    }
                }
            }

            return best;
        }

        // ------------------------------------------------------------------ 材质与工具

        private static Mats CreateMaterials()
        {
            return new Mats
            {
                Shell = Load("M_Robot_Shell", new Color(0.88f, 0.89f, 0.90f), 0.05f, 0.55f),
                Dark = Load("M_Robot_Dark", new Color(0.09f, 0.10f, 0.12f), 0.25f, 0.35f),
                Metal = Load("M_Robot_Metal", new Color(0.66f, 0.69f, 0.74f), 0.45f, 0.55f),
                Deck = Load("M_Robot_Deck", new Color(0.46f, 0.48f, 0.51f), 0.20f, 0.30f),
                Concrete = Load("M_Station_Concrete", new Color(0.42f, 0.43f, 0.45f), 0f, 0.35f),
                Cyan = Load("M_Robot_Cyan", new Color(0.02f, 0.10f, 0.12f), 0f, 0.65f, new Color(0.05f, 0.80f, 1f), 3f),
                Blue = Load("M_Robot_Blue", new Color(0.02f, 0.05f, 0.12f), 0f, 0.65f, new Color(0.10f, 0.45f, 1f), 2.6f),
                Orange = Load("M_Robot_Orange", new Color(0.12f, 0.05f, 0.01f), 0f, 0.6f, new Color(1f, 0.42f, 0.03f), 2.5f),
                Red = Load("M_Robot_Red", new Color(0.12f, 0.02f, 0.02f), 0f, 0.6f, new Color(0.9f, 0.05f, 0.04f), 2f),
                Yellow = Load("M_Robot_Yellow", new Color(0.12f, 0.09f, 0.01f), 0f, 0.6f, new Color(1f, 0.72f, 0.05f), 2.2f),
                RedSolid = Load("M_Robot_RedSolid", new Color(0.62f, 0.06f, 0.06f), 0f, 0.4f),
            };
        }

        private static Material GetAccent(Mats mats, Color accent)
        {
            if (accent.r > 0.8f && accent.g < 0.2f) return mats.Red;
            if (accent.r > 0.8f && accent.g > 0.6f) return mats.Yellow;
            if (accent.r > 0.9f && accent.g < 0.6f) return mats.Orange;
            if (accent.b > 0.8f && accent.g > 0.3f && accent.g < 0.7f) return mats.Blue;
            return mats.Cyan;
        }

        private static Material Load(string name, Color color, float metallic, float smoothness, Color? emission = null, float intensity = 1f)
        {
            string path = Path.Combine("Assets/Materials/DeliveryRobot", name + ".mat");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            if (!AssetDatabase.IsValidFolder("Assets/Materials/DeliveryRobot"))
            {
                AssetDatabase.CreateFolder("Assets/Materials", "DeliveryRobot");
            }

            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value * intensity);
            }

            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static GameObject AddCube(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = size;
            MeshRenderer renderer = cube.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return cube;
        }

        /// <summary>地面标线/停机位底板：不参与碰撞，避免机器人 SphereCast 擦到贴地薄片误判。</summary>
        private static GameObject AddDecal(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject cube = AddCube(parent, name, position, size, material);
            Collider collider = cube.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            MeshRenderer renderer = cube.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            return cube;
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
