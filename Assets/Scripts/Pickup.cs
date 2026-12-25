using UnityEngine;

public sealed class Pickup : MonoBehaviour
{
    [SerializeField, Min(1)] private int id = 1;
    [SerializeField] private LevelController level;
    private bool taken;

    private void OnTriggerEnter(Collider other)
    {
        if (taken || level == null || other.attachedRigidbody == null)
            return;

        if (other.attachedRigidbody.TryGetComponent(out PilotMotor pilot) &&
            level.TryCollect(pilot, id, transform.position))
        {
            taken = true;
            gameObject.SetActive(false);
        }
    }
}
