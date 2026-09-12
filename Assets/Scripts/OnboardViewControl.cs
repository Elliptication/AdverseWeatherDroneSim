using UnityEngine;

public class OnboardViewControl : MonoBehaviour
{

    [Header("Stabilizer Bar Settings")]
    [SerializeField] Transform stabilizerBarReference;
    [SerializeField] RectTransform stabilizerBar;
    private float barRotation = 0;



    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        barRotation = stabilizerBarReference.rotation.eulerAngles.z;
        stabilizerBar.SetPositionAndRotation(stabilizerBar.position, Quaternion.Euler(new Vector3(0, 0, barRotation)));
    }
}
