using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// MainMenuUI - Controls the main menu screen.
///
/// SCENE HIERARCHY (MainMenu scene):
///   Canvas
///   └─ Background (Image - game art or gradient)
///   └─ TitlePanel
///      └─ TitleText (TextMeshPro)
///      └─ SubtitleText (TextMeshPro)
///   └─ ButtonPanel (UIAnimator)
///      └─ BtnPlay    (Button)
///      └─ BtnSettings (Button)
///      └─ BtnCredits  (Button)
///      └─ BtnQuit     (Button)
///   └─ VersionText (TextMeshPro, bottom-left)
///   └─ ConfirmQuitPanel (UIAnimator - starts hidden)
///      └─ ConfirmText
///      └─ BtnConfirmYes
///      └─ BtnConfirmNo
///   └─ FadeOverlay (Image, black, starts transparent)
///
/// SETUP: Attach this script to the Canvas or a persistent UI Manager GO.
/// Wire all references in the Inspector.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [Header("Panels")]
    public UIAnimator ButtonPanel;
    public UIAnimator ConfirmQuitPanel;

    [Header("Buttons")]
    public Button BtnPlay;
    public Button BtnSettings;
    public Button BtnCredits;
    public Button BtnQuit;
    public Button BtnConfirmYes;
    public Button BtnConfirmNo;

    [Header("Text")]
    public TextMeshProUGUI VersionText;
    public TextMeshProUGUI TitleText;

    [Header("Fade Overlay")]
    public Image FadeOverlay;

    [Header("Audio Clips")]
    public AudioClip MenuMusic;
    public AudioClip ButtonClickSFX;
    public AudioClip ButtonHoverSFX;

    [Header("Settings & Credits Prefabs")]
    [Tooltip("Assign the Settings panel GO (scene or instantiated).")]
    public SettingsUI SettingsPanelPrefab;
    [Tooltip("Assign the Credits panel GO.")]
    public CreditsUI  CreditsPanelPrefab;

    private SettingsUI _settingsPanel;
    private CreditsUI  _creditsPanel;
    private bool _isTransitioning = false;

    void Start()
    {
        // Version label
        if (VersionText)
            VersionText.text = $"v{Application.version}";

        // Wire buttons
        BtnPlay?.onClick.AddListener(OnPlayClicked);
        BtnSettings?.onClick.AddListener(OnSettingsClicked);
        BtnCredits?.onClick.AddListener(OnCreditsClicked);
        BtnQuit?.onClick.AddListener(OnQuitClicked);
        BtnConfirmYes?.onClick.AddListener(OnConfirmQuit);
        BtnConfirmNo?.onClick.AddListener(OnCancelQuit);

        // Add hover sounds to all buttons
        AddHoverSound(BtnPlay);
        AddHoverSound(BtnSettings);
        AddHoverSound(BtnCredits);
        AddHoverSound(BtnQuit);

        // Init panels
        ConfirmQuitPanel?.HideImmediate();

        // Prepare sub-panels
        if (SettingsPanelPrefab != null)
        {
            _settingsPanel = SettingsPanelPrefab;
            _settingsPanel.GetComponent<UIAnimator>()?.HideImmediate();
        }
        if (CreditsPanelPrefab != null)
        {
            _creditsPanel = CreditsPanelPrefab;
            _creditsPanel.GetComponent<UIAnimator>()?.HideImmediate();
        }

        // Start music
        if (MenuMusic)
            AudioManager.Instance?.PlayMusic(MenuMusic, fadeIn: true);

        // Fade in
        if (FadeOverlay) FadeOverlay.color = Color.black;
        ButtonPanel?.HideImmediate();
        StartCoroutine(FadeInMenu());
    }

    private System.Collections.IEnumerator FadeInMenu()
    {
        yield return new WaitForSeconds(0.1f);
        // Fade overlay out
        if (FadeOverlay)
        {
            float t = 0f;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                FadeOverlay.color = new Color(0, 0, 0, 1f - t / 0.6f);
                yield return null;
            }
            FadeOverlay.color = new Color(0, 0, 0, 0);
        }
        // Animate in buttons
        ButtonPanel?.Show();
    }

    // ── Button Handlers ───────────────────────────────────────────────────────
    private void OnPlayClicked()
    {
        if (_isTransitioning) return;
        PlayClickSound();
        _isTransitioning = true;
        ButtonPanel?.Hide(() =>
        {
            GameManager.Instance.LoadGame(GameManager.SCENE_GAME);
        });
    }

    private void OnSettingsClicked()
    {
        if (_isTransitioning) return;
        PlayClickSound();
        if (_settingsPanel != null)
        {
            ButtonPanel?.Hide();
            _settingsPanel.Open(onClose: () => ButtonPanel?.Show());
        }
        else
        {
            Debug.LogWarning("MainMenuUI: SettingsPanel not assigned!");
        }
    }

    private void OnCreditsClicked()
    {
        if (_isTransitioning) return;
        PlayClickSound();
        if (_creditsPanel != null)
        {
            ButtonPanel?.Hide();
            _creditsPanel.Open(onClose: () => ButtonPanel?.Show());
        }
        else
        {
            GameManager.Instance.LoadCredits();
        }
    }

    private void OnQuitClicked()
    {
        if (_isTransitioning) return;
        PlayClickSound();
        ConfirmQuitPanel?.Show();
    }

    private void OnConfirmQuit()
    {
        PlayClickSound();
        GameManager.Instance.QuitGame();
    }

    private void OnCancelQuit()
    {
        PlayClickSound();
        ConfirmQuitPanel?.Hide();
    }

    // ── Audio ─────────────────────────────────────────────────────────────────
    private void PlayClickSound()
    {
        AudioManager.Instance?.PlayUI(ButtonClickSFX);
    }

    private void AddHoverSound(Button btn)
    {
        if (btn == null || ButtonHoverSFX == null) return;
        var trigger = btn.gameObject.GetComponent<UnityEngine.EventSystems.EventTrigger>();
        if (trigger == null) trigger = btn.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        var entry = new UnityEngine.EventSystems.EventTrigger.Entry
        {
            eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter
        };
        entry.callback.AddListener(_ => AudioManager.Instance?.PlayUI(ButtonHoverSFX));
        trigger.triggers.Add(entry);
    }
}
