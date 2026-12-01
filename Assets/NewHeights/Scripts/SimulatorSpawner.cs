using UnityEngine;
using UnityEngine.XR.Management;

namespace NewHeights
{
    public class SimulatorSpawner : MonoBehaviour
    {
        public GameObject simulatorPrefab;

        void Awake()
        {
            if (!simulatorPrefab) return;
            var manager = XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null;
            if (manager && manager.activeLoader) return;
            Instantiate(simulatorPrefab);
        }
    }
}
