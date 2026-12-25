using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PauseDemo : MonoBehaviour
{
    private bool paused;

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            paused = !paused;
            Time.timeScale = paused ? 0f : 1f;
        }
        transform.Rotate(0f, 30f * Time.deltaTime, 0f, Space.World);
    }

    private void OnDisable() => Time.timeScale = 1f;

    private void OnGUI() =>
        GUI.Label(new Rect(16, 16, 310, 40), paused ? "Пауза. Пробел: продолжить" : "Пробел: поставить на паузу");
}
