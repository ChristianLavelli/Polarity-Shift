using UnityEngine;

// Drives the existing locomotion and mirrored cover states from measured movement.
internal sealed class RobotMovementAnimation
{
    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int MoveZHash = Animator.StringToHash("MoveZ");
    private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
    private static readonly int TurnHash = Animator.StringToHash("Turn");
    private static readonly int InCoverHash = Animator.StringToHash("InCover");
    private static readonly int CoverMovingHash = Animator.StringToHash("CoverMoving");
    private static readonly int CoverRightHash = Animator.StringToHash("CoverRight");
    private static readonly int PatrolWalkingHash = Animator.StringToHash("PatrolWalking");
    private readonly Animator animator;
    private readonly float dampTime;
    private readonly float fullTurnSpeed;

    internal RobotMovementAnimation(Animator animator, float dampTime, float fullTurnSpeed)
    {
        this.animator = animator;
        this.dampTime = dampTime;
        this.fullTurnSpeed = fullTurnSpeed;
    }

    // Derives the slide direction from actual velocity relative to the wall face.
    internal void Tick(Transform root, Vector3 velocity, float speed, float turnSpeed,
        bool useCover, bool sliding, Vector3 coverFacing, bool coverRight, bool patrolWalking)
    {
        if (animator == null) return;
        // Patrol ownership selects walking; actual velocity still selects idle or movement.
        animator.SetBool(PatrolWalkingHash, patrolWalking && !useCover);
        velocity.y = 0f;
        Vector3 local = root.InverseTransformDirection(velocity);
        Vector2 movement = speed > 0f ?
            Vector2.ClampMagnitude(new Vector2(local.x, local.z) / speed, 1f) : Vector2.zero;
        animator.SetFloat(MoveXHash, movement.x, dampTime, Time.deltaTime);
        animator.SetFloat(MoveZHash, movement.y, dampTime, Time.deltaTime);
        animator.SetFloat(MoveSpeedHash, movement.magnitude);
        animator.SetFloat(TurnHash, Mathf.Clamp(turnSpeed / Mathf.Max(fullTurnSpeed, 1f), -1f, 1f),
            dampTime, Time.deltaTime);

        bool moving = false;
        if (useCover && sliding)
        {
            Vector3 right = Vector3.Cross(Vector3.up, coverFacing).normalized;
            float sideways = Vector3.Dot(velocity, right);
            moving = Mathf.Abs(sideways) > 0.05f;
            if (moving) coverRight = sideways > 0f;
        }
        animator.SetBool(InCoverHash, useCover);
        animator.SetBool(CoverMovingHash, moving);
        animator.SetBool(CoverRightHash, coverRight);
    }

    // Preserves the tested animation gate before stepping out to shoot.
    internal bool HasLeftCover()
    {
        if (animator == null) return true;
        if (animator.GetBool(InCoverHash) || animator.IsInTransition(0)) return false;
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        return !state.IsName("CoverIdleLeft") && !state.IsName("CoverIdleRight") &&
            !state.IsName("CoverMoveLeft") && !state.IsName("CoverMoveRight");
    }

    internal void Reset()
    {
        if (animator == null) return;
        animator.SetBool(PatrolWalkingHash, false);
        animator.SetFloat(MoveXHash, 0f);
        animator.SetFloat(MoveZHash, 0f);
        animator.SetFloat(MoveSpeedHash, 0f);
        animator.SetFloat(TurnHash, 0f);
        animator.SetBool(InCoverHash, false);
        animator.SetBool(CoverMovingHash, false);
        animator.SetBool(CoverRightHash, false);
    }
}