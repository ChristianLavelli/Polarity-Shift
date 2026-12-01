using UnityEngine;
using UnityEngine.Animations.Rigging;

// Blends a shooting rig without changing the character's locomotion controller.
internal static class RobotArmPose
{
    // Applies the same raise and lower timing used by the original behaviour.
    internal static void Blend(
        Rig shootingRig,
        bool raised,
        float raiseDuration,
        float lowerDuration)
    {
        if (shootingRig == null)
        {
            return;
        }

        float duration = raised ? raiseDuration : lowerDuration;

        shootingRig.weight = Mathf.MoveTowards(
            shootingRig.weight,
            raised ? 1f : 0f,
            Time.deltaTime / Mathf.Max(0.01f, duration));
    }
}