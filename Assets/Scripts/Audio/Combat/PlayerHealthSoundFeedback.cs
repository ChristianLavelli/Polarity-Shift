using UnityEngine;

// Plays the accepted nonfatal player damage.
[RequireComponent(typeof(PlayerHealth))]
public class PlayerHealthSoundFeedback : MonoBehaviour
{
    private PlayerHealth health;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
    }

    private void OnEnable()
    {
        health.Damaged += HandleDamaged;
    }

    private void OnDisable()
    {
        health.Damaged -= HandleDamaged;
    }

    // The fatal damage waits for the result panel.
    private void HandleDamaged()
    {
        if (!health.IsDefeated && CombatSoundPlayer.Instance != null)
        {
            CombatSoundPlayer.Instance.PlayPlayerDamage();
        }
    }
}