using FutureCommunity.Robots;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FutureCommunity.Demo
{
    /// <summary>
    /// 深色科技风 HUD：左侧机器人清单、底部指令面板、右侧事件日志、顶部状态栏。
    /// 运行时用 uGUI 搭建，不依赖预制体；所有交互都走 RobotDemoController。
    /// </summary>
    public class RobotHud : MonoBehaviour
    {
        public RobotDemoController controller;

        private static readonly Color PanelColor = new Color(0.035f, 0.065f, 0.09f, 0.92f);
        private static readonly Color PanelAlt = new Color(0.06f, 0.11f, 0.15f, 0.92f);
        private static readonly Color Accent = new Color(0.20f, 0.88f, 1f, 1f);
        private static readonly Color TextColor = new Color(0.83f, 0.93f, 1f, 1f);
        private static readonly Color DimColor = new Color(0.52f, 0.66f, 0.76f, 1f);
        private static readonly Color ButtonColor = new Color(0.07f, 0.15f, 0.21f, 0.95f);

        private Font _font;
        private Transform _uiRoot;
        private RectTransform _canvasRect;
        private RectTransform _nameplate;
        private Text _nameplateText;
        private Text _modeText;
        private Text _selectedText;
        private Text _statusText;
        private Text _logText;
        private Text _cargoLabel;
        private Text _droneLabel;
        private Text _deliveryLabel;
        private readonly System.Collections.Generic.List<Image> _robotButtonImages =
            new System.Collections.Generic.List<Image>();
        private readonly System.Collections.Generic.List<Text> _robotButtonTexts =
            new System.Collections.Generic.List<Text>();
        private float _refreshTimer;

        private void Start()
        {
            if (controller == null)
            {
                controller = GetComponent<RobotDemoController>();
            }

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
            BuildTopBar();
            BuildRobotPanel();
            BuildCommandPanel();
            BuildLogPanel();
            BuildNameplate();

            controller.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (controller != null)
            {
                controller.Changed -= Refresh;
            }
        }

        private void Update()
        {
            HandleHotkeys();

            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.25f;
                Refresh();
            }

            UpdateNameplate();
        }

        private void HandleHotkeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || controller == null)
            {
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame) controller.ShowGlobal();
            if (keyboard.digit2Key.wasPressedThisFrame) controller.FollowSelected();
            if (keyboard.digit3Key.wasPressedThisFrame) controller.FocusSelected();
            if (keyboard.fKey.wasPressedThisFrame) controller.ToggleCargo();
            if (keyboard.gKey.wasPressedThisFrame) controller.ToggleDrone();
        }

        // ------------------------------------------------------------------
        // 构建
        // ------------------------------------------------------------------

        private void BuildCanvas()
        {
            GameObject canvasObject = new GameObject("HUD_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            _uiRoot = canvasObject.transform;
            _canvasRect = canvasObject.GetComponent<RectTransform>();

            if (EventSystem.current == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            }
        }

        private void BuildTopBar()
        {
            RectTransform bar = Panel("TopBar", _uiRoot, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -66f), Vector2.zero, PanelColor);

            Text title = Text("Title", bar, "未来社区 · 配送机器人调度中心", 24, TextAnchor.MiddleLeft, TextColor,
                new Vector2(0f, 0f), new Vector2(0.55f, 1f), new Vector2(24f, 0f), Vector2.zero);
            title.fontStyle = FontStyle.Bold;

            _modeText = Text("Mode", bar, "镜头 · 全局", 18, TextAnchor.MiddleRight, Accent,
                new Vector2(0.55f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-24f, 0f));

            Panel("AccentLine", bar, new Vector2(0f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(0f, 2f), Accent);
        }

        private void BuildRobotPanel()
        {
            RectTransform panel = Panel("RobotPanel", _uiRoot, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(16f, 250f), new Vector2(376f, -82f), PanelColor);

            Text title = Text("Title", panel, "机器人清单", 19, TextAnchor.MiddleLeft, Accent,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -40f), new Vector2(-16f, -6f));
            title.fontStyle = FontStyle.Bold;

            if (controller == null || controller.registry == null)
            {
                return;
            }

            for (int i = 0; i < controller.registry.Robots.Count; i++)
            {
                int index = i;
                DeliveryRobotController robot = controller.registry.Robots[i];

                Button button = CreateButton(panel, "Robot_" + i, "", Vector2.zero, Vector2.zero, () =>
                {
                    controller.SelectRobot(controller.registry.Robots[index]);
                }, out Text label);

                RectTransform rt = button.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.offsetMin = new Vector2(12f, -52f - i * 66f - 62f);
                rt.offsetMax = new Vector2(-12f, -52f - i * 66f);

                label.alignment = TextAnchor.MiddleLeft;
                label.fontSize = 17;
                label.lineSpacing = 1.05f;

                _robotButtonImages.Add(button.GetComponent<Image>());
                _robotButtonTexts.Add(label);
            }
        }

        private void BuildCommandPanel()
        {
            RectTransform panel = Panel("CommandPanel", _uiRoot, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(16f, 16f), new Vector2(-16f, 226f), PanelColor);

            _selectedText = Text("Selected", panel, "当前机器人：-", 22, TextAnchor.MiddleLeft, TextColor,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -46f), new Vector2(-24f, -8f));
            _selectedText.fontStyle = FontStyle.Bold;

            _statusText = Text("Status", panel, "", 17, TextAnchor.MiddleLeft, DimColor,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -82f), new Vector2(-24f, -46f));

            float x = 24f;
            CreateButton(panel, "Cargo", "打开货舱", new Vector2(x, 18f), new Vector2(168f, 46f),
                () => controller.ToggleCargo(), out _cargoLabel);
            x += 180f;
            CreateButton(panel, "Drone", "派出无人机", new Vector2(x, 18f), new Vector2(168f, 46f),
                () => controller.ToggleDrone(), out _droneLabel);
            x += 180f;
            CreateButton(panel, "Delivery", "开始配送", new Vector2(x, 18f), new Vector2(168f, 46f),
                () => controller.StartDelivery(), out _deliveryLabel);
            x += 180f;
            CreateButton(panel, "Follow", "跟随镜头  2", new Vector2(x, 18f), new Vector2(160f, 46f),
                () => controller.FollowSelected(), out _);
            x += 172f;
            CreateButton(panel, "Focus", "特写镜头  3", new Vector2(x, 18f), new Vector2(160f, 46f),
                () => controller.FocusSelected(), out _);
            x += 172f;
            CreateButton(panel, "Global", "全局镜头  1", new Vector2(x, 18f), new Vector2(160f, 46f),
                () => controller.ShowGlobal(), out _);
        }

        private void BuildLogPanel()
        {
            RectTransform panel = Panel("LogPanel", _uiRoot, new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-396f, 250f), new Vector2(-16f, -82f), PanelColor);

            Text title = Text("Title", panel, "事件日志", 19, TextAnchor.MiddleLeft, Accent,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -40f), new Vector2(-16f, -6f));
            title.fontStyle = FontStyle.Bold;

            _logText = Text("Log", panel, "", 16, TextAnchor.UpperLeft, DimColor,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(16f, 12f), new Vector2(-16f, -48f));
            _logText.lineSpacing = 1.25f;
        }

        /// <summary>屏幕空间姓名牌：跟随选中机器人的世界坐标，始终可读、不被建筑遮挡。</summary>
        private void BuildNameplate()
        {
            _nameplate = Panel("Nameplate", _uiRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.03f, 0.08f, 0.12f, 0.92f));
            _nameplate.pivot = new Vector2(0.5f, 0.5f);
            _nameplate.sizeDelta = new Vector2(340f, 46f);
            _nameplate.anchoredPosition = new Vector2(-2000f, 0f);

            _nameplateText = Text("Label", _nameplate, "", 20, TextAnchor.MiddleCenter,
                new Color(0.72f, 0.95f, 1f), Vector2.zero, Vector2.one,
                new Vector2(8f, 2f), new Vector2(-8f, -2f));

            _nameplate.gameObject.SetActive(false);
        }

        private void UpdateNameplate()
        {
            if (_nameplate == null || controller == null)
            {
                return;
            }

            DeliveryRobotController robot = controller.Selected;
            Camera camera = controller.rig != null && controller.rig.targetCamera != null
                ? controller.rig.targetCamera
                : Camera.main;

            if (robot == null || camera == null)
            {
                _nameplate.gameObject.SetActive(false);
                return;
            }

            Vector3 screen = camera.WorldToScreenPoint(robot.transform.position + Vector3.up * 2.0f);
            if (screen.z <= 0f)
            {
                _nameplate.gameObject.SetActive(false);
                return;
            }

            _nameplate.gameObject.SetActive(true);

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out Vector2 local))
            {
                _nameplate.anchoredPosition = local + new Vector2(0f, 20f);
            }

            _nameplateText.text = RobotRegistry.PrettyName(robot) + "   ·   " + controller.StatusText(robot);
        }

        // ------------------------------------------------------------------
        // 刷新
        // ------------------------------------------------------------------

        private void Refresh()
        {
            if (controller == null)
            {
                return;
            }

            DeliveryRobotController selected = controller.Selected;

            if (_modeText != null)
            {
                string mode = controller.rig != null ? ModeName(controller.rig.Mode) : "-";
                _modeText.text = "镜头 · " + mode + "    选中 · " + (selected != null ? RobotRegistry.PrettyName(selected) : "无");
            }

            if (_selectedText != null)
            {
                _selectedText.text = "当前机器人：" + (selected != null ? RobotRegistry.PrettyName(selected) : "未选择");
            }

            if (_statusText != null && selected != null)
            {
                float battery = controller.BatteryOf(selected);
                string cargo = selected.CargoOpenAmount > 0.5f ? "打开" : "关闭";
                string drone = selected.drone == null ? "无平台" : (selected.drone.IsAirborne ? "已起飞" : "待命");
                string delivery = controller.Phase == DeliveryPhase.Working
                    ? "     配送 " + Mathf.RoundToInt(controller.DeliveryProgress * 100f) + "%"
                    : (controller.Phase == DeliveryPhase.Completed ? "     配送 已完成" : string.Empty);

                _statusText.text = "状态 " + controller.StatusText(selected) +
                                   "     电量 " + Mathf.RoundToInt(battery) + "%" +
                                   "     货舱 " + cargo +
                                   "     无人机 " + drone + delivery;
            }

            if (_deliveryLabel != null)
            {
                _deliveryLabel.text = controller.Phase == DeliveryPhase.Working ? "配送中…" : "开始配送";
            }

            if (_cargoLabel != null && selected != null)
            {
                _cargoLabel.text = selected.CargoOpenAmount > 0.5f ? "关闭货舱  F" : "打开货舱  F";
            }

            if (_droneLabel != null && selected != null)
            {
                _droneLabel.text = selected.drone != null && selected.drone.IsAirborne ? "召回无人机  G" : "派出无人机  G";
            }

            if (controller.registry != null)
            {
                for (int i = 0; i < _robotButtonTexts.Count && i < controller.registry.Robots.Count; i++)
                {
                    DeliveryRobotController robot = controller.registry.Robots[i];
                    bool isSelected = robot == selected;

                    _robotButtonTexts[i].text = RobotRegistry.PrettyName(robot) + "\n" +
                                                controller.StatusText(robot) + " · " +
                                                Mathf.RoundToInt(controller.BatteryOf(robot)) + "% · " +
                                                (robot.CargoOpenAmount > 0.5f ? "已开舱" : "货舱关闭");
                    _robotButtonTexts[i].color = isSelected ? Accent : TextColor;

                    if (_robotButtonImages.Count > i)
                    {
                        _robotButtonImages[i].color = isSelected
                            ? new Color(0.10f, 0.34f, 0.42f, 0.95f)
                            : ButtonColor;
                    }
                }
            }

            if (_logText != null)
            {
                _logText.text = string.Join("\n", controller.Logs);
            }
        }

        private static string ModeName(CameraMode mode)
        {
            switch (mode)
            {
                case CameraMode.Global: return "全局";
                case CameraMode.Follow: return "跟随";
                case CameraMode.Focus: return "特写";
                default: return mode.ToString();
            }
        }

        // ------------------------------------------------------------------
        // uGUI 工具
        // ------------------------------------------------------------------

        private RectTransform Panel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            GameObject go = new GameObject(name, typeof(Image));
            go.transform.SetParent(parent, false);

            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        private Text Text(string name, Transform parent, string content, int size, TextAnchor anchor,
            Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name, typeof(Text));
            go.transform.SetParent(parent, false);

            Text text = go.GetComponent<Text>();
            text.font = _font;
            text.text = content;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return text;
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size,
            UnityAction onClick, out Text labelText)
        {
            GameObject go = new GameObject(name, typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            Image image = go.GetComponent<Image>();
            image.color = ButtonColor;

            Button button = go.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.75f, 0.95f, 1f);
            colors.pressedColor = new Color(0.55f, 0.85f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(onClick);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;

            labelText = Text("Label", go.transform, label, 17, TextAnchor.MiddleCenter, TextColor,
                Vector2.zero, Vector2.one, new Vector2(6f, 0f), new Vector2(-6f, 0f));

            return button;
        }
    }
}
