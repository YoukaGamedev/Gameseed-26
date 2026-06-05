using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// SplashScreenUI - Shows studio/engine logos then transitions to Main Menu.
///
/// SCENE SETUP:
///   Canvas (Screen Space Overlay, Sort Order 99)
///   └─ Background (Image, full-screen black)
///      └─ LogoImage (Image, centered, anchored center)
///      └─ SubtitleText (TextMeshPro or Text, centered below logo)
///      └─ SkipHint (Text: "Press any key to skip")
///      └─ FadeOverlay (Image, full-screen black, blocks raycasts)
/// </summary>
public class SplashScreenUI : MonoBehaviour
{
    [System.Serializable]
    public class SplashEntry
    {
        public Sprite Logo;
        [Tooltip("Subtitle shown below logo (optional).")]
        public string Subtitle;
        [Tooltip("How long to hold the logo at full opacity.")]
        public float HoldDuration = 2f;
        [Tooltip("Fade in duration.")]
        public float FadeIn  = 0.8f;
        [Tooltip("Fade out duration.")]
        public float FadeOut = 0.8f;
    }

    [Header("Splash Sequence")]
    public SplashEntry[] SplashEntries;
    [Tooltip("Allow player to skip splash by pressing any key.")]
    public bool AllowSkip = true;

    [Header("UI References")]
    public Image    LogoImage;
    public TMPro.TextMeshProUGUI SubtitleText;   // or use UnityEngine.UI.Text
    public TMPro.TextMeshProUGUI SkipHintText;
    public Image    FadeOverlay;   // Full-screen black overlay

    [Header("Transition")]
    public float FinalFadeToDuration = 0.6f;

    private bool _skipped = false;

    void Start()
    {
        if (FadeOverlay) FadeOverlay.color = Color.black;
        if (LogoImage)   { LogoImage.color = new Color(1,1,1,0); LogoImage.gameObject.SetActive(false); }
        if (SubtitleText) SubtitleText.alpha = 0f;
        if (SkipHintText) SkipHintText.alpha = 0f;

        StartCoroutine(RunSplashSequence());
    }

    void Update()
    {
        if (AllowSkip && !_skipped && Input.anyKeyDown)
        {
            _skipped = true;
        }
    }

    private IEnumerator RunSplashSequence()
    {
        // Initial black screen hold
        yield return new WaitForSeconds(0.3f);

        // Fade in skip hint
        if (SkipHintText)
        {
            StartCoroutine(FadeGraphic(SkipHintText.GetComponent<CanvasRenderer>(),
                                       SkipHintText, 0f, 0.6f, 0.5f));
        }

        foreach (var entry in SplashEntries)
        {
            if (_skipped) break;
            yield return StartCoroutine(ShowLogo(entry));
        }

        // Fade to black then load next scene
        yield return StartCoroutine(FadeOverlayTo(1f, FinalFadeToDuration));
        GameManager.Instance.LoadMainMenu();
    }

    private IEnumerator ShowLogo(SplashEntry entry)
    {
        if (LogoImage == null) yield break;

        LogoImage.gameObject.SetActive(true);
        LogoImage.sprite = entry.Logo;
        LogoImage.color  = new Color(1, 1, 1, 0);

        if (SubtitleText != null)
        {
            SubtitleText.text  = entry.Subtitle;
            SubtitleText.alpha = 0f;
        }

        // Fade overlay OUT (reveal scene)
        yield return StartCoroutine(FadeOverlayTo(0f, entry.FadeIn));

        // Fade in logo
        yield return StartCoroutine(FadeImage(LogoImage, 0f, 1f, entry.FadeIn));

        // Fade in subtitle
        if (SubtitleText != null && !string.IsNullOrEmpty(entry.Subtitle))
            yield return StartCoroutine(FadeText(SubtitleText, 0f, 1f, 0.4f));

        // Hold
        float held = 0f;
        while (held < entry.HoldDuration && !_skipped)
        {
            held += Time.deltaTime;
            yield return null;
        }

        // Fade out
        if (SubtitleText != null)
            StartCoroutine(FadeText(SubtitleText, 1f, 0f, entry.FadeOut * 0.6f));
        yield return StartCoroutine(FadeImage(LogoImage, 1f, 0f, entry.FadeOut));

        yield return FadeOverlayTo(1f, 0.3f);
        LogoImage.gameObject.SetActive(false);
        yield return new WaitForSeconds(0.2f);
    }

    // ── Fade Helpers ──────────────────────────────────────────────────────────
    private IEnumerator FadeOverlayTo(float target, float duration)
    {
        if (FadeOverlay == null) yield break;
        float start = FadeOverlay.color.a;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(start, target, t / duration);
            FadeOverlay.color = new Color(0, 0, 0, a);
            yield return null;
        }
        FadeOverlay.color = new Color(0, 0, 0, target);
    }

    private IEnumerator FadeImage(Image img, float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            img.color = new Color(1, 1, 1, Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        img.color = new Color(1, 1, 1, to);
    }

    private IEnumerator FadeText(TMPro.TextMeshProUGUI txt, float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            txt.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        txt.alpha = to;
    }

    private IEnumerator FadeGraphic(CanvasRenderer cr, TMPro.TextMeshProUGUI txt,
                                    float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            txt.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        txt.alpha = to;
    }
}
