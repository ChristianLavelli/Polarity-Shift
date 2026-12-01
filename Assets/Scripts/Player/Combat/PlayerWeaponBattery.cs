using System;
using UnityEngine;

// Owns the rechargeable shot reserve and an optional temporary unlimited energy buff.
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerHealth))]
public class PlayerWeaponBattery : MonoBehaviour
{
    [SerializeField] private EncounterController encounter;
    [SerializeField, Min(1)] private int capacity = 6;
    [SerializeField, Min(0.1f)] private float rechargeDelay = 2f;
    [SerializeField, Min(0.05f)] private float rechargeInterval = 0.5f;

    private PlayerHealth health;
    private float rechargeRemaining;
    private float superchargeRemaining;

    public int CurrentCharges { get; private set; }
    public int Capacity => capacity;

    public bool IsSupercharged =>
        isActiveAndEnabled && superchargeRemaining > 0f;

    public float SuperchargeRemaining => superchargeRemaining;

    public bool HasCharge =>
        isActiveAndEnabled && (IsSupercharged || CurrentCharges > 0);

    public event Action<int, int> ChargesChanged;

    // Initializes once; enabling the component never refills the reserve.
    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
        CurrentCharges = capacity;
        rechargeRemaining = rechargeDelay;
        superchargeRemaining = 0f;
    }

    // Pauses the energy updates with gameplay and stops them after the defeat or encounter end.
    private bool CanOperate()
    {
        return isActiveAndEnabled &&
            Time.timeScale > 0f &&
            !GameSceneLoader.IsLoading &&
            health != null &&
            !health.IsDefeated &&
            (encounter == null || !encounter.HasEnded);
    }

    // Counts down supercharge or performs the original delayed recharge.
    private void Update()
    {
        if (!CanOperate())
            return;

        if (superchargeRemaining > 0f)
        {
            superchargeRemaining = Mathf.Max(
                0f, superchargeRemaining - Time.deltaTime);
            return;
        }

        if (CurrentCharges >= capacity)
            return;

        rechargeRemaining -= Time.deltaTime;

        while (rechargeRemaining <= 0f && CurrentCharges < capacity)
        {
            CurrentCharges++;
            rechargeRemaining += Mathf.Max(0.05f, rechargeInterval);

            ChargesChanged?.Invoke(CurrentCharges, capacity);
        }
    }

    // Refills the spent charges and refreshes the buff without stacking its duration.
    public bool TryActivateSupercharge(float duration)
    {
        if (!CanOperate() || duration <= 0f)
            return false;

        CurrentCharges = capacity;
        rechargeRemaining = Mathf.Max(0.1f, rechargeDelay);
        superchargeRemaining = duration;

        ChargesChanged?.Invoke(CurrentCharges, capacity);
        return true;
    }

    // Spends the energy only after firing checks, unless the supercharge is currently active.
    public bool TryConsumeCharge()
    {
        if (!CanOperate())
            return false;

        if (IsSupercharged)
            return true;

        if (CurrentCharges <= 0)
            return false;

        CurrentCharges--;
        rechargeRemaining = Mathf.Max(0.1f, rechargeDelay);

        ChargesChanged?.Invoke(CurrentCharges, capacity);
        return true;
    }
}