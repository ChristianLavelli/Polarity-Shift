using UnityEngine;
using UnityEngine.AI;

// Stops combat and collisions while keeping the defeated enemy visible.
[RequireComponent(typeof(EnemyPolarityHealth))]
public class EnemyDefeatController : MonoBehaviour
{
    [SerializeField] private Behaviour[] disableOnDefeat;

    private EnemyPolarityHealth health;
    private NavMeshAgent agent;
    private bool handled;

    // Caches the health and the optional navigation component.
    private void Awake()
    {
        health = GetComponent<EnemyPolarityHealth>();
        TryGetComponent(out agent);
    }

    private void OnEnable()
    {
        health.Defeated += HandleDefeated;
    }

    private void OnDisable()
    {
        health.Defeated -= HandleDefeated;
    }

    // Releases the behaviour owned resources before disabling the navigation.
    private void HandleDefeated(EnemyPolarityHealth enemy)
    {
        if (handled)
        {
            return;
        }

        handled = true;

        if (disableOnDefeat != null)
        {
            foreach (Behaviour component in disableOnDefeat)
            {
                if (component != null &&
                    component != this &&
                    component != health)
                {
                    component.enabled = false;
                }
            }
        }

        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }

            agent.enabled = false;
        }

        foreach (Collider collider in GetComponentsInChildren<Collider>(true))
        {
            collider.enabled = false;
        }
    }
}