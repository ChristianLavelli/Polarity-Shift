using UnityEngine;

// Clears the scene's fog once the living Player steps inside the button's activation volume.
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
public class FogClearSwitch : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerHealth player;
    [SerializeField] private EncounterController encounter;
    [SerializeField] private GameObject fogRoot;
    [SerializeField] private GameObject outlineZonesRoot;
    [SerializeField] private FogOutlineController outlineController;

    [Header("Button")]
    [SerializeField] private Transform buttonCap;
    [SerializeField, Min(0f)] private float pressDistance = 0.04f;

    private CharacterController playerController;
    private BoxCollider activationVolume;
    private bool activated;

    // Validates the scene references and finds the activation volume on this object.
    private void Awake()
    {
        activationVolume = GetComponent<BoxCollider>();

        if (player == null ||
            !player.TryGetComponent(out playerController) ||
            activationVolume == null ||
            !activationVolume.isTrigger ||
            fogRoot == null ||
            outlineZonesRoot == null ||
            outlineController == null)
        {
            Debug.LogError(
                "Assign the switch references and add a BoxCollider with Is Trigger enabled.",
                this);

            enabled = false;
        }
    }

    // Checks the Player's feet after movement without depending on the model's pivot.
    private void LateUpdate()
    {
        if (activated ||
            Time.timeScale <= 0f ||
            GameSceneLoader.IsLoading ||
            player == null ||
            player.IsDefeated ||
            (encounter != null && encounter.HasEnded) ||
            !activationVolume.enabled ||
            !playerController.enabled ||
            !playerController.isGrounded)
        {
            return;
        }

        Bounds bounds = playerController.bounds;
        Vector3 feet = bounds.center;
        feet.y = bounds.min.y + 0.02f;

        Vector3 closest = activationVolume.ClosestPoint(feet);

        if ((closest - feet).sqrMagnitude > 0.0001f)
            return;

        Activate();
    }

    // Clears the visual fog and disables both the outline zones and their camera controller.
    private void Activate()
    {
        activated = true;

        if (buttonCap != null)
            buttonCap.localPosition -= Vector3.up * pressDistance;

        outlineController.enabled = false;
        outlineZonesRoot.SetActive(false);
        fogRoot.SetActive(false);
    }
}