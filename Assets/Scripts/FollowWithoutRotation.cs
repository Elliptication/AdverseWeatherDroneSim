using UnityEngine;

public class FollowWithoutRotation : MonoBehaviour
{
    [SerializeField]
    Transform followTransform;
    [SerializeField]float followHeight;
    

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (followTransform == null)
        {
            Debug.LogError("No Transform Found");
        }
    }

    // Update is called once per frame
    void Update()
    {
        GetComponent<Transform>().SetPositionAndRotation(new Vector3(followTransform.position.x, followTransform.position.y + followHeight, followTransform.position.z), new Quaternion(0, 0, 0, 0));
    }
}
