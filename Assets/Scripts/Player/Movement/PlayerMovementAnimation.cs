using UnityEngine;

// Updates the locomotion and the cover's parameters from actual movement and facing.
internal sealed class PlayerMovementAnimation
{
    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int MoveZHash = Animator.StringToHash("MoveZ");
    private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
    private static readonly int TurnHash = Animator.StringToHash("Turn");
    private static readonly int InCoverHash = Animator.StringToHash("InCover");
    private static readonly int CoverMovingHash = Animator.StringToHash("CoverMoving");
    private static readonly int CoverRightHash = Animator.StringToHash("CoverRight");

    private readonly PlayerMovement owner;
    private bool wasInCover;
    private bool lastCoverDirectionRight;

    internal PlayerMovementAnimation(PlayerMovement owner)
    {
        this.owner = owner;
    }

    // Blends the locomotion after movement and aiming have finished for this frame.
    internal void Update(float currentTurnSpeed)
    {
        if (owner.PlayerAnimator == null)
        {
            return;
        }

        Vector3 horizontalVelocity = owner.Controller.velocity;
        horizontalVelocity.y = 0f;

        Vector3 localVelocity =
            owner.transform.InverseTransformDirection(horizontalVelocity);

        Vector2 animationMovement = Vector2.zero;

        if (owner.MoveSpeed > 0f)
        {
            animationMovement = Vector2.ClampMagnitude(
                new Vector2(localVelocity.x, localVelocity.z) / owner.MoveSpeed,
                1f);
        }

        owner.PlayerAnimator.SetFloat(
            MoveXHash,
            animationMovement.x,
            owner.AnimationDampTime,
            Time.deltaTime);

        owner.PlayerAnimator.SetFloat(
            MoveZHash,
            animationMovement.y,
            owner.AnimationDampTime,
            Time.deltaTime);

        owner.PlayerAnimator.SetFloat(
            MoveSpeedHash,
            animationMovement.magnitude);

        float turnAmount = Mathf.Clamp(
            currentTurnSpeed / Mathf.Max(owner.FullTurnAnimationSpeed, 1f),
            -1f,
            1f);

        owner.PlayerAnimator.SetFloat(
            TurnHash,
            turnAmount,
            owner.AnimationDampTime,
            Time.deltaTime);

        UpdateCoverAnimation(horizontalVelocity);
    }

    // Keeps the last sliding direction and blends into cover immediately on return.
    private void UpdateCoverAnimation(Vector3 horizontalVelocity)
    {
        bool attachedToCover =
            owner.Cover != null &&
            owner.Cover.IsInCover;

        // Each new entry starts with the original, unmirrored idle pose.
        if (attachedToCover && !wasInCover)
        {
            lastCoverDirectionRight = false;
        }

        bool returningToCover =
             attachedToCover &&
             owner.Cover.IsReturningFromPeek;

        bool useCoverPose =
            attachedToCover &&
            (!owner.Cover.IsPeeking || returningToCover);

        bool movingAlongCover = false;

        if (useCoverPose && !returningToCover)
        {
            // Uses the wall's relative right, independent of the camera or the turning blend.
            Vector3 coverRight = Vector3.Cross(
                Vector3.up,
                owner.Cover.OutwardNormal).normalized;

            float sidewaysSpeed = Vector3.Dot(
                horizontalVelocity,
                coverRight);

            movingAlongCover = Mathf.Abs(sidewaysSpeed) > 0.05f;

            if (movingAlongCover)
            {
                lastCoverDirectionRight = sidewaysSpeed > 0f;
            }
        }

        owner.PlayerAnimator.SetBool(InCoverHash, useCoverPose);
        owner.PlayerAnimator.SetBool(CoverMovingHash, movingAlongCover);
        owner.PlayerAnimator.SetBool(CoverRightHash, lastCoverDirectionRight);

        wasInCover = attachedToCover;
    }

    // Releases the cover animation conditions so defeat and other states can take over.
    internal void Reset()
    {
        wasInCover = false;
        lastCoverDirectionRight = false;

        if (owner.PlayerAnimator == null)
        {
            return;
        }

        owner.PlayerAnimator.SetBool(InCoverHash, false);
        owner.PlayerAnimator.SetBool(CoverMovingHash, false);
        owner.PlayerAnimator.SetBool(CoverRightHash, false);
    }
}