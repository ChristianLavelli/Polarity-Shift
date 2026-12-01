using UnityEngine;

// Temporarily disables only components that were enabled when the action began.
internal sealed class StealthBehaviourLock
{
    private readonly Behaviour[] behaviours;
    private readonly bool[] enabledBefore;
    private bool locked;

    internal StealthBehaviourLock(Behaviour[] behaviours)
    {
        this.behaviours = behaviours;
        enabledBefore = new bool[behaviours.Length];
    }

    internal void Lock()
    {
        if (locked) return;
        locked = true;
        for (int i = 0; i < behaviours.Length; i++)
        {
            Behaviour component = behaviours[i];
            enabledBefore[i] = component != null && component.enabled;
            if (enabledBefore[i]) component.enabled = false;
        }
    }

    internal void Release(bool restore)
    {
        if (!locked) return;
        locked = false;
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (restore && enabledBefore[i] && behaviours[i] != null)
                behaviours[i].enabled = true;
            enabledBefore[i] = false;
        }
    }
}
