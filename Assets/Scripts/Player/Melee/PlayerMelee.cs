using UnityEngine;
using UnityEngine.InputSystem;

// Starts one punch per Q press and resolves its impact at the configured clip progress.
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerMovement))]
[RequireComponent(typeof(PlayerHealth))]
[DefaultExecutionOrder(100)]
public class PlayerMelee : MonoBehaviour
{
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private RuntimeAnimatorController meleeController;
    [SerializeField] private EncounterController encounter;

    [Header("Hit")]
    [SerializeField, Min(1)] private int damage = 1;
    [SerializeField, Min(0.1f)] private float attackRange = 1f;
    [SerializeField, Range(1f, 180f)] private float attackAngle = 90f;
    [SerializeField, Min(0f)] private float maximumHeightDifference = 0.5f;
    [SerializeField, Min(0.1f)] private float hitHeight = 0.45f;
    [SerializeField] private LayerMask enemyMask;
    [SerializeField] private LayerMask obstacleMask = 1;

    [Header("Animation")]
    [SerializeField, Range(0f, 1f)] private float impactNormalizedTime = 0.35f;
    [SerializeField, Min(0.2f)] private float maximumDuration = 5f;

    private CharacterController controller;
    private PlayerMovement movement;
    private PlayerHealth health;
    private PlayerCover cover;
    private PlayerMeleeAnimation meleeAnimation;
    private PlayerMeleeHit hitResolver;
    private float elapsed;
    private bool impactApplied;

    public bool IsPlaying { get; private set; }

    internal int Damage => damage;
    internal float AttackRange => attackRange;
    internal float AttackAngle => attackAngle;
    internal float MaximumHeightDifference => maximumHeightDifference;
    internal float HitHeight => hitHeight;
    internal LayerMask EnemyMask => enemyMask;
    internal LayerMask ObstacleMask => obstacleMask;

    private bool FinishingVictory =>
        impactApplied && encounter != null &&
        encounter.HasEnded && encounter.PlayerWon;

    // Caches the existing player components and creates the action's helpers.
    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();
        TryGetComponent(out cover);

        if (playerAnimator == null)
            playerAnimator = movement.PlayerAnimator;

        meleeAnimation = new(this, playerAnimator, meleeController);
        hitResolver = new(this);
    }

    // Allows the defeat to cancel the action without restoring the living player animation.
    private void OnEnable()
    {
        health.Defeated += HandleDefeated;
    }

    // Called by PlayerMovement so a punch owns the frame before other interactions.
    public bool ProcessInput()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null || !keyboard.qKey.wasPressedThisFrame ||
            !CanBegin())
        {
            return false;
        }

        IsPlaying = true;
        impactApplied = false;
        elapsed = 0f;

        if (!meleeAnimation.Begin())
            Finish();

        return true;
    }

    // Requires the ordinary grounded control and a complete animation and encounter setup.
    private bool CanBegin()
    {
        return isActiveAndEnabled && !IsPlaying &&
            Time.timeScale > 0f && !GameSceneLoader.IsLoading &&
            health != null && !health.IsDefeated &&
            controller != null && controller.enabled && controller.isGrounded &&
            movement != null && movement.isActiveAndEnabled &&
            (cover == null || !cover.IsInCover) &&
            encounter != null && !encounter.HasEnded &&
            enemyMask.value != 0 &&
            meleeAnimation != null && meleeAnimation.IsAvailable;
    }

    // Applies one impact and lets recovery finish after a final enemy victory freeze.
    private void LateUpdate()
    {
        if (!IsPlaying)
            return;

        if (health.IsDefeated || GameSceneLoader.IsLoading ||
            !controller.enabled ||
            (encounter != null && encounter.HasEnded && !FinishingVictory) ||
            !meleeAnimation.IsExpectedState)
        {
            Finish();
            return;
        }

        if (Time.timeScale <= 0f && !FinishingVictory)
            return;

        meleeAnimation.SetUnscaled(FinishingVictory);
        elapsed += FinishingVictory
            ? Time.unscaledDeltaTime : Time.deltaTime;

        float progress = meleeAnimation.NormalizedTime;

        if (!impactApplied && progress >= impactNormalizedTime)
        {
            // Marks before the damage events, which may immediately decide the encounter.
            impactApplied = true;
            hitResolver.Apply();

            if (!IsPlaying)
                return;

            if (FinishingVictory)
                meleeAnimation.SetUnscaled(true);
        }

        if (progress >= 1f || elapsed >= maximumDuration)
            Finish();
    }

    // Restores only the living players and leaves the ended encounters in control of the gameplay.
    private void Finish()
    {
        if (!IsPlaying)
            return;

        IsPlaying = false;
        bool alive = health != null && !health.IsDefeated;

        meleeAnimation.RestoreAnimator(alive);

        if (movement != null)
            movement.ResetVerticalSpeed();

        meleeAnimation.ReleaseLocks(
            alive,
            alive && (encounter == null || !encounter.HasEnded));
    }

    // Preserves the defeat's ownership of the animation and the controls.
    private void HandleDefeated()
    {
        Finish();
    }

    // Unsubscribes from the defeat and releases an interrupted punch.
    private void OnDisable()
    {
        if (health != null)
            health.Defeated -= HandleDefeated;

        Finish();
    }
}