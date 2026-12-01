using UnityEngine;

// Reports an actual Character Controller collisions to damaging barriers.
[RequireComponent(typeof(CharacterController))]
public class PlayerBarrierContact : MonoBehaviour
{
    // Checks whether the contacted collider belongs to a damaging barrier.
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider.TryGetComponent(
            out PolarityBarrierDamage barrierDamage))
        {
            barrierDamage.TryContactDamage();
        }
    }
}