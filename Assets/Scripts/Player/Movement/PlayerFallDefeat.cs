using UnityEngine;

// Ends the encounter when the Player falls below the level's lowest safe height.
[DisallowMultipleComponent]
public class PlayerFallDefeat : MonoBehaviour
{
    [SerializeField] private EncounterController encounter;
    [SerializeField] private float defeatHeight = -12f;

    // Validates the encounter's reference before monitoring the Player.
    private void Awake()
    {
        if (encounter != null)
            return;

        Debug.LogError("Assign the scene EncounterController.", this);
        enabled = false;
    }

    // Uses a fixed world height so jumping or climbing cannot move the defeat threshold.
    private void Update()
    {
        if (Time.timeScale <= 0f ||
            GameSceneLoader.IsLoading ||
            encounter.HasEnded)
        {
            return;
        }

        if (transform.position.y <= defeatHeight)
            encounter.TryReportPlayerFall();
    }
}