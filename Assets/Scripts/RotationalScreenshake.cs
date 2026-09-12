using System.Collections;
using UnityEditor.ShaderGraph.Internal;
using UnityEngine;

public class RotationalScreenshake : MonoBehaviour
{
    [Header("Shake Settings")]
    [SerializeField] private float maxShakeIntensity = 1f;
    [SerializeField] private float shakeFrequency = 30f;
    [SerializeField] private float dampening = 1f;

    [Header("Distance-Based Intensity")]
    [SerializeField] private float maxDistance = 100f;
    [SerializeField] private float minDistance = 0.5f;   // shouldn't be 0, breaks stuff
    [SerializeField] private AnimationCurve intensityCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private LayerMask groundLayerMask = -1;
    [SerializeField] private LayerMask edgeLayerMask = -1; 
    [SerializeField] private float maxRaycastDistance = 1000f;

    [Header("Rotation Shake")]
    [SerializeField] private float maxRotationShake = 2f;
    [SerializeField] private Vector3 rotationAxis = Vector3.forward;

    [Header("Position Shake")]
    [SerializeField] private float maxPositionShake = 0.1f;
    [SerializeField] private bool usePositionShake = true;

    [SerializeField] AnimationCurve positionShakeCurve;

    [Header("Speed-Based Sinusoidal Vibration")]
    [SerializeField] private bool enableSpeedVibration = true;
    [SerializeField] private Rigidbody speedReference; 
    [SerializeField] private float maxSpeed = 50f; 
    [SerializeField] private AnimationCurve speedVibrationCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
    [SerializeField] private float vibrationFrequency = 15f; 
    [SerializeField] private float maxVibrationIntensity = 0.5f; 
    [SerializeField] private Vector3 vibrationAxis = Vector3.up; 
    [SerializeField] private bool useMultiAxisVibration = true; 
    [SerializeField] private Vector3 secondaryVibrationAxis = Vector3.right;
    [SerializeField] private float secondaryAxisRatio = 0.6f;

    [SerializeField] private AnimationCurve extraVibrationCurve = AnimationCurve.Linear(0f, 0f, 1f, 1.4f);
    [SerializeField] private float adjustableSpeedVibMax;

    [Header("Manual Control")]
    [SerializeField] private bool enableManualShake = false;
    [SerializeField] private float manualIntensity = 1f;

    [Header("External References")]
    [SerializeField] private Transform droneModel; 
    [SerializeField] private Transform heightReference;
    [SerializeField] private DroneTilt droneTilt;

    [Header("Ship Edge Shake")]
    public float edgeShakeMulti;

    private Transform shakeTarget;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private bool usesTiltScript = false;

    private float shakeTimer = 0f;
    private float currentIntensity = 0f;
    private bool isShaking = false;

    private float vibrationTimer = 0f;
    private float currentSpeedVibrationIntensity = 0f;
    private float currentSpeed = 0f;

    private float rotationOffset = 0f;
    private Vector3 positionOffset = Vector3.zero;
    private Vector3 speedVibrationOffset = Vector3.zero;

    private float noiseOffsetX;
    private float noiseOffsetY;
    private float noiseOffsetZ;
    private float rotationNoiseOffset;

    void Start()
    {
        if (droneModel != null)
        {
            shakeTarget = droneModel;
        }
        else
        {
            shakeTarget = transform;
            Debug.LogWarning("No drone model assigned to screenshake. Using this GameObject's transform instead.");
        }

        if (droneTilt == null)
        {
            droneTilt = shakeTarget.GetComponent<DroneTilt>();
        }

        usesTiltScript = droneTilt != null;

        if (speedReference == null)
        {
            speedReference = GetComponentInParent<Rigidbody>();
        }

        originalPosition = shakeTarget.localPosition;
        originalRotation = shakeTarget.localRotation;

        noiseOffsetX = Random.Range(0f, 1000f);
        noiseOffsetY = Random.Range(0f, 1000f);
        noiseOffsetZ = Random.Range(0f, 1000f);
        rotationNoiseOffset = Random.Range(0f, 1000f);

        if (speedVibrationCurve.keys.Length <= 1)
        {
            SetupDefaultSpeedVibrationCurve();
        }
    }

    void SetupDefaultSpeedVibrationCurve()
    {
        //camel curve
        Keyframe[] keys = new Keyframe[5];
        keys[0] = new Keyframe(0f, 0f);
        keys[1] = new Keyframe(0.3f, 0.8f);
        keys[2] = new Keyframe(0.6f, 0.3f);
        keys[3] = new Keyframe(0.85f, 0.9f);
        keys[4] = new Keyframe(1f, 1f);
        
        speedVibrationCurve = new AnimationCurve(keys);
        
        for (int i = 0; i < keys.Length; i++)
        {
            speedVibrationCurve.SmoothTangents(i, 0.3f);
        }
    }

    void Update()
    {
        UpdateShakeIntensity();
        UpdateSpeedVibration();

        if (currentIntensity > 0.001f || currentSpeedVibrationIntensity > 0.001f)
        {
            isShaking = true;
            ApplyShake();
        }
        else if (isShaking)
        {
            StopShake();
        }

        shakeTimer += Time.deltaTime;
        vibrationTimer += Time.deltaTime;
    }

    void LateUpdate()
    {
        if (usesTiltScript && isShaking)
        {
            ApplyShakeWithTilt();
        }
    }

    void UpdateShakeIntensity()
    {
        float distanceBasedIntensity = 0f;

        if (enableManualShake)
        {
            distanceBasedIntensity = manualIntensity;
        }
        else
        {
            Transform referenceTransform = heightReference != null ? heightReference : shakeTarget;
            if (GetDistanceToEdge(referenceTransform).Item2)
            {
                float distanceToGround = GetDistanceToEdge(referenceTransform).Item1;
                float distanceRatio = Mathf.InverseLerp(maxDistance, minDistance, distanceToGround);
                distanceBasedIntensity = intensityCurve.Evaluate(distanceRatio) * edgeShakeMulti;
            }
            else
            {
                float distanceToGround = GetDistanceToGround(referenceTransform).Item1;
                float distanceRatio = Mathf.InverseLerp(maxDistance, minDistance, distanceToGround);
                distanceBasedIntensity = intensityCurve.Evaluate(distanceRatio);
            }
        }

        currentIntensity = Mathf.Lerp(currentIntensity, distanceBasedIntensity, Time.deltaTime * dampening);
    }

    void UpdateSpeedVibration()
    {
        if (!enableSpeedVibration || speedReference == null)
        {
            currentSpeedVibrationIntensity = 0f;
            return;
        }

        currentSpeed = new Vector2(speedReference.linearVelocity.x, speedReference.linearVelocity.z).magnitude;
        float speedRatio = Mathf.Clamp01(currentSpeed / maxSpeed);
        float extraRatio = Mathf.Clamp01(currentSpeed / adjustableSpeedVibMax);

        float targetVibrationIntensity = speedVibrationCurve.Evaluate(speedRatio) * maxVibrationIntensity * extraVibrationCurve.Evaluate(extraRatio);
        
        currentSpeedVibrationIntensity = Mathf.Lerp(currentSpeedVibrationIntensity, targetVibrationIntensity, Time.deltaTime * dampening);
    }

    (float, bool) GetDistanceToGround(Transform referenceTransform)
    {
        Vector3 rayOrigin = referenceTransform.position;
        Vector3 rayDirection = Vector3.down;

        RaycastHit hit;
        if (Physics.Raycast(rayOrigin, rayDirection, out hit, maxRaycastDistance, groundLayerMask))
        {
            return (hit.distance, true);
        }

        return (maxRaycastDistance, false);
    }

    (float, bool) GetDistanceToEdge(Transform referenceTransform)
    {
        Vector3 rayOrigin = referenceTransform.position;
        Vector3 rayDirection = Vector3.down;

        RaycastHit hit;
        if (Physics.Raycast(rayOrigin, rayDirection, out hit, maxRaycastDistance, edgeLayerMask))
        {
            return (hit.distance, true);
        }

        return (maxRaycastDistance, false);
    }

    void ApplyShake()
    {
        if (!usesTiltScript)
        {
            ApplyShakeTransform();
        }
    }

    void ApplyShakeTransform()
    {
        float time = shakeTimer * shakeFrequency;

        float rotationNoise = (Mathf.PerlinNoise(time + rotationNoiseOffset, 0f) - 0.5f) * 2f;
        rotationOffset = rotationNoise * maxRotationShake * currentIntensity;

        Vector3 rotationShake = rotationAxis.normalized * rotationOffset;
        Quaternion shakeRotation = Quaternion.Euler(rotationShake);

        CalculateSpeedVibration();

        Vector3 totalPositionOffset = Vector3.zero;

        if (usePositionShake)
        {
            float posX = (Mathf.PerlinNoise(time + noiseOffsetX, 0f) - 0.5f) * 2f;
            float posY = (Mathf.PerlinNoise(time + noiseOffsetY, 0f) - 0.5f) * 2f;
            float posZ = (Mathf.PerlinNoise(time + noiseOffsetZ, 0f) - 0.5f) * 2f;

            positionOffset = new Vector3(posX, posY, posZ) * maxPositionShake * currentIntensity * positionShakeCurve.Evaluate(Mathf.Sqrt(Mathf.Pow(speedReference.linearVelocity.x, 2) + Mathf.Pow(speedReference.linearVelocity.z, 2)));
            totalPositionOffset += positionOffset;
        }

        totalPositionOffset += speedVibrationOffset;

        shakeTarget.localRotation = originalRotation * shakeRotation;
        shakeTarget.localPosition = originalPosition + totalPositionOffset;
    }

    void ApplyShakeWithTilt()
    {
        float time = shakeTimer * shakeFrequency;

        float rotationNoise = (Mathf.PerlinNoise(time + rotationNoiseOffset, 0f) - 0.5f) * 2f;
        rotationOffset = rotationNoise * maxRotationShake * currentIntensity;

        Quaternion currentRotation = shakeTarget.localRotation;

        Vector3 rotationShake = rotationAxis.normalized * rotationOffset;
        Quaternion shakeRotation = Quaternion.Euler(rotationShake);
        shakeTarget.localRotation = currentRotation * shakeRotation;

        CalculateSpeedVibration();

        Vector3 totalPositionOffset = Vector3.zero;

        if (usePositionShake)
        {
            float posX = (Mathf.PerlinNoise(time + noiseOffsetX, 0f) - 0.5f) * 2f;
            float posY = (Mathf.PerlinNoise(time + noiseOffsetY, 0f) - 0.5f) * 2f;
            float posZ = (Mathf.PerlinNoise(time + noiseOffsetZ, 0f) - 0.5f) * 2f;

            positionOffset = new Vector3(posX, posY, posZ) * maxPositionShake * currentIntensity;
            totalPositionOffset += positionOffset;
        }

        totalPositionOffset += speedVibrationOffset;

        shakeTarget.localPosition = originalPosition + totalPositionOffset;
    }

    void CalculateSpeedVibration()
    {
        if (currentSpeedVibrationIntensity <= 0.001f)
        {
            speedVibrationOffset = Vector3.zero;
            return;
        }

        float vibTime = vibrationTimer * vibrationFrequency;

        float primaryVibration = Mathf.Sin(vibTime) * currentSpeedVibrationIntensity;
        Vector3 primaryOffset = vibrationAxis.normalized * primaryVibration;

        speedVibrationOffset = primaryOffset;

        if (useMultiAxisVibration)
        {
            float secondaryVibration = Mathf.Sin(vibTime * 1.3f + Mathf.PI * 0.25f) * currentSpeedVibrationIntensity * secondaryAxisRatio;
            Vector3 secondaryOffset = secondaryVibrationAxis.normalized * secondaryVibration;
            speedVibrationOffset += secondaryOffset;

            Vector3 tertiaryAxis = Vector3.Cross(vibrationAxis.normalized, secondaryVibrationAxis.normalized);
            float tertiaryVibration = Mathf.Sin(vibTime * 0.8f + Mathf.PI * 0.5f) * currentSpeedVibrationIntensity * (secondaryAxisRatio * 0.5f);
            Vector3 tertiaryOffset = tertiaryAxis * tertiaryVibration;
            speedVibrationOffset += tertiaryOffset;
        }
    }

    void StopShake()
    {
        if (!usesTiltScript)
        {
            shakeTarget.localRotation = Quaternion.Lerp(shakeTarget.localRotation, originalRotation, Time.deltaTime * dampening * 2f);

            if (usePositionShake || enableSpeedVibration)
            {
                shakeTarget.localPosition = Vector3.Lerp(shakeTarget.localPosition, originalPosition, Time.deltaTime * dampening * 2f);
            }

            if (Quaternion.Angle(shakeTarget.localRotation, originalRotation) < 0.1f)
            {
                shakeTarget.localRotation = originalRotation;
                shakeTarget.localPosition = originalPosition;
                isShaking = false;
                rotationOffset = 0f;
                positionOffset = Vector3.zero;
                speedVibrationOffset = Vector3.zero;
            }
        }
        else
        {
            if (usePositionShake || enableSpeedVibration)
            {
                shakeTarget.localPosition = Vector3.Lerp(shakeTarget.localPosition, originalPosition, Time.deltaTime * dampening * 2f);
            }

            isShaking = false;
            rotationOffset = 0f;
            positionOffset = Vector3.zero;
            speedVibrationOffset = Vector3.zero;
        }
    }

    public void SetManualShake(bool enabled, float intensity = 1f)
    {
        enableManualShake = enabled;
        manualIntensity = Mathf.Clamp01(intensity);
    }

    public void TriggerShakeBurst(float duration, float intensity = 1f)
    {
        StartCoroutine(ShakeBurst(duration, intensity));
    }

    private IEnumerator ShakeBurst(float duration, float intensity)
    {
        bool wasManualEnabled = enableManualShake;
        float originalManualIntensity = manualIntensity;

        SetManualShake(true, intensity);
        yield return new WaitForSeconds(duration);

        if (wasManualEnabled)
            SetManualShake(true, originalManualIntensity);
        else
            SetManualShake(false);
    }

    public void UpdateOriginalTransform()
    {
        originalPosition = shakeTarget.localPosition;
        originalRotation = shakeTarget.localRotation;
    }

    public void SetDroneModel(Transform newDroneModel)
    {
        if (newDroneModel != null)
        {
            droneModel = newDroneModel;
            shakeTarget = newDroneModel;

            droneTilt = shakeTarget.GetComponent<DroneTilt>();
            usesTiltScript = droneTilt != null;

            UpdateOriginalTransform();
        }
    }

    public void SetDroneTilt(DroneTilt newDroneTilt)
    {
        droneTilt = newDroneTilt;
        usesTiltScript = droneTilt != null;
    }

    public void SetHeightReference(Transform newReference)
    {
        heightReference = newReference;
    }

    public void SetSpeedReference(Rigidbody newSpeedReference)
    {
        speedReference = newSpeedReference;
    }

    public void SetSinusoidalVibration(bool enabled)
    {
        enableSpeedVibration = enabled;
    }

    /// <summary>
    /// The Standard Vibration Intensity(SVI) for Outside is 0.05, Inside is being finetuned but probably 0.8
    /// </summary>
    public void SetSinusoidalVibrationIntensity(float intensity)
    {
        maxVibrationIntensity = intensity;
    }

    public float CurrentIntensity => currentIntensity;
    public float CurrentSpeedVibrationIntensity => currentSpeedVibrationIntensity;
    public float CurrentSpeed => currentSpeed;
    public bool IsShaking => isShaking;
    public float MaxDistance
    {
        get => maxDistance;
        set => maxDistance = value;
    }
    public float MinDistance
    {
        get => minDistance;
        set => minDistance = value;
    }
    public LayerMask GroundLayerMask
    {
        get => groundLayerMask;
        set => groundLayerMask = value;
    }
    public float CurrentDistanceToGround => GetDistanceToGround(heightReference != null ? heightReference : shakeTarget).Item1;

    void OnValidate()
    {
        if (minDistance >= maxDistance)
            minDistance = maxDistance - 0.1f;

        maxShakeIntensity = Mathf.Max(0f, maxShakeIntensity);
        shakeFrequency = Mathf.Max(0.1f, shakeFrequency);
        dampening = Mathf.Max(0.1f, dampening);
        maxRaycastDistance = Mathf.Max(1f, maxRaycastDistance);
        maxSpeed = Mathf.Max(0.1f, maxSpeed);
        vibrationFrequency = Mathf.Max(0.1f, vibrationFrequency);
        maxVibrationIntensity = Mathf.Max(0f, maxVibrationIntensity);
        secondaryAxisRatio = Mathf.Clamp01(secondaryAxisRatio);
    }

    void OnDrawGizmosSelected()
    {
        if (Application.isPlaying && (heightReference != null || shakeTarget != null))
        {
            Transform referenceTransform = heightReference != null ? heightReference : shakeTarget;
            Vector3 rayOrigin = referenceTransform.position;

            Gizmos.color = Color.red;
            Vector3 rayEnd = rayOrigin + Vector3.down * maxRaycastDistance;

            RaycastHit hit;
            if (Physics.Raycast(rayOrigin, Vector3.down, out hit, maxRaycastDistance, groundLayerMask))
            {
                rayEnd = hit.point;
                Gizmos.color = Color.green;

                Gizmos.DrawWireSphere(hit.point, 0.5f);
            }

            Gizmos.DrawLine(rayOrigin, rayEnd);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(rayOrigin + Vector3.down * minDistance, 0.3f);
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(rayOrigin + Vector3.down * maxDistance, 0.3f);

            if (enableSpeedVibration && Application.isPlaying)
            {
                Gizmos.color = Color.cyan;
                Vector3 vibrationVisual = referenceTransform.position + speedVibrationOffset * 10f; 
                Gizmos.DrawWireSphere(vibrationVisual, 0.2f);
                Gizmos.DrawLine(referenceTransform.position, vibrationVisual);
            }
        }
    }
}