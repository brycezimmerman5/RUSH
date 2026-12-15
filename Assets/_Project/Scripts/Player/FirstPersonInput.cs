using UnityEngine;
#if RUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Rush.Player
{
    /// <summary>
    /// Reads player input once per frame and exposes it as plain values, so movement and camera code
    /// never touch an input backend directly. Uses the Input System package when it is installed and
    /// enabled, and falls back to the legacy Input Manager otherwise.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public class FirstPersonInput : MonoBehaviour
    {
#if RUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        [Tooltip("Optional. Actions are looked up by name (Move, Look, Jump, Sprint, Crouch, Interact) in the map below, " +
                 "which matches the InputSystem_Actions asset from Unity 6 templates. Missing actions fall back to built-in bindings.")]
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private string actionMapName = "Player";
#endif

        [Tooltip("Lock and hide the cursor when play starts. Escape releases it; clicking the game view captures it again.")]
        [SerializeField] private bool lockCursorOnStart = true;

        public Vector2 Move { get; private set; }

        /// <summary>Raw look input. A per-frame pointer delta in pixels when <see cref="LookIsPointerDelta"/> is true, otherwise a stick value in [-1, 1].</summary>
        public Vector2 Look { get; private set; }
        public bool LookIsPointerDelta { get; private set; } = true;

        public bool JumpPressed { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool CrouchPressed { get; private set; }
        public bool CrouchHeld { get; private set; }
        public bool InteractPressed { get; private set; }

        public bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;

        /// <summary>
        /// While true, movement, look, jump, sprint and crouch read as idle and the cursor stays free for UI.
        /// Interact still works so the player can back out.
        /// </summary>
        public bool GameplayInputBlocked { get; private set; }

#if RUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction jumpAction;
        private InputAction sprintAction;
        private InputAction crouchAction;
        private InputAction interactAction;
        private InputActionMap defaultMap;

        private void Awake()
        {
            if (actions != null)
            {
                InputActionMap map = actions.FindActionMap(actionMapName, false);
                if (map != null)
                {
                    moveAction = map.FindAction("Move");
                    lookAction = map.FindAction("Look");
                    jumpAction = map.FindAction("Jump");
                    sprintAction = map.FindAction("Sprint");
                    crouchAction = map.FindAction("Crouch");
                    interactAction = map.FindAction("Interact");
                }
                else
                {
                    Debug.LogWarning($"{nameof(FirstPersonInput)}: action map '{actionMapName}' not found in '{actions.name}'. Using built-in bindings.", this);
                }
            }

            if (moveAction == null || lookAction == null || jumpAction == null || sprintAction == null || crouchAction == null ||
                interactAction == null)
            {
                defaultMap = CreateDefaultMap();
                moveAction ??= defaultMap.FindAction("Move");
                lookAction ??= defaultMap.FindAction("Look");
                jumpAction ??= defaultMap.FindAction("Jump");
                sprintAction ??= defaultMap.FindAction("Sprint");
                crouchAction ??= defaultMap.FindAction("Crouch");
                interactAction ??= defaultMap.FindAction("Interact");
            }
        }

        private void OnEnable()
        {
            moveAction?.Enable();
            lookAction?.Enable();
            jumpAction?.Enable();
            sprintAction?.Enable();
            crouchAction?.Enable();
            interactAction?.Enable();
        }

        private void OnDisable()
        {
            moveAction?.Disable();
            lookAction?.Disable();
            jumpAction?.Disable();
            sprintAction?.Disable();
            crouchAction?.Disable();
            interactAction?.Disable();
            ClearState();
        }

        private void OnDestroy()
        {
            defaultMap?.Dispose();
        }

        private static InputActionMap CreateDefaultMap()
        {
            var map = new InputActionMap("Player");

            InputAction move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            InputAction look = map.AddAction("Look", InputActionType.Value, expectedControlLayout: "Vector2");
            look.AddBinding("<Pointer>/delta");
            look.AddBinding("<Gamepad>/rightStick");

            InputAction jump = map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth");

            InputAction sprint = map.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            sprint.AddBinding("<Gamepad>/leftStickPress");

            InputAction crouch = map.AddAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");
            crouch.AddBinding("<Keyboard>/c");
            crouch.AddBinding("<Gamepad>/buttonEast");

            InputAction interact = map.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            interact.AddBinding("<Gamepad>/buttonNorth");

            return map;
        }

        private void ReadInput()
        {
            Move = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);

            InputControl lookControl = lookAction.activeControl;
            LookIsPointerDelta = lookControl == null || lookControl.device is Pointer;
            Look = CursorLocked ? lookAction.ReadValue<Vector2>() : Vector2.zero;

            JumpPressed = jumpAction.WasPressedThisFrame();
            JumpHeld = jumpAction.IsPressed();
            SprintHeld = sprintAction.IsPressed();
            CrouchPressed = crouchAction.WasPressedThisFrame();
            CrouchHeld = crouchAction.IsPressed();
            InteractPressed = interactAction.WasPressedThisFrame();
        }

        private static bool ReleaseCursorPressed() =>
            Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        private static bool CaptureCursorPressed() =>
            Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER
        // The default Input Manager "Mouse X/Y" axes scale raw pixel deltas by 0.1.
        private const float LegacyMouseAxisToPixels = 10f;

        private void OnDisable() => ClearState();

        private void ReadInput()
        {
            Move = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);

            LookIsPointerDelta = true;
            Look = CursorLocked
                ? new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * LegacyMouseAxisToPixels
                : Vector2.zero;

            JumpPressed = Input.GetKeyDown(KeyCode.Space);
            JumpHeld = Input.GetKey(KeyCode.Space);
            SprintHeld = Input.GetKey(KeyCode.LeftShift);
            CrouchPressed = Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.C);
            CrouchHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
            InteractPressed = Input.GetKeyDown(KeyCode.E);
        }

        private static bool ReleaseCursorPressed() => Input.GetKeyDown(KeyCode.Escape);
        private static bool CaptureCursorPressed() => Input.GetMouseButtonDown(0);

#else
        private void Awake() =>
            Debug.LogError($"{nameof(FirstPersonInput)}: no input backend is enabled. Set Player Settings > Active Input Handling.", this);

        private void OnDisable() => ClearState();

        private void ReadInput() { }
        private static bool ReleaseCursorPressed() => false;
        private static bool CaptureCursorPressed() => false;
#endif

        private void Start()
        {
            if (lockCursorOnStart)
                SetCursorLocked(true);
        }

        private void Update()
        {
            if (!GameplayInputBlocked)
            {
                if (CursorLocked && ReleaseCursorPressed())
                    SetCursorLocked(false);
                else if (!CursorLocked && lockCursorOnStart && CaptureCursorPressed())
                    SetCursorLocked(true);
            }

            ReadInput();

            if (GameplayInputBlocked)
                ClearGameplayState();
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>Blocks gameplay input and frees the cursor (e.g. for a conversation), or restores both.</summary>
        public void SetGameplayInputBlocked(bool blocked)
        {
            if (GameplayInputBlocked == blocked)
                return;

            GameplayInputBlocked = blocked;
            if (blocked)
            {
                ClearGameplayState();
                SetCursorLocked(false);
            }
            else if (lockCursorOnStart)
            {
                SetCursorLocked(true);
            }
        }

        private void ClearState()
        {
            ClearGameplayState();
            InteractPressed = false;
        }

        private void ClearGameplayState()
        {
            Move = Vector2.zero;
            Look = Vector2.zero;
            JumpPressed = JumpHeld = SprintHeld = CrouchPressed = CrouchHeld = false;
        }
    }
}
