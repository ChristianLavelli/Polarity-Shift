using UnityEngine;

// Routes the enemies' impacts and defeat to an emitter outside of the enemies' hierarchy.
[RequireComponent(typeof(EnemyPolarityHealth))]
public class EnemyHealthSoundFeedback : MonoBehaviour
{
    private EnemyPolarityHealth health;

    private void Awake()
    {
        health = GetComponent<EnemyPolarityHealth>();
    }

    private void OnEnable()
    {
        health.Damaged += HandleDamaged;
        health.ShotBlocked += HandleBlocked;
        health.Defeated += HandleDefeated;
    }

    private void OnDisable()
    {
        health.Damaged -= HandleDamaged;
        health.ShotBlocked -= HandleBlocked;
        health.Defeated -= HandleDefeated;
    }

    private void HandleDamaged()
    {
        if (CombatSoundPlayer.Instance != null)
            CombatSoundPlayer.Instance.PlayEnemyDamage();
    }

    private void HandleBlocked()
    {
        if (CombatSoundPlayer.Instance != null)
            CombatSoundPlayer.Instance.PlayBlockedHit();
    }

    private void HandleDefeated(EnemyPolarityHealth enemy)
    {
        if (CombatSoundPlayer.Instance != null)
            CombatSoundPlayer.Instance.PlayEnemyDefeat();
    }
}
