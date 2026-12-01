using UnityEngine;
using UnityEngine.UI;

// Displays the remaining health as bright hearts and lost health as faded hearts.
public class PlayerHealthView : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;

    [Tooltip("Assign the heart Images in order, from left to right.")]
    [SerializeField] private Image[] hearts;

    [SerializeField] private Color normalColour = Color.white;
    [SerializeField] private Color damageColour = Color.red;
    [SerializeField, Range(0f, 1f)] private float depletedAlpha = 0.25f;
    [SerializeField, Min(0f)] private float flashDuration = 0.2f;

    private int displayedHealth;
    private int displayedMaximum;
    private float flashRemaining;

    // Subscribes whenever the HUD becomes active.
    private void OnEnable()
    {
        flashRemaining = 0f;

        if (playerHealth != null)
        {
            playerHealth.HealthChanged += Refresh;
            playerHealth.Damaged += ShowDamage;
        }

        RefreshCurrentHealth();
    }

    // Refreshes again after every scene object's Awake has initialized.
    private void Start()
    {
        RefreshCurrentHealth();
    }

    // Updates the colours only while the temporary damage highlight is running.
    private void Update()
    {
        if (flashRemaining <= 0f)
            return;

        flashRemaining = Mathf.Max(
            0f, flashRemaining - Time.deltaTime);

        UpdateHearts();
    }

    // Removes the subscriptions so reopening the HUD cannot duplicate callbacks.
    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.HealthChanged -= Refresh;
            playerHealth.Damaged -= ShowDamage;
        }

        flashRemaining = 0f;
    }

    // Reads the current health when the HUD initially appears or is reopened.
    private void RefreshCurrentHealth()
    {
        if (playerHealth != null)
        {
            Refresh(
                playerHealth.CurrentHealth,
                playerHealth.MaxHealth);
        }
    }

    // Stores the latest values without modifying the player's health.
    private void Refresh(int currentHealth, int maxHealth)
    {
        displayedMaximum = Mathf.Max(0, maxHealth);
        displayedHealth = Mathf.Clamp(
            currentHealth, 0, displayedMaximum);

        UpdateHearts();
    }

    // Highlights the remaining hearts after an accepted damage event.
    private void ShowDamage()
    {
        flashRemaining = flashDuration;
        UpdateHearts();
    }

    // Keeps the depleted hearts visible instead of removing their HUD positions.
    private void UpdateHearts()
    {
        if (hearts == null)
            return;

        for (int i = 0; i < hearts.Length; i++)
        {
            Image heart = hearts[i];

            if (heart == null)
                continue;

            heart.enabled = i < displayedMaximum;

            if (!heart.enabled)
                continue;

            bool filled = i < displayedHealth;

            Color colour = filled && flashRemaining > 0f
                ? damageColour
                : normalColour;

            if (!filled)
                colour.a *= depletedAlpha;

            heart.color = colour;
        }
    }
}