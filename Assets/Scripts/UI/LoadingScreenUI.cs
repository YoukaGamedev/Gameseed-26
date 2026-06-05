using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// LoadingScreenUI - Displayed while async loading is in progress.
/// Loaded additively by GameManager on top of the current scene.
///
/// HIERARCHY (LoadingScreen scene):
///   Canvas (Sort Order 100)
///   └─ Background (Image - full black or art)
///   └─ LogoImage (small game logo, optional)
///   └─ ProgressBar
///      └─ BarBackground (Image)
///      └─ BarFill (Image - fill method: Horizontal)
///      └─ PercentText (TextMeshPro, e.g. "47%")
///   └─ LoadingText (TextMeshPro, e.g. "Loading...")
///   └─ TipText (TextMeshPro - rotating tips)
///   └─ Spinner (Image - rotated in Update)
///   └─ FadeOverlay (Image - for fade-in effect)
/// </summary>
public class LoadingScreenUI : MonoBehaviour
{
    [Header("Progress Bar")]
    public Image  BarFill;
    public TextMeshProUGUI PercentText;

    [Header("Text")]
    public TextMeshProUGUI LoadingText;
    public TextMeshProUGUI TipText;

    [Header("Spinner")]
    public RectTransform Spinner;
    public float SpinnerSpeed = 180f;  // degrees/sec

    [Header("Fade")]
    public Image FadeOverlay;
    public float FadeInDuration = 0.4f;

    [Header("Tips")]
    [TextArea(1, 3)]
    public string[] Tips =
    {
        "Tip: Explore every corner — secrets are hidden throughout the world.",
        "Tip: Upgrading your equipment early makes later areas much easier.",
        "Tip: Save often to avoid losing progress.",
        "Tip: Listening to conversations may reveal hidden quests.",
        "Tip: Different enemies have different weaknesses. Observe before attacking.",
    };

    [Header("Loading Text Variants")]
    public string[] LoadingTextVariants =
    {
        "Loading...", "Preparing world...", "Almost there...", "Generating terrain...", "Building atmosphere..."
    };

    private float _displayProgress   = 0f;
    private float _targetProgress    = 0f;
    private int   _tipIndex          = 0;
    private float _tipTimer          = 0f;
    private const float TIP_INTERVAL = 4f;

    void OnEnable()
    {
        GameManager.OnLoadingProgress += OnLoadingProgress;
        GameManager.OnGameLoaded      += OnGameLoaded;
    }

    void OnDisable()
    {
        GameManager.OnLoadingProgress -= OnLoadingProgress;
        GameManager.OnGameLoaded      -= OnGameLoaded;
    }

    void Start()
    {
        // Reset bar
        if (BarFill)    BarFill.fillAmount = 0f;
        if (PercentText) PercentText.text  = "0%";

        // Set random tip and loading text
        if (Tips.Length > 0)
        {
            _tipIndex = Random.Range(0, Tips.Length);
            if (TipText) TipText.text = Tips[_tipIndex];
        }
        if (LoadingText && LoadingTextVariants.Length > 0)
            LoadingText.text = LoadingTextVariants[Random.Range(0, LoadingTextVariants.Length)];

        // Fade in
        if (FadeOverlay)
        {
            FadeOverlay.color = Color.black;
            StartCoroutine(FadeIn());
        }
    }

    void Update()
    {
        // Smooth progress bar
        _displayProgress = Mathf.MoveTowards(_displayProgress, _targetProgress, Time.deltaTime * 1.5f);
        UpdateBar(_displayProgress);

        // Spin the spinner
        if (Spinner)
            Spinner.Rotate(0, 0, -SpinnerSpeed * Time.deltaTime);

        // Cycle tips
        if (Tips.Length > 1)
        {
            _tipTimer += Time.deltaTime;
            if (_tipTimer >= TIP_INTERVAL)
            {
                _tipTimer = 0f;
                _tipIndex = (_tipIndex + 1) % Tips.Length;
                StartCoroutine(CrossfadeTip(Tips[_tipIndex]));
            }
        }
    }

    // ── Event Handlers ────────────────────────────────────────────────────────
    private void OnLoadingProgress(float progress)
    {
        _targetProgress = progress;
    }

    private void OnGameLoaded()
    {
        _targetProgress = 1f;
        if (LoadingText) LoadingText.text = "Ready!";
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private void UpdateBar(float value)
    {
        if (BarFill)     BarFill.fillAmount = value;
        if (PercentText) PercentText.text   = Mathf.RoundToInt(value * 100f) + "%";
    }

    private IEnumerator FadeIn()
    {
        float t = 0f;
        while (t < FadeInDuration)
        {
            t += Time.deltaTime;
            FadeOverlay.color = new Color(0, 0, 0, 1f - t / FadeInDuration);
            yield return null;
        }
        FadeOverlay.color = new Color(0, 0, 0, 0);
    }

    private IEnumerator CrossfadeTip(string newTip)
    {
        if (TipText == null) yield break;
        float t = 0f;
        float duration = 0.4f;

        // Fade out
        while (t < duration)
        {
            t += Time.deltaTime;
            TipText.alpha = 1f - t / duration;
            yield return null;
        }
        TipText.text  = newTip;
        TipText.alpha = 0f;

        // Fade in
        t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            TipText.alpha = t / duration;
            yield return null;
        }
        TipText.alpha = 1f;
    }
}
