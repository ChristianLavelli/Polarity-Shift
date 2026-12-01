using UnityEngine;
using UnityEngine.InputSystem;

// Moves out from a cover edge and returns to the saved hiding position.
internal sealed class PlayerCoverPeek
{
    private enum PeekPhase
    {
        None,
        MovingOut,
        Exposed,
        Returning
    }

    private readonly PlayerCover owner;
    private readonly CharacterController controller;
    private PeekPhase phase;
    private Vector3 hidePosition;
    private Vector3 peekPosition;

    internal bool IsActive => phase != PeekPhase.None;
    internal bool CanShoot => phase == PeekPhase.Exposed;
    internal bool IsReturning => phase == PeekPhase.Returning;
    internal float Side { get; private set; }

    internal PlayerCoverPeek(PlayerCover owner, CharacterController controller)
    {
        this.owner = owner;
        this.controller = controller;
    }

    // Returns horizontal displacement; PlayerMovement applies it with gravity.
    internal Vector3 GetDisplacement(Vector3 requestedDisplacement)
    {
        bool fireHeld = Mouse.current != null &&
            Mouse.current.leftButton.isPressed;

        if (phase == PeekPhase.None)
        {
            if (!fireHeld || !TryStartPeek(requestedDisplacement))
            {
                return owner.ConstrainMovement(requestedDisplacement);
            }
        }

        // Finishes returning before accepting another peek request.
        if (!fireHeld && phase != PeekPhase.Returning)
        {
            phase = PeekPhase.Returning;
        }

        if (phase == PeekPhase.Exposed)
        {
            return Vector3.zero;
        }

        Vector3 target = phase == PeekPhase.Returning
            ? hidePosition
            : peekPosition;

        Vector3 offset = target - owner.transform.position;
        offset.y = 0f;

        // Actual arrival is required: a blocked approach cannot enable shooting.
        if (offset.sqrMagnitude <= 0.0001f)
        {
            phase = phase == PeekPhase.Returning
                ? PeekPhase.None
                : PeekPhase.Exposed;

            return Vector3.zero;
        }

        return Vector3.ClampMagnitude(
            offset, owner.PeekMoveSpeed * Time.deltaTime);
    }

    // Starts only at a missing wall end, retaining enough offset for the body.
    private bool TryStartPeek(Vector3 requestedDisplacement)
    {
        Vector3 tangent = Vector3.Cross(
            Vector3.up, owner.OutwardNormal).normalized;

        Vector3 scale = owner.transform.lossyScale;
        float horizontalScale = Mathf.Max(
            Mathf.Abs(scale.x), Mathf.Abs(scale.z));

        float radius = controller.radius * horizontalScale;
        float edgeProbeDistance = radius + 0.1f;
        Vector3 origin = owner.GetProbeOrigin();

        bool positiveEdge = !owner.HasMatchingWallAt(
            origin + tangent * edgeProbeDistance);

        bool negativeEdge = !owner.HasMatchingWallAt(
            origin - tangent * edgeProbeDistance);

        if (!positiveEdge && !negativeEdge)
        {
            return false;
        }

        float side;

        if (positiveEdge && negativeEdge)
        {
            side = Vector3.Dot(requestedDisplacement, tangent) < 0f
                ? -1f
                : 1f;
        }
        else
        {
            side = positiveEdge ? 1f : -1f;
        }

        float distance = Mathf.Max(owner.PeekDistance, radius * 2f + 0.1f);

        Side = side;

        hidePosition = owner.transform.position;
        peekPosition = hidePosition + tangent * (side * distance);
        phase = PeekPhase.MovingOut;
        return true;
    }

    // Cancels the state without teleporting when the player leaves cover.
    internal void Reset()
    {
        phase = PeekPhase.None;
        hidePosition = Vector3.zero;
        peekPosition = Vector3.zero;
        Side = 0f;
    }
}