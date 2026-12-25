using UnityEngine;

public sealed class FollowCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 14f, -12f);
    [SerializeField] private float lookAhead = 4f;

    private void LateUpdate()
    {
        if (target == null)
            return;
        transform.position = target.position + offset;
        transform.LookAt(target.position + Vector3.forward * lookAhead);
    }
}
