using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Management;

namespace NewHeights
{
    public class SimulatorSpawner : MonoBehaviour
    {
        public GameObject simulatorPrefab;
        public float walkSpeed = 1.4f;
        public Vector3 leftHandOffset = new Vector3(-0.07f, -0.15f, 0.12f);
        public Vector3 rightHandOffset = new Vector3(0.07f, -0.15f, 0.12f);

        static GameObject _simulator;

        public static bool Active => _simulator;

        void Awake()
        {
            if (!simulatorPrefab) return;
            var manager = XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null;
            if (manager && manager.activeLoader) return;

            if (!_simulator)
            {
                _simulator = Instantiate(simulatorPrefab);
                DontDestroyOnLoad(_simulator);
                var driver = _simulator.GetComponentInChildren<XRInteractionSimulator>();
                if (driver)
                {
                    driver.translateXSpeed = 0.5f;
                    driver.translateZSpeed = 0.5f;
                    driver.translateYSpeed = 0.4f;
                    driver.bodyTranslateMultiplier = walkSpeed / 0.5f;
                }
            }
            PlaceHands();
        }

        void PlaceHands()
        {
            var origin = FindAnyObjectByType<XROrigin>();
            if (!origin || !origin.CameraFloorOffsetObject) return;
            var offsetRoot = origin.CameraFloorOffsetObject.transform;
            Hold(offsetRoot, "Left Controller", leftHandOffset);
            Hold(offsetRoot, "Right Controller", rightHandOffset);
        }

        static void Hold(Transform offsetRoot, string name, Vector3 offset)
        {
            var controller = offsetRoot.Find(name);
            if (!controller) return;
            var holder = new GameObject(name + " Simulator Offset").transform;
            holder.SetParent(offsetRoot, false);
            holder.localPosition = offset;
            holder.gameObject.AddComponent<SimulatorHandFollow>().offset = offset;
            controller.SetParent(holder, false);
        }
    }
}
