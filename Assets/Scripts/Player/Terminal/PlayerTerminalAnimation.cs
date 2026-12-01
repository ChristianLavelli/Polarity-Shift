using UnityEngine;
using UnityEngine.Animations.Rigging;

// Preserves the controls and plays the upper body typing over a standing idle animation.
internal sealed class PlayerTerminalAnimation
{
    private const string TypingLayerName = "TerminalUpperBody";

    private static readonly int IdleState =
        Animator.StringToHash("Base Layer.TerminalIdle");

    private static readonly int TypingState =
        Animator.StringToHash("TerminalUpperBody.TerminalTyping");

    private readonly Animator animator;
    private readonly RuntimeAnimatorController typingController;
    private readonly StealthBehaviourLock controls;
    private readonly StealthBehaviourLock rigs;

    private RuntimeAnimatorController originalController;
    private AnimatorUpdateMode originalUpdateMode;
    private AnimatorCullingMode originalCulling;
    private bool originalRootMotion;
    private bool originalEnabled;
    private float originalSpeed;
    private int typingLayer = -1;

    internal bool IsAvailable =>
        animator != null && typingController != null;

    internal bool IsTypingState =>
        animator != null && animator.enabled &&
        typingLayer >= 0 && typingLayer < animator.layerCount &&
        animator.GetCurrentAnimatorStateInfo(typingLayer).fullPathHash
            == TypingState;

    internal bool HasFinished =>
        IsTypingState &&
        animator.GetCurrentAnimatorStateInfo(typingLayer).normalizedTime >= 1f;

    // Caches the player controls and rig builders used by the terminal action.
    internal PlayerTerminalAnimation(
        PlayerTerminalInteraction owner,
        Animator animator,
        RuntimeAnimatorController typingController)
    {
        this.animator = animator;
        this.typingController = typingController;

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

    // Records the original animation before locking the normal controls.
    internal void CaptureAndLock()
    {
        originalController = animator.runtimeAnimatorController;
        originalUpdateMode = animator.updateMode;
        originalCulling = animator.cullingMode;
        originalRootMotion = animator.applyRootMotion;
        originalEnabled = animator.enabled;
        originalSpeed = animator.speed;

        controls.Lock();
        rigs.Lock();
    }

    // Plays the masked upper body typing over a standing idle animation on the base layer.
    internal bool BeginTyping()
    {
        animator.enabled = true;
        animator.applyRootMotion = false;
        animator.updateMode = AnimatorUpdateMode.Normal;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.speed = 1f;
        animator.runtimeAnimatorController = typingController;
        animator.Rebind();

        typingLayer = animator.GetLayerIndex(TypingLayerName);

        if (typingLayer <= 0 ||
            !animator.HasState(0, IdleState) ||
            !animator.HasState(typingLayer, TypingState))
        {
            return false;
        }

        animator.SetLayerWeight(typingLayer, 1f);
        animator.Play(IdleState, 0, 0f);
        animator.Play(TypingState, typingLayer, 0f);
        animator.Update(0f);

        return true;
    }

    // Restores the animation only while alive, preserving the defeat's ownership.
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

    // Restores only the components whose previous states and encounter state permit it.
    internal void ReleaseLocks(bool alive, bool restoreControls)
    {
        rigs.Release(alive);
        controls.Release(restoreControls);
    }
}