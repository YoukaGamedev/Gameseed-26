using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// GameManager - Singleton core manager for game state.
/// Attach to a persistent GameObject in the first scene (SplashScreen).
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // ── Scene Build Index Constants ──────────────────────────────────────────
    public const int SCENE_SPLASH      = 0;
    public const int SCENE_MAIN_MENU   = 1;
    public const int SCENE_LOADING     = 2;   // Additive loading screen scene
    public const int SCENE_GAME        = 3;   // First gameplay scene
    public const int SCENE_CREDITS     = 4;

    // ── Game State ───────────────────────────────────────────────────────────
    public enum GameState { Splash, MainMenu, Loading, Playing, Paused, Credits }
    public GameState CurrentState { get; private set; } = GameState.Splash;

    // ── Events ───────────────────────────────────────────────────────────────
    public static event System.Action<GameState> OnGameStateChanged;
    public static event System.Action<float>     OnLoadingProgress;   // 0..1
    public static event System.Action            OnGameLoaded;

    private AsyncOperation _loadingOperation;

    // ── Init ─────────────────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        SetState(GameState.Splash);
    }

    // ── State Machine ─────────────────────────────────────────────────────────
    public void SetState(GameState newState)
    {
        CurrentState = newState;
        OnGameStateChanged?.Invoke(newState);

        switch (newState)
        {
            case GameState.Playing:
                Time.timeScale = 1f;
                break;
            case GameState.Paused:
                Time.timeScale = 0f;
                break;
        }
    }

    // ── Scene Navigation ──────────────────────────────────────────────────────
    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SCENE_MAIN_MENU);
        SetState(GameState.MainMenu);
    }

    /// <summary>Starts async load with loading screen overlay.</summary>
    public void LoadGame(int targetSceneIndex = SCENE_GAME)
    {
        StartCoroutine(LoadSceneAsync(targetSceneIndex));
    }

    public void LoadCredits()
    {
        SceneManager.LoadScene(SCENE_CREDITS);
        SetState(GameState.Credits);
    }

    public void ResumeGame()
    {
        SetState(GameState.Playing);
    }

    public void PauseGame()
    {
        SetState(GameState.Paused);
    }

    public void QuitToMainMenu()
    {
        Time.timeScale = 1f;
        SetState(GameState.MainMenu);
        SceneManager.LoadScene(SCENE_MAIN_MENU);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ── Async Loading ─────────────────────────────────────────────────────────
    private IEnumerator LoadSceneAsync(int sceneIndex)
    {
        SetState(GameState.Loading);

        // Load the loading screen additively first
        AsyncOperation loadingScreenOp = SceneManager.LoadSceneAsync(SCENE_LOADING, LoadSceneMode.Additive);
        yield return loadingScreenOp;

        // Small delay so loading screen fully appears
        yield return new WaitForSeconds(0.1f);

        // Start loading the actual scene (don't activate yet)
        _loadingOperation = SceneManager.LoadSceneAsync(sceneIndex);
        _loadingOperation.allowSceneActivation = false;

        float displayProgress = 0f;

        while (!_loadingOperation.isDone)
        {
            // Unity reports 0..0.9 for loading, then jumps to 1 when activated
            float targetProgress = Mathf.Clamp01(_loadingOperation.progress / 0.9f);

            // Smooth the progress bar movement
            displayProgress = Mathf.MoveTowards(displayProgress, targetProgress, Time.deltaTime * 0.8f);
            OnLoadingProgress?.Invoke(displayProgress);

            if (_loadingOperation.progress >= 0.9f)
            {
                // Ensure bar reaches 100% visually before switching scenes
                displayProgress = Mathf.MoveTowards(displayProgress, 1f, Time.deltaTime * 0.5f);
                OnLoadingProgress?.Invoke(displayProgress);

                if (displayProgress >= 0.99f)
                {
                    OnGameLoaded?.Invoke();
                    yield return new WaitForSeconds(0.4f); // Brief pause at 100%
                    _loadingOperation.allowSceneActivation = true;
                }
            }

            yield return null;
        }

        // Unload the loading screen overlay
        SceneManager.UnloadSceneAsync(SCENE_LOADING);
        SetState(GameState.Playing);
    }
}
