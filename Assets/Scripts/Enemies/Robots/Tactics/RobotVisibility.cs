using System;
using UnityEngine;

// Treats the matching barriers as transparent to the robot's perception.
internal sealed class RobotVisibility
{
    private RaycastHit[] hits = new RaycastHit[16];

    internal bool IsClear(Vector3 origin, Vector3 target, LayerMask mask, Polarity observerPolarity)
    {
        Vector3 offset = target - origin;
        float distance = offset.magnitude;
        if (distance < 0.001f) return true;

        int count;
        while (true)
        {
            count = Physics.RaycastNonAlloc(
                origin, offset / distance, hits, distance,
                mask, QueryTriggerInteraction.Ignore);
            if (count < hits.Length) break;
            Array.Resize(ref hits, hits.Length * 2);
        }

        // Inspects every hit; a matching gate must not hide a wall behind it.
        for (int i = 0; i < count; i++)
        {
            Collider collider = hits[i].collider;
            if (collider == null) continue;
            PolarityBarrier barrier = collider.GetComponentInParent<PolarityBarrier>();
            if (barrier != null && barrier.BarrierPolarity == observerPolarity)
                continue;
            return false;
        }
        return true;
    }
}