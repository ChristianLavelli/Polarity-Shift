using UnityEngine;
using UnityEngine.UI;

// Displays the available charges brightly and the spent charges as faded batteries.
public class PlayerBatteryView : MonoBehaviour
{
    [SerializeField] private PlayerWeaponBattery battery;
    [SerializeField] private Image[] icons;
    [SerializeField] private Color chargedColour = Color.white;
    [SerializeField, Range(0f, 1f)] private float depletedAlpha = 0.25f;

    private void OnEnable()
    {
        if (battery != null)
            battery.ChargesChanged += Refresh;

        RefreshCurrentCharges();
    }

    // Reads the initialized values after every scene object's Awake has completed.
    private void Start()
    {
        RefreshCurrentCharges();
    }

    private void OnDisable()
    {
        if (battery != null)
            battery.ChargesChanged -= Refresh;
    }

    private void RefreshCurrentCharges()
    {
        if (battery != null)
            Refresh(battery.CurrentCharges, battery.Capacity);
    }

    // Keeps the spent icons visible so the reserve's total capacity remains clear.
    private void Refresh(int currentCharges, int capacity)
    {
        if (icons == null)
            return;

        for (int i = 0; i < icons.Length; i++)
        {
            Image icon = icons[i];

            if (icon == null)
                continue;

            icon.enabled = i < capacity;

            if (!icon.enabled)
                continue;

            Color colour = chargedColour;

            if (i >= currentCharges)
                colour.a *= depletedAlpha;

            icon.color = colour;
        }
    }
}