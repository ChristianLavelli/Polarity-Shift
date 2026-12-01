using UnityEngine;

// Plays the victory or the player defeat once when the delayed result panel appears.
[RequireComponent(typeof(EncounterController))]
public class EncounterSoundFeedback : MonoBehaviour
{
    private EncounterController encounter;
    private bool resultPlayed;

    private void Awake()
    {
        encounter = GetComponent<EncounterController>();
    }

    private void OnEnable()
    {
        encounter.EncounterEnded += HandleEnded;
        if (encounter.ResultReady) HandleEnded(encounter.PlayerWon);
    }

    // Handles the results published before this component's Start.
    private void Start()
    {
        if (encounter.ResultReady) HandleEnded(encounter.PlayerWon);
    }

    private void OnDisable()
    {
        encounter.EncounterEnded -= HandleEnded;
    }

    private void HandleEnded(bool playerWon)
    {
        if (resultPlayed || CombatSoundPlayer.Instance == null) return;
        resultPlayed = true;

        if (playerWon)
            CombatSoundPlayer.Instance.PlayVictory();
        else
            CombatSoundPlayer.Instance.PlayPlayerDefeat();
    }
}