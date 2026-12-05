using UnityEngine;

namespace FutureCommunity.Traffic
{
    /// <summary>
    /// 车队生成器：在若干条车道上按间距生成车辆，并接好
    /// RouteFollower / VehicleMotor / VehicleDriver / SignalBridge 的引用。
    /// </summary>
    [DisallowMultipleComponent]
    public class TrafficFleetSpawner : MonoBehaviour
    {
        [Header("生成配置")]
        public GameObject vehiclePrefab;
        public GameObject[] vehiclePrefabs;
        public LaneRoute[] routes;
        public TrafficSignalBridge signals;

        [Tooltip("每条车道生成的车辆数")]
        public int vehiclesPerRoute = 2;

        [Tooltip("同车道相邻车辆沿路线的间距（米）")]
        public float spacing = 30f;

        [Tooltip("生成后随机错开的距离，避免完全同步")]
        public float jitter = 6f;

        private void Start()
        {
            if (vehiclePrefab == null || routes == null || routes.Length == 0)
            {
                return;
            }

            for (int r = 0; r < routes.Length; r++)
            {
                LaneRoute route = routes[r];
                if (route == null)
                {
                    continue;
                }

                route.Rebuild();

                for (int i = 0; i < vehiclesPerRoute; i++)
                {
                    // 每条路线错开出生位置，避免多条路线在同一车道口叠在一起。
                    float distance = (i * spacing + r * 17f + Random.Range(0f, jitter))
                                     % Mathf.Max(1f, route.Length - 10f);
                    Spawn(route, distance);
                }
            }
        }

        private void Spawn(LaneRoute route, float distance)
        {
            GameObject prefab = PickPrefab();
            if (prefab == null)
            {
                return;
            }

            GameObject vehicle = Instantiate(prefab, transform);
            vehicle.name = "Vehicle_" + route.name + "_" + Mathf.RoundToInt(distance);

            RouteFollower follower = vehicle.GetComponent<RouteFollower>();
            if (follower == null)
            {
                follower = vehicle.AddComponent<RouteFollower>();
            }

            follower.route = route;
            follower.startDistance = distance;

            VehicleMotor motor = vehicle.GetComponent<VehicleMotor>();
            if (motor == null)
            {
                motor = vehicle.AddComponent<VehicleMotor>();
            }

            motor.maxSpeed = route.speedLimit;

            VehicleDriver driver = vehicle.GetComponent<VehicleDriver>();
            if (driver == null)
            {
                driver = vehicle.AddComponent<VehicleDriver>();
            }

            driver.follower = follower;
            driver.motor = motor;
            driver.signals = signals;
        }

        /// <summary>从车型列表里随机取一辆；没有列表时退回单车型。</summary>
        private GameObject PickPrefab()
        {
            if (vehiclePrefabs != null && vehiclePrefabs.Length > 0)
            {
                return vehiclePrefabs[Random.Range(0, vehiclePrefabs.Length)];
            }

            return vehiclePrefab;
        }
    }
}
