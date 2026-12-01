using UnityEngine;

// Stores the first view completion separately from the destination of the current viewing.
public static class IntroPlayback
{
    private const string SeenKey = "PolarityShift.IntroSeen";
    public static bool HasSeen => PlayerPrefs.GetInt(SeenKey, 0) == 1;
    public static string Destination { get; private set; }

    // Clears the pending destination when entering Play Mode, including when the domain reload is disabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => Destination = null;

    // Remembers where this viewing should end and restores the previous destination if loading fails.
    public static bool Begin(string introScene, string destination)
    {
        if (GameSceneLoader.IsLoading) return false;
        string previous = Destination;
        Destination = destination;
        if (GameSceneLoader.Load(introScene)) return true;
        Destination = previous;
        return false;
    }

    // Loads the viewing destination and saves the completion only after the scene load has started successfully.
    public static bool Finish(string fallbackDestination)
    {
        string destination = string.IsNullOrWhiteSpace(Destination)
            ? fallbackDestination : Destination;
        if (!GameSceneLoader.Load(destination)) return false;
        PlayerPrefs.SetInt(SeenKey, 1);
        PlayerPrefs.Save();
        Destination = null;
        return true;
    }
}