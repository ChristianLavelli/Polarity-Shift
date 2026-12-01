using UnityEngine;

// Damages an opposite polarity player touching or overlapping the barrier.
[RequireComponent(typeof(PolarityBarrier), typeof(BoxCollider))]
public class PolarityBarrierDamage : MonoBehaviour
{
    [SerializeField] private PlayerPolarity playerPolarity;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private CharacterController playerController;

    [SerializeField] private LayerMask playerLayer;
    [SerializeField, Min(1)] private int contactDamage = 1;
    [SerializeField, Min(0f)] private float contactMargin = 0.05f;

    private PolarityBarrier barrier;
    private BoxCollider barrierCollider;

    private readonly Collider[] overlapResults = new Collider[8];

    // Caches the components that define the barrier's polarity and shape.
    private void Awake()
    {
        barrier = GetComponent<PolarityBarrier>();
        barrierCollider = GetComponent<BoxCollider>();
    }

    // Checks the contact after movement, independently of ignored collision pairs.
    private void LateUpdate()
    {
        if (Time.timeScale == 0f ||
            playerPolarity == null ||
            playerHealth == null ||
            playerController == null ||
            !playerController.enabled ||
            !playerController.gameObject.activeInHierarchy ||
            !barrierCollider.enabled ||
            playerHealth.IsDefeated)
        {
            return;
        }

        if (playerPolarity.CurrentPolarity == barrier.BarrierPolarity)
        {
            return;
        }

        if (IsPlayerTouching())
        {
            TryContactDamage();
        }
    }

    // Queries a slightly expanded box to include the contact at the capsule's skin.
    private bool IsPlayerTouching()
    {
        Vector3 scale = transform.lossyScale;

        scale = new Vector3(
            Mathf.Abs(scale.x),
            Mathf.Abs(scale.y),
            Mathf.Abs(scale.z));

        Vector3 halfExtents = Vector3.Scale(
            barrierCollider.size * 0.5f,
            scale);

        halfExtents += Vector3.one * contactMargin;

        Vector3 centre = transform.TransformPoint(
            barrierCollider.center);

        int count = Physics.OverlapBoxNonAlloc(
            centre,
            halfExtents,
            overlapResults,
            transform.rotation,
            playerLayer,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            if (overlapResults[i] == playerController)
            {
                return true;
            }
        }

        return false;
    }

    // Applies the contact damage from either a collision or an overlap check.
    public void TryContactDamage()
    {
        if (!isActiveAndEnabled ||
            Time.timeScale == 0f ||
            barrier == null ||
            barrierCollider == null ||
            !barrierCollider.enabled ||
            playerPolarity == null ||
            playerHealth == null ||
            playerHealth.IsDefeated)
        {
            return;
        }

        if (playerPolarity.CurrentPolarity != barrier.BarrierPolarity)
        {
            playerHealth.TryTakeDamage(contactDamage);
        }
    }
}