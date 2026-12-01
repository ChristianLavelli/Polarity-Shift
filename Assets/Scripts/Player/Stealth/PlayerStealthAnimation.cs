using UnityEngine;
using UnityEngine.Animations.Rigging;

// Plays a dedicated full body strike and resolves defeat at its actual clip progress.
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerHealth))]
[RequireComponent(typeof(PlayerStealthKill))]
[DefaultExecutionOrder(100)]
public class PlayerStealthAnimation : MonoBehaviour
{
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private RuntimeAnimatorController stealthController;
    [SerializeField] private EncounterController encounter;
    [SerializeField] private string strikeState = "Base Layer.StealthPalmStrike";
    [SerializeField, Range(0f, 1f)] private float impactNormalizedTime = 17f / 48f;
    [SerializeField, Min(1f)] private float maximumDuration = 10f;

    private PlayerHealth health;
    private PlayerStealthKill interaction;
    private PlayerCover cover;
    private EnemyStealthTarget target;
    private StealthBehaviourLock controls;
    private StealthBehaviourLock rigs;
    private RuntimeAnimatorController originalController;
    private AnimatorUpdateMode originalUpdateMode;
    private AnimatorCullingMode originalCulling;
    private bool originalRootMotion;
    private bool originalAnimatorEnabled;
    private float originalSpeed;
    private int stateHash;
    private bool impactApplied;
    private float elapsed;

    public bool IsPlaying { get; private set; }
    private bool FinishingVictory => impactApplied && encounter != null &&
        encounter.HasEnded && encounter.PlayerWon;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
        interaction = GetComponent<PlayerStealthKill>();
        TryGetComponent(out cover);
        TryGetComponent(out PlayerMovement movement);
        TryGetComponent(out PlayerShooting shooting);
        TryGetComponent(out PlayerPolarity polarity);
        controls = new(new Behaviour[] { movement, shooting, polarity, cover });
        if (playerAnimator == null) playerAnimator = GetComponentInChildren<Animator>(true);
        RigBuilder[] builders = GetComponentsInChildren<RigBuilder>(true);
        Behaviour[] rigComponents = new Behaviour[builders.Length];
        for (int i = 0; i < builders.Length; i++) rigComponents[i] = builders[i];
        rigs = new(rigComponents);
        stateHash = Animator.StringToHash(strikeState);
    }

    private void OnEnable() => health.Defeated += HandlePlayerDefeated;

    // Validates the setup before taking control; a missing controller never kills silently.
    internal bool TryBegin(EnemyStealthTarget candidate)
    {
        if (!isActiveAndEnabled || IsPlaying || health.IsDefeated ||
            Time.timeScale <= 0f || (encounter != null && encounter.HasEnded)) return false;
        if (playerAnimator == null || stealthController == null || encounter == null)
        {
            Debug.LogError("Assign Player Animator, Stealth Controller and the scene Encounter Controller.", this);
            return false;
        }
        if (candidate == null || !candidate.TryReserve(this)) return false;

        target = candidate;
        IsPlaying = true;
        impactApplied = false;
        elapsed = 0f;
        originalController = playerAnimator.runtimeAnimatorController;
        originalUpdateMode = playerAnimator.updateMode;
        originalCulling = playerAnimator.cullingMode;
        originalRootMotion = playerAnimator.applyRootMotion;
        originalAnimatorEnabled = playerAnimator.enabled;
        originalSpeed = playerAnimator.speed;

        if (cover != null)
            cover.ExitCover();
        controls.Lock();
        rigs.Lock();

        Vector3 direction = candidate.transform.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

        playerAnimator.enabled = true;
        playerAnimator.applyRootMotion = false;
        playerAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        playerAnimator.updateMode = AnimatorUpdateMode.Normal;
        playerAnimator.speed = 1f;
        playerAnimator.runtimeAnimatorController = stealthController;
        playerAnimator.Rebind();
        if (!playerAnimator.HasState(0, stateHash))
        {
            Debug.LogError("Stealth Controller needs the state " + strikeState, this);
            Finish();
            return false;
        }
        playerAnimator.Play(stateHash, 0, 0f);
        playerAnimator.Update(0f);
        return true;
    }

    // Pauses normally, but lets recovery finish after a final enemy victory freeze.
    private void LateUpdate()
    {
        if (!IsPlaying) return;
        if (health.IsDefeated || playerAnimator == null ||
            (encounter != null && encounter.HasEnded && !FinishingVictory))
        {
            Finish();
            return;
        }
        if (Time.timeScale <= 0f && !FinishingVictory) return;

        playerAnimator.updateMode = FinishingVictory
            ? AnimatorUpdateMode.UnscaledTime : AnimatorUpdateMode.Normal;
        elapsed += FinishingVictory ? Time.unscaledDeltaTime : Time.deltaTime;
        AnimatorStateInfo state = playerAnimator.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash != stateHash)
        {
            Finish();
            return;
        }

        if (!impactApplied)
        {
            if (target == null || !target.IsReservedBy(this))
            {
                Finish();
                return;
            }
            if (state.normalizedTime >= impactNormalizedTime)
            {
                if (!interaction.CanReachForImpact(target))
                {
                    Finish();
                    return;
                }
                // Marks before invoking listeners: the final kill freezes the encounter.
                impactApplied = true;
                if (!target.Health.TryStealthDefeat())
                {
                    Finish();
                    return;
                }
                if (FinishingVictory)
                    playerAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
            }
        }

        if (state.normalizedTime >= 1f || elapsed >= maximumDuration)
            Finish();
    }

    // Restores only living actors, preserving defeat's ownership of animation/control.
    private void Finish()
    {
        if (!IsPlaying) return;
        IsPlaying = false;
        EnemyStealthTarget previousTarget = target;
        target = null;
        if (previousTarget != null) previousTarget.Release(this);

        bool alive = health != null && !health.IsDefeated;
        if (alive && playerAnimator != null)
        {
            playerAnimator.runtimeAnimatorController = originalController;
            playerAnimator.updateMode = originalUpdateMode;
            playerAnimator.cullingMode = originalCulling;
            playerAnimator.applyRootMotion = originalRootMotion;
            playerAnimator.speed = originalSpeed;
            playerAnimator.Rebind();
            playerAnimator.Update(0f);
            playerAnimator.enabled = originalAnimatorEnabled;
        }
        rigs.Release(alive);
        controls.Release(alive && (encounter == null || !encounter.HasEnded));
    }

    private void HandlePlayerDefeated() => Finish();

    private void OnDisable()
    {
        if (health != null) health.Defeated -= HandlePlayerDefeated;
        Finish();
    }
}
