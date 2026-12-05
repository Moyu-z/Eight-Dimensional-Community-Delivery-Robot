using FutureCommunity.Robots;
using UnityEngine;

namespace FutureCommunity.Demo
{
    /// <summary>
    /// 选中反馈：机器人脚下的青色光环。
    /// 头顶姓名牌由 HUD 用屏幕空间跟随标签绘制，避免被站台顶棚遮挡。
    /// </summary>
    public class RobotSelectionFeedback : MonoBehaviour
    {
        public RobotDemoController controller;

        private LineRenderer _ring;

        private void Start()
        {
            CreateRing();
            _ring.enabled = false;
        }

        private void LateUpdate()
        {
            if (controller == null || controller.Selected == null)
            {
                _ring.enabled = false;
                return;
            }

            DeliveryRobotController robot = controller.Selected;
            _ring.enabled = true;
            _ring.transform.position = robot.transform.position + Vector3.up * 0.03f;
            _ring.transform.rotation = Quaternion.identity;
        }

        private void CreateRing()
        {
            GameObject go = new GameObject("SelectionRing");
            go.transform.SetParent(transform, false);

            _ring = go.AddComponent<LineRenderer>();
            _ring.useWorldSpace = false;
            _ring.loop = true;
            _ring.positionCount = 48;
            _ring.startWidth = 0.08f;
            _ring.endWidth = 0.08f;
            _ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _ring.receiveShadows = false;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            Material material = new Material(shader) { name = "SelectionRing" };
            material.color = new Color(0.20f, 0.90f, 1f, 0.9f);
            _ring.material = material;
            _ring.startColor = new Color(0.20f, 0.90f, 1f, 0.9f);
            _ring.endColor = new Color(0.20f, 0.90f, 1f, 0.9f);

            Vector3[] points = new Vector3[48];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = i / (float)points.Length * Mathf.PI * 2f;
                points[i] = new Vector3(Mathf.Cos(angle) * 0.95f, 0f, Mathf.Sin(angle) * 0.95f);
            }

            _ring.SetPositions(points);
        }
    }
}
