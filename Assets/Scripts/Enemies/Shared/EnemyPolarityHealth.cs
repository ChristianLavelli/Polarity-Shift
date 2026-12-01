using System;
using UnityEngine;

// Receives opposite polarity shots, polarity independent melee attacks and validated stealth defeats.
public class EnemyPolarityHealth : MonoBehaviour
{
    [SerializeField] private Polarity enemyPolarity = Polarity.Positive;
    [SerializeField, Min(1)] private int maxHealth = 3;

    [SerializeField] private Renderer coreRenderer;
    [SerializeField] private Material positiveMaterial;
    [SerializeField] private Material negativeMaterial;
    [SerializeField] private Material damagedMaterial;
    [SerializeField] private Material blockedMaterial;
    [SerializeField, Min(0f)] private float flashDuration = 0.12f;

    private int currentHealth;
    private Material normalMaterial;
    private float flashRemaining;
    private bool defeated;

    public int CurrentHealth => currentHealth;
    public Polarity CurrentPolarity => enemyPolarity;
    public bool IsAlerted { get; private set; }
    public bool IsDefeated => defeated;
    public Renderer CoreRenderer => coreRenderer;

    public event Action Damaged;
    public event Action ShotBlocked;
    public event Action<EnemyPolarityHealth> Defeated;

    // Initializes health and the core's normal polarity colour.
    private void Awake()
    {
        currentHealth = maxHealth;
        normalMaterial = enemyPolarity == Polarity.Positive
            ? positiveMaterial
            : negativeMaterial;
        SetMaterial(normalMaterial);
    }

    // Restores the polarity colour after temporary hit feedback.
    private void Update()
    {
        if (defeated || flashRemaining <= 0f) return;
        flashRemaining -= Time.deltaTime;
        if (flashRemaining <= 0f) SetMaterial(normalMaterial);
    }

    // Emits one appropriate feedback event for each accepted hit.
    public void ReceiveShot(Polarity shotPolarity, int damage)
    {
        if (defeated || damage <= 0) return;
        IsAlerted = true;

        if (shotPolarity == enemyPolarity)
        {
            Flash(blockedMaterial);
            ShotBlocked?.Invoke();
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - damage);
        if (currentHealth == 0)
        {
            CompleteDefeat();
            return;
        }

        Flash(damagedMaterial);
        Damaged?.Invoke();
    }

    // Applies the normal melee damage regardless of polarity through the existing feedback events.
    public bool TryReceiveMeleeDamage(int damage)
    {
        if (!isActiveAndEnabled || defeated || damage <= 0 ||
            Time.timeScale <= 0f)
        {
            return false;
        }

        IsAlerted = true;
        currentHealth = Mathf.Max(0, currentHealth - damage);

        if (currentHealth == 0)
        {
            CompleteDefeat();
            return true;
        }

        Flash(damagedMaterial);
        Damaged?.Invoke();
        return true;
    }

    // Called only after the interaction has validated range, awareness and access.
    public bool TryStealthDefeat()
    {
        if (defeated || Time.timeScale == 0f) return false;
        CompleteDefeat();
        return true;
    }

    // Resolves all fatal hits through the existing sound, wreck and encounter events.
    private void CompleteDefeat()
    {
        if (defeated) return;
        currentHealth = 0;
        defeated = true;
        flashRemaining = 0f;
        Defeated?.Invoke(this);
    }

    // Displays a short flash without changing the enemy's actual polarity.
    private void Flash(Material material)
    {
        SetMaterial(material);
        flashRemaining = flashDuration;
    }

    // Uses shared materials without creating per enemy material instances.
    private void SetMaterial(Material material)
    {
        if (coreRenderer != null && material != null)
            coreRenderer.sharedMaterial = material;
    }
}