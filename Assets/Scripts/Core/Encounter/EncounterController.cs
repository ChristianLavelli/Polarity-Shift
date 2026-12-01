using System;
using System.Collections.Generic;
using UnityEngine;

// Locks the outcome once and waits for the defeat presentations before the result UI.
public class EncounterController : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private EnemyPolarityHealth[] enemies;
    [SerializeField, Min(0f)] private float victoryPresentationDelay = 1.4f;
    [SerializeField, Min(0f)] private float defeatPresentationDelay = 0.35f;
    [SerializeField] private bool requireFinalObjective;

    private readonly HashSet<EnemyPolarityHealth> remainingEnemies = new();
    private readonly List<CharacterDefeatAnimation> enemyAnimations = new();
    private readonly List<DroneDefeatFall> droneFalls = new();
    private readonly List<CharacterDefeatVoidFall> bodyFalls = new();
    private CharacterDefeatAnimation playerAnimation;
    private PlayerStealthAnimation playerStealthAnimation;
    private PlayerMelee playerMelee;
    private bool awaitingResult;
    private bool initialized;
    private float presentationRemaining;

    public bool HasEnded { get; private set; }
    public bool PlayerWon { get; private set; }
    public bool ResultReady { get; private set; }
    public int RemainingEnemies => remainingEnemies.Count;

    public event Action OutcomeDecided;
    public event Action<bool> EncounterEnded;

    // Unlocks the final objective after the combat and its pending presentations have finished.
    public bool CanCompleteFinalObjective =>
        isActiveAndEnabled && initialized && requireFinalObjective &&
        !HasEnded && Time.timeScale > 0f && !GameSceneLoader.IsLoading &&
        playerHealth != null && !playerHealth.IsDefeated &&
        remainingEnemies.Count == 0 && !HasUnfinishedPresentation();

    // Registers the living enemies and caches the optional presentation components.
    private void Start()
    {
        if (playerHealth == null || enemies == null || enemies.Length == 0)
        {
            Debug.LogError("Assign the Player Health and encounter enemies.", this);
            return;
        }

        playerHealth.TryGetComponent(out playerStealthAnimation);
        playerHealth.TryGetComponent(out playerMelee);

        playerAnimation = playerHealth.GetComponent<CharacterDefeatAnimation>();
        playerHealth.Defeated += HandlePlayerDefeated;

        if (playerHealth.TryGetComponent(out CharacterDefeatVoidFall playerFall))
            bodyFalls.Add(playerFall);

        foreach (EnemyPolarityHealth enemy in enemies)
        {
            if (enemy == null) continue;
            if (enemy.TryGetComponent(out CharacterDefeatAnimation animation))
            {
                enemyAnimations.Add(animation);
            }

            if (enemy.TryGetComponent(out DroneDefeatFall fall))
            {
                droneFalls.Add(fall);
            }

            if (!enemy.IsDefeated && remainingEnemies.Add(enemy))
                enemy.Defeated += HandleEnemyDefeated;

            if (enemy.TryGetComponent(out CharacterDefeatVoidFall bodyFall))
                bodyFalls.Add(bodyFall);
        }

        initialized = true;

        if (playerHealth.IsDefeated)
            EndEncounter(false);
        else if (remainingEnemies.Count == 0 && !requireFinalObjective)
            EndEncounter(true);
    }

    // Both victory and defeat wait for the actual pending animations and falls.
    private void Update()
    {
        if (!awaitingResult) return;
        presentationRemaining -= Time.unscaledDeltaTime;
        if (presentationRemaining <= 0f && !HasUnfinishedPresentation())
            PublishResult();
    }

    // Removes the defeated enemies and optionally waits for the final objective.
    private void HandleEnemyDefeated(EnemyPolarityHealth enemy)
    {
        if (HasEnded || !remainingEnemies.Remove(enemy))
            return;

        enemy.Defeated -= HandleEnemyDefeated;

        if (remainingEnemies.Count == 0 && !requireFinalObjective)
            EndEncounter(true);
    }

    // Uses the existing victory flow only after the unlocked objective is completed.
    public bool TryCompleteFinalObjective()
    {
        if (!CanCompleteFinalObjective)
            return false;

        EndEncounter(true);
        return true;
    }


    private void HandlePlayerDefeated()
    {
        EndEncounter(false);
    }

    // Resolves falling into the void through the existing defeat presentation and UI.
    public bool TryReportPlayerFall()
    {
        if (!isActiveAndEnabled || !initialized || HasEnded)
            return false;

        EndEncounter(false);
        return true;
    }

    // Freezes the dangerous gameplay immediately while the unscaled presentation continues.
    private void EndEncounter(bool playerWon)
    {
        if (HasEnded) return;
        HasEnded = true;
        PlayerWon = playerWon;
        Time.timeScale = 0f;
        awaitingResult = true;
        presentationRemaining = playerWon
            ? victoryPresentationDelay : defeatPresentationDelay;

        // Separates the immediate gameplay cleanup from the delayed result display.
        OutcomeDecided?.Invoke();
    }

    private bool HasUnfinishedPresentation()
    {
        if (playerMelee != null &&
            playerMelee.isActiveAndEnabled && playerMelee.IsPlaying)
        {
            return true;
        }

        if (playerStealthAnimation != null &&
            playerStealthAnimation.isActiveAndEnabled &&
            playerStealthAnimation.IsPlaying)
            return true;

        if (playerAnimation != null &&
            playerAnimation.isActiveAndEnabled && playerAnimation.IsPlaying)
            return true;

        foreach (CharacterDefeatAnimation animation in enemyAnimations)
        {
            if (animation != null &&
                animation.isActiveAndEnabled && animation.IsPlaying)
                return true;
        }

        foreach (DroneDefeatFall fall in droneFalls)
        {
            if (fall != null && fall.isActiveAndEnabled && fall.IsFalling)
                return true;
        }

        foreach (CharacterDefeatVoidFall bodyFall in bodyFalls)
        {
            if (bodyFall != null &&
                bodyFall.isActiveAndEnabled && bodyFall.IsFalling)
            {
                return true;
            }
        }

        return false;
    }

    // The result listeners see a completed presentation, not merely a locked outcome.
    private void PublishResult()
    {
        if (ResultReady) return;
        awaitingResult = false;
        ResultReady = true;
        EncounterEnded?.Invoke(PlayerWon);
    }

    private void OnDestroy()
    {
        if (playerHealth != null)
            playerHealth.Defeated -= HandlePlayerDefeated;
        foreach (EnemyPolarityHealth enemy in remainingEnemies)
        {
            if (enemy != null) enemy.Defeated -= HandleEnemyDefeated;
        }
        if (HasEnded) Time.timeScale = 1f;
    }
}