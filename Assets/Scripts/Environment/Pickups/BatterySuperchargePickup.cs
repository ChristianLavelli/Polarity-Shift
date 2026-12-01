using UnityEngine;

// Refills the assigned Player's battery and grants a temporary supercharge on contact.
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
public class BatterySuperchargePickup : MonoBehaviour
{
    [SerializeField] private PlayerWeaponBattery playerBattery;
    [SerializeField, Min(0.1f)] private float superchargeDuration = 8f;

    private bool collected;

    // Checks that this pickup has a target battery and an active trigger collider.
    private void Awake()
    {
        BoxCollider volume = GetComponent<BoxCollider>();

        if (playerBattery == null ||
            volume == null ||
            !volume.enabled ||
            !volume.isTrigger)
        {
            Debug.LogError(
                "Assign Player Battery and enable Is Trigger on the pickup collider.",
                this);

            enabled = false;
        }
    }

    // Collects the item when the assigned Player enters its trigger.
    private void OnTriggerEnter(Collider other)
    {
        TryCollect(other);
    }

    // Retries when collection becomes available while the Player remains inside.
    private void OnTriggerStay(Collider other)
    {
        TryCollect(other);
    }

    // Consumes the collectible only after the battery accepts its effect.
    private void TryCollect(Collider other)
    {
        if (collected || playerBattery == null)
            return;

        if (other.GetComponentInParent<PlayerWeaponBattery>() != playerBattery)
            return;

        if (!playerBattery.TryActivateSupercharge(superchargeDuration))
            return;

        collected = true;
        gameObject.SetActive(false);
    }
}