using UnityEngine;

// Displays the polarity above the player and keeps the symbol facing the camera.
public class PlayerPolarityIndicator : MonoBehaviour
{
    [SerializeField] private PlayerPolarity playerPolarity;
    [SerializeField] private Renderer coreRenderer;
    [SerializeField] private GameObject verticalBar;
    [SerializeField] private Material positiveMaterial;
    [SerializeField] private Material negativeMaterial;
    [SerializeField] private Camera gameplayCamera;

    // Finds the references that can be resolved from the scene's hierarchy.
    private void Awake()
    {
        if (playerPolarity == null)
        {
            playerPolarity = GetComponentInParent<PlayerPolarity>();
        }

        if (gameplayCamera == null)
        {
            gameplayCamera = Camera.main;
        }
    }

    // Subscribes to the polarity changes while the indicator is active.
    private void OnEnable()
    {
        if (playerPolarity != null)
        {
            playerPolarity.PolarityChanged += Refresh;
        }
    }

    // Displays the initial state after all Awake methods have been completed.
    private void Start()
    {
        if (playerPolarity != null)
        {
            Refresh(playerPolarity.CurrentPolarity);
        }
    }

    // Keeps the indicator readable as the player turns.
    private void LateUpdate()
    {
        if (gameplayCamera != null)
        {
            transform.rotation = gameplayCamera.transform.rotation;
        }

        if (playerPolarity != null)
        {
            Refresh(playerPolarity.CurrentPolarity);
        }
    }

    // Removes the subscription when the indicator is disabled or destroyed.
    private void OnDisable()
    {
        if (playerPolarity != null)
        {
            playerPolarity.PolarityChanged -= Refresh;
        }
    }

    // Updates the colour and toggles the vertical stroke of the plus symbol.
    private void Refresh(Polarity polarity)
    {
        bool isPositive = polarity == Polarity.Positive;

        Material targetMaterial = isPositive
            ? positiveMaterial
            : negativeMaterial;

        if (coreRenderer != null &&
            coreRenderer.sharedMaterial != targetMaterial)
        {
            coreRenderer.sharedMaterial = targetMaterial;
        }

        if (verticalBar != null &&
            verticalBar.activeSelf != isPositive)
        {
            verticalBar.SetActive(isPositive);
        }
    }
}