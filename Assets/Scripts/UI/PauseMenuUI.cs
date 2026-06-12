using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// PauseMenuUI - In-game pause menu overlay.
/// Press Escape to open/close.
///
/// PENTING: 
///   - GameObject PauseMenu harus SELALU ACTIVE di scene
///   - MenuPanel TIDAK boleh punya CanvasGroup (biarkan parent yang kontrol)
///   - Visibilitas dikontrol lewat CanvasGroup di root saja
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class PauseMenuUI : MonoBehaviour
{
    [Header("Main Buttons")]
    public Button BtnResume;
    public Button BtnSettings;
    public Button BtnCredits;
    public Button BtnQuitToMenu;
    public Button BtnQuitToDesktop;

    [Header("Confirm Quit Subpanel")]
    public UIAnimator      ConfirmQuitPanel;
    public TextMeshProUGUI ConfirmMessageText;
    public Button          BtnConfirmYes;
    public Button          BtnConfirmNo;

    [Header("Settings & Credits")]
    public SettingsUI SettingsPanel;
    public CreditsUI  CreditsPanel;

    [Header("Audio")]
    public AudioClip OpenSFX;
    public AudioClip CloseSFX;
    public AudioClip ClickSFX;

    private CanvasGroup  _cg;
    private bool         _isPaused;
    private bool         _initialized;
    private bool         _listenersWired;

    private enum QuitTarget { Desktop, MainMenu }
    private QuitTarget _pendingQuit;

    // ── Init ──────────────────────────────────────────────────────────────────
    void Awake() => EnsureInit();
    void Start()  => EnsureInit();

    private void EnsureInit()
    {
        if (_initialized) return;
        _initialized = true;

        _cg = GetComponent<CanvasGroup>();

        // Sembunyikan via CanvasGroup — GameObject TETAP ACTIVE
        // supaya Update() berjalan untuk deteksi Escape
        _cg.alpha          = 0f;
        _cg.interactable   = false;
        _cg.blocksRaycasts = false;

        // Pastikan TIDAK ada CanvasGroup lain di child MenuPanel
        // yang bisa memblokir interaksi
        SanitizeChildCanvasGroups();

        ConfirmQuitPanel?.HideImmediate();
        EnsureListeners();
    }

    /// <summary>
    /// Cek child CanvasGroup yang mungkin memblokir input.
    /// MenuPanel child tidak perlu CanvasGroup — hapus otomatis.
    /// </summary>
    private void SanitizeChildCanvasGroups()
    {
        // Cari semua CanvasGroup di children (bukan di root ini)
        var childGroups = GetComponentsInChildren<CanvasGroup>(true);
        foreach (var cg in childGroups)
        {
            if (cg.gameObject == gameObject) continue; // skip root
            // Kalau CanvasGroup di child dengan interactable=false, set ke true
            // KECUALI ConfirmQuitPanel yang dikelola UIAnimator
            if (ConfirmQuitPanel != null &&
                cg.gameObject == ConfirmQuitPanel.gameObject) continue;
            if (SettingsPanel != null &&
                cg.gameObject == SettingsPanel.gameObject) continue;
            if (CreditsPanel != null &&
                cg.gameObject == CreditsPanel.gameObject) continue;

            // Child CanvasGroup lain yang tidak dikelola: pastikan interactable
            if (!cg.interactable)
            {
                cg.interactable   = true;
                cg.blocksRaycasts = true;
                cg.alpha          = 1f;
                Debug.Log($"[PauseMenuUI] Fixed CanvasGroup on {cg.gameObject.name}");
            }
        }
    }

    private void EnsureListeners()
    {
        if (_listenersWired) return;
        _listenersWired = true;

        BtnResume?.onClick.AddListener(OnResume);
        BtnSettings?.onClick.AddListener(OnSettings);
        BtnCredits?.onClick.AddListener(OnCredits);
        BtnQuitToMenu?.onClick.AddListener(OnQuitToMenu);
        BtnQuitToDesktop?.onClick.AddListener(OnQuitToDesktop);
        BtnConfirmYes?.onClick.AddListener(OnConfirmQuit);
        BtnConfirmNo?.onClick.AddListener(OnCancelQuit);
    }

    // ── Update: Escape Key ────────────────────────────────────────────────────
    void Update()
    {
        // Cek input dengan unscaled time aman karena GetKeyDown tidak terpengaruh timeScale
        bool pauseKey = InputManager.Instance != null
            ? InputManager.Instance.GetKeyDown(InputManager.GameAction.Pause)
            : Input.GetKeyDown(KeyCode.Escape);

        if (pauseKey) TogglePause();
    }

    // ── Pause / Resume ────────────────────────────────────────────────────────
    public void TogglePause()
    {
        if (_isPaused) ClosePause();
        else           OpenPause();
    }

    public void OpenPause()
    {
        if (_isPaused) return;
        _isPaused = true;

        // Unlock cursor supaya bisa klik tombol pause menu
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;

        // Matikan look supaya kamera tidak ikut mouse
        if (FirstPersonController.Instance != null)
            FirstPersonController.Instance.CanLook = false;

        GameManager.Instance?.PauseGame();
        AudioManager.Instance?.PlayUI(OpenSFX);

        StopAllCoroutines();
        StartCoroutine(FadeIn());
    }

    public void ClosePause()
    {
        if (!_isPaused) return;
        _isPaused = false;

        AudioManager.Instance?.PlayUI(CloseSFX);
        ConfirmQuitPanel?.Hide();

        if (SettingsPanel != null && SettingsPanel.gameObject.activeSelf)
            SettingsPanel.Close();
        if (CreditsPanel != null && CreditsPanel.gameObject.activeSelf)
            CreditsPanel.Close();

        StopAllCoroutines();
        StartCoroutine(FadeOut(() =>
        {
            // Lock cursor kembali dan aktifkan look
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;

            if (FirstPersonController.Instance != null)
                FirstPersonController.Instance.CanLook = true;

            GameManager.Instance?.ResumeGame();
        }));
    }

    // ── Fade (pakai unscaledDeltaTime — jalan saat timeScale = 0) ─────────────
    private System.Collections.IEnumerator FadeIn()
    {
        _cg.alpha          = 0f;
        _cg.interactable   = false;
        _cg.blocksRaycasts = true;  // blokir raycast dari awal biar tidak klik dunia

        float t = 0f, dur = 0.2f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            _cg.alpha = Mathf.Clamp01(t / dur);
            yield return null;
        }

        _cg.alpha          = 1f;
        _cg.interactable   = true;  // ← AKTIFKAN setelah fade selesai
        _cg.blocksRaycasts = true;
    }

    private System.Collections.IEnumerator FadeOut(System.Action onDone = null)
    {
        _cg.interactable   = false;
        _cg.blocksRaycasts = false;

        float t = 0f, dur = 0.18f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            _cg.alpha = Mathf.Clamp01(1f - t / dur);
            yield return null;
        }

        _cg.alpha = 0f;
        onDone?.Invoke();
    }

    // ── Button Handlers ───────────────────────────────────────────────────────
    private void OnResume()
    {
        PlayClick();
        ClosePause();
    }

    private void OnSettings()
    {
        PlayClick();
        SettingsPanel?.Open();
    }

    private void OnCredits()
    {
        PlayClick();
        CreditsPanel?.Open();
    }

    private void OnQuitToMenu()
    {
        PlayClick();
        _pendingQuit = QuitTarget.MainMenu;
        if (ConfirmMessageText)
            ConfirmMessageText.text = "Return to Main Menu?\nUnsaved progress will be lost.";
        ConfirmQuitPanel?.Show();
    }

    private void OnQuitToDesktop()
    {
        PlayClick();
        _pendingQuit = QuitTarget.Desktop;
        if (ConfirmMessageText)
            ConfirmMessageText.text = "Quit to Desktop?\nUnsaved progress will be lost.";
        ConfirmQuitPanel?.Show();
    }

    private void OnConfirmQuit()
    {
        PlayClick();
        Time.timeScale = 1f;
        _isPaused = false;
        switch (_pendingQuit)
        {
            case QuitTarget.MainMenu: GameManager.Instance?.QuitToMainMenu(); break;
            case QuitTarget.Desktop:  GameManager.Instance?.QuitGame();       break;
        }
    }

    private void OnCancelQuit()
    {
        PlayClick();
        ConfirmQuitPanel?.Hide();
    }

    private void PlayClick() => AudioManager.Instance?.PlayUI(ClickSFX);

    public bool IsPaused => _isPaused;
}