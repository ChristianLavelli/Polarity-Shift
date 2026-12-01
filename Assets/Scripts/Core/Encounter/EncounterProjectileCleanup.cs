using UnityEngine;

// Returns the remaining shots to their pools as soon as the outcome is decided.
[RequireComponent(typeof(EncounterController))]
public class EncounterProjectileCleanup : MonoBehaviour
{
    private EncounterController encounter;
    private bool cleared;

    private void Awake()
    {
        encounter = GetComponent<EncounterController>();
    }

    private void OnEnable()
    {
        encounter.OutcomeDecided += ClearProjectiles;
        if (encounter.HasEnded) ClearProjectiles();
    }

    private void OnDisable()
    {
        encounter.OutcomeDecided -= ClearProjectiles;
    }

    // The one off snapshot is safe to iterate while the entries deactivate themselves.
    private void ClearProjectiles()
    {
        if (cleared) return;
        cleared = true;

        PolarityProjectile[] projectiles =
            FindObjectsByType<PolarityProjectile>(FindObjectsSortMode.None);

        foreach (PolarityProjectile projectile in projectiles)
        {
            if (projectile != null) projectile.Despawn();
        }
    }
}
