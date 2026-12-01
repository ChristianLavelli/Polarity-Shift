using System.Collections.Generic;
using UnityEngine;

// Defines the two ends and the movement points of one usable ladder.
[DisallowMultipleComponent]
public class LadderRoute : MonoBehaviour
{
    [SerializeField] private Transform bottomApproach;
    [SerializeField] private Transform bottomClimb;
    [SerializeField] private Transform topClimb;
    [SerializeField] private Transform topExit;

    [SerializeField, Min(0.1f)] private float interactionDistance = 0.8f;
    [SerializeField, Min(0.01f)] private float maximumHeightDifference = 0.35f;

    [Tooltip("Only the ladder colliders that the player must pass through.")]
    [SerializeField] private Collider[] traversalColliders;

    internal static readonly HashSet<LadderRoute> Routes = new();

    internal Transform BottomApproach => bottomApproach;
    internal Transform BottomClimb => bottomClimb;
    internal Transform TopClimb => topClimb;
    internal Transform TopExit => topExit;
    internal Collider[] TraversalColliders => traversalColliders;

    internal bool IsConfigured =>
        bottomApproach != null && bottomClimb != null &&
        topClimb != null && topExit != null &&
        topClimb.position.y > bottomClimb.position.y + 0.1f;

    // Registers this ladder while its scene object is available.
    private void OnEnable()
    {
        Routes.Add(this);
    }

    // Removes disabled or unloaded ladders from the interaction search.
    private void OnDisable()
    {
        Routes.Remove(this);
    }

    // Selects the nearer usable end while keeping upper and lower floors separate.
    internal bool TryGetEntrance(
        Vector3 position, out bool ascending, out float distance)
    {
        ascending = true;
        distance = float.PositiveInfinity;

        if (!isActiveAndEnabled || !IsConfigured)
            return false;

        float bottomDistance = GetEntranceDistance(
            position, bottomApproach.position);

        float topDistance = GetEntranceDistance(
            position, topExit.position);

        ascending = bottomDistance <= topDistance;
        distance = ascending ? bottomDistance : topDistance;

        return distance <= interactionDistance * interactionDistance;
    }

    // Checks the horizontal proximity only when the player's feet are on the same floor.
    private float GetEntranceDistance(Vector3 position, Vector3 entrance)
    {
        Vector3 difference = position - entrance;

        if (Mathf.Abs(difference.y) > maximumHeightDifference)
            return float.PositiveInfinity;

        difference.y = 0f;
        return difference.sqrMagnitude;
    }
}