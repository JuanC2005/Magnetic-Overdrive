using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerInput))]
public sealed class GameplayInputRouter : MonoBehaviour
{
    public event Action<Vector2> MoveChanged;
    public event Action<Vector2> LookChanged;
    public event Action AttackStarted;
    public event Action AttackCanceled;
    public event Action InteractStarted;
    public event Action InteractCanceled;
    public event Action JumpPerformed;
    public event Action PreviousPerformed;
    public event Action NextPerformed;
    public event Action BuildPerformed;
    public event Action PausePerformed;

    private PlayerInput playerInput;
    private InputActionMap playerMap;
    private InputAction move;
    private InputAction look;
    private InputAction attack;
    private InputAction interact;
    private InputAction jump;
    private InputAction previous;
    private InputAction next;
    private InputAction build;
    private InputAction pause;
    private bool lastAttack;
    private bool lastInteract;
    private bool lastJump;
    private bool lastPrevious;
    private bool lastNext;
    private bool lastBuild;
    private bool lastPause;
    private Vector2 lastMove;

    public bool IsReady => playerMap != null && playerMap.enabled;

    public void SimulateBuildForTests()
    {
        BuildPerformed?.Invoke();
    }

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        ConfigureActions();
    }

    private void OnEnable()
    {
        ConfigureActions();
        playerMap?.Enable();
        playerInput.ActivateInput();
        playerInput.SwitchCurrentActionMap("Player");
    }

    private void Start()
    {
        playerMap?.Enable();
    }

    private void OnDisable()
    {
    }

    private void ConfigureActions()
    {
        if (playerInput == null || playerInput.actions == null)
        {
            return;
        }

        playerMap = playerInput.actions.FindActionMap("Player", true);
        move = playerMap.FindAction("Move", true);
        look = playerMap.FindAction("Look", true);
        attack = playerMap.FindAction("Attack", true);
        interact = playerMap.FindAction("Interact", true);
        jump = playerMap.FindAction("Jump", true);
        previous = playerMap.FindAction("Previous", true);
        next = playerMap.FindAction("Next", true);
        build = playerMap.FindAction("Build", true);
        pause = playerMap.FindAction("Pause", true);
        playerInput.defaultActionMap = "Player";
    }

    private static void AddBindingIfMissing(InputAction action, string binding)
    {
        if (action == null)
        {
            return;
        }

        foreach (InputBinding existing in action.bindings)
        {
            if (existing.path == binding)
            {
                return;
            }
        }

        action.AddBinding(binding);
    }

    private void Update()
    {
        if (playerMap == null || !playerMap.enabled)
        {
            return;
        }

        Keyboard keyboard = InputSystem.devices.OfType<Keyboard>().LastOrDefault();
        Mouse mouse = InputSystem.devices.OfType<Mouse>().LastOrDefault();
        Vector2 movement = move != null ? move.ReadValue<Vector2>() : Vector2.zero;
        if (keyboard != null)
        {
            float horizontal = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            float vertical = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            if (Mathf.Abs(horizontal) > 0.01f || Mathf.Abs(vertical) > 0.01f)
            {
                movement = Vector2.ClampMagnitude(new Vector2(horizontal, vertical), 1f);
            }
        }

        if (movement != lastMove || movement.sqrMagnitude > 0.001f)
        {
            MoveChanged?.Invoke(movement);
            lastMove = movement;
        }

        if (mouse != null)
        {
            Vector2 lookDelta = mouse.delta.ReadValue();
            if (lookDelta.sqrMagnitude > 0.001f)
            {
                LookChanged?.Invoke(lookDelta);
            }
        }

        bool attackPressed = (mouse != null && mouse.leftButton.isPressed) ||
            (keyboard != null && keyboard.enterKey.isPressed) ||
            (attack != null && attack.IsPressed());
        EmitButtonEdge(attackPressed, ref lastAttack, AttackStarted, AttackCanceled);

        bool interactPressed = (keyboard != null && keyboard.eKey.isPressed) || (interact != null && interact.IsPressed());
        EmitButtonEdge(interactPressed, ref lastInteract, InteractStarted, InteractCanceled);

        bool jumpPressed = (keyboard != null && keyboard.spaceKey.isPressed) || (jump != null && jump.IsPressed());
        if (jumpPressed && !lastJump) JumpPerformed?.Invoke();
        lastJump = jumpPressed;

        bool previousPressed = (keyboard != null && keyboard.digit1Key.isPressed) || (previous != null && previous.IsPressed());
        if (previousPressed && !lastPrevious) PreviousPerformed?.Invoke();
        lastPrevious = previousPressed;

        bool nextPressed = (keyboard != null && keyboard.digit2Key.isPressed) ||
            (mouse != null && mouse.rightButton.isPressed) ||
            (next != null && next.IsPressed());
        if (nextPressed && !lastNext) NextPerformed?.Invoke();
        lastNext = nextPressed;

        bool buildPressed = (keyboard != null && keyboard.fKey.isPressed) || (build != null && build.IsPressed());
        if (buildPressed && !lastBuild) BuildPerformed?.Invoke();
        lastBuild = buildPressed;

        bool pausePressed = (keyboard != null && keyboard.escapeKey.isPressed) || (pause != null && pause.IsPressed());
        if (pausePressed && !lastPause) PausePerformed?.Invoke();
        lastPause = pausePressed;
    }

    private static void EmitButtonEdge(bool pressed, ref bool previous, Action started, Action canceled)
    {
        if (pressed && !previous) started?.Invoke();
        if (!pressed && previous) canceled?.Invoke();
        previous = pressed;
    }

    private void Subscribe()
    {
        if (move == null)
        {
            return;
        }

        move.performed += OnMove;
        move.canceled += OnMove;
        look.performed += OnLook;
        look.canceled += OnLook;
        attack.started += OnAttackStarted;
        attack.canceled += OnAttackCanceled;
        interact.started += OnInteractStarted;
        interact.canceled += OnInteractCanceled;
        jump.performed += OnJump;
        previous.performed += OnPrevious;
        next.performed += OnNext;
        build.performed += OnBuild;
        pause.performed += OnPause;
    }

    private void Unsubscribe()
    {
        if (move != null) move.performed -= OnMove;
        if (move != null) move.canceled -= OnMove;
        if (look != null) look.performed -= OnLook;
        if (look != null) look.canceled -= OnLook;
        if (attack != null) attack.started -= OnAttackStarted;
        if (attack != null) attack.canceled -= OnAttackCanceled;
        if (interact != null) interact.started -= OnInteractStarted;
        if (interact != null) interact.canceled -= OnInteractCanceled;
        if (jump != null) jump.performed -= OnJump;
        if (previous != null) previous.performed -= OnPrevious;
        if (next != null) next.performed -= OnNext;
        if (build != null) build.performed -= OnBuild;
        if (pause != null) pause.performed -= OnPause;
    }

    private void OnMove(InputAction.CallbackContext context) => MoveChanged?.Invoke(context.ReadValue<Vector2>());
    private void OnLook(InputAction.CallbackContext context) => LookChanged?.Invoke(context.ReadValue<Vector2>());
    private void OnAttackStarted(InputAction.CallbackContext context) => AttackStarted?.Invoke();
    private void OnAttackCanceled(InputAction.CallbackContext context) => AttackCanceled?.Invoke();
    private void OnInteractStarted(InputAction.CallbackContext context) => InteractStarted?.Invoke();
    private void OnInteractCanceled(InputAction.CallbackContext context) => InteractCanceled?.Invoke();
    private void OnJump(InputAction.CallbackContext context) => JumpPerformed?.Invoke();
    private void OnPrevious(InputAction.CallbackContext context) => PreviousPerformed?.Invoke();
    private void OnNext(InputAction.CallbackContext context) => NextPerformed?.Invoke();
    private void OnBuild(InputAction.CallbackContext context) => BuildPerformed?.Invoke();
    private void OnPause(InputAction.CallbackContext context) => PausePerformed?.Invoke();
}
