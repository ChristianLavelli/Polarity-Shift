using UnityEngine;

// Restricts the visual detection to targets near the observer's floor height.
[DisallowMultipleComponent]
public class EnemySightHeightLimit : MonoBehaviour
{
    [Tooltip("Optional floor-level reference that moves with the enemy. Otherwise uses this object's position.")]
    [SerializeField] private Transform floorReference;

    [SerializeField, Min(0f)]
    private float maximumHeightDifference = 0.5f;

    // Compares floor level positions rather than eyes, weapons or hovering visuals.
    public bool Allows(Transform target)
    {
        if (!isActiveAndEnabled)
            return true;

        if (target == null)
            return false;

        float observerHeight = floorReference != null
            ? floorReference.position.y
            : transform.position.y;

        return Mathf.Abs(target.position.y - observerHeight)
            <= maximumHeightDifference;
    }
}