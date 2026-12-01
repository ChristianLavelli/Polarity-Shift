using UnityEngine;

// Damages the player on contact only when their polarity differs.
[RequireComponent(typeof(CapsuleCollider))]
[RequireComponent(typeof(EnemyPolarityHealth))]
public class DroneContactDamage : MonoBehaviour
{
    [SerializeField] private PlayerPolarity playerPolarity;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private CharacterController playerController;
    [SerializeField] private LayerMask playerLayer;

    [SerializeField, Min(1)] private int contactDamage = 1;
    [SerializeField, Min(0f)] private float contactMargin = 0.03f;

    private readonly Collider[] contacts = new Collider[8];

    private CapsuleCollider bodyCollider;
    private EnemyPolarityHealth enemyHealth;

    // Caches the drone's body and polarity.
    private void Awake()
    {
        bodyCollider = GetComponent<CapsuleCollider>();
        enemyHealth = GetComponent<EnemyPolarityHealth>();
    }

    // Checks the upright capsule after movement, including a small contact margin.
    private void LateUpdate()
    {
        if (Time.timeScale == 0f ||
            playerPolarity == null ||
            playerHealth == null ||
            playerController == null ||
            !playerController.enabled ||
            playerHealth.IsDefeated ||
            enemyHealth.IsDefeated ||
            !bodyCollider.enabled ||
            playerPolarity.CurrentPolarity == enemyHealth.CurrentPolarity)
        {
            return;
        }

        Vector3 centre = transform.TransformPoint(bodyCollider.center);

        float radius = bodyCollider.radius;
        float halfSegment = Mathf.Max(
            0f,
            bodyCollider.height * 0.5f - radius);

        Vector3 top = centre + Vector3.up * halfSegment;
        Vector3 bottom = centre - Vector3.up * halfSegment;

        int count = Physics.OverlapCapsuleNonAlloc(
            bottom,
            top,
            radius + contactMargin,
            contacts,
            playerLayer,
            QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            if (contacts[i] == playerController)
            {
                playerHealth.TryTakeDamage(contactDamage);
                return;
            }
        }
    }
}