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
        private Text _listTitle;
        private RectTransform _listContent;
        private float _refreshTimer;

        private const float ListPadding = 4f;
        private const float RowGap = 4f;

        /// <summary>清单里的一行：名称 + 状态/电量/进度。</summary>
        private sealed class RobotRow
        {
            public Image Background;
            public Text Name;
            public Text Info;
        }

        private readonly System.Collections.Generic.List<RobotRow> _rows =
            new System.Collections.Generic.List<RobotRow>();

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

            _listTitle = Text("Title", panel, "机器人清单", 19, TextAnchor.MiddleLeft, Accent,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -40f), new Vector2(-16f, -6f));
            _listTitle.fontStyle = FontStyle.Bold;

            if (controller == null || controller.registry == null)
            {
                return;
            }

            // 可视区：行数超过可视高度时自动出现滚动，9 台以上也不会顶出面板。
            RectTransform viewport = Panel("ListViewport", panel, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(8f, 8f), new Vector2(-8f, -46f), new Color(0f, 0f, 0f, 0f));
            Image viewportImage = viewport.GetComponent<Image>();
            viewportImage.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            GameObject contentObject = new GameObject("Content", typeof(RectTransform));
            contentObject.transform.SetParent(viewport, false);
            _listContent = contentObject.GetComponent<RectTransform>();
            _listContent.anchorMin = new Vector2(0f, 1f);
            _listContent.anchorMax = new Vector2(1f, 1f);
            _listContent.pivot = new Vector2(0.5f, 1f);
            _listContent.anchoredPosition = Vector2.zero;

            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = _listContent;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            int count = controller.registry.Robots.Count;
            float rowHeight = RowHeightFor(count);
            _listContent.sizeDelta = new Vector2(0f, ListPadding * 2f + count * (rowHeight + RowGap));

            for (int i = 0; i < count; i++)
            {
                _rows.Add(CreateRobotRow(_listContent, i, rowHeight));
            }
        }

        /// <summary>机器人少的时候行高给足，多的时候压缩到 44 px，超过 8 台交给滚动。</summary>
        private static float RowHeightFor(int count)
        {
            if (count <= 5)
            {
                return 62f;
            }

            return count <= 8 ? 50f : 44f;
        }

        private RobotRow CreateRobotRow(RectTransform parent, int index, float height)
        {
            GameObject rowObject = new GameObject("Robot_" + index, typeof(Image), typeof(Button));
            rowObject.transform.SetParent(parent, false);

            Image image = rowObject.GetComponent<Image>();
            image.color = ButtonColor;

            Button button = rowObject.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.75f, 0.95f, 1f);
            colors.pressedColor = new Color(0.55f, 0.85f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(() => controller.SelectRobot(controller.registry.Robots[index]));

            RectTransform rt = rowObject.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(-10f, height);
            rt.anchoredPosition = new Vector2(0f, -(ListPadding + index * (height + RowGap)));

            Text name = Text("Name", rowObject.transform, "", 16, TextAnchor.MiddleLeft, TextColor,
                new Vector2(0f, 0f), new Vector2(0.62f, 1f), new Vector2(10f, 0f), Vector2.zero);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            Text info = Text("Info", rowObject.transform, "", 12, TextAnchor.MiddleRight, DimColor,
                new Vector2(0.62f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-8f, 0f));
            info.horizontalOverflow = HorizontalWrapMode.Overflow;

            return new RobotRow { Background = image, Name = name, Info = info };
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
                DeliveryPhase phase = controller.PhaseOf(selected);
                string delivery = phase == DeliveryPhase.Working
                    ? "     配送 " + Mathf.RoundToInt(controller.ProgressOf(selected) * 100f) + "%"
                    : (phase == DeliveryPhase.Completed ? "     配送 已完成" : string.Empty);

                _statusText.text = "状态 " + controller.StatusText(selected) +
                                   "     电量 " + Mathf.RoundToInt(battery) + "%" +
                                   "     货舱 " + cargo +
                                   "     无人机 " + drone + delivery;
            }

            if (_deliveryLabel != null)
            {
                _deliveryLabel.text = controller.PhaseOf(selected) == DeliveryPhase.Working ? "配送中…" : "开始配送";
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
                int active = controller.ActiveMissionCount();
                if (_listTitle != null)
                {
                    _listTitle.text = "机器人清单 · " + controller.registry.Robots.Count + " 台" +
                                      (active > 0 ? "（在途 " + active + "）" : string.Empty);
                }

                for (int i = 0; i < _rows.Count && i < controller.registry.Robots.Count; i++)
                {
                    DeliveryRobotController robot = controller.registry.Robots[i];
                    if (robot == null)
                    {
                        continue;
                    }

                    bool isSelected = robot == selected;
                    RobotRow row = _rows[i];
                    DeliveryPhase phase = controller.PhaseOf(robot);

                    string info = controller.StatusText(robot) + " · " +
                                  Mathf.RoundToInt(controller.BatteryOf(robot)) + "%";
                    if (phase == DeliveryPhase.Working)
                    {
                        info += " · " + Mathf.RoundToInt(controller.ProgressOf(robot) * 100f) + "%";
                    }
                    else if (phase == DeliveryPhase.Completed)
                    {
                        info += " · 已完成";
                    }

                    row.Name.text = RobotRegistry.PrettyName(robot);
                    row.Name.color = isSelected ? Accent : TextColor;
                    row.Info.text = info;
                    row.Info.color = phase == DeliveryPhase.Working ? Accent : DimColor;
                    row.Background.color = isSelected
                        ? new Color(0.10f, 0.34f, 0.42f, 0.95f)
                        : ButtonColor;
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
