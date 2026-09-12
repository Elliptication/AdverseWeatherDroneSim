using UnityEngine;
using TMPro;

public class SpeedDisplay : MonoBehaviour
{
    public Rigidbody speedRB;
    [SerializeField] TMP_Text speedText;

    bool isRB = true;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (speedRB == null)
        {
            speedText.text = "No Rigidbody found";
            isRB = false;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (isRB)
        {
            var fwdSpeed = Mathf.Sqrt(Mathf.Pow(speedRB.linearVelocity.x, 2) + Mathf.Pow(speedRB.linearVelocity.z, 2));
            var verticalSpeed = Mathf.Abs(speedRB.linearVelocity.y);
            speedText.text = "Forward Speed: " + Mathf.Round(fwdSpeed * 100)/100 + "\nVertical Speed: " + Mathf.Round(verticalSpeed*100)/100;
        }
    }
}
