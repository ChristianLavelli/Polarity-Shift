using TMPro;
using UnityEngine;

// Displays the remaining supercharge time without owning a separate countdown.
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasGroup))]
[RequireComponent(typeof(TextMeshProUGUI))]
public class PlayerSuperchargeView : MonoBehaviour
{
    [SerializeField] private PlayerWeaponBattery battery;
    [SerializeField] private EncounterController encounter;

    private PlayerHealth health;
    private TMP_Text label;
    private CanvasGroup group;
    private int displayedTenths = -1;

    // Caches the text and Player health and prevents the label from intercepting input.
    private void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
        group = GetComponent<CanvasGroup>();

        if (battery == null || !battery.TryGetComponent(out health))
        {
            Debug.LogError("Assign the Player Weapon Battery.", this);
            group.alpha = 0f;
            enabled = false;
            return;
        }

        label.raycastTarget = false;
        group.interactable = false;
        group.blocksRaycasts = false;
        group.alpha = 0f;
    }

    // Reads the actual battery timer after gameplay updates, including during pause.
    private void LateUpdate()
    {
        bool visible =
            battery != null && battery.IsSupercharged &&
            health != null && !health.IsDefeated &&
            !GameSceneLoader.IsLoading &&
            (encounter == null || !encounter.HasEnded);

        group.alpha = visible ? 1f : 0f;

        if (!visible)
        {
            displayedTenths = -1;
            return;
        }

        int tenths = Mathf.CeilToInt(battery.SuperchargeRemaining * 10f);

        if (tenths == displayedTenths)
            return;

        displayedTenths = tenths;
        label.SetText("SUPERCHARGE {0:1}s", tenths / 10f);
    }

    // Hides the countdown immediately when its UI object is disabled.
    private void OnDisable()
    {
        if (group != null)
            group.alpha = 0f;

        displayedTenths = -1;
    }
}