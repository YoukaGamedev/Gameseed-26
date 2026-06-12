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

        // ── 1. Load loading screen additively ────────────────────────────────
        bool loadingSceneLoaded = false;

        // Check if loading scene is already open (edge case)
        Scene loadingScene = SceneManager.GetSceneByBuildIndex(SCENE_LOADING);
        if (!loadingScene.isLoaded)
        {
            AsyncOperation loadingScreenOp = SceneManager.LoadSceneAsync(SCENE_LOADING, LoadSceneMode.Additive);

            // Wait until fully loaded
            while (!loadingScreenOp.isDone)
                yield return null;

            loadingSceneLoaded = true;
        }
        else
        {
            loadingSceneLoaded = false; // was already open, don't unload it
        }

        // Small delay so loading screen canvas renders at least one frame
        yield return new WaitForEndOfFrame();
        yield return new WaitForSeconds(0.15f);

        // ── 2. Begin loading target scene (hold activation) ──────────────────
        _loadingOperation = SceneManager.LoadSceneAsync(sceneIndex);
        _loadingOperation.allowSceneActivation = false;

        float displayProgress = 0f;

        while (!_loadingOperation.isDone)
        {
            // Unity reports 0..0.9 during load, then stalls until allowSceneActivation
            float targetProgress = Mathf.Clamp01(_loadingOperation.progress / 0.9f);

            displayProgress = Mathf.MoveTowards(displayProgress, targetProgress, Time.deltaTime * 0.8f);
            OnLoadingProgress?.Invoke(displayProgress);

            if (_loadingOperation.progress >= 0.9f)
            {
                // Drive bar to 100% visually before activating
                displayProgress = Mathf.MoveTowards(displayProgress, 1f, Time.deltaTime * 0.5f);
                OnLoadingProgress?.Invoke(displayProgress);

                if (displayProgress >= 0.99f)
                {
                    OnGameLoaded?.Invoke();
                    yield return new WaitForSeconds(0.4f);
                    _loadingOperation.allowSceneActivation = true;
                }
            }

            yield return null;
        }

        // ── 3. Unload loading screen (only if we loaded it) ──────────────────
        if (loadingSceneLoaded)
        {
            // Re-fetch scene reference after other scenes have loaded
            Scene sceneToUnload = SceneManager.GetSceneByBuildIndex(SCENE_LOADING);
            if (sceneToUnload.isLoaded)
            {
                AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(sceneToUnload);
                while (unloadOp != null && !unloadOp.isDone)
                    yield return null;
            }
            else
            {
                Debug.LogWarning("[GameManager] Loading scene was already unloaded — skipping UnloadSceneAsync.");
            }
        }

        SetState(GameState.Playing);
    }
}
