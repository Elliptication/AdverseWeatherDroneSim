using UnityEngine;
using TMPro;
using System;
using UnityEngine.InputSystem;

public class ControlSwitcher : MonoBehaviour
{

    public static String currentControlScheme = "Keyboard";


    /// <summary>
    /// Pass in 0 for KeyboardMouse and 1 for Gamepad.
    /// </summary>
    public void UpdateControlScheme(int type)
    {
        if (0 == type)
        {
            currentControlScheme = "Keyboard";
        }
        else
        {
            currentControlScheme = "Gamepad";
        }
    }
    
    public void OnStart(InputAction.CallbackContext ctx)
{
    if (ctx.control.device is Keyboard)
    {
        UpdateControlScheme(0);
    }
    else if (ctx.control.device is Gamepad)
    {
        UpdateControlScheme(1);
    }
}
}
