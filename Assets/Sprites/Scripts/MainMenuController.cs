using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Scene")]
    [Tooltip("Full path of the enabled gameplay scene in Build Settings.")]
    [SerializeField] private string _gameplayScenePath = "Assets/Scenes/SampleScene.unity";

    [Header("Menu Buttons")]
    [SerializeField] private UnityEngine.UI.Button _startButton;
    [SerializeField] private UnityEngine.UI.Button _exitButton;

    private bool _transitionStarted;
    private bool _previousCursorVisible;
    private CursorLockMode _previousCursorLock;
    private bool _ownsCursor;

    private void OnEnable()
    {
        _previousCursorVisible = Cursor.visible;
        _previousCursorLock = Cursor.lockState;
        _ownsCursor = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (_startButton != null) _startButton.onClick.AddListener(StartNewGame);
        if (_exitButton != null) _exitButton.onClick.AddListener(ExitGame);
    }

    private void Start()
    {
        if (_startButton != null) _startButton.Select();
    }

    private void OnDisable()
    {
        if (_startButton != null) _startButton.onClick.RemoveListener(StartNewGame);
        if (_exitButton != null) _exitButton.onClick.RemoveListener(ExitGame);
        RestoreCursor();
    }

    public void StartNewGame()
    {
        if (_transitionStarted) return;
        if (string.IsNullOrEmpty(_gameplayScenePath) || !Application.CanStreamedLevelBeLoaded(_gameplayScenePath))
        {
            Debug.LogError("The main menu gameplay scene must be enabled in Build Settings: " + _gameplayScenePath, this);
            return;
        }

        _transitionStarted = true;
        if (_startButton != null) _startButton.interactable = false;
        if (_exitButton != null) _exitButton.interactable = false;
        RestoreCursor();
        Time.timeScale = 1f;
        SceneManager.LoadScene(_gameplayScenePath, LoadSceneMode.Single);
    }

    public void ExitGame()
    {
        if (_transitionStarted) return;
        if (Application.isEditor)
        {
            Debug.Log("Exit Game closes the standalone application. It does not close the Unity Editor.", this);
            return;
        }
        _transitionStarted = true;
        Application.Quit();
    }

    private void RestoreCursor()
    {
        if (!_ownsCursor) return;
        _ownsCursor = false;
        Cursor.lockState = _previousCursorLock;
        Cursor.visible = _previousCursorVisible;
    }
}
