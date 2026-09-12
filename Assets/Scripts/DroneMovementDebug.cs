using UnityEngine;

public class DroneMovementDebug : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private DroneMovement droneMovement;

    [Header("Debug Settings")]
    [SerializeField] private bool showDebugGUI = true;
    [SerializeField] private bool logToConsole = false;
    [SerializeField] private float logInterval = 0.5f; // Log every 0.5 seconds

    private Vector3 lastVelocity;
    private Vector3 lastHorizontalVelocity;
    private float lastHorizontalSpeed;
    private float lastLogTime;

    // Force tracking
    private Vector3 lastThrustForce;
    private Vector3 lastWindForce;
    private Vector3 lastBrakeForce;
    private Vector3 netAcceleration;
    private Vector3 horizontalAcceleration;
    
    // Thrust analysis
    private float calculatedThrustAccel;
    private float calculatedHorizontalThrustAccel;
    private float calculatedVerticalThrustAccel;
    private float tiltAngle;
    private float desiredUpAccel;

    void Start()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (droneMovement == null) droneMovement = GetComponent<DroneMovement>();

        lastVelocity = rb.linearVelocity;
        lastHorizontalVelocity = new Vector3(lastVelocity.x, 0f, lastVelocity.z);
        lastHorizontalSpeed = lastHorizontalVelocity.magnitude;
    }

    void FixedUpdate()
    {
        Vector3 currentVelocity = rb.linearVelocity;
        Vector3 currentHorizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        float currentHorizontalSpeed = currentHorizontalVelocity.magnitude;

        // Calculate acceleration from velocity change
        Vector3 velocityDelta = currentVelocity - lastVelocity;
        netAcceleration = velocityDelta / Time.fixedDeltaTime;
        horizontalAcceleration = new Vector3(netAcceleration.x, 0f, netAcceleration.z);

        // Calculate net force (F = ma)
        Vector3 netForce = netAcceleration * rb.mass;
        Vector3 horizontalNetForce = new Vector3(netForce.x, 0f, netForce.z);

        // Calculate theoretical thrust values
        CalculateThrustAnalysis();

        // Check for speed constraints
        float speedChange = currentHorizontalSpeed - lastHorizontalSpeed;
        bool isSpeedCapped = Mathf.Abs(speedChange) < 0.01f && currentHorizontalSpeed > 0.1f;

        if (Time.time - lastLogTime >= logInterval && logToConsole)
        {
            Debug.Log($"[DroneDebug] Horizontal Speed: {currentHorizontalSpeed:F2} m/s | " +
                     $"Speed Change: {speedChange:F4} m/s | " +
                     $"Horizontal Accel: {horizontalAcceleration.magnitude:F2} m/s² | " +
                     $"Horizontal Net Force: {horizontalNetForce.magnitude:F2} N | " +
                     $"Is Capped: {isSpeedCapped} | " +
                     $"Linear Damping: {rb.linearDamping} | " +
                     $"Mass: {rb.mass} | " +
                     $"Tilt Angle: {tiltAngle:F1}° | " +
                     $"Theoretical Max Speed: {calculatedHorizontalThrustAccel / rb.linearDamping:F2} m/s");
        }

        lastVelocity = currentVelocity;
        lastHorizontalVelocity = currentHorizontalVelocity;
        lastHorizontalSpeed = currentHorizontalSpeed;
        lastLogTime = Time.time;
    }

    void OnGUI()
    {
        if (!showDebugGUI) return;

        Vector3 currentVelocity = rb.linearVelocity;
        Vector3 currentHorizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        float currentHorizontalSpeed = currentHorizontalVelocity.magnitude;
        Vector3 horizontalNetForce = new Vector3(netAcceleration.x * rb.mass, 0f, netAcceleration.z * rb.mass);

        GUIStyle style = new GUIStyle();
        style.fontSize = 14;
        style.normal.textColor = Color.white;
        style.fontStyle = FontStyle.Bold;

        float yPos = 10f;
        float lineHeight = 20f;

        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"=== DRONE MOVEMENT DEBUG ===", style);
        yPos += lineHeight;

        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Horizontal Speed: {currentHorizontalSpeed:F3} m/s");
        yPos += lineHeight;

        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Max Horizontal Speed (set): {(droneMovement != null ? droneMovement.maxHorizontalSpeed.ToString("F1") : "N/A")} m/s");
        yPos += lineHeight;

        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Horizontal Velocity: ({currentHorizontalVelocity.x:F2}, {currentHorizontalVelocity.z:F2})");
        yPos += lineHeight;

        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Horizontal Acceleration: {horizontalAcceleration.magnitude:F3} m/s²");
        yPos += lineHeight;

        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Horizontal Net Force: {horizontalNetForce.magnitude:F3} N");
        yPos += lineHeight;

        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Linear Damping: {rb.linearDamping}");
        yPos += lineHeight;

        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Mass: {rb.mass}");
        yPos += lineHeight;

        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Max Total Thrust Accel: {(droneMovement != null ? droneMovement.maxTotalThrustAcceleration.ToString("F1") : "N/A")} m/s²");
        yPos += lineHeight;

        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Max Tilt Angle: {(droneMovement != null ? droneMovement.maxTiltAngleDegrees.ToString("F1") : "N/A")}°");
        yPos += lineHeight;

        // Check if speed is being constrained
        float speedChange = currentHorizontalSpeed - lastHorizontalSpeed;
        bool isSpeedCapped = Mathf.Abs(speedChange) < 0.01f && currentHorizontalSpeed > 0.1f;
        
        Color capColor = isSpeedCapped ? Color.red : Color.green;
        style.normal.textColor = capColor;
        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Speed Change: {speedChange:F4} m/s | Capped: {isSpeedCapped}", style);
        yPos += lineHeight;

        // Calculate expected max speed from damping
        if (horizontalAcceleration.magnitude > 0.01f)
        {
            float expectedMaxSpeed = horizontalAcceleration.magnitude / rb.linearDamping;
            style.normal.textColor = Color.yellow;
            GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Expected Max Speed (from damping): {expectedMaxSpeed:F3} m/s", style);
            yPos += lineHeight;
        }

        // Show velocity components
        yPos += lineHeight;
        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"--- Velocity Components ---");
        yPos += lineHeight;
        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"X: {currentVelocity.x:F3} m/s");
        yPos += lineHeight;
        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Y: {currentVelocity.y:F3} m/s");
        yPos += lineHeight;
        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Z: {currentVelocity.z:F3} m/s");

        // Thrust analysis
        yPos += lineHeight;
        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"--- Thrust Analysis ---");
        yPos += lineHeight;
        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Desired Up Accel: {desiredUpAccel:F3} m/s²");
        yPos += lineHeight;
        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Tilt Angle: {tiltAngle:F2}°");
        yPos += lineHeight;
        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Calculated Thrust Accel: {calculatedThrustAccel:F3} m/s²");
        yPos += lineHeight;
        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Horizontal Thrust Component: {calculatedHorizontalThrustAccel:F3} m/s²");
        yPos += lineHeight;
        GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Vertical Thrust Component: {calculatedVerticalThrustAccel:F3} m/s²");
        yPos += lineHeight;
        
        // Expected max speed calculation
        if (calculatedHorizontalThrustAccel > 0.01f)
        {
            float expectedMaxSpeed = calculatedHorizontalThrustAccel / rb.linearDamping;
            style.normal.textColor = Color.cyan;
            GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Expected Max Speed (thrust/damping): {expectedMaxSpeed:F3} m/s", style);
            yPos += lineHeight;
            
            // Compare with actual
            float speedRatio = currentHorizontalSpeed / expectedMaxSpeed;
            style.normal.textColor = speedRatio > 0.9f ? Color.green : Color.red;
            GUI.Label(new Rect(10, yPos, 500, lineHeight), $"Actual/Expected Ratio: {speedRatio:P1}", style);
        }
    }

    private void CalculateThrustAnalysis()
    {
        if (droneMovement == null) return;

        // Estimate desiredUpAccel (gravity when hovering)
        desiredUpAccel = Physics.gravity.magnitude; // Default assumption

        // Try to get input to calculate tilt
        var inputActions = droneMovement.InputActions;
        Vector2 input = Vector2.zero;
        if (inputActions != null)
        {
            var map = inputActions.FindActionMap("Drone") ?? inputActions.FindActionMap("Player");
            if (map != null)
            {
                var moveAction = map.FindAction("Move") ?? map.FindAction("XZMove");
                if (moveAction != null)
                {
                    input = moveAction.ReadValue<Vector2>();
                }
            }
        }

        // Calculate virtual tilt (same as in DroneMovement)
        Vector3 localInput = new Vector3(input.x, 0f, input.y);
        float targetPitchDeg = Mathf.Clamp(localInput.z, -1f, 1f) * droneMovement.maxTiltAngleDegrees;
        float targetRollDeg = -Mathf.Clamp(localInput.x, -1f, 1f) * droneMovement.maxTiltAngleDegrees;
        
        // Calculate tilt angle from pitch/roll
        float pitchRad = targetPitchDeg * Mathf.Deg2Rad;
        float rollRad = targetRollDeg * Mathf.Deg2Rad;
        tiltAngle = Mathf.Sqrt(pitchRad * pitchRad + rollRad * rollRad) * Mathf.Rad2Deg;

        // Calculate thrust direction
        Quaternion virtualTilt = Quaternion.Euler(targetPitchDeg, 0f, targetRollDeg);
        Vector3 thrustDir = (transform.rotation * virtualTilt) * Vector3.up;
        thrustDir.Normalize();

        // Calculate thrust magnitude (same as DroneMovement)
        float cosUp = Mathf.Clamp01(Vector3.Dot(thrustDir, Vector3.up));
        calculatedThrustAccel = desiredUpAccel / Mathf.Max(0.1f, cosUp);
        calculatedThrustAccel = Mathf.Clamp(calculatedThrustAccel, 0f, droneMovement.maxTotalThrustAcceleration);

        // Calculate components
        calculatedVerticalThrustAccel = calculatedThrustAccel * cosUp;
        Vector3 horizontalThrustDir = new Vector3(thrustDir.x, 0f, thrustDir.z);
        calculatedHorizontalThrustAccel = calculatedThrustAccel * horizontalThrustDir.magnitude;
    }
}

