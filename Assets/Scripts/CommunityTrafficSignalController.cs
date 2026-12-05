using System.Collections.Generic;
using FutureCommunity.Traffic;
using UnityEngine;

namespace FutureCommunity
{
    /// <summary>
    /// 路口方向信号灯控制器：按国标"直行 → 左转"分相位放行，
    /// 每个进口道有左转 / 直行 / 右转三枚箭头灯，颜色随相位变化：
    ///   1) 直行 + 右转绿  2) 直行 + 右转黄  3) 左转绿  4) 左转黄  5) 全红
    /// 东西向放行结束后整体全红，再切换到南北向，两个方向不会同时放行。
    /// </summary>
    public class CommunityTrafficSignalController : MonoBehaviour, ITrafficSignalSource
    {
        [Header("相位时长（秒）")]
        public float straightGreen = 16f;
        public float straightYellow = 3f;
        public float leftGreen = 8f;
        public float leftYellow = 3f;
        public float allRed = 2f;

        private sealed class LensSet
        {
            public readonly List<Renderer> Left = new List<Renderer>();
            public readonly List<Renderer> Straight = new List<Renderer>();
            public readonly List<Renderer> Right = new List<Renderer>();
        }

        private readonly Dictionary<string, LensSet> _axes = new Dictionary<string, LensSet>();

        private Material _green;
        private Material _yellow;
        private Material _red;

        private int _step;
        private float _timer;
        private bool _eastWestPhase = true;

        private void Awake()
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                const string prefix = "SignalLens_";
                if (!r.gameObject.name.StartsWith(prefix))
                    continue;

                // 名称格式：SignalLens_{NS|EW}_{Left|Straight|Right}
                string rest = r.gameObject.name.Substring(prefix.Length);
                int split = rest.LastIndexOf('_');
                if (split <= 0)
                    continue;

                string axis = rest.Substring(0, split);
                string move = rest.Substring(split + 1);

                if (!_axes.TryGetValue(axis, out LensSet set))
                {
                    set = new LensSet();
                    _axes[axis] = set;
                }

                set.Left.AddRange(move == "Left" ? new[] { r } : new Renderer[0]);
                set.Straight.AddRange(move == "Straight" ? new[] { r } : new Renderer[0]);
                set.Right.AddRange(move == "Right" ? new[] { r } : new Renderer[0]);
            }

            _green = MakeLensMaterial("SignalLens_Green", new Color(0.05f, 0.80f, 0.28f));
            _yellow = MakeLensMaterial("SignalLens_Yellow", new Color(1f, 0.70f, 0.05f));
            _red = MakeLensMaterial("SignalLens_Red", new Color(0.95f, 0.10f, 0.06f));

            ApplyStep();
        }

        /// <summary>
        /// 查询某个轴向当前的直行灯色，供车辆驾驶系统使用。
        /// 左转相位与全红相位下，直行都视为红灯。
        /// </summary>
        public TrafficLightState GetState(TrafficAxis axis, TrafficMovement movement = TrafficMovement.Straight)
        {
            bool active = _eastWestPhase ? axis == TrafficAxis.EastWest : axis == TrafficAxis.NorthSouth;
            if (!active)
            {
                return TrafficLightState.Red;
            }

            switch (_step)
            {
                case 0: // 直行 + 右转绿
                    return movement == TrafficMovement.Left ? TrafficLightState.Red : TrafficLightState.Green;
                case 1: // 直行 + 右转黄
                    return movement == TrafficMovement.Left ? TrafficLightState.Red : TrafficLightState.Yellow;
                case 2: // 左转绿
                    return movement == TrafficMovement.Left ? TrafficLightState.Green : TrafficLightState.Red;
                case 3: // 左转黄
                    return movement == TrafficMovement.Left ? TrafficLightState.Yellow : TrafficLightState.Red;
                default:
                    return TrafficLightState.Red;
            }
        }

        private static Material MakeLensMaterial(string name, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Material material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", color * 0.45f);
            material.SetFloat("_Metallic", 0.1f);
            material.SetFloat("_Smoothness", 0.75f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.9f);
            return material;
        }

        private float StepDuration(int step)
        {
            switch (step)
            {
                case 0: return straightGreen;
                case 1: return straightYellow;
                case 2: return leftGreen;
                case 3: return leftYellow;
                default: return allRed;
            }
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            float duration = StepDuration(_step);
            if (_timer < duration)
                return;

            _timer -= duration;
            _step++;
            if (_step > 4)
            {
                _step = 0;
                _eastWestPhase = !_eastWestPhase;
            }

            ApplyStep();
        }

        private void ApplyStep()
        {
            // 当前放行的轴向执行 step，另一个轴向保持全红。
            string active = _eastWestPhase ? "EW" : "NS";
            string waiting = _eastWestPhase ? "NS" : "EW";

            Paint(active, _step);
            PaintAllRed(waiting);
        }

        private void Paint(string axis, int step)
        {
            if (!_axes.TryGetValue(axis, out LensSet set))
                return;

            switch (step)
            {
                case 0: // 直行 + 右转放行
                    Fill(set.Straight, _green);
                    Fill(set.Right, _green);
                    Fill(set.Left, _red);
                    break;
                case 1: // 直行 + 右转黄灯
                    Fill(set.Straight, _yellow);
                    Fill(set.Right, _yellow);
                    Fill(set.Left, _red);
                    break;
                case 2: // 左转放行
                    Fill(set.Left, _green);
                    Fill(set.Straight, _red);
                    Fill(set.Right, _red);
                    break;
                case 3: // 左转黄灯
                    Fill(set.Left, _yellow);
                    Fill(set.Straight, _red);
                    Fill(set.Right, _red);
                    break;
                default: // 全红
                    Fill(set.Left, _red);
                    Fill(set.Straight, _red);
                    Fill(set.Right, _red);
                    break;
            }
        }

        private void PaintAllRed(string axis)
        {
            if (!_axes.TryGetValue(axis, out LensSet set))
                return;

            Fill(set.Left, _red);
            Fill(set.Straight, _red);
            Fill(set.Right, _red);
        }

        private static void Fill(List<Renderer> lenses, Material material)
        {
            for (int i = 0; i < lenses.Count; i++)
            {
                if (lenses[i] != null)
                    lenses[i].sharedMaterial = material;
            }
        }
    }
}
