using UnityEngine;

public sealed class FinishGate : MonoBehaviour
{
    [SerializeField] private LevelController level;

    private void OnTriggerEnter(Collider other)
    {
        if (level != null && other.attachedRigidbody != null &&
            other.attachedRigidbody.TryGetComponent(out PilotMotor pilot) && level.IsPilot(pilot))
            level.TryFinish();
    }
}
