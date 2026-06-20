using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// DialogManager - Fixed version:
/// - Bug dialog ngulang di akhir: pakai _isAdvancing flag
/// - Subtitle respects ToggleSubtitles setting
/// - Input E hanya diproses sekali per frame (no double-trigger)
/// </summary>
public class DialogManager : MonoBehaviour
{
    public static DialogManager Instance { get; private set; }
    public static event Action OnDialogFinished;

    [Header("UI References — Dialog Box")]
    public CanvasGroup          DialogPanel;
    public Image                PortraitFrame;
    public Image                PortraitImage;
    public TextMeshProUGUI      SpeakerNameText;
    public TextMeshProUGUI      DialogText;
    public GameObject           ContinueIndicator;

    [Header("UI References — Subtitle")]
    public TextMeshProUGUI      SubtitleText;
    public CanvasGroup          SubtitlePanel;

    [Header("Settings")]
    public bool  UseTypewriterEffect    = true;
    public float DefaultTypeSpeed       = 0.04f;
    public bool  SkipTypewriterOnClick  = true;
    

    [Header("Audio")]
    public AudioClip DialogOpenSFX;
    public AudioClip DialogCloseSFX;
    public AudioClip TextBlipSFX;
    [Range(0f, 1f)]
    public float BlipVolume             = 0.15f;
    public int   BlipEveryNChars        = 2;

    // ── State ─────────────────────────────────────────────────────────────────
    public bool       IsDialogActive   { get; private set; } = false;
    public bool       IsTyping         => _isTyping;
    public DialogData CurrentDialogData => _currentData;

    private DialogData  _currentData;
    private int         _lineIndex      = 0;
    private Coroutine   _typeCoroutine;
    private bool        _isTyping       = false;
    private bool        _skipRequested  = false;
    private bool        _isAdvancing    = false;   // ← FIX: cegah double-advance
    private int         _blipCounter    = 0;

    public static event System.Action      OnDialogStart;
    public static event System.Action      OnDialogEnd;
    public static event System.Action<int> OnLineChanged;

    // ── Init ──────────────────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (DialogPanel)       DialogPanel.alpha       = 0f;
        if (SubtitlePanel)     SubtitlePanel.alpha      = 0f;
        if (ContinueIndicator) ContinueIndicator.SetActive(false);
    }

    // ── Update — input handler ─────────────────────────────────────────────────
    // Tombol untuk lanjut dialog: Klik Kiri atau Space SAJA
    // Tombol E/Interact TIDAK bisa lanjut dialog (hanya untuk memulai interaksi)
    void Update()
    {
        if (!IsDialogActive) return;
        if (_isAdvancing)    return;

        // Hanya klik kiri ATAU Space yang bisa advance dialog
        bool pressAdvance = Input.GetMouseButtonDown(0)
                         || Input.GetKeyDown(KeyCode.Return);

        if (!pressAdvance) return;

        if (_isTyping && SkipTypewriterOnClick)
        {
            // Skip typewriter — tampilkan teks penuh seketika
            _skipRequested = true;
        }
        else if (!_isTyping)
        {
            // Lanjut ke baris berikutnya
            StartCoroutine(AdvanceLineSafe());
        }
    }

    // ── Advance dengan flag untuk cegah double-trigger ────────────────────────
    private IEnumerator AdvanceLineSafe()
    {
        _isAdvancing = true;

        _lineIndex++;
        if (_lineIndex >= _currentData.Lines.Length)
        {
            EndDialog();
        }
        else
        {
            ShowLine(_lineIndex);
        }

        // Tunggu 1 frame sebelum menerima input lagi
        yield return null;
        _isAdvancing = false;
    }

    // ── Public API ────────────────────────────────────────────────────────────
    public void StartDialog(DialogData data)
    {
        if (data == null || data.Lines == null || data.Lines.Length == 0) return;
        if (IsDialogActive) return;

        _currentData   = data;
        _lineIndex     = 0;
        _isAdvancing   = false;
        _isTyping      = false;
        _skipRequested = false;
        IsDialogActive = true;

        if (data.LockPlayer && FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = false;
            FirstPersonController.Instance.LockCursor(false);
        }

        if (data.BackgroundMusic != null)
            AudioManager.Instance?.PlayMusic(data.BackgroundMusic, fadeIn: true);

        AudioManager.Instance?.PlayUI(DialogOpenSFX);
        OnDialogStart?.Invoke();

        StartCoroutine(ShowDialogPanel(() =>
        {
            // Tunggu 1 frame setelah panel muncul baru tampilkan line pertama
            // Ini mencegah E yang sama (untuk start dialog) langsung advance
            StartCoroutine(ShowLineNextFrame(0));
        }));
    }

    private IEnumerator ShowLineNextFrame(int index)
    {
        _isAdvancing = true;
        yield return null;          // skip 1 frame
        yield return null;          // skip 1 frame lagi untuk safety
        _isAdvancing = false;
        ShowLine(index);
    }

    public void EndDialog()
    {
        if (!IsDialogActive) return;

        if (_typeCoroutine != null) { StopCoroutine(_typeCoroutine); _typeCoroutine = null; }
        _isTyping      = false;
        _isAdvancing   = false;
        _skipRequested = false;
        IsDialogActive = false;

        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = true;
            FirstPersonController.Instance.LockCursor(true);
        }

        AudioManager.Instance?.PlayUI(DialogCloseSFX);
        OnDialogEnd?.Invoke();

        OnDialogFinished?.Invoke();

        StartCoroutine(HideDialogPanel());
        HideSubtitle();
    }

    // ── Line Handling ─────────────────────────────────────────────────────────
    private void ShowLine(int index)
    {
        if (_typeCoroutine != null) { StopCoroutine(_typeCoroutine); _typeCoroutine = null; }
        _isTyping      = false;
        _skipRequested = false;

        var line = _currentData.Lines[index];
        OnLineChanged?.Invoke(index);

        if (SpeakerNameText)
        {
            SpeakerNameText.text    = line.SpeakerName;
            SpeakerNameText.enabled = !string.IsNullOrEmpty(line.SpeakerName);
        }

        bool hasPortrait = line.SpeakerPortrait != null;
        if (PortraitFrame)  PortraitFrame.gameObject.SetActive(hasPortrait);
        if (PortraitImage && hasPortrait) PortraitImage.sprite = line.SpeakerPortrait;

        if (ContinueIndicator) ContinueIndicator.SetActive(false);

        if (line.VoiceClip != null)
            AudioManager.Instance?.PlaySFX(line.VoiceClip);

        if (UseTypewriterEffect)
            _typeCoroutine = StartCoroutine(TypewriterEffect(line));
        else
        {
            if (DialogText) DialogText.text = line.Text;
            ShowSubtitle(line);
            OnLineFinished(line);
        }
    }

    private IEnumerator TypewriterEffect(DialogData.DialogLine line)
    {
        _isTyping      = true;
        _skipRequested = false;
        _blipCounter   = 0;

        if (DialogText) DialogText.text = "";
        ShowSubtitle(line);

        float speed    = line.TypewriterSpeed > 0 ? line.TypewriterSpeed : DefaultTypeSpeed;
        string fullText = line.Text;

        for (int i = 0; i <= fullText.Length; i++)
        {
            if (_skipRequested)
            {
                if (DialogText) DialogText.text = fullText;
                break;
            }

            if (DialogText) DialogText.text = fullText.Substring(0, i);

            if (i < fullText.Length && fullText[i] != ' ')
            {
                _blipCounter++;
                if (_blipCounter >= BlipEveryNChars && TextBlipSFX != null)
                {
                    _blipCounter = 0;
                    AudioManager.Instance?.PlayUI(TextBlipSFX, BlipVolume);
                }
            }

            yield return new WaitForSecondsRealtime(speed);  // ← RealTime agar jalan saat pause
        }

        _isTyping      = false;
        _skipRequested = false;
        OnLineFinished(line);
    }

    private void OnLineFinished(DialogData.DialogLine line)
    {
        if (ContinueIndicator)
            ContinueIndicator.SetActive(line.AutoAdvanceDelay <= 0);

        if (line.AutoAdvanceDelay > 0)
            StartCoroutine(AutoAdvance(line.AutoAdvanceDelay));
    }

    private IEnumerator AutoAdvance(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (IsDialogActive && !_isAdvancing)
            StartCoroutine(AdvanceLineSafe());
    }

    // ── Subtitle — cek setting SubtitlesEnabled ───────────────────────────────
    private void ShowSubtitle(DialogData.DialogLine line)
    {
        if (SubtitlePanel == null) return;

        // Cek apakah subtitle diaktifkan di Settings
        bool subtitlesOn = SettingsManager.Instance == null
            || SettingsManager.Instance.SubtitlesEnabled;

        if (!subtitlesOn)
        {
            SubtitlePanel.alpha = 0f;
            return;
        }

        if (SubtitleText != null)
            SubtitleText.text = string.IsNullOrEmpty(line.SpeakerName)
                ? line.Text
                : $"<b>{line.SpeakerName}:</b> {line.Text}";

        StartCoroutine(FadeCanvasGroup(SubtitlePanel, SubtitlePanel.alpha, 1f, 0.25f));
    }

    private void HideSubtitle()
    {
        if (SubtitlePanel == null) return;
        StartCoroutine(FadeCanvasGroup(SubtitlePanel, SubtitlePanel.alpha, 0f, 0.3f));
    }

    // ── Panel Fade ────────────────────────────────────────────────────────────
    private IEnumerator ShowDialogPanel(System.Action onDone)
    {
        if (DialogPanel == null) { onDone?.Invoke(); yield break; }
        yield return StartCoroutine(FadeCanvasGroup(DialogPanel, 0f, 1f, 0.3f));
        onDone?.Invoke();
    }

    private IEnumerator HideDialogPanel()
    {
        if (DialogPanel == null) yield break;
        yield return StartCoroutine(FadeCanvasGroup(DialogPanel, 1f, 0f, 0.3f));
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float dur)
    {
        float t  = 0f;
        cg.alpha = from;
        while (t < dur)
        {
            t        += Time.unscaledDeltaTime;
            cg.alpha  = Mathf.Lerp(from, to, t / dur);
            yield return null;
        }
        cg.alpha = to;
    }
}