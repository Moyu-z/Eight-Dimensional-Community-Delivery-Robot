using UnityEditor;
using UnityEngine;

namespace FutureCommunity.EditorTools
{
    /// <summary>
    /// 车辆设计器：从 kenney_car-kit 里挑选车型，实时预览、调整比例，
    /// 一键生成项目内可用的车辆 prefab。只使用车辆模型，不引入 Kenney 的建筑/道路资源。
    /// </summary>
    public class VehicleDesignerWindow : EditorWindow
    {
        private int _selected;
        private float _scale = 1.6f;
        private string _customName = string.Empty;
        private string _status = string.Empty;
        private Vector2 _listScroll;
        private float _yaw = 160f;

        private PreviewRenderUtility _preview;
        private GameObject _previewGo;
        private Bounds _bounds;
        private bool _dirty = true;

        [MenuItem("Tools/Future Community/Vehicle Designer 车辆设计器")]
        public static void Open()
        {
            VehicleDesignerWindow window = GetWindow<VehicleDesignerWindow>("车辆设计器");
            window.minSize = new Vector2(680f, 460f);
            window.Show();
        }

        private void OnEnable()
        {
            _selected = Mathf.Clamp(_selected, 0, KenneyVehicleLibrary.Catalog.Length - 1);
            _scale = KenneyVehicleLibrary.Catalog[_selected].Scale;
            _dirty = true;
        }

        private void OnDisable()
        {
            if (_preview != null)
            {
                _preview.Cleanup();
                _preview = null;
            }
        }

        private void OnGUI()
        {
            if (_preview == null)
            {
                CreatePreview();
            }

            if (_dirty)
            {
                RebuildPreview();
                _dirty = false;
            }

            DrawToolbar();

            EditorGUILayout.BeginHorizontal();
            DrawCatalog();
            DrawPreviewPanel();
            EditorGUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_status))
            {
                EditorGUILayout.Space(4f);
                EditorGUILayout.HelpBox(_status, MessageType.Info);
            }
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("Kenney 车辆模型（仅车辆，不含建筑与道路）", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("生成默认车队", EditorStyles.toolbarButton, GUILayout.Width(110f)))
            {
                GameObject[] fleet = KenneyVehicleLibrary.EnsureDefaultFleet();
                _status = "默认车队已生成：" + fleet.Length + " 种车型，位于 " + KenneyVehicleLibrary.PrefabFolder;
            }

            if (GUILayout.Button("刷新", EditorStyles.toolbarButton, GUILayout.Width(50f)))
            {
                AssetDatabase.Refresh();
                _dirty = true;
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawCatalog()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(230f));
            GUILayout.Label("车型目录", EditorStyles.boldLabel);
            _listScroll = EditorGUILayout.BeginScrollView(_listScroll, GUILayout.ExpandHeight(true));

            for (int i = 0; i < KenneyVehicleLibrary.Catalog.Length; i++)
            {
                KenneyVehicleLibrary.Entry entry = KenneyVehicleLibrary.Catalog[i];
                bool selected = i == _selected;
                if (GUILayout.Toggle(selected, entry.Display, "Button", GUILayout.Height(28f)) && !selected)
                {
                    _selected = i;
                    _scale = entry.Scale;
                    _customName = string.Empty;
                    _status = string.Empty;
                    _dirty = true;
                }
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawPreviewPanel()
        {
            EditorGUILayout.BeginVertical();
            Rect rect = GUILayoutUtility.GetRect(10f, 280f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            HandlePreviewInput(rect);

            if (Event.current.type == EventType.Repaint && _previewGo != null)
            {
                _preview.BeginPreview(rect, GUIStyle.none);

                float radius = Mathf.Max(1f, _bounds.extents.magnitude * 2.1f);
                _preview.camera.transform.position = _bounds.center + Quaternion.Euler(18f, _yaw, 0f) * new Vector3(0f, 0f, -radius);
                _preview.camera.transform.LookAt(_bounds.center);
                _preview.camera.Render();

                Texture texture = _preview.EndPreview();
                GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, false);
            }

            KenneyVehicleLibrary.Entry current = KenneyVehicleLibrary.Catalog[_selected];
            EditorGUILayout.LabelField("模型", current.File + ".fbx（拖拽预览可旋转）");
            EditorGUILayout.LabelField("生成尺寸", _bounds.size.ToString("F2") + " m");
            _scale = EditorGUILayout.Slider("缩放", _scale, 0.8f, 2.5f);
            _customName = EditorGUILayout.TextField("Prefab 名称", _customName);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("生成 / 更新 Prefab", GUILayout.Height(30f)))
            {
                GameObject prefab = KenneyVehicleLibrary.CreatePrefab(current, _customName, _scale);
                Selection.activeObject = prefab;
                _status = "已生成：" + AssetDatabase.GetAssetPath(prefab);
            }

            if (GUILayout.Button("选中 prefab", GUILayout.Height(30f), GUILayout.Width(110f)))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyVehicleLibrary.PrefabPath(current));
                if (prefab != null)
                {
                    Selection.activeObject = prefab;
                }
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void HandlePreviewInput(Rect rect)
        {
            if (rect.Contains(Event.current.mousePosition) && Event.current.type == EventType.MouseDrag)
            {
                _yaw += Event.current.delta.x;
                _yaw = Mathf.Repeat(_yaw, 360f);
                if (_previewGo != null)
                {
                    _previewGo.transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                }

                Repaint();
            }
        }

        private void CreatePreview()
        {
            _preview = new PreviewRenderUtility();
            _preview.camera.fieldOfView = 30f;
            _preview.camera.clearFlags = CameraClearFlags.SolidColor;
            _preview.camera.backgroundColor = new Color(0.16f, 0.18f, 0.22f);

            if (_preview.lights != null && _preview.lights.Length > 0)
            {
                _preview.lights[0].intensity = 1.35f;
                _preview.lights[0].transform.rotation = Quaternion.Euler(45f, 25f, 0f);
            }

            if (_preview.lights != null && _preview.lights.Length > 1)
            {
                _preview.lights[1].intensity = 0.55f;
                _preview.lights[1].transform.rotation = Quaternion.Euler(30f, -120f, 0f);
            }
        }

        private void RebuildPreview()
        {
            if (_preview != null)
            {
                _preview.Cleanup();
            }

            CreatePreview();
            _previewGo = null;

            KenneyVehicleLibrary.Entry entry = KenneyVehicleLibrary.Catalog[_selected];
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyVehicleLibrary.ModelPath(entry));
            if (model == null)
            {
                _status = "找不到模型：" + KenneyVehicleLibrary.ModelPath(entry);
                return;
            }

            _previewGo = Object.Instantiate(model);
            _previewGo.name = model.name;
            _preview.AddSingleGO(_previewGo);
            _previewGo.transform.localScale = Vector3.one * _scale;
            _previewGo.transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

            Renderer[] renderers = _previewGo.GetComponentsInChildren<Renderer>();
            _bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                _bounds.Encapsulate(renderers[i].bounds);
            }
        }
    }
}
