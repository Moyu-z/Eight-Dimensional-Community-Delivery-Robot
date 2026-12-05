using System.Collections.Generic;
using UnityEngine;

namespace FutureCommunity.Demo
{
    /// <summary>按站点所属片区查找共享货柜群。</summary>
    public class CargoHubRegistry : MonoBehaviour
    {
        public readonly List<CargoHub> Hubs = new List<CargoHub>();

        private void Awake()
        {
            Hubs.Clear();
            Hubs.AddRange(Object.FindObjectsByType<CargoHub>(FindObjectsSortMode.None));
        }

        public CargoHub GetFor(string stationRoot)
        {
            for (int i = 0; i < Hubs.Count; i++)
            {
                if (Hubs[i] != null && Hubs[i].stationRoot == stationRoot)
                {
                    return Hubs[i];
                }
            }

            return null;
        }
    }
}
