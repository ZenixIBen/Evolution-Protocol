using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class GameStateController : MonoBehaviour
{
    public enum GameState { Playing, Paused, GameOver }
    public static GameStateController Instance { get; private set; }
    public static bool GameplayBlocked => Instance != null && Instance.State != GameState.Playing;
    public GameState State { get; private set; } = GameState.Playing;
    public event Action StateChanged;

    [Header("Scene References")]
    [SerializeField] private UnityEngine.InputSystem.PlayerInput _playerInput;
    [SerializeField] private GameObject _pausePanel;
    [SerializeField] private GameObject _deathPanel;
    [SerializeField] private UnityEngine.UI.Button _resumeButton;

    private UnityEngine.InputSystem.InputAction _pauseAction;
    private UnityEngine.InputSystem.InputAction _restartAction;
    private readonly List<UnityEngine.InputSystem.InputActionMap> _enabledMaps = new List<UnityEngine.InputSystem.InputActionMap>();
    private float _initialTimeScale;
    private float _previousTimeScale;
    private bool _inputWasEnabled;
    private bool _ownsFreeze;
    private bool _cursorVisible;
    private CursorLockMode _cursorLock;
    private int _deathFrame;
    private bool _restartArmed;
    private bool _restarting;

    private void Awake()
    {
        Instance = this;
        _initialTimeScale = Time.timeScale;
        _pauseAction = new UnityEngine.InputSystem.InputAction("Pause", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/escape");
        _restartAction = new UnityEngine.InputSystem.InputAction("Restart", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/anyKey");
        _pauseAction.performed += OnPause;
        _restartAction.performed += OnRestart;
        _restartAction.canceled += OnRestartReleased;
        if (_pausePanel != null) _pausePanel.SetActive(false);
        if (_deathPanel != null) _deathPanel.SetActive(false);
    }

    private void OnEnable()
    {
        _pauseAction.Enable();
        if (_resumeButton != null) _resumeButton.onClick.AddListener(ResumeGame);
    }

    private void OnDisable()
    {
        _pauseAction.Disable();
        _restartAction.Disable();
        if (_resumeButton != null) _resumeButton.onClick.RemoveListener(ResumeGame);
        ReleaseFreeze();
    }

    private void OnDestroy()
    {
        _pauseAction.Dispose();
        _restartAction.Dispose();
        if (Instance == this) Instance = null;
    }

    private void OnPause(UnityEngine.InputSystem.InputAction.CallbackContext context)
    {
        if (State != GameState.GameOver) TogglePause();
    }

    private void OnRestart(UnityEngine.InputSystem.InputAction.CallbackContext context)
    {
        if (_restartArmed && Time.frameCount > _deathFrame) RestartGame();
    }

    private void OnRestartReleased(UnityEngine.InputSystem.InputAction.CallbackContext context)
    {
        _restartArmed = true;
    }

    public void TogglePause()
    {
        if (State == GameState.GameOver || _restarting) return;
        if (State == GameState.Paused) { ResumeGame(); return; }
        State = GameState.Paused;
        Freeze();
        if (_pausePanel != null) _pausePanel.SetActive(true);
        if (_resumeButton != null) _resumeButton.Select();
        StateChanged?.Invoke();
    }

    public void ResumeGame()
    {
        if (State != GameState.Paused || _restarting) return;
        if (_pausePanel != null) _pausePanel.SetActive(false);
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        State = GameState.Playing;
        StateChanged?.Invoke();
        ReleaseFreeze();
    }

    public void TriggerGameOver()
    {
        if (State == GameState.GameOver || _restarting) return;
        State = GameState.GameOver;
        Freeze();
        if (_pausePanel != null) _pausePanel.SetActive(false);
        if (_deathPanel != null) _deathPanel.SetActive(true);
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        _deathFrame = Time.frameCount;
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        _restartArmed = keyboard == null || !keyboard.anyKey.isPressed;
        _restartAction.Enable();
        StateChanged?.Invoke();
    }

    public void RestartGame()
    {
        if (State != GameState.GameOver || _restarting) return;
        _restarting = true;
        _restartAction.Disable();
        ReleaseFreeze();
        Time.timeScale = _initialTimeScale;
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

    private void Freeze()
    {
        if (_ownsFreeze) return;
        _ownsFreeze = true;
        _previousTimeScale = Time.timeScale;
        _cursorVisible = Cursor.visible;
        _cursorLock = Cursor.lockState;
        _enabledMaps.Clear();
        if (_playerInput != null)
        {
            _inputWasEnabled = _playerInput.enabled;
            if (_playerInput.actions != null)
                foreach (var map in _playerInput.actions.actionMaps)
                    if (map.enabled) _enabledMaps.Add(map);
            _playerInput.enabled = false;
        }
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ReleaseFreeze()
    {
        if (!_ownsFreeze) return;
        _ownsFreeze = false;
        Time.timeScale = _previousTimeScale;
        Cursor.lockState = _cursorLock;
        Cursor.visible = _cursorVisible;
        if (_playerInput != null)
        {
            _playerInput.enabled = _inputWasEnabled;
            if (_inputWasEnabled)
                foreach (var map in _enabledMaps) map.Enable();
        }
        _enabledMaps.Clear();
    }
}
