using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Shares one load guard and restores gameplay time when the new scene is ready.
internal static class GameSceneLoader
{
    internal static bool IsLoading { get; private set; }
    private static float previousTimeScale;

    // Also clears static state when entering Play Mode with domain reload disabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        IsLoading = false;
        Time.timeScale = 1f;
        ShowCursor();
    }

    // Rejects invalid destinations before changing pause state or starting a load.
    internal static bool Load(string sceneName)
    {
        if (IsLoading) return false;
        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Cannot load scene '{sceneName}'. Check its name and the active Build Profile's Scene List.");
            return false;
        }

        previousTimeScale = Time.timeScale;
        IsLoading = true;
        Time.timeScale = 0f;
        ShowCursor();
        SceneManager.sceneLoaded += HandleSceneLoaded;

        try
        {
            if (SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single) == null)
                throw new InvalidOperationException($"Scene loading did not start: {sceneName}");
            return true;
        }
        catch (Exception exception)
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            IsLoading = false;
            Time.timeScale = previousTimeScale;
            Debug.LogException(exception);
            return false;
        }
    }

    // Runs before Start in the new scene, so a new encounter can then freeze normally.
    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        IsLoading = false;
        Time.timeScale = 1f;
        ShowCursor();
    }

    internal static void ShowCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}