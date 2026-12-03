using PingPong.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PingPong.Platform.Input
{
    /// <summary>
    /// Player commands from Unity Input System actions: grip = grab the paddle, left menu button = menu on
    /// Touch controllers; G (grab right) and Escape on the keyboard. Everything else (mode, difficulty,
    /// passthrough, restart) is in the menu. Bindings are editable in the inspector.
    /// </summary>
    public sealed class InputSystemPlayerCommands : MonoBehaviour, IPlayerCommands
    {
        [SerializeField] InputAction _grabLeft = Button("Grab Left", "<XRController>{LeftHand}/gripPressed");
        [SerializeField] InputAction _grabRight = Button("Grab Right", "<XRController>{RightHand}/gripPressed", "<Keyboard>/g");
        [SerializeField] InputAction _menu = Button("Menu", "<XRController>{LeftHand}/menuButton", "<Keyboard>/escape");

        [SerializeField] InputAction _confirmLeft = Button("Confirm Left", "<XRController>{LeftHand}/triggerPressed");
        [SerializeField] InputAction _confirmRight = Button("Confirm Right", "<XRController>{RightHand}/triggerPressed", "<Keyboard>/t");

        public event System.Action<Hand> GrabPerformed;
        public event System.Action<Hand> ConfirmPerformed;
        public event System.Action MenuPerformed;

        void OnEnable()
        {
            _grabLeft.performed += OnGrabLeft;
            _grabRight.performed += OnGrabRight;
            _menu.performed += OnMenu;
            _confirmLeft.performed += OnConfirmLeft;
            _confirmRight.performed += OnConfirmRight;
            _grabLeft.Enable(); _grabRight.Enable(); _menu.Enable();
            _confirmLeft.Enable(); _confirmRight.Enable();
        }

        void OnDisable()
        {
            _grabLeft.Disable(); _grabRight.Disable(); _menu.Disable();
            _confirmLeft.Disable(); _confirmRight.Disable();
            _confirmLeft.performed -= OnConfirmLeft;
            _confirmRight.performed -= OnConfirmRight;
            _grabLeft.performed -= OnGrabLeft;
            _grabRight.performed -= OnGrabRight;
            _menu.performed -= OnMenu;
        }

        void OnGrabLeft(InputAction.CallbackContext _) => GrabPerformed?.Invoke(Hand.Left);
        void OnGrabRight(InputAction.CallbackContext _) => GrabPerformed?.Invoke(Hand.Right);
        void OnMenu(InputAction.CallbackContext _) => MenuPerformed?.Invoke();
        void OnConfirmLeft(InputAction.CallbackContext _) => ConfirmPerformed?.Invoke(Hand.Left);
        void OnConfirmRight(InputAction.CallbackContext _) => ConfirmPerformed?.Invoke(Hand.Right);

        static InputAction Button(string name, params string[] bindings)
        {
            var action = new InputAction(name, InputActionType.Button);
            foreach (string b in bindings) action.AddBinding(b);
            return action;
        }
    }
}
