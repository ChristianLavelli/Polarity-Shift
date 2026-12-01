using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Resolves one close range stealth interaction before PlayerCover can read E.
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerHealth))]
[RequireComponent(typeof(PlayerPolarity))]
public class PlayerStealthKill : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float interactionRange = 1.25f;
    [SerializeField, Range(1f, 180f)] private float rearAngle = 100f;
    [SerializeField, Min(0f)] private float maximumHeightDifference = 0.75f;
    [SerializeField] private LayerMask obstacleMask = 1;
    [SerializeField, Min(0.1f)] private float accessCheckHeight = 0.45f;
    [SerializeField, Min(0.01f)] private float accessCheckRadius = 0.08f;

    private CharacterController controller;
    private PlayerHealth health;
    private PlayerPolarity polarity;
    private PlayerCover cover;
    private PlayerMovement movement;
    private EnemyStealthTarget currentTarget;
    private PlayerStealthAnimation stealthAnimation;
    private Collider[] overlaps = new Collider[16];

    // The prompt revalidates rather than displaying a stale or defeated target.
    public EnemyStealthTarget CurrentTarget => CanInteract() && CanUse(currentTarget)
        ? currentTarget : null;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        health = GetComponent<PlayerHealth>();
        polarity = GetComponent<PlayerPolarity>();
        TryGetComponent(out cover);
        TryGetComponent(out movement);
        TryGetComponent(out stealthAnimation);
    }

    // Called explicitly by PlayerMovement; this component does not read E in Update.
    public bool ProcessInput()
    {
        currentTarget = null;
        if (!CanInteract()) return false;

        float bestDistance = float.PositiveInfinity;
        foreach (EnemyStealthTarget target in EnemyStealthTarget.Targets)
        {
            if (!CanUse(target)) continue;
            Vector3 offset = target.transform.position - transform.position;
            offset.y = 0f;
            float distance = offset.sqrMagnitude;
            if (distance >= bestDistance) continue;
            bestDistance = distance;
            currentTarget = target;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.eKey.wasPressedThisFrame || currentTarget == null)
            return false;

        // Rechecks immediately before applying the fatal action.
        EnemyStealthTarget selected = currentTarget;
        if (CanUse(selected) && stealthAnimation != null)
            stealthAnimation.TryBegin(selected);

        currentTarget = null;
        return true;
    }

    private bool CanInteract()
    {
        return isActiveAndEnabled && !GeneralAlarm.IsActive && Time.timeScale > 0f &&
            stealthAnimation != null && stealthAnimation.isActiveAndEnabled && !stealthAnimation.IsPlaying &&
            controller != null && controller.enabled && controller.isGrounded &&
            health != null && !health.IsDefeated &&
            movement != null && movement.isActiveAndEnabled;
    }

    // Uses the target's facing, not the direction the player is currently aiming.
    private bool CanUse(EnemyStealthTarget target)
    {
        if (target == null || !target.IsUnaware) return false;
        Vector3 toPlayer = transform.position - target.transform.position;
        if (Mathf.Abs(toPlayer.y) > maximumHeightDifference) return false;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.0001f ||
            toPlayer.sqrMagnitude > interactionRange * interactionRange) return false;
        if (!EnemyFieldOfView.Contains(-target.Forward, toPlayer, rearAngle)) return false;
        return HasClearAccess(target);
    }

    // Revalidates the impact access without requiring an unaware, unreserved target.
    internal bool CanReachForImpact(EnemyStealthTarget target)
    {
        if (target == null || target.Health == null || target.Health.IsDefeated) return false;
        Vector3 offset = target.transform.position - transform.position;
        if (Mathf.Abs(offset.y) > maximumHeightDifference) return false;
        offset.y = 0f;
        return offset.sqrMagnitude <= interactionRange * interactionRange && HasClearAccess(target);
    }

    // A short overlap capsule also detects an obstruction at the start of the path.
    private bool HasClearAccess(EnemyStealthTarget target)
    {
        Vector3 height = Vector3.up * accessCheckHeight;
        int count;
        while (true)
        {
            count = Physics.OverlapCapsuleNonAlloc(
                transform.position + height, target.transform.position + height,
                accessCheckRadius, overlaps, obstacleMask, QueryTriggerInteraction.Ignore);
            if (count < overlaps.Length) break;
            Array.Resize(ref overlaps, overlaps.Length * 2);
        }

        for (int i = 0; i < count; i++)
        {
            Collider obstacle = overlaps[i];
            if (obstacle == null || obstacle.transform.IsChildOf(transform) ||
                obstacle.transform.IsChildOf(target.transform)) continue;

            // Matching barriers allow passage; opposite barriers still block access.
            PolarityBarrier barrier = obstacle.GetComponentInParent<PolarityBarrier>();
            if (barrier != null && barrier.BarrierPolarity == polarity.CurrentPolarity)
                continue;
            return false;
        }
        return true;
    }

    private void OnDisable() => currentTarget = null;
}