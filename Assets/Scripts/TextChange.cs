using UnityEngine;
using TMPro;
using System.Collections;
using System;

public class TextChange : MonoBehaviour
{
    public TMP_Text text;
    [SerializeField] String messageAfter;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StartCoroutine(waitAndSwitchText());
    }

    IEnumerator waitAndSwitchText()
    {
        if (ControlSwitcher.currentControlScheme == "Gamepad")
        {
            text.text = "Press the A Button" + messageAfter;
        }
        else
        {
            text.text = "Press the Enter Key" + messageAfter;
        }
        yield return new WaitForSeconds(0);
    }

}
