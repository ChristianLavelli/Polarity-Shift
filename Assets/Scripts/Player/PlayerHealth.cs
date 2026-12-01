using System;
using UnityEngine;

// Owns the player's health and prevents repeated damage during invulnerability.
public class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 5;
    [SerializeField, Min(0f)] private float invulnerabilityDuration = 0.75f;
    [SerializeField] private Behaviour[] disableOnDefeat;
    [SerializeField] private Animator playerAnimator;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsDefeated => CurrentHealth <= 0;

    public event Action<int, int> HealthChanged;
    public event Action Damaged;
    public event Action Defeated;

    private static readonly int MoveXHash =
    Animator.StringToHash("MoveX");

    private static readonly int MoveZHash =
        Animator.StringToHash("MoveZ");

    private static readonly int MoveSpeedHash =
        Animator.StringToHash("MoveSpeed");

    private static readonly int TurnHash =
        Animator.StringToHash("Turn");

    private float invulnerableUntil;

    // Initializes the health at the beginning of the scene.
    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    // Applies the damage only while alive and outside the protection window.
    public bool TryTakeDamage(int damage)
    {
        if (damage <= 0 ||
            IsDefeated ||
            Time.timeScale == 0f ||
            Time.time < invulnerableUntil)
        {
            return false;
        }

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        invulnerableUntil = Time.time + invulnerabilityDuration;

        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
        Damaged?.Invoke();

        if (IsDefeated)
        {
            HandleDefeat();
        }

        return true;
    }

    // Stops the player's controls and returns the locomotion parameters to rest.
    private void HandleDefeat()
    {
        foreach (Behaviour component in disableOnDefeat)
        {
            if (component != null)
            {
                component.enabled = false;
            }
        }

        if (playerAnimator != null)
        {
            playerAnimator.SetFloat(MoveXHash, 0f);
            playerAnimator.SetFloat(MoveZHash, 0f);
            playerAnimator.SetFloat(MoveSpeedHash, 0f);
            playerAnimator.SetFloat(TurnHash, 0f);
        }

        Defeated?.Invoke();
    }

    // Provides a temporary manual damage test throughout the component menu.
    [ContextMenu("Test / Take 1 Damage")]
    private void TestTakeDamage()
    {
        if (Application.isPlaying)
        {
            TryTakeDamage(1);
        }
    }
}