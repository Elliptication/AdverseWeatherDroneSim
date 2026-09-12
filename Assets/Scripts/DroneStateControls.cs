using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class DroneStateControls : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private DroneMovement droneMovement;
    [SerializeField] private RotationalScreenshake screenshake;
    [SerializeField] private Transform bodyTransform; // visual body for reset

    [Header("Ground Detection")]
    [SerializeField] private LayerMask groundLayerMask = ~0;
    [SerializeField] private float rayLength = 0.5f;
    public bool isGrounded = true;

    [Header("Collision Layers")]
    [SerializeField] private int crashLayer = 7;
    [SerializeField] private int winLayer = 8;
    [SerializeField] private int tutorialTargetLayer = 10;

    [Header("Events")]
    public UnityEvent onGrounded;
    public UnityEvent onAirborne;
    public UnityEvent onCrash;
    public UnityEvent onWin;
    public UnityEvent onTutorialTarget;

    [Header("Default Scene Transitions (optional)")]
    [SerializeField] private bool useDefaultCrashScene = true;
    [SerializeField] private int crashSceneIndex = 3;
    [SerializeField] private bool useDefaultWinScene = true;
    [SerializeField] private int winSceneIndex = 4;
    [SerializeField] private float winDelay = 0.5f;

    [Header("Tutorial Integration (optional)")]
    [SerializeField] private TutorialSystem tutorialSystem;

    private bool lastGrounded;

    void Awake()
    {
        if (droneMovement == null) droneMovement = GetComponent<DroneMovement>();
        if (screenshake == null) screenshake = GetComponent<RotationalScreenshake>();
        lastGrounded = isGrounded;
    }

    void Update()
    {
        CheckGroundStatus();
    }

    void CheckGroundStatus()
    {
        bool hitGround = Physics.Raycast(transform.position, Vector3.down, out _, rayLength, groundLayerMask);
        isGrounded = hitGround;

        if (isGrounded != lastGrounded)
        {
            if (isGrounded)
            {
                HandleBecameGrounded();
                onGrounded?.Invoke();
            }
            else
            {
                HandleBecameAirborne();
                onAirborne?.Invoke();
            }
            lastGrounded = isGrounded;
        }
    }

    void HandleBecameGrounded()
    {
        if (screenshake != null) screenshake.enabled = false;
        ResetRotations();
    }

    void HandleBecameAirborne()
    {
        if (screenshake != null) screenshake.enabled = true;
        
    }

    void OnCollisionEnter(Collision collision)
    {
        int layer = collision.gameObject.layer;
        if (layer == crashLayer)
        {
            onCrash?.Invoke();
            if (useDefaultCrashScene)
            {
                SceneManager.LoadScene(crashSceneIndex, LoadSceneMode.Single);
            }
        }
        else if (layer == winLayer)
        {
            onWin?.Invoke();
            if (useDefaultWinScene)
            {
                StartCoroutine(WaitAndLoadWin());
            }
        }
        else if (layer == tutorialTargetLayer)
        {
            onTutorialTarget?.Invoke();
            if (tutorialSystem != null) tutorialSystem.CollidedWithTarget();
        }
    }

    IEnumerator WaitAndLoadWin()
    {
        yield return new WaitForSeconds(winDelay);
        SceneManager.LoadScene(winSceneIndex, LoadSceneMode.Single);
    }

    public void Disabled()
    {
        if (screenshake != null) screenshake.enabled = false;
        ResetRotations();
        isGrounded = true;
        onGrounded?.Invoke();
    }

    public void Enabled()
    {
        if (screenshake != null) screenshake.enabled = true;
        isGrounded = false;
        onAirborne?.Invoke();
    }

    public void WASDEnabled()
    {
        if (screenshake != null) screenshake.enabled = false;
        isGrounded = false;
        onAirborne?.Invoke();
    }

    public void SetScreenshakeSpeedVibration(bool enabled)
    {
        if (screenshake != null)
        {
            screenshake.SetSinusoidalVibration(enabled);
        }
    }

    void ResetRotations()
    {
        if (bodyTransform != null)
        {
            bodyTransform.rotation = Quaternion.Euler(0f, bodyTransform.rotation.eulerAngles.y, 0f);
        }
        if (droneMovement != null)
        {
            droneMovement.ResetXZRotations();
        }
        else
        {
            transform.rotation = Quaternion.Euler(0f, transform.rotation.eulerAngles.y, 0f);
        }
    }

    // Compatibility helper for systems that might request shutdown
    public void ForceShutdown()
    {
        Disabled();
    }
}