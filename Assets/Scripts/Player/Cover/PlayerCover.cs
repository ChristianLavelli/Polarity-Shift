using UnityEngine;
using UnityEngine.InputSystem;

// Handles entering and leaving the marked cover without owning the player's movement.
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public class PlayerCover : MonoBehaviour
{
    [SerializeField] private LayerMask coverMask = 1;
    [SerializeField, Min(0.1f)] private float detectionDistance = 0.75f;
    [SerializeField, Min(0.1f)] private float detectionHeight = 0.55f;
    [SerializeField, Min(0f)] private float wallGap = 0.03f;

    [SerializeField, Min(0.1f)] private float peekDistance = 0.5f;
    [SerializeField, Min(0.1f)] private float peekMoveSpeed = 2.5f;

    private PlayerCoverPeek peek;
    private CharacterController controller;
    private PlayerHealth playerHealth;
    private PlayerCoverSurface currentSurface;
    private Vector3 wallNormal;
    private bool inCover;

    public bool IsInCover =>
        isActiveAndEnabled &&
        inCover &&
        controller != null &&
        controller.enabled &&
        (playerHealth == null || !playerHealth.IsDefeated);

    public bool AllowsShooting =>
        (!IsInCover || (peek != null && peek.CanShoot)) &&
        (playerHealth == null || !playerHealth.IsDefeated);

    public Vector3 OutwardNormal => wallNormal;
    public bool IsPeeking => IsInCover && peek != null && peek.IsActive;
    public bool IsReturningFromPeek =>
        IsInCover && peek != null && peek.IsReturning;
    public float PeekSide => IsInCover && peek != null ? peek.Side : 0f;

    // Reuses the interaction probes without moving or attaching the player.
    public bool CanEnterCover => isActiveAndEnabled && Time.timeScale > 0f &&
        !inCover && controller != null && controller.enabled && controller.isGrounded &&
        (playerHealth == null || !playerHealth.IsDefeated) &&
        TryFindCover(out _, out _);

    internal float PeekDistance => peekDistance;
    internal float PeekMoveSpeed => peekMoveSpeed;

    // Caches the root controller and the health without adding another movement system.
    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        TryGetComponent(out playerHealth);
        peek = new PlayerCoverPeek(this, controller);
    }

    // Called by PlayerMovement before moving or aiming, keeping the input order explicit.
    public void ProcessInput()
    {
        if (!isActiveAndEnabled || Time.timeScale == 0f)
        {
            return;
        }

        if (!controller.enabled ||
            (playerHealth != null && playerHealth.IsDefeated))
        {
            ExitCover();
            return;
        }

        if (inCover &&
            (currentSurface == null ||
             !currentSurface.isActiveAndEnabled ||
             (!IsPeeking && !IsStillBesideCover())))
        {
            ExitCover();
        }

        if (Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame)
        {
            return;
        }

        if (inCover)
        {
            ExitCover();
        }
        else if (controller.isGrounded)
        {
            TryEnterCover();
        }
    }

    // Finds the nearest marked vertical surface using eight horizontal probes.
    private void TryEnterCover()
    {
        if (!TryFindCover(out RaycastHit nearestHit,
                out PlayerCoverSurface nearestSurface)) return;

        Vector3 origin = GetProbeOrigin();
        wallNormal = Vector3.ProjectOnPlane(
            nearestHit.normal, Vector3.up).normalized;
        float normalDistance = Vector3.Dot(
            origin - nearestHit.point, wallNormal);
        Vector3 adjustment = wallNormal *
            (GetStandingDistance() - normalDistance);

        controller.Move(adjustment);
        currentSurface = nearestSurface;
        inCover = true;
        if (!IsStillBesideCover()) ExitCover();
    }

    // Both the E interaction and the UI ask this same read only cover query.
    private bool TryFindCover(out RaycastHit nearestHit,
        out PlayerCoverSurface nearestSurface)
    {
        Vector3 origin = GetProbeOrigin();
        float nearestDistance = float.PositiveInfinity;
        nearestHit = default;
        nearestSurface = null;

        for (int i = 0; i < 8; i++)
        {
            Vector3 direction = Quaternion.AngleAxis(
                i * 45f, Vector3.up) * Vector3.forward;

            if (!Physics.Raycast(
                    origin,
                    direction,
                    out RaycastHit hit,
                    detectionDistance,
                    coverMask,
                    QueryTriggerInteraction.Ignore) ||
                Mathf.Abs(hit.normal.y) > 0.2f)
            {
                continue;
            }

            PlayerCoverSurface surface =
                hit.collider.GetComponentInParent<PlayerCoverSurface>();

            if (surface == null ||
                !surface.isActiveAndEnabled ||
                hit.distance >= nearestDistance)
            {
                continue;
            }

            nearestDistance = hit.distance;
            nearestHit = hit;
            nearestSurface = surface;
        }

        return nearestSurface != null;
    }

    // Combines the ordinary cover sliding with the automatic movement out and back.
    public Vector3 GetCoverDisplacement(Vector3 requestedDisplacement)
    {
        if (!IsInCover)
        {
            return requestedDisplacement;
        }

        return peek.GetDisplacement(requestedDisplacement);
    }

    // Projects the movement along the wall and stops before crossing its end.
    public Vector3 ConstrainMovement(Vector3 requestedDisplacement)
    {
        if (!IsInCover)
        {
            return requestedDisplacement;
        }

        Vector3 tangent = Vector3.Cross(
            Vector3.up, wallNormal).normalized;

        float distance = Vector3.Dot(requestedDisplacement, tangent);

        if (Mathf.Abs(distance) < 0.00001f)
        {
            return Vector3.zero;
        }

        Vector3 travelDirection = tangent * Mathf.Sign(distance);

        Vector3 scale = transform.lossyScale;
        float horizontalScale = Mathf.Max(
            Mathf.Abs(scale.x), Mathf.Abs(scale.z));

        float edgeClearance =
            controller.radius * horizontalScale + 0.03f;

        int steps = Mathf.Max(
            1, Mathf.CeilToInt(Mathf.Abs(distance) / 0.05f));

        Vector3 step = tangent * (distance / steps);
        Vector3 acceptedMovement = Vector3.zero;
        Vector3 origin = GetProbeOrigin();

        for (int i = 0; i < steps; i++)
        {
            Vector3 candidate = acceptedMovement + step;

            Vector3 centreProbe = origin + candidate;
            Vector3 leadingProbe =
                centreProbe + travelDirection * edgeClearance;

            if (!HasMatchingWallAt(centreProbe) ||
                !HasMatchingWallAt(leadingProbe))
            {
                break;
            }

            acceptedMovement = candidate;
        }

        return acceptedMovement;
    }

    // Releases the cover when its surface is removed or no longer beside the player.
    private bool IsStillBesideCover()
    {
        return HasMatchingWallAt(GetProbeOrigin());
    }

    // Requires the same marked surface and the same wall facing direction.
    internal bool HasMatchingWallAt(Vector3 origin)
    {
        if (currentSurface == null || !currentSurface.isActiveAndEnabled)
        {
            return false;
        }

        if (!Physics.Raycast(
                origin,
                -wallNormal,
                out RaycastHit hit,
                GetStandingDistance() + 0.1f,
                coverMask,
                QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return hit.collider.GetComponentInParent<PlayerCoverSurface>()
                == currentSurface &&
            Vector3.Dot(hit.normal, wallNormal) > 0.95f;
    }

    // Probes at torso height while respecting the controller's horizontal centre.
    internal Vector3 GetProbeOrigin()
    {
        Vector3 origin = controller.bounds.center;
        origin.y = transform.position.y + detectionHeight;
        return origin;
    }

    // Leaves enough space for the controller's radius, skin and a small visual gap.
    private float GetStandingDistance()
    {
        Vector3 scale = transform.lossyScale;
        float horizontalScale = Mathf.Max(
            Mathf.Abs(scale.x), Mathf.Abs(scale.z));

        return (controller.radius + controller.skinWidth) * horizontalScale
            + wallGap;
    }

    // Returns the control to normal movement and mouse aiming.
    public void ExitCover()
    {
        peek?.Reset();
        inCover = false;
        currentSurface = null;
        wallNormal = Vector3.zero;
    }

    // Prevents a disabled cover component from leaving the player attached.
    private void OnDisable()
    {
        ExitCover();
    }
}