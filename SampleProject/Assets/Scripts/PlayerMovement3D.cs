using System;
using System.Numerics;
using Engine.Core;
// Input and Key need no using lines: every script gets them as global aliases.

// Attach to a player mesh. This starter controller uses a flat floor at the
// object's starting world Y; it does not query scene meshes for collisions.
[AddComponentMenu("Scripts/Player Movement 3D")]
[DisallowMultipleComponent]
public class PlayerMovement3D : MonoBehaviour
{
    [Header("Movement")]
    [Range(0f, 20f)] public float moveSpeed = 5f;
    [Range(1f, 4f)] public float sprintMultiplier = 1.7f;
    [Range(0f, 100f)] public float acceleration = 25f;
    [Range(0f, 100f)] public float deceleration = 30f;
    [Tooltip("Optional camera/transform: movement follows its horizontal facing. Leave empty for world-space WASD.")]
    public Transform movementReference;

    [Header("Facing")]
    public bool faceMovement = true;
    [Range(0f, 30f)] public float turnSharpness = 12f;

    [Header("Flat-floor jumping")]
    public bool allowJump = true;
    [Range(0f, 10f)] public float jumpHeight = 1.5f;
    [Range(0.1f, 80f)] public float gravity = 24f;

    private Vector3 _horizontalVelocity;
    private float _verticalVelocity;
    private float _floorY;
    public bool IsGrounded { get; private set; }

    void Start()
    {
        // Record the object's origin, not the bottom of its mesh. A capsule
        // placed at Y=1 returns to Y=1, keeping its feet on a floor at Y=0.
        _floorY = transform.position.Y;
        IsGrounded = true;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 forward = Vector3.UnitZ;
        if (movementReference != null)
        {
            forward = movementReference.forward;
            forward.Y = 0f;
            forward = forward.LengthSquared() > 0.0001f ? Vector3.Normalize(forward) : Vector3.UnitZ;
        }
        Vector3 right = Vector3.Cross(Vector3.UnitY, forward);
        Vector3 direction = right * Input.GetAxisRaw("Horizontal") + forward * Input.GetAxisRaw("Vertical");
        if (direction.LengthSquared() > 1f) direction = Vector3.Normalize(direction);

        float speed = MathF.Max(0f, moveSpeed);
        if (Input.GetKey(Key.ShiftLeft) || Input.GetKey(Key.ShiftRight)) speed *= MathF.Max(1f, sprintMultiplier);
        Vector3 targetVelocity = direction * speed;
        Vector3 change = targetVelocity - _horizontalVelocity;
        float maxChange = MathF.Max(0f, direction.LengthSquared() > 0f ? acceleration : deceleration) * dt;
        float distance = change.Length();
        _horizontalVelocity += distance > maxChange && distance > 0f ? change * (maxChange / distance) : change;

        if (faceMovement && direction.LengthSquared() > 0.0001f)
        {
            Quaternion targetRotation = Transform.LookRotation(direction, Vector3.UnitY);
            float blend = 1f - MathF.Exp(-MathF.Max(0f, turnSharpness) * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, blend);
        }

        float g = MathF.Max(0.1f, gravity);
        if (allowJump && IsGrounded && Input.GetKeyDown(Key.Space))
        {
            _verticalVelocity = MathF.Sqrt(2f * g * MathF.Max(0f, jumpHeight));
            IsGrounded = false;
        }

        Vector3 position = transform.position + _horizontalVelocity * dt;
        if (!IsGrounded || position.Y > _floorY)
        {
            // Integrate constant gravity analytically for consistent jump
            // height across frame rates (rather than Euler integration).
            position.Y += _verticalVelocity * dt - 0.5f * g * dt * dt;
            _verticalVelocity -= g * dt;
            IsGrounded = false;
        }
        if (position.Y <= _floorY)
        {
            position.Y = _floorY;
            _verticalVelocity = 0f;
            IsGrounded = true;
        }
        transform.position = position;
    }
}
