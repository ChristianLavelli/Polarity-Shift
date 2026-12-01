using UnityEngine;

// Controls the passage through a barrier according to the player's polarity.
[RequireComponent(typeof(BoxCollider))]
public class PolarityBarrier : MonoBehaviour
{
    [SerializeField] private Polarity barrierPolarity = Polarity.Positive;
    [SerializeField] private PlayerPolarity playerPolarity;
    [SerializeField] private CharacterController playerController;

    private BoxCollider barrierCollider;
    private bool ignoringPlayer;
    public Polarity BarrierPolarity => barrierPolarity;

    // Caches the barrier's solid collider.
    private void Awake()
    {
        barrierCollider = GetComponent<BoxCollider>();
    }

    // Responds immediately when the player switches polarity.
    private void OnEnable()
    {
        if (playerPolarity != null)
        {
            playerPolarity.PolarityChanged += HandlePolarityChanged;
        }
    }

    // Applies the starting polarity after the scene's initialization.
    private void Start()
    {
        RefreshCollision();
    }

    // Restores blocking once a mismatched player has finished exiting.
    private void Update()
    {
        RefreshCollision();
    }

    // Refreshes the passage when the player's polarity changes.
    private void HandlePolarityChanged(Polarity polarity)
    {
        RefreshCollision();
    }

    // Allows matching polarity and safely delays blocking during overlap.
    private void RefreshCollision()
    {
        if (playerPolarity == null ||
            playerController == null ||
            !playerController.enabled ||
            !barrierCollider.enabled)
        {
            return;
        }

        bool matches =
            playerPolarity.CurrentPolarity == barrierPolarity;

        bool finishingExit =
            ignoringPlayer && IsPlayerOverlapping();

        SetIgnoringPlayer(matches || finishingExit);
    }

    // Uses conservative bounds with a small margin to avoid early reblocking.
    private bool IsPlayerOverlapping()
    {
        Bounds barrierBounds = barrierCollider.bounds;

        barrierBounds.Expand(
            playerController.skinWidth * 2f + 0.02f);

        return barrierBounds.Intersects(playerController.bounds);
    }

    // Changes only this barrier's collision pair with the player.
    private void SetIgnoringPlayer(bool shouldIgnore)
    {
        if (ignoringPlayer == shouldIgnore)
        {
            return;
        }

        Physics.IgnoreCollision(
            barrierCollider,
            playerController,
            shouldIgnore);

        ignoringPlayer = shouldIgnore;
    }

    // Removes the subscriptions and restores the collision when this script is disabled.
    private void OnDisable()
    {
        if (playerPolarity != null)
        {
            playerPolarity.PolarityChanged -= HandlePolarityChanged;
        }

        if (barrierCollider != null &&
            playerController != null &&
            ignoringPlayer)
        {
            Physics.IgnoreCollision(
                barrierCollider,
                playerController,
                false);
        }

        ignoringPlayer = false;
    }
}