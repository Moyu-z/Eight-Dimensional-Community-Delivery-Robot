using FutureCommunity.Robots;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace FutureCommunity.Demo
{
    /// <summary>鼠标左键拾取机器人；点在 UI 上时不触发。</summary>
    public class RobotPicker : MonoBehaviour
    {
        public RobotDemoController controller;
        public CameraRig rig;

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Camera camera = rig != null && rig.targetCamera != null ? rig.targetCamera : Camera.main;
            if (camera == null)
            {
                return;
            }

            Ray ray = camera.ScreenPointToRay(mouse.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 2000f))
            {
                return;
            }

            DeliveryRobotController robot = hit.collider.GetComponentInParent<DeliveryRobotController>();
            if (robot != null && controller != null)
            {
                controller.SelectRobot(robot);
            }
        }
    }
}
