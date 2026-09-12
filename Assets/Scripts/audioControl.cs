using UnityEngine;

public class audioControl : MonoBehaviour
{
    [SerializeField] AudioSource droneSound;

    [SerializeField] DroneStateControls droneStateControls;
    public bool manualControl;


    void Update()
    {
        if (droneStateControls != null)
        {
            if (droneStateControls.isGrounded)
            {
                droneSound.Stop();
            }
            else if (droneSound.isPlaying != true)
            {
                droneSound.Play();
            }
        }
        else
        {
            if (manualControl)
            {
                droneSound.Play();
            }
            else
            {
                droneSound.Stop();
            }
        }
    }
}
