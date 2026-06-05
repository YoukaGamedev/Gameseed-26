using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// PauseMenuUI - In-game pause menu overlay.
/// Handles: Resume | Settings | Credits | Quit to Main Menu | Quit to Desktop
/// Plus a shared ConfirmQuit dialog for both quit options.
///
/// HIERARCHY (add as overlay in Game scene):
///   PauseMenu (UIAnimator, CanvasGroup)
///   └─ DimBackground (Image, semi-transparent black)
///   └─ MenuPanel
///      └─ GameTitle (TextMeshPro)
///      └─ BtnResume
///      └─ BtnSettings
///      └─ BtnQuitToMenu
///      └─ BtnQuitToDesktop
///   └─ ConfirmQuitPanel (UIAnimator)
///      └─ ConfirmMessageText
///      └─ BtnConfirmYes
///      └─ BtnConfirmNo
///
/// INPUT: Press Escape to open/close. Works with new Input System too.
/// </summary>
[RequireComponent(typeof(UIAnimator))]
public class PauseMenuUI : MonoBehaviour
{
    [Header("Main Buttons")]
    public Button BtnResume;
    public Button BtnSettings;
    public Button BtnCredits;
    public Button BtnQuitToMenu;
    public Button BtnQuitToDesktop;

    [Header("Confirm Quit Subpanel")]
    public UIAnimator ConfirmQuitPanel;
    public TextMeshProUGUI ConfirmMessageText;
    public Button BtnConfirmYes;
    public Button BtnConfirmNo;

    [Header("Settings & Credits")]
    public SettingsUI SettingsPanel;
    public CreditsUI  CreditsPanel;

    [Header("Audio")]
    public AudioClip OpenSFX;
    public AudioClip CloseSFX;
    public AudioClip ClickSFX;
    public AudioClip HoverSFX;

    private UIAnimator _animator;
    private bool _isPaused = false;
    private enum QuitTarget { Desktop, MainMenu }
    private QuitTarget _pendingQuit;

    void Awake()
    {
        _animator = GetComponent<UIAnimator>();
        _animator.HideImmediate();
    }

    void Start()
    {
        // Wire main buttons
        BtnResume?.onClick.AddListener(OnResume);
        BtnSettings?.onClick.AddListener(OnSettings);
        BtnCredits?.onClick.AddListener(OnCredits);
        BtnQuitToMenu?.onClick.AddListener(OnQuitToMenu);
        BtnQuitToDesktop?.onClick.AddListener(OnQuitToDesktop);

        // Wire confirm dialog
        BtnConfirmYes?.onClick.AddListener(OnConfirmQuit);
        BtnConfirmNo?.onClick.AddListener(OnCancelQuit);

        // Hide confirm panel
        ConfirmQuitPanel?.HideImmediate();

        // Wire settings back
        if (SettingsPanel != null)
            SettingsPanel.GetComponent<UIAnimator>()?.HideImmediate();
        if (CreditsPanel != null)
            CreditsPanel.GetComponent<UIAnimator>()?.HideImmediate();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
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
        GameManager.Instance?.PauseGame();
        AudioManager.Instance?.PlayUI(OpenSFX);
        _animator.Show();
    }

    public void ClosePause()
    {
        if (!_isPaused) return;
        _isPaused = false;
        ConfirmQuitPanel?.Hide();

        if (SettingsPanel != null)
            SettingsPanel.GetComponent<UIAnimator>()?.Hide();

        _animator.Hide(() =>
        {
            GameManager.Instance?.ResumeGame();
        });
        AudioManager.Instance?.PlayUI(CloseSFX);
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
        if (SettingsPanel != null)
        {
            SettingsPanel.Open(onClose: null);
        }
    }

    private void OnCredits()
    {
        PlayClick();
        if (CreditsPanel != null)
        {
            CreditsPanel.Open(onClose: null);
        }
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
            case QuitTarget.MainMenu:
                GameManager.Instance?.QuitToMainMenu();
                break;
            case QuitTarget.Desktop:
                GameManager.Instance?.QuitGame();
                break;
        }
    }

    private void OnCancelQuit()
    {
        PlayClick();
        ConfirmQuitPanel?.Hide();
    }

    private void PlayClick()
    {
        AudioManager.Instance?.PlayUI(ClickSFX);
    }

    // ── Public API ────────────────────────────────────────────────────────────
    public bool IsPaused => _isPaused;
}
