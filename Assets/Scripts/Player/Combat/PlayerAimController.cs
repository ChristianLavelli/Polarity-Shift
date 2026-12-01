using UnityEngine;
using UnityEngine.InputSystem;

// Handles the mouse's aiming and the cover's departure and return turns.
internal sealed class PlayerAimController
{
    private readonly PlayerMovement owner;
    private bool wasAimingFromPeek;
    private float peekTurnRemaining;
    private float peekTurnSign;
    private bool wasReturningFromPeek;
    private float returnTurnRemaining;
    private float returnTurnSign;

    internal bool IsPeekTurnInProgress => peekTurnRemaining > 0f;

    internal PlayerAimController(PlayerMovement owner)
    {
        this.owner = owner;
    }

    // Faces away from the wall while hiding and follows the mouse while peeking.
    internal void Update()
    {
        if (owner.Cover != null &&
            owner.Cover.IsInCover &&
           (!owner.Cover.IsPeeking || owner.Cover.IsReturningFromPeek))
        {
            wasAimingFromPeek = false;
            peekTurnRemaining = 0f;

            RotateBackToCover();

            return;
        }

        // Leaving cover or starting another peek cancels the previous return turn.
        wasReturningFromPeek = false;
        returnTurnRemaining = 0f;
        returnTurnSign = 0f;

        if (owner.GameplayCamera == null || Mouse.current == null)
        {
            return;
        }

        Ray mouseRay = owner.GameplayCamera.ScreenPointToRay(
            Mouse.current.position.ReadValue());

        Plane aimPlane = new(
            Vector3.up,
            owner.transform.position + Vector3.up * owner.AimPlaneHeight);

        if (!aimPlane.Raycast(mouseRay, out float distance))
        {
            return;
        }

        Vector3 direction = mouseRay.GetPoint(distance)
            - owner.transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        RotateTowardsAim(direction);
    }

    // Uses direct own side returns and edge specific turns across the wall.
    private void RotateBackToCover()
    {
        bool returning = owner.Cover.IsReturningFromPeek;

        if (returning && !wasReturningFromPeek)
        {
            float signedAngle = Vector3.SignedAngle(
                owner.transform.forward,
                owner.Cover.OutwardNormal,
                Vector3.up);

            // Uses the actual facing when firing stops, since the aim may have changed.
            bool facingOwnSide = Vector3.Dot(
                owner.transform.forward,
                owner.Cover.OutwardNormal) >= 0f;

            if (facingOwnSide)
            {
                // Returns directly to the cover's facing direction.
                returnTurnSign = signedAngle >= 0f ? 1f : -1f;
                returnTurnRemaining = Mathf.Abs(signedAngle);
            }
            else
            {
                // Across the wall, preserves the return's direction for this edge.
                returnTurnSign = owner.Cover.PeekSide < 0f ? 1f : -1f;

                returnTurnRemaining = Mathf.Abs(signedAngle) < 0.1f
                    ? 0f
                    : Mathf.Repeat(signedAngle * returnTurnSign, 360f);
            }
        }

        wasReturningFromPeek = returning;

        float maximumStep = owner.RotationSpeed * Time.deltaTime;

        if (returnTurnRemaining > 0f)
        {
            float step = Mathf.Min(
                maximumStep,
                returnTurnRemaining);

            owner.transform.rotation =
                Quaternion.AngleAxis(
                    step * returnTurnSign,
                    Vector3.up) *
                owner.transform.rotation;

            returnTurnRemaining = Mathf.Max(
                0f,
                returnTurnRemaining - step);

            return;
        }

        // Handles the ordinary cover entry and maintains the alignment afterward.
        Quaternion coverRotation = Quaternion.LookRotation(
            owner.Cover.OutwardNormal,
            Vector3.up);

        owner.transform.rotation = Quaternion.RotateTowards(
            owner.transform.rotation,
            coverRotation,
            maximumStep);
    }

    // Uses direct own side aiming and edge specific departures across the wall.
    private void RotateTowardsAim(Vector3 direction)
    {
        bool aimingFromPeek =
            owner.Cover != null &&
            owner.Cover.IsInCover &&
            owner.Cover.IsPeeking &&
            !owner.Cover.IsReturningFromPeek;

        bool startingPeek =
            aimingFromPeek &&
            !wasAimingFromPeek;

        if (!aimingFromPeek)
        {
            peekTurnRemaining = 0f;
        }
        else if (startingPeek)
        {
            float signedAngle = Vector3.SignedAngle(
                owner.transform.forward,
                direction,
                Vector3.up);

            // The outward normal points into the Player's own side of the wall.
            bool aimingOnOwnSide = Vector3.Dot(
                direction.normalized,
                owner.Cover.OutwardNormal) >= 0f;

            if (aimingOnOwnSide)
            {
                // Aims directly without taking the long route around.
                peekTurnSign = signedAngle >= 0f ? 1f : -1f;
                peekTurnRemaining = Mathf.Abs(signedAngle);
            }
            else
            {
                // Across the wall, preserves the departure's direction for this edge.
                peekTurnSign = owner.Cover.PeekSide < 0f ? -1f : 1f;

                peekTurnRemaining = Mathf.Abs(signedAngle) < 0.1f
                    ? 0f
                    : Mathf.Repeat(signedAngle * peekTurnSign, 360f);
            }
        }

        wasAimingFromPeek = aimingFromPeek;

        float maximumStep = owner.RotationSpeed * Time.deltaTime;

        if (peekTurnRemaining > 0f)
        {
            float step = Mathf.Min(
                maximumStep,
                peekTurnRemaining);

            owner.transform.rotation =
                Quaternion.AngleAxis(
                    step * peekTurnSign,
                    Vector3.up) *
                owner.transform.rotation;

            peekTurnRemaining = Mathf.Max(
                0f,
                peekTurnRemaining - step);

            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(
            direction,
            Vector3.up);

        owner.transform.rotation = Quaternion.RotateTowards(
            owner.transform.rotation,
            targetRotation,
            maximumStep);
    }

    // Cancels pending turns when movement is disabled, including defeat.
    internal void Reset()
    {
        wasAimingFromPeek = false;
        peekTurnRemaining = 0f;
        wasReturningFromPeek = false;
        returnTurnRemaining = 0f;
        returnTurnSign = 0f;
    }
}