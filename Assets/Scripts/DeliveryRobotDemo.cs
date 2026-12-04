using System.Collections;
using UnityEngine;

namespace FutureCommunity.Robots
{
    /// <summary>
    /// 演示用的自动流程：待命 → 打开货柜 → 行车 → 派出无人机 → 召回 → 倒车回位。
    /// 只挂在 Workbench 场景的实例上，不写进 prefab，避免投放主场景后自动乱跑。
    /// 行车时直接平移根节点，等 NavMesh 烘焙完成后再改由 NavMeshAgent 接管。
    /// </summary>
    [DisallowMultipleComponent]
    public class DeliveryRobotDemo : MonoBehaviour
    {
        public DeliveryRobotController robot;
        public bool playOnStart = true;
        public float driveSpeed = 1.6f;
        public float turnRate = 0.6f;

        private void Start()
        {
            if (playOnStart && robot != null)
            {
                StartCoroutine(RunLoop());
            }
        }

        private void Update()
        {
            if (robot == null)
            {
                return;
            }

            transform.position += transform.forward * robot.Speed * Time.deltaTime;
            transform.Rotate(0f, robot.Steer * turnRate * Time.deltaTime, 0f, Space.World);
        }

        private IEnumerator RunLoop()
        {
            while (true)
            {
                robot.SetDrive(0f, 0f);
                yield return new WaitForSeconds(1.2f);

                robot.OpenCargo();
                yield return new WaitForSeconds(2.2f);

                robot.CloseCargo();
                yield return new WaitForSeconds(0.6f);

                robot.SetDrive(driveSpeed, 10f);
                yield return new WaitForSeconds(2.2f);

                robot.SetDrive(0f, 0f);
                yield return new WaitForSeconds(1.0f);

                robot.DispatchDrone();
                yield return new WaitForSeconds(6.5f);

                robot.RecallDrone();
                yield return new WaitForSeconds(4.5f);

                robot.SetDrive(-driveSpeed * 0.7f, -8f);
                yield return new WaitForSeconds(2.0f);

                robot.SetDrive(0f, 0f);
                yield return new WaitForSeconds(1.0f);
            }
        }
    }
}
