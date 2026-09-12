using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class DroneMovement : MonoBehaviour
{
    [Header("Input System")]
    public InputActionAsset InputActions;

    [Header("References")]
    public Rigidbody rb;
    [SerializeField] private DroneStateControls stateControls;
    [SerializeField] private Transform modelTransform;
    [SerializeField] private AdverseWeatherWindSystem windSystem;

    [Header("Speed Limits")]
    [SerializeField] public float maxHorizontalSpeed = 20f;
    [SerializeField] public float maxVerticalSpeed = 10f;
    [SerializeField] public float maxYawSpeed = 12f;

    [Header("Force/Torque Scales")]
    [SerializeField] public float horizontalAcceleration = 65f;
    [SerializeField] public float verticalAcceleration = 90f;
    [SerializeField] public float yawTorque = 140f;
    [SerializeField] public float tiltTorque = 45f; 

    [Header("Tilt Control")]
    [SerializeField] public float maxTiltAngleDegrees = 45f; 
    [SerializeField] public float tiltDamping = 5f;
    [SerializeField] public float maxTotalThrustAcceleration = 22f;

    [Header("Hover Assist")]
    [SerializeField] private bool enableHoverAssist = true;
    [SerializeField] private float verticalDamping = 3.2f; 
    [SerializeField] private float hoverMicroTurbulence = 0.0f; 
    [SerializeField] private float hoverDeadzone = 0.05f;

    [Header("Stabilization")]
    [SerializeField] private float speedThresholdForAutoLevel = 3f;
    [SerializeField] private float baseStabilization = 1.0f;
    [SerializeField] private float maxStabilizationRate = 5f;
    [SerializeField] private float angularBrake = 15f; 

    [Header("Misc")] 
    [SerializeField] public float brakeForce = 16f;

    private InputAction move;
    private InputAction throttle;
    private InputAction yaw;
    private InputAction pitch;

    private UnityEngine.Vector3 currentVelocity;
    private UnityEngine.Vector3 horizontalVelocity;
    private UnityEngine.Vector3 angularVel;
    private float currentHorizontalSpeed;
    private float lastHorizontalSpeed;
    private float fixedDt;
    private bool hasWind;
    private float desiredUpAcceleration; 

    private const float INPUT_DEADZONE = 0.01f;
    private const float VELOCITY_THRESHOLD = 0.1f;

    void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (stateControls == null) stateControls = GetComponent<DroneStateControls>();

        if (InputActions != null)
        {
            var map = InputActions.FindActionMap("Drone") ?? InputActions.FindActionMap("Player");
            if (map != null)
            {
                move = map.FindAction("Move") ?? map.FindAction("XZMove");
                throttle = map.FindAction("Throttle") ?? map.FindAction("YMove");
                yaw = map.FindAction("Yaw") ?? map.FindAction("YawRotate");
                pitch = map.FindAction("Pitch");
            }
        }

        hasWind = windSystem != null;
    }

    void OnEnable()
    {
        var map = InputActions?.FindActionMap("Drone") ?? InputActions?.FindActionMap("Player");
        map?.Enable();
    }

    void OnDisable()
    {
        var map = InputActions?.FindActionMap("Drone") ?? InputActions?.FindActionMap("Player");
        map?.Disable();
    }

    void Start()
    {
        rb.linearDamping = Mathf.Max(rb.linearDamping, 0.2f);
        rb.angularDamping = Mathf.Max(rb.angularDamping, 2f);
        rb.maxAngularVelocity = Mathf.Max(rb.maxAngularVelocity, 40f);

        rb.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        currentVelocity = rb.linearVelocity;
        horizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        lastHorizontalSpeed = horizontalVelocity.magnitude;
    }

    void FixedUpdate()
    {
        
        fixedDt = Time.fixedDeltaTime;

        currentVelocity = rb.linearVelocity;
        horizontalVelocity.x = currentVelocity.x;
        horizontalVelocity.y = 0f;
        horizontalVelocity.z = currentVelocity.z;
        currentHorizontalSpeed = horizontalVelocity.magnitude;
        angularVel = rb.angularVelocity;

        HandleVerticalMovement();
        HandleHorizontalMovement();
        HandleRotation();

        if (!IsGrounded() && hasWind)
        {
            rb.AddForce(windSystem.GetWindForceAtPosition(transform.position) / 10, ForceMode.Acceleration);
        }

        lastHorizontalSpeed = currentHorizontalSpeed;
        //patchiest fix in the world
        var e = rb.rotation.eulerAngles;
        rb.MoveRotation(Quaternion.Euler(0f, e.y, 0f));
    }

    private void HandleHorizontalMovement()
    {

        Vector2 input = move != null ? move.ReadValue<Vector2>() : Vector2.zero;
        float inputMag = input.sqrMagnitude;

        Vector3 horizontalDirection = transform.right * input.x + transform.forward * input.y;

        horizontalDirection.y = 0f;

        if(horizontalDirection.sqrMagnitude > 0.001f)
        {
            Vector3 desiredVelocity = horizontalDirection.normalized * maxHorizontalSpeed * Mathf.Clamp01(input.magnitude);
            Vector3 velocityError = desiredVelocity - horizontalVelocity;

            velocityError.y = 0f;

            Vector3 accel = Vector3.ClampMagnitude(velocityError / Time.fixedDeltaTime, horizontalAcceleration);
            rb.AddForce(accel, ForceMode.Acceleration);
        }


        if (inputMag < INPUT_DEADZONE * INPUT_DEADZONE && currentHorizontalSpeed > VELOCITY_THRESHOLD)
        {
            Vector3 horizVelDir = horizontalVelocity.normalized;
            rb.AddForce(-horizVelDir * brakeForce, ForceMode.Acceleration);
        }

        // bool grounded = IsGrounded();

        // Vector3 localInput = new Vector3(input.x, 0f, input.y);
        // float targetPitchDeg = Mathf.Clamp(localInput.z, -1f, 1f) * maxTiltAngleDegrees;
        // float targetRollDeg = -Mathf.Clamp(localInput.x, -1f, 1f) * maxTiltAngleDegrees;
        // Quaternion virtualTilt = Quaternion.Euler(targetPitchDeg, 0f, targetRollDeg);

        // Vector3 thrustDir = grounded ? Vector3.up : transform.rotation * virtualTilt * Vector3.up;
        // thrustDir.Normalize();

        // float cosUp = Mathf.Clamp01(Vector3.Dot(thrustDir, Vector3.up));
        // float thrustAccel = (desiredUpAcceleration > 0f ? desiredUpAcceleration : 0f) / Mathf.Max(0.1f, cosUp);
        // thrustAccel = Mathf.Clamp(thrustAccel, 0f, maxTotalThrustAcceleration);

        // rb.AddForce(thrustDir * thrustAccel, ForceMode.Acceleration);
    }

    private void HandleVerticalMovement()
    {

        float throttleInput = throttle != null? throttle.ReadValue<float>() : 0f;

        Debug.Log($"Throttle: {throttleInput}, Grounded: {IsGrounded()}");

        float verticalSpeed = Vector3.Dot(currentVelocity, Vector3.up);

        if (Math.Abs(throttleInput) < hoverDeadzone)
        {
            if (!enableHoverAssist)
            {
                desiredUpAcceleration = 0f;
                return;
            }

            throttleInput = 0f;
        }

        float targetVerticalSpeed = throttleInput * maxVerticalSpeed;
        float verticalSpeedError = targetVerticalSpeed - verticalSpeed;

        float requiredThrust = Physics.gravity.magnitude + verticalSpeedError * verticalDamping;

        desiredUpAcceleration = Mathf.Clamp(requiredThrust, 0f, maxTotalThrustAcceleration);

        rb.AddForce(Vector3.up * desiredUpAcceleration, ForceMode.Acceleration);
    }

    private void HandleRotation()
    {
        if (yaw == null) return;

        float yawInput = yaw.ReadValue<float>();
        float yawAbs = Mathf.Abs(yawInput);

        if (yawAbs < INPUT_DEADZONE)
        {
            if (Mathf.Abs(angularVel.y) > 0.1f)
            {
                float brake = -angularVel.y * angularBrake;
                rb.AddTorque(0f, brake, 0f, ForceMode.Force);
            }
        }
        else
        {
            if (Mathf.Abs(angularVel.y) < maxYawSpeed)
            {
                float tq = yawInput * yawTorque;
                rb.AddTorque(0f, tq, 0f, ForceMode.Force);
            }
        }

        if (pitch != null)
        {
            float pitchIn = pitch.ReadValue<float>();
            if (Mathf.Abs(pitchIn) > INPUT_DEADZONE)
            {
                rb.AddTorque(pitchIn * tiltTorque, 0f, 0f, ForceMode.Force);
            }
        }
    }

    private void HandleAutoLevelStabilization() { }

    public bool IsGrounded()
    {
        return stateControls != null && stateControls.isGrounded;
    }

    public void ResetXZRotations()
    {
        Vector3 e = transform.eulerAngles;
        transform.rotation = Quaternion.Euler(0f, e.y, 0f);
    }
}