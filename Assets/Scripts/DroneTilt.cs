using UnityEngine;
using UnityEngine.InputSystem;

public class DroneTilt : MonoBehaviour
{
    [Header("Tilt Settings")]
    [SerializeField] private float maxTiltAngle = 30f; // increase visual tilt to match faster feel
    [SerializeField] private float tiltSensitivity = 1f;

    [Header("Smoothing")]
    [SerializeField] private float tiltSmoothing = 5f;
    [SerializeField] private float uprightSmoothing = 8f;

    [Header("References")]
    [SerializeField] private DroneMovement droneMovement;

    private Transform modelTransform;
    private Vector3 targetLocalEuler;
    private InputAction moveAction;

    void Awake()
    {
        modelTransform = transform;
        targetLocalEuler = modelTransform.localEulerAngles;

        // Resolve Move action from the linked DroneMovement
        if (droneMovement != null && droneMovement.InputActions != null)
        {
            var map = droneMovement.InputActions.FindActionMap("Drone") ?? droneMovement.InputActions.FindActionMap("Player");
            if (map != null)
            {
                moveAction = map.FindAction("Move") ?? map.FindAction("XZMove");
            }
        }
    }

    void Update()
    {
        UpdateTargetTilt();
        ApplySmoothTilt();
    }

    void UpdateTargetTilt()
    {
        bool grounded = droneMovement != null && droneMovement.IsGrounded();

        Vector2 input = Vector2.zero;
        if (moveAction != null)
        {
            input = moveAction.ReadValue<Vector2>();
        }

        if (grounded || input.sqrMagnitude < 0.001f)
        {
            targetLocalEuler = new Vector3(0f, 0f, 0f);
            return;
        }

        // Map input to pitch (X) and roll (Z)
        float pitch = Mathf.Clamp(input.y, -1f, 1f) * maxTiltAngle * tiltSensitivity;   // forward/back
        float roll = -Mathf.Clamp(input.x, -1f, 1f) * maxTiltAngle * tiltSensitivity;   // bank into turn

        // Keep local Y at 0 so the model's yaw follows the parent only
        targetLocalEuler = new Vector3(pitch, 0f, roll);
    }

    void ApplySmoothTilt()
    {
        float smoothing = targetLocalEuler.sqrMagnitude < 1f ? uprightSmoothing : tiltSmoothing;

        Vector3 current = modelTransform.localEulerAngles;
        float newPitch = Mathf.LerpAngle(current.x, targetLocalEuler.x, smoothing * Time.deltaTime);
        float newYaw = 0f; // keep local yaw zeroed
        float newRoll = Mathf.LerpAngle(current.z, targetLocalEuler.z, smoothing * Time.deltaTime);

        modelTransform.localEulerAngles = new Vector3(newPitch, newYaw, newRoll);
    }

    void OnDrawGizmosSelected()
    {
        // Visualize tilt forward direction
        Gizmos.color = Color.red;
        Vector3 forward = (transform.parent != null ? transform.parent.rotation : Quaternion.identity) * Quaternion.Euler(targetLocalEuler) * Vector3.forward;
        Gizmos.DrawRay(transform.position, forward * 2f);
    }
}