using UnityEngine;
using UnityEngine.UI;

// Displays the player's current polarity as a coloured plus or minus.
public class PlayerPolarityHUD : MonoBehaviour
{
    [SerializeField] private PlayerPolarity playerPolarity;
    [SerializeField] private Image horizontalBar;
    [SerializeField] private Image verticalBar;

    [SerializeField]
    private Color positiveColour =
        new Color32(255, 149, 0, 255);

    [SerializeField]
    private Color negativeColour =
        new Color32(0, 217, 255, 255);

    // Listens for polarity changes and refreshes when the HUD is enabled.
    private void OnEnable()
    {
        if (playerPolarity != null)
        {
            playerPolarity.PolarityChanged += Refresh;
            Refresh(playerPolarity.CurrentPolarity);
        }
    }

    // Refreshes after all of the scene's objects have initialized their starting state.
    private void Start()
    {
        if (playerPolarity != null)
        {
            Refresh(playerPolarity.CurrentPolarity);
        }
    }

    // Releases the subscription when the HUD is disabled.
    private void OnDisable()
    {
        if (playerPolarity != null)
        {
            playerPolarity.PolarityChanged -= Refresh;
        }
    }

    // Updates the symbol and colour together.
    private void Refresh(Polarity polarity)
    {
        bool isPositive = polarity == Polarity.Positive;
        Color colour = isPositive ? positiveColour : negativeColour;

        if (horizontalBar != null)
        {
            horizontalBar.color = colour;
        }

        if (verticalBar != null)
        {
            verticalBar.color = colour;
            verticalBar.gameObject.SetActive(isPositive);
        }
    }
}