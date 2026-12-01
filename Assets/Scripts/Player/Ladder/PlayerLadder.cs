using UnityEngine;
using UnityEngine.InputSystem;

// Coordinates the ladder interaction, traversal and animation without owning every detail.
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerHealth))]
[DefaultExecutionOrder(50)]
public class PlayerLadder : MonoBehaviour
{
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private RuntimeAnimatorController ladderController;
    [SerializeField] private EncounterController encounter;

    [SerializeField, Min(0.1f)] private float climbSpeed = 0.65f;
    [SerializeField, Min(0.1f)] private float alignmentDuration = 0.3f;
    [SerializeField, Min(0.1f)] private float topExitDuration = 4f;
    [SerializeField, Min(0.1f)] private float bottomExitDuration = 0.3f;
    [SerializeField, Min(0.1f)] private float climbCyclesPerSecond = 1.3f;

    private CharacterController controller;
    private PlayerMovement movement;
    private PlayerHealth health;
    private PlayerCover cover;
    private PlayerLadderAnimation ladderAnimation;
    private PlayerLadderTraversal traversal;

    public bool IsClimbing { get; private set; }

    internal CharacterController Controller => controller;
    internal PlayerMovement Movement => movement;
    internal PlayerCover Cover => cover;
    internal Animator PlayerAnimator => playerAnimator;
    internal RuntimeAnimatorController LadderController => ladderController;
    internal float ClimbSpeed => climbSpeed;
    internal float AlignmentDuration => alignmentDuration;
    internal float TopExitDuration => topExitDuration;
    internal float BottomExitDuration => bottomExitDuration;
    internal float ClimbCyclesPerSecond => climbCyclesPerSecond;

    // Rechecks the same ladder selection used by the E interaction.
    public LadderRoute CurrentRoute
    {
        get
        {
            return TryFindRoute(out LadderRoute candidate, out _)
                ? candidate : null;
        }
    }

    // Supplies the direction of the current eligible ladder to the shared prompt.
    public bool CanClimbUp
    {
        get
        {
            return TryFindRoute(out _, out bool goingUp) && goingUp;
        }
    }

    // Caches the player's components and creates helpers without changing the assignments.
    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();
        TryGetComponent(out cover);

        if (playerAnimator == null)
            playerAnimator = movement.PlayerAnimator;

        ladderAnimation = new(this);
        traversal = new(this, ladderAnimation);
    }

    // Listens for defeat so climbing immediately releases a defeated player.
    private void OnEnable()
    {
        health.Defeated += HandleDefeated;
    }

    // Called by PlayerMovement after stealth and before cover reads the E key.
    public bool ProcessInput()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null || !keyboard.eKey.wasPressedThisFrame ||
            !TryFindRoute(out LadderRoute candidate, out bool goingUp))
        {
            return false;
        }

        Begin(candidate, goingUp);

        // A ladder interaction consumes E even if its setup needs correction.
        return true;
    }

    // Requires the normal grounded control and excludes cover, defeat and ended encounters.
    private bool CanInteract()
    {
        return isActiveAndEnabled && !IsClimbing &&
            Time.timeScale > 0f &&
            controller != null && controller.enabled && controller.isGrounded &&
            movement != null && movement.isActiveAndEnabled &&
            health != null && !health.IsDefeated &&
            (cover == null || !cover.IsInCover) &&
            (encounter == null || !encounter.HasEnded);
    }

    // Chooses the nearest available ladder entrance without moving the player.
    private bool TryFindRoute(out LadderRoute nearest, out bool goingUp)
    {
        nearest = null;
        goingUp = false;

        if (!CanInteract())
            return false;

        float nearestDistance = float.PositiveInfinity;

        foreach (LadderRoute candidate in LadderRoute.Routes)
        {
            if (candidate == null ||
                !candidate.TryGetEntrance(
                    transform.position, out bool candidateUp, out float distance) ||
                distance >= nearestDistance)
            {
                continue;
            }

            nearest = candidate;
            goingUp = candidateUp;
            nearestDistance = distance;
        }

        return nearest != null;
    }

    // Validates the references before taking ownership of movement and animation.
    private void Begin(LadderRoute candidate, bool goingUp)
    {
        if (playerAnimator == null || ladderController == null ||
            encounter == null)
        {
            Debug.LogError(
                "Assign Player Animator, Ladder Controller and Encounter Controller.",
                this);
            return;
        }

        traversal.Prepare(candidate, goingUp);
        IsClimbing = true;

        ladderAnimation.CaptureAndLock();
        traversal.IgnoreLadderCollisions();

        if (!ladderAnimation.Begin(goingUp))
        {
            Finish(true);
            return;
        }

        traversal.Start();
    }

    // Applies the lifecycle guards before advancing the current traversal.
    private void Update()
    {
        if (!IsClimbing)
            return;

        if (health.IsDefeated ||
            (encounter != null && encounter.HasEnded))
        {
            Finish(false);
            return;
        }

        if (!traversal.HasActiveRoute || !controller.enabled ||
            playerAnimator == null || !playerAnimator.enabled)
        {
            Finish(true);
            return;
        }

        if (Time.timeScale <= 0f)
            return;

        PlayerLadderTraversal.Result result = traversal.Tick();

        if (!IsClimbing)
            return;

        if (result == PlayerLadderTraversal.Result.Blocked)
        {
            Debug.LogWarning(
                "Ladder movement was blocked. Check marker positions and colliders.",
                this);
            Finish(true);
        }
        else if (result == PlayerLadderTraversal.Result.Completed)
        {
            Finish(false);
        }
    }

    // Restores the living players without overriding defeat's animation or controls.
    private void Finish(bool returnToStart)
    {
        if (!IsClimbing)
            return;

        IsClimbing = false;
        bool alive = health != null && !health.IsDefeated;

        if (returnToStart && alive)
            traversal.ReturnToStart();

        traversal.RestoreLadderCollisions();
        ladderAnimation.RestoreAnimator(alive);

        if (movement != null)
            movement.ResetVerticalSpeed();

        traversal.Clear();
        ladderAnimation.ReleaseLocks(
            alive, alive && (encounter == null || !encounter.HasEnded));
    }

    // Releases the traversal's ownership immediately when the player is defeated.
    private void HandleDefeated()
    {
        Finish(false);
    }

    // Unsubscribes from defeat and restores an interrupted traversal.
    private void OnDisable()
    {
        if (health != null)
            health.Defeated -= HandleDefeated;

        Finish(true);
    }
}