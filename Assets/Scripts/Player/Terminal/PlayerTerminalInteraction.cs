using UnityEngine;
using UnityEngine.InputSystem;

// Aligns the player with the final terminal and completes the victory after typing.
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerHealth))]
[DefaultExecutionOrder(50)]
public class PlayerTerminalInteraction : MonoBehaviour
{
    [SerializeField] private EncounterController encounter;
    [SerializeField] private Transform standingPoint;
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private RuntimeAnimatorController typingController;

    [SerializeField, Min(0.1f)] private float interactionDistance = 0.9f;
    [SerializeField, Min(0f)] private float maximumHeightDifference = 0.3f;
    [SerializeField, Min(0.1f)] private float approachSpeed = 2f;
    [SerializeField, Min(1f)] private float maximumTypingDuration = 20f;

    private CharacterController controller;
    private PlayerMovement movement;
    private PlayerHealth health;
    private PlayerCover cover;
    private PlayerTerminalAnimation terminalAnimation;

    private Vector3 approachStart;
    private Quaternion approachRotation;
    private float approachDuration;
    private float elapsed;
    private bool typing;

    public bool IsUsing { get; private set; }

    // Supplies the same eligibility check to the interaction input and its prompt.
    public bool CanUse
    {
        get
        {
            if (!isActiveAndEnabled || IsUsing ||
                encounter == null || !encounter.CanCompleteFinalObjective ||
                standingPoint == null || terminalAnimation == null ||
                !terminalAnimation.IsAvailable ||
                controller == null || !controller.enabled ||
                !controller.isGrounded ||
                movement == null || !movement.isActiveAndEnabled ||
                health == null || health.IsDefeated ||
                (cover != null && cover.IsInCover))
            {
                return false;
            }

            Vector3 offset = standingPoint.position - transform.position;

            if (Mathf.Abs(offset.y) > maximumHeightDifference)
                return false;

            offset.y = 0f;
            return offset.sqrMagnitude <=
                interactionDistance * interactionDistance;
        }
    }

    // Caches the existing player components and creates the animation helper.
    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();
        TryGetComponent(out cover);

        if (playerAnimator == null)
            playerAnimator = movement.PlayerAnimator;

        terminalAnimation = new(this, playerAnimator, typingController);
    }

    // Cancels the interaction immediately if defeat takes control.
    private void OnEnable()
    {
        health.Defeated += HandleDefeated;
    }

    // Called explicitly by PlayerMovement so E cannot also activate cover.
    public bool ProcessInput()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null || !keyboard.eKey.wasPressedThisFrame || !CanUse)
            return false;

        approachStart = transform.position;
        approachRotation = transform.rotation;
        approachDuration = Mathf.Max(
            0.1f,
            Vector3.Distance(approachStart, standingPoint.position) / approachSpeed);

        elapsed = 0f;
        typing = false;
        IsUsing = true;
        terminalAnimation.CaptureAndLock();
        return true;
    }

    // Runs alignment and typing while allowing pause and defeat to interrupt safely.
    private void Update()
    {
        if (!IsUsing)
            return;

        if (health.IsDefeated || encounter == null || encounter.HasEnded ||
            standingPoint == null || playerAnimator == null ||
            !controller.enabled || GameSceneLoader.IsLoading)
        {
            Finish(false);
            return;
        }

        if (Time.timeScale <= 0f)
            return;

        elapsed += Time.deltaTime;

        if (!typing)
        {
            UpdateApproach();
            return;
        }

        if (!terminalAnimation.IsTypingState ||
            elapsed >= maximumTypingDuration)
        {
            Debug.LogWarning(
                "Terminal typing was interrupted or exceeded its duration.",
                this);
            Finish(false);
            return;
        }

        if (terminalAnimation.HasFinished)
            Finish(true);
    }

    // Moves into the authored standing position without passing through obstacles.
    private void UpdateApproach()
    {
        float progress = Mathf.Clamp01(elapsed / approachDuration);
        Vector3 destination = Vector3.Lerp(
            approachStart, standingPoint.position, progress);

        controller.Move(destination - transform.position);

        if (!IsUsing)
            return;

        if ((destination - transform.position).sqrMagnitude > 0.01f)
        {
            Debug.LogWarning(
                "The terminal standing point is blocked. Check its position.",
                this);
            Finish(false);
            return;
        }

        transform.rotation = Quaternion.Slerp(
            approachRotation, standingPoint.rotation, progress);

        if (progress < 1f)
            return;

        if (!terminalAnimation.BeginTyping())
        {
            Debug.LogError(
                "The terminal controller needs Base Layer.TerminalIdle " +
                "and TerminalUpperBody.TerminalTyping.",
                this);
            Finish(false);
            return;
        }

        typing = true;
        elapsed = 0f;
    }

    // Restores the animation before publishing victory through the encounter controller.
    private void Finish(bool completeObjective)
    {
        if (!IsUsing)
            return;

        IsUsing = false;
        bool alive = health != null && !health.IsDefeated;

        terminalAnimation.RestoreAnimator(alive);

        if (movement != null)
            movement.ResetVerticalSpeed();

        if (completeObjective && alive && encounter != null)
            encounter.TryCompleteFinalObjective();

        terminalAnimation.ReleaseLocks(
            alive,
            alive && (encounter == null || !encounter.HasEnded));
    }

    // Preserves the defeat animation instead of restoring the typing controller.
    private void HandleDefeated()
    {
        Finish(false);
    }

    // Unsubscribes from defeat and releases an interrupted interaction.
    private void OnDisable()
    {
        if (health != null)
            health.Defeated -= HandleDefeated;

        Finish(false);
    }
}