using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class RingDetector : MonoBehaviour
{
    private RingCourseWithArrow courseManager;
    private Renderer ringRenderer;
    public int ringIndex; // Set this in inspector for each ring
    private Color ringColor;

    void Start()
    {
        courseManager = FindObjectOfType<RingCourseWithArrow>();
        ringRenderer = GetComponentInChildren<Renderer>();
        ringColor = ringRenderer.material.color;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Drone"))
        {
            StartCoroutine(FlashRing(3));
            courseManager.OnRingPassed(ringIndex);
            GetComponent<AudioSource>().Play();
        }
    }
    
    IEnumerator FlashRing(float duration)
    {
        float elapsedTime = 0f;

        ringRenderer.material.color = Color.green;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            ringRenderer.material.color = Color.Lerp(Color.green, ringColor, elapsedTime / duration);
            yield return null;
        }
    }

}