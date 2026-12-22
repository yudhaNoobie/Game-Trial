using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GameTrial.Core
{
    /// <summary>
    /// Dual-backend input: prefers the New Input System and falls back to the
    /// legacy Input Manager when both handlers are enabled, or when only the
    /// legacy backend is active.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class GameInput : MonoBehaviour
    {
        public static GameInput Instance { get; private set; }

        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool AdvancePressed { get; private set; }
        public bool CancelPressed { get; private set; }
        public bool TimeTogglePressed { get; private set; }
        public bool PhoneTogglePressed { get; private set; }
        public bool StatusTogglePressed { get; private set; }
        public int HotbarPressedIndex { get; private set; } = -1;
        public bool PointerClickPressed { get; private set; }
        public Vector2 PointerPosition { get; private set; }

#if ENABLE_INPUT_SYSTEM
        InputAction _move;
        InputAction _look;
        InputAction _sprint;
        InputAction _interact;
        InputAction _advance;
        InputAction _cancel;
        InputAction _timeToggle;
        InputAction _phoneToggle;
        InputAction _statusToggle;
        InputAction _pointerClick;
        InputAction _pointerPosition;
        InputAction[] _hotbar;
        bool _actionsReady;
#endif

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            BuildActions();
        }

        void OnEnable()
        {
            EnableActions();
        }

        void OnDisable()
        {
            DisableActions();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            DisposeActions();
        }

        void Update()
        {
            Poll();
        }

        public void ConsumeInteract()
        {
            InteractPressed = false;
        }

        public void ConsumeAdvance()
        {
            AdvancePressed = false;
        }

        public void ConsumeCancel()
        {
            CancelPressed = false;
        }

        void Poll()
        {
            InteractPressed = false;
            AdvancePressed = false;
            CancelPressed = false;
            TimeTogglePressed = false;
            PhoneTogglePressed = false;
            StatusTogglePressed = false;
            PointerClickPressed = false;
            HotbarPressedIndex = -1;
            Move = Vector2.zero;
            Look = Vector2.zero;
            SprintHeld = false;
            PointerPosition = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            if (_actionsReady && NewInputAvailable())
            {
                Move = Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
                Look = _look.ReadValue<Vector2>();
                SprintHeld = _sprint.IsPressed();
                InteractPressed = _interact.WasPressedThisFrame();
                AdvancePressed = _advance.WasPressedThisFrame();
                CancelPressed = _cancel.WasPressedThisFrame();
                TimeTogglePressed = _timeToggle.WasPressedThisFrame();
                PhoneTogglePressed = _phoneToggle.WasPressedThisFrame();
                StatusTogglePressed = _statusToggle.WasPressedThisFrame();
                PointerClickPressed = _pointerClick.WasPressedThisFrame();
                PointerPosition = _pointerPosition.ReadValue<Vector2>();

                for (int i = 0; i < _hotbar.Length; i++)
                {
                    if (_hotbar[i].WasPressedThisFrame())
                    {
                        HotbarPressedIndex = i;
                        break;
                    }
                }

                return;
            }
#endif

            PollLegacy();
        }

        void PollLegacy()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            Move = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
            Look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 12f;
            SprintHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            InteractPressed = Input.GetKeyDown(KeyCode.E);
            AdvancePressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
            CancelPressed = Input.GetKeyDown(KeyCode.Escape);
            TimeTogglePressed = Input.GetKeyDown(KeyCode.T);
            PhoneTogglePressed = Input.GetKeyDown(KeyCode.H);
            StatusTogglePressed = Input.GetKeyDown(KeyCode.Tab);
            PointerClickPressed = Input.GetMouseButtonDown(0);
            PointerPosition = Input.mousePosition;

            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) HotbarPressedIndex = 0;
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) HotbarPressedIndex = 1;
            else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) HotbarPressedIndex = 2;
            else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) HotbarPressedIndex = 3;
            else if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) HotbarPressedIndex = 4;
            else if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Keypad6)) HotbarPressedIndex = 5;
            else if (Input.GetKeyDown(KeyCode.Alpha7) || Input.GetKeyDown(KeyCode.Keypad7)) HotbarPressedIndex = 6;
            else if (Input.GetKeyDown(KeyCode.Alpha8) || Input.GetKeyDown(KeyCode.Keypad8)) HotbarPressedIndex = 7;
            else if (Input.GetKeyDown(KeyCode.Alpha9) || Input.GetKeyDown(KeyCode.Keypad9)) HotbarPressedIndex = 8;
            else if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0)) HotbarPressedIndex = 9;
#endif
        }

        void BuildActions()
        {
#if ENABLE_INPUT_SYSTEM
            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick");

            _look = new InputAction("Look", InputActionType.Value);
            _look.AddBinding("<Mouse>/delta");
            _look.AddBinding("<Gamepad>/rightStick").WithProcessor("scaleVector2(x=8,y=8)");

            _sprint = new InputAction("Sprint", InputActionType.Button);
            _sprint.AddBinding("<Keyboard>/leftShift");
            _sprint.AddBinding("<Keyboard>/rightShift");
            _sprint.AddBinding("<Gamepad>/leftStickPress");

            _interact = new InputAction("Interact", InputActionType.Button);
            _interact.AddBinding("<Keyboard>/e");
            _interact.AddBinding("<Gamepad>/buttonSouth");

            _advance = new InputAction("Advance", InputActionType.Button);
            _advance.AddBinding("<Keyboard>/space");
            _advance.AddBinding("<Keyboard>/enter");
            _advance.AddBinding("<Mouse>/leftButton");
            _advance.AddBinding("<Gamepad>/buttonSouth");

            _cancel = new InputAction("Cancel", InputActionType.Button);
            _cancel.AddBinding("<Keyboard>/escape");
            _cancel.AddBinding("<Gamepad>/buttonEast");

            _timeToggle = new InputAction("TimeToggle", InputActionType.Button);
            _timeToggle.AddBinding("<Keyboard>/t");
            _timeToggle.AddBinding("<Gamepad>/select");

            _phoneToggle = new InputAction("PhoneToggle", InputActionType.Button);
            _phoneToggle.AddBinding("<Keyboard>/h");
            _phoneToggle.AddBinding("<Gamepad>/buttonNorth");

            _statusToggle = new InputAction("StatusToggle", InputActionType.Button);
            _statusToggle.AddBinding("<Keyboard>/tab");
            _statusToggle.AddBinding("<Gamepad>/start");

            _pointerClick = new InputAction("PointerClick", InputActionType.Button);
            _pointerClick.AddBinding("<Mouse>/leftButton");

            _pointerPosition = new InputAction("PointerPosition", InputActionType.Value);
            _pointerPosition.AddBinding("<Mouse>/position");
            _pointerPosition.AddBinding("<Pointer>/position");

            _hotbar = new InputAction[10];
            string[] keys =
            {
                "1", "2", "3", "4", "5", "6", "7", "8", "9", "0"
            };
            for (int i = 0; i < 10; i++)
            {
                _hotbar[i] = new InputAction("Hotbar" + keys[i], InputActionType.Button);
                _hotbar[i].AddBinding("<Keyboard>/" + keys[i]);
                _hotbar[i].AddBinding("<Keyboard>/numpad" + keys[i]);
            }

            _actionsReady = true;
#endif
        }

        void EnableActions()
        {
#if ENABLE_INPUT_SYSTEM
            if (!_actionsReady)
            {
                return;
            }

            _move.Enable();
            _look.Enable();
            _sprint.Enable();
            _interact.Enable();
            _advance.Enable();
            _cancel.Enable();
            _timeToggle.Enable();
            _phoneToggle.Enable();
            _statusToggle.Enable();
            _pointerClick.Enable();
            _pointerPosition.Enable();
            for (int i = 0; i < _hotbar.Length; i++)
            {
                _hotbar[i].Enable();
            }
#endif
        }

        void DisableActions()
        {
#if ENABLE_INPUT_SYSTEM
            if (!_actionsReady)
            {
                return;
            }

            _move.Disable();
            _look.Disable();
            _sprint.Disable();
            _interact.Disable();
            _advance.Disable();
            _cancel.Disable();
            _timeToggle.Disable();
            _phoneToggle.Disable();
            _statusToggle.Disable();
            _pointerClick.Disable();
            _pointerPosition.Disable();
            for (int i = 0; i < _hotbar.Length; i++)
            {
                _hotbar[i].Disable();
            }
#endif
        }

        void DisposeActions()
        {
#if ENABLE_INPUT_SYSTEM
            if (!_actionsReady)
            {
                return;
            }

            _move.Dispose();
            _look.Dispose();
            _sprint.Dispose();
            _interact.Dispose();
            _advance.Dispose();
            _cancel.Dispose();
            _timeToggle.Dispose();
            _phoneToggle.Dispose();
            _statusToggle.Dispose();
            _pointerClick.Dispose();
            _pointerPosition.Dispose();
            for (int i = 0; i < _hotbar.Length; i++)
            {
                _hotbar[i].Dispose();
            }

            _actionsReady = false;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        static bool NewInputAvailable()
        {
            return Keyboard.current != null || Gamepad.current != null || Mouse.current != null;
        }
#endif
    }
}
