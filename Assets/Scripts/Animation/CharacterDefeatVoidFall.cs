using System;
using UnityEngine;
using UnityEngine.AI;

// Lowers the unsupported defeated characters and hides the bodies that fall into the void.
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterDefeatAnimation))]
[DefaultExecutionOrder(200)]
public class CharacterDefeatVoidFall : MonoBehaviour
{
    [SerializeField] private EncounterController encounter;
    [SerializeField] private Animator characterAnimator;
    [SerializeField] private LayerMask groundMask = 1;

    [SerializeField, Min(0.1f)] private float gravity = 9f;
    [SerializeField, Min(0.01f)] private float supportTolerance = 0.08f;
    [SerializeField, Min(0.01f)] private float probeLift = 0.35f;
    [SerializeField, Min(0f)] private float landingClearance = 0.03f;
    [SerializeField, Min(1f)] private float maximumFallDistance = 8f;
    [SerializeField, Min(0.5f)] private float maximumFallDuration = 3f;

    private PlayerHealth playerHealth;
    private EnemyPolarityHealth enemyHealth;
    private NavMeshAgent agent;
    private Transform hips;
    private Renderer[] renderers;
    private Collider[] colliders;
    private RaycastHit[] groundHits = new RaycastHit[16];

    private bool watching;
    private bool fallingStarted;
    private float fallSpeed;
    private float fallElapsed;
    private float fallDistance;

    public bool IsFalling { get; private set; }

    // Caches the body geometry and optional navigation without changing a living actor.
    private void Awake()
    {
        TryGetComponent(out playerHealth);
        TryGetComponent(out enemyHealth);
        TryGetComponent(out agent);

        if (characterAnimator == null)
            characterAnimator = GetComponentInChildren<Animator>(true);

        if (characterAnimator != null && characterAnimator.isHuman)
            hips = characterAnimator.GetBoneTransform(HumanBodyBones.Hips);

        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
    }

    // Watches the defeat events from either kind of humanoid character.
    private void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.Defeated += HandlePlayerDefeated;

        if (enemyHealth != null)
            enemyHealth.Defeated += HandleEnemyDefeated;
    }

    // Starts checking the support after the Player's defeat animation is requested.
    private void HandlePlayerDefeated()
    {
        watching = true;
    }

    // Starts checking support after a Robot's defeat animation is requested.
    private void HandleEnemyDefeated(EnemyPolarityHealth enemy)
    {
        watching = true;
    }

    // Checks the animated body's support and continues the falls during the encounter results.
    private void LateUpdate()
    {
        if (!watching || GameSceneLoader.IsLoading)
            return;

        // Ordinary pause freezes the fall; an ended encounter allows its presentation.
        if (Time.timeScale <= 0f &&
            (encounter == null || !encounter.HasEnded))
        {
            return;
        }

        if (!TryGetBodyBounds(out Bounds bounds))
        {
            watching = false;
            IsFalling = false;
            return;
        }

        if (TryFindFloor(bounds, supportTolerance, out _))
        {
            IsFalling = false;
            fallSpeed = 0f;
            return;
        }

        BeginFall();

        float deltaTime = Time.unscaledDeltaTime;
        fallElapsed += deltaTime;
        fallSpeed += gravity * deltaTime;

        float distance = fallSpeed * deltaTime;

        // Sweeps down far enough to detect a lower platform before crossing it.
        if (TryFindFloor(bounds, distance, out float floorHeight))
        {
            distance = Mathf.Max(
                0f, bounds.min.y - floorHeight - landingClearance);

            MoveDown(distance);
            IsFalling = false;
            fallSpeed = 0f;
        }
        else
        {
            MoveDown(distance);
        }

        if (fallDistance >= maximumFallDistance ||
            fallElapsed >= maximumFallDuration)
        {
            HideBody();
        }
    }

    // Disables the body collisions and navigation once gravity takes over the corpse.
    private void BeginFall()
    {
        IsFalling = true;

        if (fallingStarted)
            return;

        fallingStarted = true;

        if (agent != null)
            agent.enabled = false;

        foreach (Collider bodyCollider in colliders)
        {
            if (bodyCollider != null)
                bodyCollider.enabled = false;
        }
    }

    // Measures the visible body meshes without including particle effects.
    private bool TryGetBodyBounds(out Bounds bounds)
    {
        bounds = default;
        bool found = false;

        foreach (Renderer bodyRenderer in renderers)
        {
            if (bodyRenderer == null || !bodyRenderer.enabled ||
                !bodyRenderer.gameObject.activeInHierarchy ||
                (bodyRenderer is not MeshRenderer &&
                 bodyRenderer is not SkinnedMeshRenderer))
            {
                continue;
            }

            if (!found)
            {
                bounds = bodyRenderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(bodyRenderer.bounds);
            }
        }

        return found;
    }

    // Looks below the hips' horizontal position at the visible body's lowest height.
    private bool TryFindFloor(
        Bounds bounds, float depth, out float floorHeight)
    {
        Vector3 centre = hips != null ? hips.position : bounds.center;

        Vector3 origin = new(
            centre.x,
            bounds.min.y + probeLift,
            centre.z);

        int count;

        while (true)
        {
            count = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                groundHits,
                probeLift + Mathf.Max(depth, supportTolerance),
                groundMask,
                QueryTriggerInteraction.Ignore);

            if (count < groundHits.Length)
                break;

            Array.Resize(ref groundHits, groundHits.Length * 2);
        }

        floorHeight = 0f;
        float nearestDistance = float.PositiveInfinity;
        bool found = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = groundHits[i];

            if (hit.collider == null ||
                hit.transform.IsChildOf(transform) ||
                hit.normal.y < 0.5f ||
                hit.distance >= nearestDistance)
            {
                continue;
            }

            nearestDistance = hit.distance;
            floorHeight = hit.point.y;
            found = true;
        }

        return found;
    }

    // Moves the entire defeated actor while leaving the bone animation intact.
    private void MoveDown(float distance)
    {
        transform.position += Vector3.down * distance;
        fallDistance += distance;
    }

    // Hides the presentation without destroying the health objects or encounter references.
    private void HideBody()
    {
        foreach (Renderer bodyRenderer in renderers)
        {
            if (bodyRenderer != null)
                bodyRenderer.enabled = false;
        }

        watching = false;
        IsFalling = false;
    }

    // Unsubscribes and prevents a disabled fall from holding up the result screen.
    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.Defeated -= HandlePlayerDefeated;

        if (enemyHealth != null)
            enemyHealth.Defeated -= HandleEnemyDefeated;

        watching = false;
        IsFalling = false;
    }
}