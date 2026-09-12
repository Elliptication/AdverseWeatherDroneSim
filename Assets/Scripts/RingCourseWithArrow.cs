using System.Collections;
using UnityEngine;

public class RingCourseWithArrow : MonoBehaviour
{
    [Header("Course Setup")]
    public GameObject[] rings;
    public Transform droneTransform;

    [Header("Arrow System")]
    public AdvancedRingArrow ringArrow;

    [Header("Audio Control")]
    [SerializeField] AudioSource finalSuccessSound;

    private int currentRingIndex = 0;

    void Start()
    {
        // Auto-find drone if not assigned
        if (droneTransform == null)
            droneTransform = GameObject.FindGameObjectWithTag("Drone").transform;

        // Auto-find arrow system if not assigned
        if (ringArrow == null)
            ringArrow = FindAnyObjectByType<AdvancedRingArrow>();

        // Populate rings array if empty
        if (rings.Length == 0)
            rings = GameObject.FindGameObjectsWithTag("Ring");

        ringArrow.SetTargetRing(null);
    }

    public void ResetRingCourse()
    {
        currentRingIndex = 0;
        UpdateArrowTarget();
    }

    public void OnRingPassed(int ringIndex)
    {
        // Verify this is the correct ring in sequence
        if (ringIndex == currentRingIndex)
        {
            currentRingIndex++;
            if (currentRingIndex < rings.Length)
            {
                UpdateArrowTarget();
            }
            else
            {
                CourseCompleted();
            }
        }
    }

    void UpdateArrowTarget()
    {
        if (currentRingIndex < rings.Length && ringArrow != null)
        {
            ringArrow.SetTargetRing(rings[currentRingIndex].transform);
        }
    }

    void CourseCompleted()
    {
        ringArrow.SetTargetRing(null); // Hide arrow
        finalSuccessSound.Play();
        Debug.Log("Course Completed!");
        StartCoroutine(WaitOnCompletion(1));
    }

    private IEnumerator WaitOnCompletion(float duration)
    {
        yield return new WaitForSeconds(duration);
        FindAnyObjectByType<TutorialSystem>().CollidedWithTarget();
    }

    public void SetRingArray(GameObject[] newRings)
    {
        rings = newRings;
        UpdateArrowTarget();
    }

}