using System;
using UnityEngine;

// Lowers a defeated drone until its visible geometry reaches the floor.
[RequireComponent(typeof(EnemyPolarityHealth))]
public class DroneDefeatFall : MonoBehaviour
{
    [SerializeField] private LayerMask groundMask = 1;
    [SerializeField, Min(0.1f)] private float gravity = 9f;
    [SerializeField, Min(0f)] private float landingClearance = 0.03f;

    public bool IsFalling { get; private set; }

    private EnemyPolarityHealth health;
    private float remainingDistance;
    private float fallSpeed;
    private RaycastHit[] groundHits = new RaycastHit[16];

    private void Awake()
    {
        health = GetComponent<EnemyPolarityHealth>();
    }

    private void OnEnable()
    {
        health.Defeated += HandleDefeated;
    }

    private void OnDisable()
    {
        health.Defeated -= HandleDefeated;
        IsFalling = false;
    }

    // Calculates the descent from the visible mesh bounds, excluding the particle renderers.
    private void HandleDefeated(EnemyPolarityHealth enemy)
    {
        Bounds bounds = new(transform.position, Vector3.zero);
        bool foundRenderer = false;

        foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
        {
            if (renderer is not MeshRenderer and not SkinnedMeshRenderer)
                continue;
            if (!renderer.enabled) continue;

            if (!foundRenderer)
            {
                bounds = renderer.bounds;
                foundRenderer = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        if (!foundRenderer) return;

        Vector3 origin = new(
            bounds.center.x,
            bounds.min.y + 0.15f,
            bounds.center.z);

        float groundHeight = transform.position.y;
        float closestDistance = float.PositiveInfinity;
        int count = FindGroundHits(origin);

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = groundHits[i];
            if (hit.transform.IsChildOf(transform) ||
                hit.normal.y < 0.5f ||
                hit.distance >= closestDistance)
            {
                continue;
            }

            closestDistance = hit.distance;
            groundHeight = hit.point.y;
        }

        remainingDistance = Mathf.Max(
            0f, bounds.min.y - groundHeight - landingClearance);
        fallSpeed = 0f;
        IsFalling = remainingDistance > 0.001f;
    }

    // Reuses storage. A full buffer must be expanded and queried again because
    // a truncated result is not guaranteed to contain the nearest valid floor.
    private int FindGroundHits(Vector3 origin)
    {
        while (true)
        {
            int count = Physics.RaycastNonAlloc(
                origin, Vector3.down, groundHits, 10f,
                groundMask, QueryTriggerInteraction.Ignore);

            if (count < groundHits.Length) return count;
            Array.Resize(ref groundHits, groundHits.Length * 2);
        }
    }

    // Continues the descent while the gameplay is frozen for the result's presentation.
    private void Update()
    {
        if (!IsFalling) return;
        fallSpeed += gravity * Time.unscaledDeltaTime;
        float distance = Mathf.Min(
            remainingDistance, fallSpeed * Time.unscaledDeltaTime);
        transform.position += Vector3.down * distance;
        remainingDistance -= distance;
        if (remainingDistance <= 0.001f) IsFalling = false;
    }
}