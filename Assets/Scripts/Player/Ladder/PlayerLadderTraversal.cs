using System.Collections.Generic;
using UnityEngine;

// Moves the player through the ladder's phases and restores the changed collision pairs.
internal sealed class PlayerLadderTraversal
{
    internal enum Result
    {
        Running,
        Completed,
        Blocked
    }

    private readonly PlayerLadder owner;
    private readonly PlayerLadderAnimation animation;
    private readonly List<Collider> ignoredColliders = new();

    private LadderRoute route;
    private bool ascending;
    private int phase;
    private float phaseTime;
    private float phaseDuration;
    private float animationTime;

    private Vector3 phaseStart;
    private Vector3 phaseEnd;
    private Vector3 returnPosition;
    private Quaternion returnRotation;
    private Quaternion alignmentStartRotation;

    internal bool HasActiveRoute =>
        route != null && route.isActiveAndEnabled;

    // Keeps the references to the existing player component and its animation helper.
    internal PlayerLadderTraversal(
        PlayerLadder owner, PlayerLadderAnimation animation)
    {
        this.owner = owner;
        this.animation = animation;
    }

    // Records the selected route and a safe return position before the control is locked.
    internal void Prepare(LadderRoute candidate, bool goingUp)
    {
        route = candidate;
        ascending = goingUp;
        returnPosition = owner.transform.position;
        returnRotation = owner.transform.rotation;
    }

    // Starts mounting from the lower floor or reversing the upper dismount.
    internal void Start()
    {
        phase = 0;
        animationTime = 0f;
        alignmentStartRotation = owner.transform.rotation;

        StartPhase(
            ascending ? route.BottomClimb.position : route.TopClimb.position,
            ascending ? owner.AlignmentDuration : owner.TopExitDuration);
    }

    // Advances the movement and the animation once after the owner's lifecycle checks.
    internal Result Tick()
    {
        phaseTime += Time.deltaTime;
        float progress = Mathf.Clamp01(phaseTime / phaseDuration);

        Vector3 destination = Vector3.Lerp(phaseStart, phaseEnd, progress);
        owner.Controller.Move(destination - owner.transform.position);

        // A collision callback may have already ended the traversal.
        if (!owner.IsClimbing)
            return Result.Running;

        if ((destination - owner.transform.position).sqrMagnitude > 0.01f)
            return Result.Blocked;

        UpdatePose(progress);

        if (progress >= 1f && AdvancePhase())
            return Result.Completed;

        return Result.Running;
    }

    // Applies the mounting rotation and the correct forward or reversed clip progress.
    private void UpdatePose(float progress)
    {
        if (phase == 0)
        {
            owner.transform.rotation = Quaternion.Slerp(
                alignmentStartRotation,
                route.BottomClimb.rotation,
                progress);

            if (!ascending)
                animation.SetTime(1f - progress);
        }
        else if (phase == 1)
        {
            animationTime += Time.deltaTime * owner.ClimbCyclesPerSecond;
            float cycle = Mathf.Repeat(animationTime, 1f);

            animation.SetTime(ascending ? cycle : 1f - cycle);
        }
        else if (ascending)
        {
            animation.SetTime(progress);
        }
    }

    // Starts each segment from the player's actual current position.
    private void StartPhase(Vector3 destination, float duration)
    {
        phaseStart = owner.transform.position;
        phaseEnd = destination;
        phaseDuration = Mathf.Max(0.01f, duration);
        phaseTime = 0f;
    }

    // Connects mounting, vertical climbing and dismounting in the tested order.
    private bool AdvancePhase()
    {
        if (phase == 0)
        {
            phase = 1;
            animationTime = 0f;
            animation.PlayClimb(ascending);

            Vector3 destination = ascending
                ? route.TopClimb.position : route.BottomClimb.position;

            float duration =
                Vector3.Distance(owner.transform.position, destination) /
                owner.ClimbSpeed;

            StartPhase(destination, duration);
        }
        else if (phase == 1)
        {
            phase = 2;

            if (ascending)
                animation.PlayTop();

            StartPhase(
                ascending ? route.TopExit.position : route.BottomApproach.position,
                ascending ? owner.TopExitDuration : owner.BottomExitDuration);
        }
        else
        {
            return true;
        }

        return false;
    }

    // Ignores the route's obstacles and enemy bodies for the entire traversal.
    internal void IgnoreLadderCollisions()
    {
        ignoredColliders.Clear();

        Collider[] colliders = route.TraversalColliders;

        if (colliders != null)
        {
            foreach (Collider obstacle in colliders)
                IgnoreCollisionPair(obstacle);
        }

        IgnoreEnemyBodies();
    }

    // Finds the existing enemies once when climbing begins, including their child colliders.
    private void IgnoreEnemyBodies()
    {
        EnemyPolarityHealth[] enemies =
            Object.FindObjectsByType<EnemyPolarityHealth>(
                FindObjectsSortMode.None);

        foreach (EnemyPolarityHealth enemy in enemies)
        {
            if (enemy == null)
                continue;

            Collider[] bodies = enemy.GetComponentsInChildren<Collider>();

            foreach (Collider body in bodies)
            {
                // Trigger volumes retain their existing behaviour.
                if (body == null || body.isTrigger)
                    continue;

                IgnoreCollisionPair(body);
            }
        }
    }

    // Records only the collision pairs changed by this action so restoration preserves the prior settings.
    private void IgnoreCollisionPair(Collider obstacle)
    {
        CharacterController controller = owner.Controller;

        if (controller == null ||
            obstacle == null ||
            obstacle == controller ||
            !obstacle.enabled ||
            !obstacle.gameObject.activeInHierarchy ||
            ignoredColliders.Contains(obstacle) ||
            Physics.GetIgnoreCollision(controller, obstacle))
        {
            return;
        }

        Physics.IgnoreCollision(controller, obstacle, true);
        ignoredColliders.Add(obstacle);
    }

    // Restores every collision pair changed by this traversal.
    internal void RestoreLadderCollisions()
    {
        foreach (Collider obstacle in ignoredColliders)
        {
            if (owner.Controller != null && obstacle != null)
                Physics.IgnoreCollision(owner.Controller, obstacle, false);
        }

        ignoredColliders.Clear();
    }

    // Returns an interrupted living player to the position where the action began.
    internal void ReturnToStart()
    {
        CharacterController controller = owner.Controller;

        if (controller == null || !controller.enabled)
            return;

        controller.enabled = false;
        owner.transform.SetPositionAndRotation(returnPosition, returnRotation);
        controller.enabled = true;
    }

    // Releases the route reference after its collision pairs have been restored.
    internal void Clear()
    {
        route = null;
    }
}