using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// SubtitleUI - Tampilan dialog/subtitle di layar.
/// Auto-sync dengan DialogManager.
///
/// HIERARCHY:
///   SubtitleRoot [Canvas / CanvasGroup]
///   └── DialogPanel [Image — background gelap semi-transparan]
///       └── SpeakerPortrait [Image] (opsional, kiri)
///       └── TextContainer
///           ├── SpeakerNameText [TextMeshPro — nama karakter]
///           └── DialogBodyText [TextMeshPro — isi dialog]
///   └── ContinueIndicator [GameObject — animasi bounce]
///       └── ContinueIcon [Image — ikon panah/segitiga]
/// </summary>
public class SubtitleUI : MonoBehaviour
{
    [Header("Panel References")]
    public CanvasGroup     RootGroup;
    public Image           DialogBackground;
    public Image           SpeakerPortrait;
    public TextMeshProUGUI SpeakerNameText;
    public TextMeshProUGUI DialogBodyText;

    [Header("Continue Indicator")]
    public GameObject  ContinueIndicator;
    public float       BounceHeight = 6f;
    public float       BounceSpeed  = 2f;

    [Header("Fade")]
    public float FadeSpeed = 6f;

    [Header("Subtitle Settings")]
    [Tooltip("Jika false, panel tidak tampil saat SubtitlesEnabled = false di Settings")]
    public bool RespectSubtitleSetting = true;

    private float _targetAlpha = 0f;
    private Vector2 _continueBasePos;
    private RectTransform _continueRT;
    private bool _isVisible;

    void Awake()
    {
        if (RootGroup  != null) RootGroup.alpha = 0f;
        if (ContinueIndicator != null)
        {
            ContinueIndicator.SetActive(false);
            _continueRT      = ContinueIndicator.GetComponent<RectTransform>();
            if (_continueRT) _continueBasePos = _continueRT.anchoredPosition;
        }
    }

    void OnEnable()
    {
        DialogManager.OnDialogStart   += OnDialogStart;
        DialogManager.OnDialogEnd     += OnDialogEnd;
        DialogManager.OnLineChanged   += OnLineChanged;
    }

    void OnDisable()
    {
        DialogManager.OnDialogStart   -= OnDialogStart;
        DialogManager.OnDialogEnd     -= OnDialogEnd;
        DialogManager.OnLineChanged   -= OnLineChanged;
    }

    void Update()
    {
        // Smooth fade
        if (RootGroup != null)
            RootGroup.alpha = Mathf.MoveTowards(RootGroup.alpha, _targetAlpha,
                                                FadeSpeed * Time.deltaTime);

        // Bounce continue indicator
        if (ContinueIndicator != null && ContinueIndicator.activeSelf && _continueRT != null)
        {
            float y = _continueBasePos.y + Mathf.Sin(Time.time * BounceSpeed * Mathf.PI) * BounceHeight;
            _continueRT.anchoredPosition = new Vector2(_continueBasePos.x, y);
        }
    }

    // ── Event Handlers ────────────────────────────────────────────────────────
    private void OnDialogStart()
    {
        if (RespectSubtitleSetting && SettingsManager.Instance != null
            && !SettingsManager.Instance.SubtitlesEnabled) return;

        _isVisible    = true;
        _targetAlpha  = 1f;
        if (ContinueIndicator != null) ContinueIndicator.SetActive(false);
    }

    private void OnDialogEnd()
    {
        _isVisible   = false;
        _targetAlpha = 0f;
        if (ContinueIndicator != null) ContinueIndicator.SetActive(false);
    }

    private void OnLineChanged(int lineIndex)
    {
        if (!_isVisible) return;

        var dm = DialogManager.Instance;
        if (dm == null || dm.CurrentDialogData == null) return;

        var lines = dm.CurrentDialogData.Lines;
        if (lineIndex >= lines.Length) return;

        var line = lines[lineIndex];

        // Speaker name
        if (SpeakerNameText != null)
        {
            SpeakerNameText.text = line.SpeakerName;
            SpeakerNameText.gameObject.SetActive(!string.IsNullOrEmpty(line.SpeakerName));
        }

        // Portrait
        if (SpeakerPortrait != null)
        {
            SpeakerPortrait.sprite = line.SpeakerPortrait;
            SpeakerPortrait.gameObject.SetActive(line.SpeakerPortrait != null);
        }

        // Body text — DialogManager handles typewriter, we just mirror it
        // OR we can display it directly here if SubtitleUI is standalone
        if (DialogBodyText != null && !DialogManager.Instance.IsTyping)
            DialogBodyText.text = line.Text;

        if (ContinueIndicator != null)
            ContinueIndicator.SetActive(!dm.IsTyping);
    }

    // Called by DialogManager when typewriter finishes a line
    public void ShowContinue() =>
        ContinueIndicator?.SetActive(true);

    public void HideContinue() =>
        ContinueIndicator?.SetActive(false);

    public void SetBodyText(string text)
    {
        if (DialogBodyText != null) DialogBodyText.text = text;
    }
}