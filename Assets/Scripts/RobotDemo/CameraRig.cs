using UnityEngine;
using UnityEngine.InputSystem;

namespace FutureCommunity.Demo
{
    /// <summary>镜头模式。</summary>
    public enum CameraMode
    {
        Global,
        Follow,
        Focus
    }

    /// <summary>
    /// 三模式镜头：全局俯视、跟随选中机器人、站点/机器人特写。
    /// 位置和朝向每帧向目标姿态阻尼插值，切换模式时自然过渡，不会瞬移。
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        [Header("相机")]
        public Camera targetCamera;

        [Header("全局模式")]
        public Vector3 globalPivot = new Vector3(60f, 0f, 80f);
        public float globalDistance = 620f;
        public float globalPitch = 58f;

        [Header("跟随模式")]
        public float followDistance = 14f;
        public float followPitch = 22f;

        [Header("特写模式")]
        public float focusDistance = 9f;
        public float focusPitch = 24f;

        [Header("过渡")]
        public float damping = 5f;

        public CameraMode Mode { get; private set; } = CameraMode.Global;
        public Transform FollowTarget { get; private set; }
        public Transform FocusTarget { get; private set; }

        private float _yaw = 40f;
        private float _pitch = 55f;
        private float _distance = 300f;
        private Vector3 _pivot;

        private Transform CameraTransform
        {
            get { return targetCamera != null ? targetCamera.transform : transform; }
        }

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            }

            _pivot = globalPivot;
            _distance = globalDistance;
            _pitch = globalPitch;
            ApplyImmediate();
        }

        private void LateUpdate()
        {
            ReadInput();

            Vector3 pivot = _pivot;
            float pitch = _pitch;

            if (Mode == CameraMode.Follow && FollowTarget != null)
            {
                pivot = FollowTarget.position + Vector3.up * 1.1f;
                pitch = Mathf.Clamp(_pitch, 5f, 70f);
            }
            else if (Mode == CameraMode.Focus && FocusTarget != null)
            {
                pivot = FocusTarget.position + Vector3.up * 0.9f;
                pitch = Mathf.Clamp(_pitch, 5f, 60f);
            }
            else if (Mode == CameraMode.Global)
            {
                pivot = _pivot;
                pitch = Mathf.Clamp(_pitch, 15f, 85f);
            }

            Quaternion rotation = Quaternion.Euler(pitch, _yaw, 0f);
            Vector3 position = pivot - rotation * Vector3.forward * _distance;

            float t = 1f - Mathf.Exp(-damping * Time.deltaTime);
            Transform cam = CameraTransform;
            cam.position = Vector3.Lerp(cam.position, position, t);
            cam.rotation = Quaternion.Slerp(cam.rotation, rotation, t);
        }

        private void ReadInput()
        {
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;

            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    _distance = Mathf.Clamp(_distance - scroll * 0.06f, 4f, 420f);
                }

                if (mouse.rightButton.isPressed)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    _yaw += delta.x * 0.18f;
                    _pitch -= delta.y * 0.12f;
                }

                if (mouse.middleButton.isPressed && Mode == CameraMode.Global)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    Quaternion yawOnly = Quaternion.Euler(0f, _yaw, 0f);
                    Vector3 right = yawOnly * Vector3.right;
                    Vector3 forward = yawOnly * Vector3.forward;
                    _pivot -= (right * delta.x + forward * delta.y) * _distance * 0.0016f;
                }
            }

            if (keyboard != null && Mode == CameraMode.Global)
            {
                Vector3 move = Vector3.zero;
                if (keyboard.wKey.isPressed) move += Vector3.forward;
                if (keyboard.sKey.isPressed) move += Vector3.back;
                if (keyboard.aKey.isPressed) move += Vector3.left;
                if (keyboard.dKey.isPressed) move += Vector3.right;

                if (move.sqrMagnitude > 0.01f)
                {
                    Quaternion yawOnly = Quaternion.Euler(0f, _yaw, 0f);
                    _pivot += yawOnly * move.normalized * (80f * Time.deltaTime);
                }
            }
        }

        public void SetMode(CameraMode mode)
        {
            Mode = mode;

            if (mode == CameraMode.Global)
            {
                _distance = globalDistance;
                _pitch = globalPitch;
                _pivot = globalPivot;
            }
            else if (mode == CameraMode.Follow)
            {
                _distance = followDistance;
                _pitch = followPitch;
            }
            else
            {
                _distance = focusDistance;
                _pitch = focusPitch;
            }
        }

        public void Follow(Transform target)
        {
            FollowTarget = target;

            // 从机器人正前方偏侧一点跟随，避免站台顶棚挡住视线。
            if (target != null)
            {
                _yaw = target.eulerAngles.y + 205f;
            }

            SetMode(CameraMode.Follow);
        }

        public void Focus(Transform target)
        {
            FocusTarget = target;

            // 特写从机器人正前方偏侧一点看，避开站台顶棚和背后的树。
            if (target != null)
            {
                _yaw = target.eulerAngles.y + 205f;
            }

            SetMode(CameraMode.Focus);
        }

        public void GoGlobal()
        {
            SetMode(CameraMode.Global);
        }

        /// <summary>把相机直接摆到当前目标姿态（初始化用）。</summary>
        private void ApplyImmediate()
        {
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Transform cam = CameraTransform;
            cam.position = _pivot - rotation * Vector3.forward * _distance;
            cam.rotation = rotation;
        }
    }
}
