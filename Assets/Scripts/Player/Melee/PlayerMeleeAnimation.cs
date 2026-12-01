using UnityEngine;
using UnityEngine.Animations.Rigging;

// Temporarily plays a full body punch while preserving the original animator and controls.
internal sealed class PlayerMeleeAnimation
{
    private static readonly int PunchState =
        Animator.StringToHash("Base Layer.MeleePunch");

    private readonly PlayerMelee owner;
    private readonly Animator animator;
    private readonly RuntimeAnimatorController meleeController;
    private readonly StealthBehaviourLock controls;
    private readonly StealthBehaviourLock rigs;

    private RuntimeAnimatorController originalController;
    private AnimatorUpdateMode originalUpdateMode;
    private AnimatorCullingMode originalCulling;
    private bool originalRootMotion;
    private bool originalEnabled;
    private float originalSpeed;

    internal bool IsAvailable =>
        animator != null && meleeController != null;

    internal bool IsExpectedState =>
        animator != null && animator.enabled &&
        animator.runtimeAnimatorController == meleeController &&
        animator.GetCurrentAnimatorStateInfo(0).fullPathHash == PunchState;

    internal float NormalizedTime =>
        animator.GetCurrentAnimatorStateInfo(0).normalizedTime;

    // Caches the controls and rigs that must not compete with the punch.
    internal PlayerMeleeAnimation(
        PlayerMelee owner,
        Animator animator,
        RuntimeAnimatorController meleeController)
    {
        this.owner = owner;
        this.animator = animator;
        this.meleeController = meleeController;

        owner.TryGetComponent(out PlayerMovement movement);
        owner.TryGetComponent(out PlayerShooting shooting);
        owner.TryGetComponent(out PlayerPolarity polarity);
        owner.TryGetComponent(out PlayerCover cover);
        owner.TryGetComponent(out PlayerStealthKill stealth);

        controls = new(new Behaviour[]
        {
            movement, shooting, polarity, cover, stealth
        });

        RigBuilder[] builders = owner.GetComponentsInChildren<RigBuilder>(true);
        Behaviour[] components = new Behaviour[builders.Length];

        for (int i = 0; i < builders.Length; i++)
            components[i] = builders[i];

        rigs = new(components);
    }

    // Records the current animation and starts the validated punch state.
    internal bool Begin()
    {
        originalController = animator.runtimeAnimatorController;
        originalUpdateMode = animator.updateMode;
        originalCulling = animator.cullingMode;
        originalRootMotion = animator.applyRootMotion;
        originalEnabled = animator.enabled;
        originalSpeed = animator.speed;

        controls.Lock();
        rigs.Lock();

        animator.enabled = true;
        animator.applyRootMotion = false;
        animator.updateMode = AnimatorUpdateMode.Normal;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.speed = 1f;
        animator.runtimeAnimatorController = meleeController;
        animator.Rebind();

        if (!animator.HasState(0, PunchState))
        {
            Debug.LogError(
                "The melee controller needs Base Layer.MeleePunch.",
                owner);
            return false;
        }

        animator.Play(PunchState, 0, 0f);
        animator.Update(0f);
        return true;
    }

    // Allows the recovery to finish during the existing final enemy victory freeze.
    internal void SetUnscaled(bool unscaled)
    {
        animator.updateMode = unscaled
            ? AnimatorUpdateMode.UnscaledTime
            : AnimatorUpdateMode.Normal;
    }

    // Restores the animation only while alive so defeat retains ownership.
    internal void RestoreAnimator(bool alive)
    {
        if (!alive || animator == null)
            return;

        animator.runtimeAnimatorController = originalController;
        animator.updateMode = originalUpdateMode;
        animator.cullingMode = originalCulling;
        animator.applyRootMotion = originalRootMotion;
        animator.speed = originalSpeed;
        animator.Rebind();

        if (animator.gameObject.activeInHierarchy)
            animator.Update(0f);

        animator.enabled = originalEnabled;
    }

    // Restores only the previously enabled components when the encounter permits it.
    internal void ReleaseLocks(bool alive, bool restoreControls)
    {
        rigs.Release(alive);
        controls.Release(restoreControls);
    }
}