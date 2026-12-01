using UnityEngine;
using UnityEngine.InputSystem;

// Owns the movement's settings and runs cover, movement, aiming and animation in order.
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private Camera gameplayCamera;
    [SerializeField, Min(0f)] private float moveSpeed = 4f;
    [SerializeField, Min(0f)] private float coverMoveSpeed = 2f;
    [SerializeField, Min(0f)] private float rotationSpeed = 720f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float aimPlaneHeight = 0.9f;
    [SerializeField] private Animator playerAnimator;
    [SerializeField, Min(0f)] private float animationDampTime = 0.1f;
    [SerializeField, Min(1f)] private float fullTurnAnimationSpeed = 180f;


    private CharacterController characterController;
    private PlayerCover playerCover;
    private PlayerStealthKill stealthKill;
    private float verticalSpeed;
    private float currentTurnSpeed;
    private PlayerAimController aiming;
    private PlayerMovementAnimation movementAnimation;
    private PlayerLadder ladder;
    private PlayerTerminalInteraction terminal;
    private PlayerMelee melee;

    public bool IsPeekTurnInProgress =>
        aiming != null && aiming.IsPeekTurnInProgress;

    internal Camera GameplayCamera => gameplayCamera;
    internal float RotationSpeed => rotationSpeed;
    internal float AimPlaneHeight => aimPlaneHeight;
    internal Animator PlayerAnimator => playerAnimator;
    internal float MoveSpeed => moveSpeed;
    internal float AnimationDampTime => animationDampTime;
    internal float FullTurnAnimationSpeed => fullTurnAnimationSpeed;
    internal CharacterController Controller => characterController;
    internal PlayerCover Cover => playerCover;

    // Caches dependencies and creates helpers without changing the Inspector's assignments.
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        TryGetComponent(out playerCover);
        TryGetComponent(out stealthKill);
        TryGetComponent(out ladder);
        TryGetComponent(out terminal);
        TryGetComponent(out melee);

        if (gameplayCamera == null)
        {
            gameplayCamera = Camera.main;
        }

        aiming = new PlayerAimController(this);
        movementAnimation = new PlayerMovementAnimation(this);
    }

    // Keeps cover input, movement, aiming and animation in their tested order.
    private void Update()
    {
        if (Time.timeScale == 0f || !characterController.enabled)
        {
            return;
        }

        // A punch owns this frame before other actions can read their input.
        if (melee != null && melee.ProcessInput())
            return;

        // A successful E interaction owns this frame before cover can read E.
        if (stealthKill != null && stealthKill.ProcessInput())
            return;

        // The ladder input takes priority over cover after stealth has declined the interaction.
        if (ladder != null && ladder.ProcessInput())
            return;

        // The final terminal owns E before cover can read the same input.
        if (terminal != null && terminal.ProcessInput())
            return;

        if (playerCover != null)
        {
            playerCover.ProcessInput();
        }

        Move();

        Vector3 previousForward = transform.forward;
        aiming.Update();

        currentTurnSpeed = Time.deltaTime > 0f
            ? Vector3.SignedAngle(
                previousForward,
                transform.forward,
                Vector3.up) / Time.deltaTime
            : 0f;

        movementAnimation.Update(currentTurnSpeed);
    }

    // Reads WASD and arrow keys without increasing the diagonal movement speed.
    private Vector2 ReadMovementInput()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return Vector2.zero;
        }

        float horizontal = 0f;
        float vertical = 0f;

        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            horizontal -= 1f;

        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            horizontal += 1f;

        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            vertical -= 1f;

        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            vertical += 1f;

        return Vector2.ClampMagnitude(
            new Vector2(horizontal, vertical), 1f);
    }

    // Applies the normal movement, cover sliding or automatic peeking with gravity.
    private void Move()
    {
        if (gameplayCamera == null)
        {
            return;
        }

        Vector2 input = ReadMovementInput();

        Vector3 cameraForward = Vector3.ProjectOnPlane(
            gameplayCamera.transform.forward, Vector3.up).normalized;

        Vector3 cameraRight = Vector3.ProjectOnPlane(
            gameplayCamera.transform.right, Vector3.up).normalized;

        Vector3 movement =
            cameraRight * input.x + cameraForward * input.y;

        if (characterController.isGrounded && verticalSpeed < 0f)
        {
            verticalSpeed = -2f;
        }

        verticalSpeed += gravity * Time.deltaTime;

        bool inCover = playerCover != null && playerCover.IsInCover;
        float currentSpeed = inCover ? coverMoveSpeed : moveSpeed;

        Vector3 displacement = movement * (currentSpeed * Time.deltaTime);

        if (inCover)
        {
            displacement = playerCover.GetCoverDisplacement(displacement);
        }

        displacement.y = verticalSpeed * Time.deltaTime;
        characterController.Move(displacement);
    }

    // Prevents the gravity accumulated before a ladder action from affecting its landing.
    internal void ResetVerticalSpeed()
    {
        verticalSpeed = 0f;
    }

    // Clears the aiming state and the cover animation conditions when movement is disabled.
    private void OnDisable()
    {
        aiming?.Reset();
        movementAnimation?.Reset();
    }
}