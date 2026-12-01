using UnityEngine;

// Plays a dedicated particle aura while the living Player has an active supercharge.
[DisallowMultipleComponent]
[RequireComponent(typeof(ParticleSystem))]
public class PlayerSuperchargeEffect : MonoBehaviour
{
    [SerializeField] private PlayerWeaponBattery battery;
    [SerializeField] private EncounterController encounter;

    private PlayerHealth health;
    private ParticleSystem effect;
    private bool showing;

    // Configures the effect to follow the gameplay time and starts with no visible particles.
    private void Awake()
    {
        effect = GetComponent<ParticleSystem>();

        ParticleSystem[] systems =
            GetComponentsInChildren<ParticleSystem>(true);

        foreach (ParticleSystem system in systems)
        {
            ParticleSystem.MainModule main = system.main;
            main.useUnscaledTime = false;
            main.playOnAwake = false;
        }

        effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        if (battery == null || !battery.TryGetComponent(out health))
        {
            Debug.LogError("Assign the Player Weapon Battery.", this);
            enabled = false;
        }
    }

    // Changes the playback only when the buff's visible state changes.
    private void LateUpdate()
    {
        bool shouldShow =
            battery != null && battery.IsSupercharged &&
            health != null && !health.IsDefeated &&
            !GameSceneLoader.IsLoading &&
            (encounter == null || !encounter.HasEnded);

        if (shouldShow == showing)
            return;

        showing = shouldShow;

        if (showing)
            effect.Play(true);
        else
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    // Clears the particles immediately if the effect or the Player is disabled.
    private void OnDisable()
    {
        if (effect != null)
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        showing = false;
    }
}