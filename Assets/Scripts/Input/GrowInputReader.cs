using UnityEngine;
using UnityEngine.InputSystem;

namespace Grow.Input
{
    public class GrowInputReader : MonoBehaviour
    {
        public static GrowInputReader Instance { get; private set; }

        [SerializeField] InputActionAsset inputActions;

        InputAction pointAction;
        InputAction clickAction;
        InputAction orbitAction;
        InputAction lookAction;
        InputAction zoomAction;
        InputAction toggleUndergroundAction;
        InputAction moveAction;

        public Vector2 PointerPosition => pointAction != null ? pointAction.ReadValue<Vector2>() : ReadMousePosition();
        public Vector2 Move => moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 LookDelta => lookAction != null ? lookAction.ReadValue<Vector2>() : Vector2.zero;
        public float ScrollDelta => zoomAction != null ? zoomAction.ReadValue<Vector2>().y : 0f;
        public bool OrbitHeld => orbitAction != null && orbitAction.IsPressed();
        public bool ClickPressedThisFrame => clickAction != null && clickAction.WasPressedThisFrame();
        public bool ClickReleasedThisFrame => clickAction != null && clickAction.WasReleasedThisFrame();
        public bool ClickHeld => clickAction != null && clickAction.IsPressed();
        public bool ToggleUndergroundPressed => toggleUndergroundAction != null && toggleUndergroundAction.WasPressedThisFrame();
        public bool ShiftHeld => Keyboard.current != null
            && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        /// <summary>Hold Caps Lock to flower a stem (click tip). Shift is for splits.</summary>
        public bool CapsHeld => Keyboard.current != null && Keyboard.current.capsLockKey.isPressed;
        /// <summary>Hold Z to aim / redirect a lateral stem (1 GP).</summary>
        public bool RedirectHeld => Keyboard.current != null && Keyboard.current.zKey.isPressed;
        /// <summary>F releases seeds once a bloom is ready.</summary>
        public bool FlowerPressedThisFrame => Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        public bool CancelPressedThisFrame => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            BindActions();
        }

        void OnEnable()
        {
            inputActions?.Enable();
        }

        void Update()
        {
            inputActions?.Enable();
        }

        static Vector2 ReadMousePosition()
        {
            Mouse mouse = Mouse.current;
            return mouse != null ? mouse.position.ReadValue() : Vector2.zero;
        }

        void OnDisable()
        {
            inputActions?.Disable();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetInputActions(InputActionAsset actions)
        {
            inputActions?.Disable();
            inputActions = actions;
            BindActions();
            inputActions?.Enable();
        }

        void BindActions()
        {
            if (inputActions == null)
            {
                Debug.LogError("GrowInputReader: Assign GrowInputActions in the inspector.");
                return;
            }

            InputActionMap map = inputActions.FindActionMap("Gameplay", true);
            pointAction = map.FindAction("Point", true);
            clickAction = map.FindAction("Click", true);
            orbitAction = map.FindAction("Orbit", true);
            lookAction = map.FindAction("Look", true);
            zoomAction = map.FindAction("Zoom", true);
            toggleUndergroundAction = map.FindAction("ToggleUnderground", true);
            moveAction = map.FindAction("Move", true);
        }
    }
}