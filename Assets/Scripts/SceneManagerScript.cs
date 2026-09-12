using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using System.Collections;

public class SceneManagerScript : MonoBehaviour
{

    public InputActionAsset InputActions;

    public int sceneToChangeToID = 0;
    [SerializeField] bool isStart;
    InputAction enter;
    InputAction space;


    private void OnAwake()
    {
        InputSystem.Update();
    }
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

    void Start()
    {
        if (InputActions != null)
        {
            enter = InputActions.FindAction("Start");
            space = InputActions.FindAction("Tutorial");
        }
    }

    void Update()
    {
        if (enter.IsPressed())
        {
            StartCoroutine(PlayDemo());
        }
        if (space.IsPressed() && isStart)
        {
            SceneManager.LoadScene(5, LoadSceneMode.Single);
        }
    }

    IEnumerator PlayDemo()
    {
        yield return new WaitForSeconds(0.02f);
        SceneManager.LoadScene(sceneToChangeToID, LoadSceneMode.Single);
    }
}
