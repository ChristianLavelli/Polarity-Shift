using UnityEngine;

// Follows the player while preserving the scene's viewing angle and offset.
public class PlayerCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new(0f, 14f, -10f);
    [SerializeField] private bool followVerticalMovement;
    [SerializeField, Min(0.01f)] private float verticalSmoothTime = 0.25f;

    private float targetHeight;
    private float verticalVelocity;

    // Starts at the target's current height without an initial camera transition.
    private void Start()
    {
        if (target == null)
            return;

        targetHeight = target.position.y;
        FollowTarget();
    }

    // Follows after the movement while freezing the vertical smoothing during pause.
    private void LateUpdate()
    {
        if (target == null)
            return;

        if (followVerticalMovement && Time.timeScale > 0f)
        {
            targetHeight = Mathf.SmoothDamp(
                targetHeight,
                target.position.y,
                ref verticalVelocity,
                verticalSmoothTime,
                Mathf.Infinity,
                Time.deltaTime);
        }

        FollowTarget();
    }

    // Maintains the world space offset without changing the camera's rotation.
    private void FollowTarget()
    {
        if (target == null)
            return;

        Vector3 anchor = target.position;
        anchor.y = targetHeight;

        transform.position = anchor + offset;
    }
}