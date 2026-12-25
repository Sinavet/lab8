using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public sealed class ForceDemo : MonoBehaviour
{
    private Rigidbody body;
    private bool apply;

    private void Awake() => body = GetComponent<Rigidbody>();
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            apply = true;
    }

    private void FixedUpdate()
    {
        if (!apply) return;
        apply = false;
        body.AddForce(Vector3.forward * 3f, ForceMode.VelocityChange);
    }

    private void OnGUI() => GUI.Label(new Rect(16, 16, 310, 40), "Пробел: приложить импульс к кубу");
}
