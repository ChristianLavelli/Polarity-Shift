using UnityEngine;

// Owns the idle scan heading, turning and waiting between directions.
public partial class EnemyTurretShooting
{
    private Quaternion scanHomeRotation;
    private Quaternion scanTargetRotation;
    private float scanHoldUntil;
    private bool scanInitialized;
    private bool scanHolding;
    private bool alarmScanActive;

    // Turns towards a random heading, then holds before choosing another.
    private void UpdateIdleScan(Transform pivot)
    {
        if (!scanInitialized)
        {
            scanHomeRotation = pivot.rotation;
            scanTargetRotation = pivot.rotation;
            scanHolding = true;
            scanHoldUntil = Time.time + GetScanHoldDuration();
            scanInitialized = true;
        }

        // Active scanning uses the same speed as smooth combat aiming, without holds.
        if (GeneralAlarm.IsActive)
        {
            if (!alarmScanActive)
            {
                alarmScanActive = true;
                ChooseAlarmHeading(pivot);
            }
            pivot.rotation = Quaternion.RotateTowards(
                pivot.rotation, scanTargetRotation, combatTurnSpeed * Time.deltaTime);
            if (Quaternion.Angle(pivot.rotation, scanTargetRotation) <= 0.1f)
                ChooseAlarmHeading(pivot);
            return;
        }

        if (alarmScanActive)
        {
            alarmScanActive = false;
            scanHolding = true;
            scanHoldUntil = Time.time + GetScanHoldDuration();
        }

        if (scanHolding)
        {
            if (Time.time < scanHoldUntil)
                return;

            float yaw = Random.Range(-scanHalfAngle, scanHalfAngle);

            scanTargetRotation =
                Quaternion.AngleAxis(yaw, Vector3.up) * scanHomeRotation;

            scanHolding = false;
        }

        pivot.rotation = Quaternion.RotateTowards(
            pivot.rotation,
            scanTargetRotation,
            scanTurnSpeed * Time.deltaTime);

        if (Quaternion.Angle(pivot.rotation, scanTargetRotation) > 0.1f)
            return;

        scanHolding = true;
        scanHoldUntil = Time.time + GetScanHoldDuration();
    }

    // Longer heading changes avoid tiny oscillations; alarm sweeps can cover all directions.
    private void ChooseAlarmHeading(Transform pivot)
    {
        float direction = Random.value < 0.5f ? -1f : 1f;
        float yaw = direction * Random.Range(90f, 160f);
        scanTargetRotation = Quaternion.AngleAxis(yaw, Vector3.up) * pivot.rotation;
    }

    // Keeps the maximum valid even when the Inspector's values are reversed.
    private float GetScanHoldDuration()
    {
        float minimum = Mathf.Max(0f, scanHoldMinimum);
        float maximum = Mathf.Max(minimum, scanHoldMaximum);

        return Random.Range(minimum, maximum);
    }
}