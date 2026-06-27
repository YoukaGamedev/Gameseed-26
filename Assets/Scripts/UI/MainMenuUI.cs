using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class MainMenuUI : MonoBehaviour
{
    [Header("Intro Screen")]
    public GameObject    IntroPanel;
    public RectTransform TopCover;
    public RectTransform BottomCover;
    public CanvasGroup   TapToStartText;
    public float         IntroOpenDuration = 1.2f;

    [Header("Intro Audio")]
    public AudioClip TapToStartSFX;   // sound saat tap
    public AudioClip IntroAmbientSFX; // optional ambient sebelum music mulai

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
    [Tooltip("Image full-screen hitam untuk fade in/out. Wajib ada di atas semua UI (Sort Order tinggi).")]
    public Image FadeOverlay;
    [Tooltip("Durasi fade in saat scene pertama kali muncul.")]
    public float FadeInDuration  = 0.6f;
    [Tooltip("Durasi fade out saat transisi ke scene lain.")]
    public float FadeOutDuration = 0.5f;

    [Header("Audio Clips")]
    public AudioClip MenuMusic;
    public AudioClip ButtonClickSFX;
    public AudioClip ButtonHoverSFX;

    [Header("Settings & Credits")]
    public SettingsUI SettingsPanelPrefab;
    public CreditsUI  CreditsPanelPrefab;

    private SettingsUI _settingsPanel;
    private CreditsUI  _creditsPanel;
    private bool       _isTransitioning = false;
    private bool       _introFinished   = false;
    private bool       _introOpening    = false;

    // ── Init ──────────────────────────────────────────────────────────────────
    void Start()
    {
        // Version
        if (VersionText) VersionText.text = $"v{Application.version}";

        // Wire buttons
        BtnPlay?.onClick.AddListener(OnPlayClicked);
        BtnSettings?.onClick.AddListener(OnSettingsClicked);
        BtnCredits?.onClick.AddListener(OnCreditsClicked);
        BtnQuit?.onClick.AddListener(OnQuitClicked);
        BtnConfirmYes?.onClick.AddListener(OnConfirmQuit);
        BtnConfirmNo?.onClick.AddListener(OnCancelQuit);

        // Hover sounds
        AddHoverSound(BtnPlay);
        AddHoverSound(BtnSettings);
        AddHoverSound(BtnCredits);
        AddHoverSound(BtnQuit);
        AddHoverSound(BtnConfirmYes);
        AddHoverSound(BtnConfirmNo);

        // Init panels hidden
        ConfirmQuitPanel?.HideImmediate();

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

        // Pastikan fade overlay hitam penuh di awal
        SetFadeOverlay(1f);
        ButtonPanel?.HideImmediate();

        if (IntroPanel != null)
        {
            IntroPanel.SetActive(true);
            // Fade in dari hitam ke intro panel
            StartCoroutine(FadeOverlayTo(0f, FadeInDuration, () =>
            {
                // Optional: mainkan ambient sebelum music
                if (IntroAmbientSFX)
                    AudioManager.Instance?.PlayAmbient(IntroAmbientSFX);

                StartCoroutine(PulseTapText());
            }));
        }
        else
        {
            _introFinished = true;
            // Music langsung mulai kalau tidak ada intro
            if (MenuMusic)
                AudioManager.Instance?.PlayMusic(MenuMusic, fadeIn: true);
            StartCoroutine(FadeInMenu());
        }
    }

    void Update()
    {
        if (_introFinished || _introOpening) return;
        if (Input.anyKeyDown || Input.GetMouseButtonDown(0))
            StartCoroutine(OpenIntroSequence());
    }

    // ── Fade Overlay Helpers ──────────────────────────────────────────────────
    private void SetFadeOverlay(float alpha)
    {
        if (FadeOverlay == null) return;
        var c          = FadeOverlay.color;
        c.a            = alpha;
        FadeOverlay.color = c;
        FadeOverlay.gameObject.SetActive(true);
        // Saat alpha 0 matikan raycast supaya tidak blok klik
        FadeOverlay.raycastTarget = alpha > 0.01f;
    }

    /// <summary>Fade overlay ke target alpha, panggil callback saat selesai.</summary>
    private IEnumerator FadeOverlayTo(float target, float duration,
                                       System.Action onDone = null)
    {
        if (FadeOverlay == null) { onDone?.Invoke(); yield break; }

        FadeOverlay.gameObject.SetActive(true);
        FadeOverlay.raycastTarget = true;

        float startAlpha = FadeOverlay.color.a;
        float t          = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            SetFadeOverlay(Mathf.Lerp(startAlpha, target, t / duration));
            yield return null;
        }

        SetFadeOverlay(target);

        // Kalau sudah transparan, matikan raycast
        if (target <= 0.01f)
            FadeOverlay.raycastTarget = false;

        onDone?.Invoke();
    }

    // ── Fade In Menu (setelah intro atau langsung) ────────────────────────────
    private IEnumerator FadeInMenu()
    {
        yield return new WaitForSeconds(0.05f);
        yield return StartCoroutine(FadeOverlayTo(0f, FadeInDuration));
        ButtonPanel?.Show();
    }

    // ── Intro Sequence ────────────────────────────────────────────────────────
    private IEnumerator OpenIntroSequence()
    {
        _introOpening = true;

        // Sound saat tap
        if (TapToStartSFX)
            AudioManager.Instance?.PlayUI(TapToStartSFX);

        // Fade out "Tap to Start" text
        if (TapToStartText != null)
        {
            float t = 0f;
            float startA = TapToStartText.alpha;
            while (t < 0.25f)
            {
                t += Time.deltaTime;
                TapToStartText.alpha = Mathf.Lerp(startA, 0f, t / 0.25f);
                yield return null;
            }
            TapToStartText.alpha = 0f;
        }

        // Animasi cover buka (split ke atas & bawah)
        if (TopCover != null && BottomCover != null)
        {
            Vector2 topStart    = TopCover.anchoredPosition;
            Vector2 bottomStart = BottomCover.anchoredPosition;
            Vector2 topTarget   = topStart    + Vector2.up   * TopCover.rect.height;
            Vector2 bottomTarget= bottomStart + Vector2.down * BottomCover.rect.height;

            float timer = 0f;
            while (timer < IntroOpenDuration)
            {
                timer += Time.deltaTime;
                float n = Mathf.Clamp01(timer / IntroOpenDuration);
                n = 1f - Mathf.Pow(1f - n, 4f);   // ease out quart
                TopCover.anchoredPosition    = Vector2.Lerp(topStart,    topTarget,    n);
                BottomCover.anchoredPosition = Vector2.Lerp(bottomStart, bottomTarget, n);
                yield return null;
            }
        }

        // Mulai music main menu SETELAH tap
        if (MenuMusic)
            AudioManager.Instance?.PlayMusic(MenuMusic, fadeIn: true);

        // Stop ambient intro kalau ada
        if (IntroAmbientSFX)
            AudioManager.Instance?.StopAmbient(fade: true);

        if (IntroPanel != null)
            IntroPanel.SetActive(false);

        _introFinished = true;
        yield return StartCoroutine(FadeInMenu());
    }

    private IEnumerator PulseTapText()
    {
        while (!_introFinished)
        {
            // Fade in
            float t = 0f;
            while (t < 1f && !_introFinished)
            {
                t += Time.deltaTime;
                if (TapToStartText) TapToStartText.alpha = Mathf.Lerp(0.2f, 1f, t);
                yield return null;
            }
            // Fade out
            t = 0f;
            while (t < 1f && !_introFinished)
            {
                t += Time.deltaTime;
                if (TapToStartText) TapToStartText.alpha = Mathf.Lerp(1f, 0.2f, t);
                yield return null;
            }
        }
    }

    // ── Button Handlers ───────────────────────────────────────────────────────
    private void OnPlayClicked()
    {
        if (_isTransitioning) return;
        PlayClick();
        _isTransitioning = true;

        // Fade out sebelum load scene
        ButtonPanel?.Hide();
        StartCoroutine(FadeOverlayTo(1f, FadeOutDuration, () =>
        {
            AudioListener.volume = 0f;
            GameManager.Instance?.LoadGame(GameManager.SCENE_GAME);
        }));
    }

    private void OnSettingsClicked()
    {
        if (_isTransitioning) return;
        PlayClick();
        if (_settingsPanel != null)
        {
            ButtonPanel?.Hide();
            _settingsPanel.Open(onClose: () => ButtonPanel?.Show());
        }
        else Debug.LogWarning("MainMenuUI: SettingsPanel not assigned!");
    }

    private void OnCreditsClicked()
    {
        if (_isTransitioning) return;
        PlayClick();
        if (_creditsPanel != null)
        {
            ButtonPanel?.Hide();
            _creditsPanel.Open(onClose: () => ButtonPanel?.Show());
        }
        else
        {
            _isTransitioning = true;
            StartCoroutine(FadeOverlayTo(1f, FadeOutDuration, () =>
                GameManager.Instance?.LoadCredits()));
        }
    }

    private void OnQuitClicked()
    {
        if (_isTransitioning) return;
        PlayClick();
        ConfirmQuitPanel?.Show();
    }

    private void OnConfirmQuit()
    {
        PlayClick();
        StartCoroutine(FadeOverlayTo(1f, FadeOutDuration, () =>
            GameManager.Instance?.QuitGame()));
    }

    private void OnCancelQuit()
    {
        PlayClick();
        ConfirmQuitPanel?.Hide();
    }

    // ── Audio ─────────────────────────────────────────────────────────────────
    private void PlayClick() => AudioManager.Instance?.PlayUI(ButtonClickSFX);

    private void AddHoverSound(Button btn)
    {
        if (btn == null || ButtonHoverSFX == null) return;

        var trigger = btn.gameObject.GetComponent<EventTrigger>();
        if (trigger == null) trigger = btn.gameObject.AddComponent<EventTrigger>();

        // Cegah duplicate listener
        trigger.triggers.RemoveAll(e => e.eventID == EventTriggerType.PointerEnter);

        var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entry.callback.AddListener(_ =>
        {
            if (btn.interactable)
                AudioManager.Instance?.PlayUI(ButtonHoverSFX);
        });
        trigger.triggers.Add(entry);
    }
}