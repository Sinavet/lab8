using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public sealed class PilotMotor : MonoBehaviour
{
    [SerializeField] private LevelController level;
    [SerializeField] private TrackSettings settings;
    private Rigidbody body;
    private Vector2 move;
    private int tapSteps;
    private const float MinimumPressSeconds = 0.2f;

    public event Action BarrierHit;

    public float Speed
    {
        get
        {
            Vector3 velocity = body != null ? body.linearVelocity : Vector3.zero;
            return new Vector2(velocity.x, velocity.z).magnitude;
        }
    }

    private void Awake() => body = GetComponent<Rigidbody>();
    private void Update()
    {
        if (level == null || !level.CanMove)
        {
            move = Vector2.zero;
            tapSteps = 0;
            return;
        }

        Vector2 held = ReadMoveInput();
        Vector2 pressed = ReadMoveInput(true);
        if (pressed != Vector2.zero)
        {
            move = held == Vector2.zero ? pressed : held;
            tapSteps = Mathf.RoundToInt(MinimumPressSeconds / Time.fixedDeltaTime);
        }
        else if (held != Vector2.zero || tapSteps == 0)
        {
            move = held;
        }
    }

    private void FixedUpdate()
    {
        if (level != null && level.CanMove)
        {
            ApplyMovement(move);
            if (tapSteps > 0) tapSteps--;
        }
    }

    public static Vector2 ReadMoveInput() => ReadMoveInput(false);

    private static Vector2 ReadMoveInput(bool pressedThisFrame)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return Vector2.zero;

        float x = 0f;
        float z = 0f;
        bool Active(UnityEngine.InputSystem.Controls.KeyControl key) =>
            pressedThisFrame ? key.wasPressedThisFrame : key.isPressed;
        if (Active(keyboard.aKey) || Active(keyboard.leftArrowKey)) x--;
        if (Active(keyboard.dKey) || Active(keyboard.rightArrowKey)) x++;
        if (Active(keyboard.sKey) || Active(keyboard.downArrowKey)) z--;
        if (Active(keyboard.wKey) || Active(keyboard.upArrowKey)) z++;
        return Vector2.ClampMagnitude(new Vector2(x, z), 1f);
    }

    private void ApplyMovement(Vector2 direction)
    {
        Vector3 target = new Vector3(direction.x, 0f, direction.y) * settings.maximumSpeed;
        Vector3 current = body.linearVelocity;
        current.y = 0f;
        Vector3 force = Vector3.ClampMagnitude((target - current) / Time.fixedDeltaTime, settings.acceleration);
        body.AddForce(force, ForceMode.Acceleration);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (level != null && level.CanMove && collision.collider.GetComponentInParent<Barrier>() != null)
            BarrierHit?.Invoke();
    }

    public void StopMotion()
    {
        move = Vector2.zero;
        tapSteps = 0;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }
}
