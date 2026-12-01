using UnityEngine;

// Coordinates the alarm's lifetime without storing or broadcasting the Player's position.
[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
public class GeneralAlarm : MonoBehaviour
{
    [SerializeField] private EncounterController encounter;
    [SerializeField, Min(0.1f)] private float clearAfterSeconds = 8f;
    private static GeneralAlarm instance;
    private bool active;
    private float lastSightingTime;

    public static bool IsActive => instance != null &&
        instance.isActiveAndEnabled && instance.active;
    public static int ClearVersion { get; private set; }

    // Supports repeated Play sessions when the domain reload is disabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        ClearVersion = 0;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogError("Use one GeneralAlarm in each gameplay scene.", this);
            enabled = false;
            return;
        }
        instance = this;
    }

    private void OnEnable()
    {
        if (instance == null) instance = this;
    }

    // Called only by a living, active enemy that has current visual contact.
    public static void ReportSighting()
    {
        ReportEvidence();
    }

    // Called once per wreck; does not reveal or update any Player position.
    public static void ReportWreckDiscovery()
    {
        ReportEvidence();
    }

    // Both kinds of evidence share the existing scaled countdown and end guards.
    private static void ReportEvidence()
    {
        if (instance == null || !instance.isActiveAndEnabled || Time.timeScale <= 0f)
            return;
        if (instance.encounter != null && instance.encounter.HasEnded) return;
        instance.lastSightingTime = Time.time;
        instance.active = true;
    }

    // Runs after AI sight reports, including the turrets' LateUpdate.
    private void LateUpdate()
    {
        if (encounter != null && encounter.HasEnded)
        {
            Clear();
            return;
        }
        if (!active || Time.timeScale <= 0f) return;
        if (Time.time - lastSightingTime >= clearAfterSeconds)
            Clear();
    }

    private void Clear()
    {
        if (!active) return;
        active = false;
        ClearVersion++;
    }

    private void OnDisable()
    {
        if (instance != this) return;
        Clear();
        instance = null;
    }
}