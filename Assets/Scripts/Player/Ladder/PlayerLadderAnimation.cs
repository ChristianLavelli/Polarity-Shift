using UnityEngine;
using UnityEngine.Animations.Rigging;

// Temporarily owns the ladder animation and preserves the player's previous control states.
internal sealed class PlayerLadderAnimation
{
    private static readonly int ClimbState =
        Animator.StringToHash("Base Layer.LadderClimb");

    private static readonly int TopState =
        Animator.StringToHash("Base Layer.LadderClimbToTop");

    private static readonly int ClimbTime =
        Animator.StringToHash("ClimbTime");

    private readonly PlayerLadder owner;
    private readonly StealthBehaviourLock controls;
    private readonly StealthBehaviourLock rigs;

    private RuntimeAnimatorController originalController;
    private AnimatorUpdateMode originalUpdateMode;
    private AnimatorCullingMode originalCulling;
    private bool originalRootMotion;
    private bool originalAnimatorEnabled;
    private float originalSpeed;

    // Finds the same controls and rig builders previously cached by PlayerLadder.
    internal PlayerLadderAnimation(PlayerLadder owner)
    {
        this.owner = owner;

        owner.TryGetComponent(out PlayerShooting shooting);
        owner.TryGetComponent(out PlayerPolarity polarity);
        owner.TryGetComponent(out PlayerStealthKill stealth);

        controls = new(new Behaviour[]
        {
            owner.Movement, shooting, polarity, owner.Cover, stealth
        });

        RigBuilder[] builders = owner.GetComponentsInChildren<RigBuilder>(true);
        Behaviour[] rigComponents = new Behaviour[builders.Length];

        for (int i = 0; i < builders.Length; i++)
            rigComponents[i] = builders[i];

        rigs = new(rigComponents);
    }

    // Saves the animation settings before exiting cover and disabling the controls and rigs.
    internal void CaptureAndLock()
    {
        Animator animator = owner.PlayerAnimator;

        originalController = animator.runtimeAnimatorController;
        originalUpdateMode = animator.updateMode;
        originalCulling = animator.cullingMode;
        originalRootMotion = animator.applyRootMotion;
        originalAnimatorEnabled = animator.enabled;
        originalSpeed = animator.speed;

        if (owner.Cover != null)
            owner.Cover.ExitCover();

        controls.Lock();
        rigs.Lock();
    }

    // Installs the ladder controller and selects the initial mounting pose.
    internal bool Begin(bool ascending)
    {
        Animator animator = owner.PlayerAnimator;

        animator.enabled = true;
        animator.applyRootMotion = false;
        animator.updateMode = AnimatorUpdateMode.Normal;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.speed = 1f;
        animator.runtimeAnimatorController = owner.LadderController;
        animator.Rebind();

        if (!animator.HasState(0, ClimbState) ||
            !animator.HasState(0, TopState))
        {
            Debug.LogError(
                "The Ladder Controller needs LadderClimb and LadderClimbToTop states.",
                owner);
            return false;
        }

        Play(ascending ? ClimbState : TopState, ascending ? 0f : 1f);
        return true;
    }

    // Enters the climbing cycle at the appropriate endpoint for its direction.
    internal void PlayClimb(bool ascending)
    {
        Play(ClimbState, ascending ? 0f : 1f);
    }

    // Starts the forward top out animation before moving onto the upper platform.
    internal void PlayTop()
    {
        Play(TopState, 0f);
    }

    // Selects a state and evaluates its initial pose immediately.
    private void Play(int state, float time)
    {
        Animator animator = owner.PlayerAnimator;
        animator.SetFloat(ClimbTime, time);
        animator.Play(state, 0, 0f);
        animator.Update(0f);
    }

    // Samples the climbing or top out pose through its existing Motion Time parameter.
    internal void SetTime(float time)
    {
        owner.PlayerAnimator.SetFloat(ClimbTime, time);
    }

    // Restores the animation only while the player is alive, preserving defeat ownership.
    internal void RestoreAnimator(bool alive)
    {
        Animator animator = owner.PlayerAnimator;

        if (!alive || animator == null)
            return;

        animator.runtimeAnimatorController = originalController;
        animator.applyRootMotion = originalRootMotion;
        animator.updateMode = originalUpdateMode;
        animator.cullingMode = originalCulling;
        animator.speed = originalSpeed;
        animator.Rebind();

        if (animator.gameObject.activeInHierarchy)
            animator.Update(0f);

        animator.enabled = originalAnimatorEnabled;
    }

    // Restores only the previously enabled components when their owners permit it.
    internal void ReleaseLocks(bool restoreRigs, bool restoreControls)
    {
        rigs.Release(restoreRigs);
        controls.Release(restoreControls);
    }
}