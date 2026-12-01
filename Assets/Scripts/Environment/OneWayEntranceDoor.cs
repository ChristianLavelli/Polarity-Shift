using UnityEngine;

// Opens from either side and closes when the Player moves away from the doorway.
public class OneWayEntranceDoor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform doorwayCentre;
    [SerializeField] private Transform leftPanel;
    [SerializeField] private Transform rightPanel;
    [SerializeField] private BoxCollider blockingCollider;

    [Header("Opening")]
    [SerializeField, Min(0.1f)] private float openingDistance = 2f;
    [SerializeField, Min(0.1f)] private float maximumHeightDifference = 2f;
    [SerializeField, Min(0.01f)] private float slideDistance = 0.7f;
    [SerializeField, Min(0.01f)] private float slideDuration = 0.6f;

    [Header("Closing")]
    [SerializeField, Min(0.1f)] private float closingDistance = 3f;
    [SerializeField, Min(0f)] private float clearanceMargin = 0.2f;

    private Vector3 leftClosedPosition;
    private Vector3 rightClosedPosition;
    private Bounds closedDoorBounds;
    private CharacterController playerController;
    private PlayerHealth playerHealth;

    private float openingAmount;
    private bool wantsOpen;

    // Validates the references and records the closed panels and doorway clearance.
    private void Awake()
    {
        if (player == null ||
            doorwayCentre == null ||
            leftPanel == null ||
            rightPanel == null ||
            blockingCollider == null)
        {
            Debug.LogError(
                "Assign Player, Doorway Centre, both panels and Blocking Collider.",
                this);

            enabled = false;
            return;
        }

        leftClosedPosition = leftPanel.localPosition;
        rightClosedPosition = rightPanel.localPosition;

        player.TryGetComponent(out playerController);
        player.TryGetComponent(out playerHealth);

        blockingCollider.enabled = true;
        closedDoorBounds = blockingCollider.bounds;
        closedDoorBounds.Expand(clearanceMargin * 2f);
    }

    // Updates proximity and panel movement while respecting pause, loading and defeat.
    private void Update()
    {
        if (Time.timeScale <= 0f ||
            GameSceneLoader.IsLoading ||
            player == null ||
            (playerHealth != null && playerHealth.IsDefeated))
        {
            return;
        }

        UpdateOpeningRequest();

        openingAmount = Mathf.MoveTowards(
            openingAmount,
            wantsOpen ? 1f : 0f,
            Time.deltaTime / Mathf.Max(0.01f, slideDuration));

        ApplyPanelPositions();

        // Restores the barrier only when the panels have fully closed.
        blockingCollider.enabled = !wantsOpen && openingAmount <= 0f;
    }

    // Uses separate opening and closing distances to avoid repeated direction changes.
    private void UpdateOpeningRequest()
    {
        Vector3 offset = player.position - doorwayCentre.position;
        Vector3 horizontalOffset = Vector3.ProjectOnPlane(offset, Vector3.up);

        float distanceSquared = horizontalOffset.sqrMagnitude;
        bool withinHeight =
            Mathf.Abs(offset.y) <= maximumHeightDifference;

        float effectiveClosingDistance = Mathf.Max(
            closingDistance, openingDistance + 0.25f);

        // Keeps the panels open whenever the Player occupies the doorway.
        if (!PlayerHasClearedDoor())
        {
            wantsOpen = true;
        }
        else if (withinHeight &&
            distanceSquared <= openingDistance * openingDistance)
        {
            wantsOpen = true;
        }
        else if (!withinHeight ||
            distanceSquared >=
                effectiveClosingDistance * effectiveClosingDistance)
        {
            wantsOpen = false;
        }
    }

    // Checks the Player's full controller bounds before allowing the door to close.
    private bool PlayerHasClearedDoor()
    {
        if (playerController != null &&
            playerController.enabled &&
            playerController.gameObject.activeInHierarchy)
        {
            return !closedDoorBounds.Intersects(playerController.bounds);
        }

        return !closedDoorBounds.Contains(player.position);
    }

    // Slides the panels in their shared parent's local coordinate space.
    private void ApplyPanelPositions()
    {
        Vector3 displacement =
            Vector3.right * (slideDistance * openingAmount);

        leftPanel.localPosition = leftClosedPosition - displacement;
        rightPanel.localPosition = rightClosedPosition + displacement;
    }
}