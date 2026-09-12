using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraSwitch : MonoBehaviour
{

    [SerializeField] private InputAction switchCamAction;
    [SerializeField] CinemachineCamera outside;
    [SerializeField] CinemachineCamera droneCam;
    [SerializeField] bool isOutsideCam = true;
    public float onboardShakeIntensity = 0.5f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        switchCamAction.performed += _ => SwitchPriority(); 
    }

    void OnEnable()
    {
        switchCamAction.Enable();
    }

    void OnDisable()
    {
        switchCamAction.Disable();
    }

    // Update is called once per frame
    void Update()
    {

    }

    private void SwitchPriority()
    {
        if (isOutsideCam)
        {
            outside.Priority = 0;
            droneCam.Priority = 1;
            GetComponentInParent<RotationalScreenshake>().SetSinusoidalVibrationIntensity(onboardShakeIntensity);
        }
        else
        {
            droneCam.Priority = 0;
            outside.Priority = 1;
            GetComponentInParent<RotationalScreenshake>().SetSinusoidalVibrationIntensity(0.05f);
        }
        isOutsideCam = !isOutsideCam;
    }
}
