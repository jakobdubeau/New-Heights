using UnityEngine;
using UnityEngine.XR.Management;

namespace NewHeights
{
    public class SimulatorSpawner : MonoBehaviour
    {
        public GameObject simulatorPrefab;
        public float walkSpeed = 1.4f;

        void Awake()
        {
            if (!simulatorPrefab) return;
            var manager = XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null;
            if (manager && manager.activeLoader) return;
            var sim = Instantiate(simulatorPrefab);
            var driver = sim.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator>();
            if (driver)
            {
                driver.translateXSpeed = 0.5f;
                driver.translateZSpeed = 0.5f;
                driver.translateYSpeed = 0.4f;
                driver.bodyTranslateMultiplier = walkSpeed / 0.5f;
            }
        }
    }
}
