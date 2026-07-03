using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// GameOverManager - Handle Game Over (ditangkap) dan Win (berhasil kabur).
///
/// HIERARCHY (Canvas):
///   GameOverPanel [CanvasGroup]
///   └── Background [Image hitam semi-transparan]
///   └── TitleText [TextMeshPro: "GAME OVER" atau "BERHASIL!"]
///   └── SubText [TextMeshPro: deskripsi]
///   └── BtnRetry [Button]
///   └── BtnMainMenu [Button]
///
///   WinPanel [CanvasGroup] — sama strukturnya
/// </summary>
public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance { get; private set; }

    [Header("Game Over Panel")]
    public CanvasGroup     GameOverPanel;
    public TextMeshProUGUI GameOverTitle;
    public TextMeshProUGUI GameOverSubText;
    public Button          BtnRetry;
    public Button          BtnMainMenu;
    public AudioClip       GameOverSFX;

    [Header("Win Panel")]
    public CanvasGroup     WinPanel;
    public TextMeshProUGUI WinTitle;
    public TextMeshProUGUI WinSubText;
    public Button          BtnContinue;
    public AudioClip       WinSFX;

    [Header("Win Settings")]
    public float ToBeContinuedDuration = 5f;

    [Header("Screen Effect")]
    public Image FadeOverlay;
    public float FadeInDuration = 1.5f;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        HideAll();
    }

    void OnEnable()
    {
        AnomalyAI.OnPlayerCaught += ShowGameOver;
        GameEvents.OnPlayerEscaped += ShowWin;
    }

    void OnDisable()
    {
        AnomalyAI.OnPlayerCaught -= ShowGameOver;
        GameEvents.OnPlayerEscaped -= ShowWin;
    }

    void Start()
    {
        BtnRetry?.onClick.AddListener(Retry);
        BtnMainMenu?.onClick.AddListener(GoToMainMenu);
        BtnContinue?.onClick.AddListener(Continue);
    }

    private void HideAll()
    {
        Hide(GameOverPanel);
        Hide(WinPanel);
    }

    // ── Game Over ─────────────────────────────────────────────────────────────
    public void ShowGameOver()
    {
        StartCoroutine(ShowPanelRoutine(GameOverPanel, GameOverSFX,
            "GAME OVER", "Kamu tertangkap oleh anomali..."));
    }

    // ── Win ───────────────────────────────────────────────────────────────────
    public void ShowWin()
    {
        StartCoroutine(ShowWinRoutine());
    }

    private IEnumerator ShowPanelRoutine(CanvasGroup panel, AudioClip sfx,
                                          string title, string sub)
    {
        // Freeze game
        Time.timeScale = 0f;

        // Lock cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;

        // Disable player
        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = false;
            FirstPersonController.Instance.CanLook = false;
        }

        // Fade overlay
        if (FadeOverlay != null)
        {
            FadeOverlay.gameObject.SetActive(true);
            float t = 0f;
            while (t < FadeInDuration)
            {
                t += Time.unscaledDeltaTime;
                FadeOverlay.color = new Color(0f, 0f, 0f, Mathf.Lerp(0f, 0.85f, t / FadeInDuration));
                yield return null;
            }
        }

        // SFX
        if (sfx) AudioManager.Instance?.PlayUI(sfx);

        // Set text
        if (panel == GameOverPanel)
        {
            if (GameOverTitle)   GameOverTitle.text   = title;
            if (GameOverSubText) GameOverSubText.text = sub;
        }
        else
        {
            if (WinTitle)   WinTitle.text   = title;
            if (WinSubText) WinSubText.text = sub;
        }

        // Show panel dengan fade
        yield return StartCoroutine(FadePanel(panel, 0f, 1f, 0.5f));
        panel.interactable   = true;
        panel.blocksRaycasts = true;
    }

    private IEnumerator ShowWinRoutine()
    {
        yield return StartCoroutine(ShowPanelRoutine(
            WinPanel,
            WinSFX,
            "TO BE CONTINUED...",
            "Perjalanan belum berakhir."
        ));

        yield return new WaitForSecondsRealtime(ToBeContinuedDuration);

        Time.timeScale = 1f;
        GameManager.Instance?.LoadMainMenu();
    }

    private IEnumerator FadePanel(CanvasGroup cg, float from, float to, float dur)
    {
        cg.gameObject.SetActive(true);
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Lerp(from, to, t / dur);
            yield return null;
        }
        cg.alpha = to;
    }

    private void Hide(CanvasGroup cg)
    {
        if (cg == null) return;
        cg.alpha          = 0f;
        cg.interactable   = false;
        cg.blocksRaycasts = false;
    }

    // ── Buttons ───────────────────────────────────────────────────────────────
    private void Retry()
    {
        Time.timeScale = 1f;
        GameManager.Instance?.LoadGame(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    private void GoToMainMenu()
    {
        Time.timeScale = 1f;
        GameManager.Instance?.LoadMainMenu();
    }

    private void Continue()
    {
        Time.timeScale = 1f;
        GameManager.Instance?.LoadMainMenu();
    }
}