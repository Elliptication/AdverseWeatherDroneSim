using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using System;


public enum TutorialStateType
{
    Normal,
    WaitForTarget,
    Intermission,
    Advanced,
    Complete
}

public class TutorialSystem : MonoBehaviour
{
    [Header("Input")]
    public InputActionAsset InputActions;
    private InputAction enter;
    private InputAction spaceKey;

    private RingCourseWithArrow ringCourse;

    [Header("UI Elements")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private GameObject titlePanel;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private GameObject bodyPanel;
    [SerializeField] private TMP_Text continueText;
    [SerializeField] private RawImage displayGraph;
    [SerializeField] private Texture[] displayImages;

    [Header("Game Objects")]
    [SerializeField] private DroneStateControls droneStateControls;
    [SerializeField] private Transform droneTransform;

    [Header("Tutorial Configuration")]
    [SerializeField] private List<TutorialState> tutorialStates = new List<TutorialState>();
    [SerializeField] private int currentStateIndex = 0;

    private bool isGamepad => ControlSwitcher.currentControlScheme == "Gamepad";
    private TutorialState CurrentState => currentStateIndex < tutorialStates.Count ? tutorialStates[currentStateIndex] : null;

    #region Unity Lifecycle
    private void OnEnable()
    {
        if (InputActions != null)
        {
            InputActions.FindActionMap("UI").Enable();
        }
    }

    private void OnDisable()
    {
        if (InputActions != null)
        {
            InputActions.FindActionMap("UI").Disable();
        }
    }

    private void Start()
    {
        InitializeInputActions();
        InitializeDefaultStates();
        EnterState(0);
        ringCourse = FindAnyObjectByType<RingCourseWithArrow>();
    }

    private void Update()
    {
        HandleInput();
    }
    #endregion

    #region Input Handling
    private void InitializeInputActions()
    {
        if (InputActions != null)
        {
            enter = InputActions.FindAction("Start");
            spaceKey = InputActions.FindAction("Tutorial");
        }
    }

    private void HandleInput()
    {
        if (enter.IsPressed() && enter.WasPressedThisDynamicUpdate())
        {
            HandleEnterInput();
        }

        if (spaceKey.IsPressed() && spaceKey.WasPressedThisDynamicUpdate())
        {
            HandleSpaceInput();
        }
    }

    private void HandleEnterInput()
    {
        var state = CurrentState;
        if (state == null) return;
        if (state.stateType == TutorialStateType.WaitForTarget) return;

        if (state.loadSceneOnEnter)
            {
                SceneManager.LoadScene(state.sceneToLoad, LoadSceneMode.Single);
                return;
            }

        int nextIndex = state.nextStateOnEnter == -1 ? currentStateIndex + 1 : state.nextStateOnEnter;
        EnterState(nextIndex);
    }

    private void HandleSpaceInput()
    {
        var state = CurrentState;
        if (state == null || state.nextStateOnSpace == -1) return;

        EnterState(state.nextStateOnSpace);
    }
    #endregion

    #region State Management
    private void EnterState(int stateIndex)
    {
        if (stateIndex < 0 || stateIndex >= tutorialStates.Count) return;

        // Exit current state
        if (CurrentState != null)
        {
            CurrentState.onExitState?.Invoke();
        }

        currentStateIndex = stateIndex;
        var newState = CurrentState;

        if (newState == null) return;

        // Apply state settings
        ApplyStateSettings(newState);

        // Update UI
        UpdateUI(newState);

        // Handle state-specific behavior
        HandleStateType(newState);

        // Invoke enter event
        newState.onEnterState?.Invoke();

        // Show continue text if needed
        if (newState.waitForInput)
        {
            StartCoroutine(ShowContinueText());
        }
    }

    private void ApplyStateSettings(TutorialState state)
    {
        // Set drone settings
        droneStateControls.Enabled();

        if (state.enableMovement)
        {
            droneStateControls.WASDEnabled();
        }
        else
        {
            droneStateControls.Disabled();
        }

        droneStateControls.SetScreenshakeSpeedVibration(state.enableVibration);

        // Set title font size
        titleText.fontSize = state.titleFontSize;
    }

    private void UpdateUI(TutorialState state)
    {
        // Update text
        titleText.text = state.title;
        bodyText.text = GetControlSchemeText(state.bodyText);

        // Handle display image
        if (state.showGraph && state.displayImageIndex >= 0 && state.displayImageIndex < displayImages.Length)
        {
            displayGraph.texture = displayImages[state.displayImageIndex];
            displayGraph.color = Color.white;
        }
        else
        {
            displayGraph.color = new Color(1f, 1f, 1f, 0f);
        }

        // Show/hide UI based on state type
        if (state.stateType == TutorialStateType.WaitForTarget)
        {
            DisableTextAndPanels();
        }
        else
        {
            EnableTextAndPanels();
        }
    }

    private void HandleStateType(TutorialState state)
    {
        switch (state.stateType)
        {
            case TutorialStateType.WaitForTarget:
                // Movement is handled by state settings
                break;
            case TutorialStateType.Intermission:
                // Special handling for intermission states
                break;
            case TutorialStateType.Advanced:
                // Any advanced tutorial specific logic
                break;
            case TutorialStateType.Complete:
                // Completion logic
                break;
        }
    }

    private string GetControlSchemeText(string text)
    {
        // Replace placeholders with control scheme specific text
        if (isGamepad)
        {
            return text.Replace("{MOVE}", "Left Joystick")
                      .Replace("{UPDOWN}", "Right Joystick's Y axis")
                      .Replace("{ROTATE}", "Right Joystick's X axis")
                      .Replace("{CAMERA}", "Y Button")
                      .Replace("{CONTINUE}", "A")
                      .Replace("{SKIP}", "X");
        }
        else
        {
            return text.Replace("{MOVE}", "WASD")
                      .Replace("{UPDOWN}", "Q and E")
                      .Replace("{ROTATE}", "Left and Right Arrow Keys")
                      .Replace("{CAMERA}", "B Key")
                      .Replace("{CONTINUE}", "ENTER")
                      .Replace("{SKIP}", "SPACE");
        }
    }
    #endregion

    #region UI Helper Methods
    private void DisableTextAndPanels()
    {
        titleText.enabled = false;
        bodyText.enabled = false;
        titlePanel.SetActive(false);
        bodyPanel.SetActive(false);
        continueText.enabled = false;
    }

    private void EnableTextAndPanels()
    {
        titleText.enabled = true;
        bodyText.enabled = true;
        titlePanel.SetActive(true);
        bodyPanel.SetActive(true);
        continueText.enabled = true;
    }

    private IEnumerator ShowContinueText()
    {
        continueText.text = "";
        yield return new WaitForSeconds(1f);

        continueText.text = isGamepad ? "Press A to continue..." : "Press ENTER to continue...";
    }
    #endregion

    #region Public Methods
    public void CollidedWithTarget()
    {
        var state = CurrentState;
        if (state != null && state.stateType == TutorialStateType.WaitForTarget)
        {
            ResetScene();
            HandleTargetCollision();
        }
    }

    public void GoToState(int stateIndex)
    {
        EnterState(stateIndex);
    }

    public void GoToState(string stateName)
    {
        int index = tutorialStates.FindIndex(s => s.stateName == stateName);
        if (index >= 0)
        {
            EnterState(index);
        }
    }

    public void NextState()
    {
        EnterState(currentStateIndex + 1);
    }

    public void PreviousState()
    {
        EnterState(currentStateIndex - 1);
    }
    #endregion

    #region Scene Management
    private void HandleTargetCollision()
    {
        EnableTextAndPanels();

        // Find the next appropriate state after target collision
        var state = CurrentState;
        int nextIndex = state.nextStateOnEnter == -1 ? currentStateIndex + 1 : state.nextStateOnEnter;
        EnterState(nextIndex);
    }

    private void ResetScene()
    {
        Debug.Log("Reset");
        droneTransform.SetPositionAndRotation(new Vector3(0, 0.335f, 0), Quaternion.identity);
        droneTransform.gameObject.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        droneTransform.gameObject.GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
        droneStateControls.Disabled();
    }

    #endregion

    #region Default States Setup
    private void InitializeDefaultStates()
    {
        if (tutorialStates.Count > 0) return; // Don't override if states are already configured

        tutorialStates = new List<TutorialState>
        {
            // Basic Tutorial States
            new TutorialState
            {
                stateName = "Welcome",
                title = "TUTORIAL",
                bodyText = "Press {CONTINUE} to begin the tutorial.\nPress {SKIP} to skip to the advanced tutorial.",
                nextStateOnSpace = 6 // Skip to advanced tutorial
            },
            new TutorialState
            {
                stateName = "Introduction",
                title = "TUTORIAL",
                bodyText = "Welcome to the tutorial! You'll be learning the mechanics behind flying a drone in this simulation."
            },
            new TutorialState
            {
                stateName = "FlightControlsExplanation",
                title = "FLIGHT CONTROLS",
                bodyText = "Use {MOVE} to fly in the XY plane.\nUse {UPDOWN} to move up and down.\nUse {ROTATE} to rotate left and right."
            },
            new TutorialState
            {
                stateName = "FlightControlsPractice",
                title = "FLIGHT CONTROLS",
                bodyText = "Fly to the target behind you! You will need to use all three basic controls.",
                stateType = TutorialStateType.WaitForTarget,
                enableMovement = true,
                waitForInput = false
            },
            new TutorialState
            {
                stateName = "CameraControls",
                title = "CAMERA CONTROL",
                bodyText = "Good job!\nOne more control you may use: Press the {CAMERA} to switch camera views."
            },
            new TutorialState
            {
                stateName = "BasicComplete",
                title = "COMPLETE",
                bodyText = "Congratulations! You are done with the tutorial. Press {CONTINUE} to continue to the challenge briefing\nPress {SKIP} to continue to the advanced tutorial.",
                loadSceneOnEnter = true,
                nextStateOnSpace = 6 // Advanced tutorial
            },
            
            // Advanced Tutorial States
            new TutorialState
            {
                stateName = "AdvancedIntro",
                title = "ADVANCED TUTORIAL",
                titleFontSize = 100f,
                bodyText = "The advanced tutorial will cover the different types of vibrations and wind patterns you will experience when flying.",
                stateType = TutorialStateType.Advanced
            },
            new TutorialState
            {
                stateName = "SpeedVibrationExplanation",
                title = "SPEED-BASED VIBRATION",
                bodyText = "The speed-based vibration is sinusoidal shaking. It follows the camel's hump pattern shown, with the vibration strengthening at medium-low and high speeds.",
                showGraph = true,
                displayImageIndex = 1
            },
            new TutorialState
            {
                stateName = "SpeedVibrationPractice",
                title = "SPEED-BASED VIBRATION",
                bodyText = "Fly to the same target as before, and watch how the sinusoidal vibration shakes the drone.",
                stateType = TutorialStateType.WaitForTarget,
                enableMovement = true,
                enableVibration = true,
                waitForInput = false
            },
            new TutorialState
            {
                stateName = "SpeedVibrationIntermission",
                title = "SPEED-BASED VIBRATION",
                bodyText = "Good job! The craft shook at higher speeds, but the low region wasn't super noticeable. Let's try again.",
                stateType = TutorialStateType.Intermission
            },
            new TutorialState
            {
                stateName = "LimitedSpeedPractice",
                title = "SPEED-BASED VIBRATION",
                bodyText = "I've limited the drone's max speed.\nMake the flight again and watch how the vibration almost disappears at the new limited speed.",
                stateType = TutorialStateType.WaitForTarget,
                enableMovement = true,
                enableVibration = true,
                forceConstant = 11f,
                waitForInput = false
            },
            new TutorialState
            {
                stateName = "TurbulenceIntro",
                title = "TURBULENCE",
                bodyText = "When you fly, there's another type of vibration caused by the wind and environment. It's called turbulence.",
                forceConstant = 20f
            },
            new TutorialState
            {
                stateName = "TurbulenceSpeed",
                title = "TURBULENCE",
                bodyText = "Turbulence is strong at lower speeds and decreases in influence as the speed grows.",
                showGraph = true,
                displayImageIndex = 2
            },
            new TutorialState
            {
                stateName = "TurbulenceCorners",
                title = "TURBULENCE",
                bodyText = "It is also strong around the corners of objects due to the turbulent flow when going around a corner.",
                showGraph = true,
                displayImageIndex = 3
            },
            new TutorialState
            {
                stateName = "AdvancedComplete",
                title = "TURBULENCE",
                bodyText = "You'll see turbulence during the actual simulation.\nCongratulations on completing the advanced tutorial! Press {CONTINUE} to continue to the mission briefing.",
                loadSceneOnEnter = true,
                sceneToLoad = 1
            }
        };
    }
    #endregion
}

[System.Serializable]
public class TutorialState
{
    [Header("State Info")]
    public string stateName;
    public string title;
    [TextArea(3, 5)]
    public string bodyText;
    public int displayImageIndex = -1; // -1 means no image
    public bool showGraph = false;
    
    [Header("State Behavior")]
    public TutorialStateType stateType;
    public bool waitForInput = true;
    public bool enableMovement = false;
    public bool enableVibration = false;
    public float forceConstant = 20f;
    public float titleFontSize = 72f;
    
    [Header("Navigation")]
    public int nextStateOnEnter = -1; // -1 means increment by 1
    public int nextStateOnSpace = -1; // -1 means no space action
    public bool loadSceneOnEnter = false;
    public int sceneToLoad = 1;
    
    [Header("Actions")]
    public UnityEngine.Events.UnityEvent onEnterState;
    public UnityEngine.Events.UnityEvent onExitState;
}
