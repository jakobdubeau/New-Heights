using UnityEngine;
using UnityEngine.InputSystem;

namespace NewHeights
{
    public class SafeExit : MonoBehaviour
    {
        InputAction _exit;

        void OnEnable()
        {
            _exit = new InputAction("Safe Exit", InputActionType.Button);
            _exit.AddBinding("<XRController>{LeftHand}/menuButton");
            _exit.AddBinding("<XRController>{LeftHand}/{MenuButton}");
            _exit.AddBinding("<Keyboard>/escape");
            _exit.performed += _ => Exit();
            _exit.Enable();
        }

        void OnDisable()
        {
            _exit?.Disable();
            _exit?.Dispose();
        }

        void Exit()
        {
            if (LevelTask.Current != null) LevelTask.Current.ReturnToHub();
            else SceneFlow.Load(GameSession.HubScene);
        }
    }
}
