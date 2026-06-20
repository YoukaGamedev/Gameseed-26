using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// LoadingScreenUI - Revised:
/// - Background image acak dari array
/// - Vignette overlay
/// - Fade in saat muncul, fade out saat selesai lalu masuk game
/// - Progress bar mulai dari 0 (delay 1 detik sebelum mulai terisi)
/// - Bar fill dari kiri ke kanan dengan smooth
///
/// HIERARCHY (LoadingScreen scene):
///   Canvas [Sort Order 100]
///   └─ BackgroundImage [Image, full-screen] ← gambar acak
///   └─ VignetteOverlay [Image, full-screen, sprite vignette radial]
///   └─ LogoImage [Image, optional]
///   └─ ProgressBarRoot
///      └─ BarBackground [Image]
///      └─ BarFill [Image — Anchor: left-stretch, Fill Method: NONE]
///              JANGAN pakai Fill Method — kita scale dengan sizeDelta
///   └─ PercentText [TextMeshPro]
///   └─ LoadingText [TextMeshPro]
///   └─ TipText [TextMeshPro]
///   └─ Spinner [RectTransform + Image]
///   └─ FadeOverlay [Image, full-screen hitam, Sort paling atas]
/// </summary>
public class LoadingScreenUI : MonoBehaviour
{
    [Header("Background — acak tiap load")]
    [Tooltip("Drag beberapa Image sprite sebagai background. Akan dipilih acak.")]
    public Sprite[] BackgroundImages;
    public Image    BackgroundImage;

    [Header("Vignette")]
    [Tooltip("Image dengan sprite vignette (radial gradient gelap di tepi).")]
    public Image  VignetteOverlay;
    [Range(0f, 1f)]
    public float  VignetteAlpha    = 0.6f;

    [Header("Progress Bar")]
    [Tooltip("RectTransform dari bar fill. Pakai scale width, bukan fill method.")]
    public RectTransform BarFillRect;
    public Image         BarFillImage;
    public Image         BarBackground;
    public TextMeshProUGUI PercentText;

    [Header("Bar Colors")]
    public Color BarColorStart  = new Color(0.2f, 0.6f, 1f);   // biru
    public Color BarColorEnd    = new Color(0.1f, 1f, 0.4f);   // hijau

    [Header("Text")]
    public TextMeshProUGUI LoadingText;
    public TextMeshProUGUI TipText;

    [Header("Spinner")]
    public RectTransform Spinner;
    public float         SpinnerSpeed = 200f;

    [Header("Fade")]
    public Image FadeOverlay;
    public float FadeInDuration  = 0.5f;
    public float FadeOutDuration = 0.6f;
    [Tooltip("Delay sebelum progress bar mulai bergerak (detik).")]
    public float BarStartDelay   = 1.0f;

    [Header("Tips")]
    [TextArea(1, 3)]
    public string[] Tips =
    {
        "Tip: Jelajahi setiap sudut — rahasia tersembunyi di mana saja.",
        "Tip: Tingkatkan peralatan lebih awal untuk memudahkan area selanjutnya.",
        "Tip: Dengarkan percakapan NPC untuk menemukan quest tersembunyi.",
        "Tip: Setiap musuh punya kelemahan — amati sebelum menyerang.",
        "Tip: Simpan progres sesering mungkin.",
    };

    [Header("Loading Text Variants")]
    public string[] LoadingTextVariants =
    {
        "Memuat...", "Menyiapkan dunia...", "Sebentar lagi...",
        "Membangun terrain...", "Memuat atmosfer..."
    };

    // ── Private ───────────────────────────────────────────────────────────────
    private float _displayProgress = 0f;
    private float _targetProgress  = 0f;
    private bool  _barStarted      = false;   // delay sebelum bar mulai
    private bool  _gameLoaded      = false;
    private bool  _fadingOut       = false;
    private int   _tipIndex        = 0;
    private float _tipTimer        = 0f;
    private const float TIP_INTERVAL = 4f;
    private float _barFullWidth    = 0f;      // lebar penuh bar background

    // ── Events ────────────────────────────────────────────────────────────────
    void OnEnable()
    {
        GameManager.OnLoadingProgress += OnLoadingProgress;
        GameManager.OnGameLoaded      += OnGameLoaded;
    }

    void OnDisable()
    {
        GameManager.OnLoadingProgress -= OnLoadingProgress;
        GameManager.OnGameLoaded      -= OnGameLoaded;
        // Safety net — pastikan audio tidak tetap mute kalau scene di-unload paksa
        AudioListener.volume = 1f;
    }

    // ── Init ──────────────────────────────────────────────────────────────────
    void Start()
    {
        // ── Background acak ───────────────────────────────────────────────────
        if (BackgroundImage != null && BackgroundImages != null && BackgroundImages.Length > 0)
        {
            BackgroundImage.sprite = BackgroundImages[Random.Range(0, BackgroundImages.Length)];
            BackgroundImage.color  = Color.white;
        }

        // ── Vignette ──────────────────────────────────────────────────────────
        if (VignetteOverlay != null)
        {
            var c        = VignetteOverlay.color;
            c.a          = VignetteAlpha;
            VignetteOverlay.color = c;
        }

        // ── Progress bar — mulai dari 0 (kosong) ─────────────────────────────
        _displayProgress = 0f;
        _targetProgress  = 0f;
        _barStarted      = false;

        // Jangan baca width di Start() — layout belum selesai
        // Width dibaca di SetBarWidth() setiap frame (lazy init)
        _barFullWidth = 0f;

        // Set bar kosong di awal
        SetBarWidth(0f);
        if (PercentText) PercentText.text = "0%";

        // ── Tip & loading text ────────────────────────────────────────────────
        if (Tips.Length > 0)
        {
            _tipIndex = Random.Range(0, Tips.Length);
            if (TipText) TipText.text = Tips[_tipIndex];
        }
        if (LoadingText != null && LoadingTextVariants.Length > 0)
            LoadingText.text = LoadingTextVariants[Random.Range(0, LoadingTextVariants.Length)];

        // ── Fade in dari hitam ────────────────────────────────────────────────
        if (FadeOverlay != null)
        {
            FadeOverlay.color         = Color.black;
            FadeOverlay.raycastTarget = true;
        }
        StartCoroutine(FadeIn());

        // ── Delay bar start ───────────────────────────────────────────────────
        StartCoroutine(DelayBarStart());

        // ── Mute semua audio saat loading ─────────────────────────────────────
        AudioListener.volume = 0f;
    }

    // ── Update ────────────────────────────────────────────────────────────────
    void Update()
    {
        // Spinner selalu berputar
        if (Spinner)
            Spinner.Rotate(0f, 0f, -SpinnerSpeed * Time.deltaTime);

        // Progress bar hanya bergerak setelah delay & bar started
        if (_barStarted && !_fadingOut)
        {
            _displayProgress = Mathf.MoveTowards(
                _displayProgress, _targetProgress, Time.deltaTime * 0.6f);
            UpdateBar(_displayProgress);
        }

        // Cycle tips
        if (Tips.Length > 1 && !_fadingOut)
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

    // ── Event Callbacks ───────────────────────────────────────────────────────
    private void OnLoadingProgress(float progress)
    {
        // Hanya update target kalau bar sudah mulai
        if (_barStarted)
            _targetProgress = progress;
        else
            // Simpan progress masuk tapi belum tampilkan
            _targetProgress = progress;
    }

    private void OnGameLoaded()
    {
        _gameLoaded     = true;
        _targetProgress = 1f;

        if (LoadingText) LoadingText.text = "Siap!";

        // Tunggu bar mencapai 100% lalu fade out
        StartCoroutine(WaitForBarThenFadeOut());
    }

    // ── Bar Start Delay ───────────────────────────────────────────────────────
    private IEnumerator DelayBarStart()
    {
        yield return new WaitForSeconds(BarStartDelay);
        _barStarted = true;
    }

    // ── Wait bar 100% then fade out ───────────────────────────────────────────
    private IEnumerator WaitForBarThenFadeOut()
    {
        // Tunggu bar benar-benar mencapai 100%
        while (_displayProgress < 0.995f)
            yield return null;

        // Tampilkan 100% sebentar
        UpdateBar(1f);
        yield return new WaitForSeconds(0.4f);

        // Fade out
        _fadingOut = true;
        yield return StartCoroutine(FadeOut());
    }

    // ── Bar Rendering ─────────────────────────────────────────────────────────
    private void SetBarWidth(float normalizedValue)
    {
        normalizedValue = Mathf.Clamp01(normalizedValue);

        if (BarFillRect != null)
        {
            // Lazy-init: baca width dari BarBackground setiap kali
            // supaya layout sudah selesai dan nilai benar
            if (BarBackground != null)
            {
                float w = BarBackground.rectTransform.rect.width;
                if (w > 1f) _barFullWidth = w;  // update kalau valid
            }

            // Fallback: ambil dari parent BarFillRect
            if (_barFullWidth <= 1f)
            {
                var parent = BarFillRect.parent as RectTransform;
                if (parent != null)
                {
                    float w = parent.rect.width;
                    if (w > 1f) _barFullWidth = w;
                }
            }

            // Pastikan anchor & pivot benar setiap kali
            // (kalau diubah di editor bisa reset)
            BarFillRect.anchorMin = new Vector2(0f, 0f);
            BarFillRect.anchorMax = new Vector2(0f, 1f);
            BarFillRect.pivot     = new Vector2(0f, 0.5f);

            if (_barFullWidth > 1f)
            {
                // Gunakan sizeDelta.x = lebar penuh × progress
                var sd = BarFillRect.sizeDelta;
                sd.x   = _barFullWidth * normalizedValue;
                BarFillRect.sizeDelta = sd;
            }
        }

        if (BarFillImage != null)
            BarFillImage.color = Color.Lerp(BarColorStart, BarColorEnd, normalizedValue);
    }

    private void UpdateBar(float value)
    {
        SetBarWidth(value);
        if (PercentText)
            PercentText.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    // ── Fade In ───────────────────────────────────────────────────────────────
    private IEnumerator FadeIn()
    {
        if (FadeOverlay == null) yield break;

        float t = 0f;
        while (t < FadeInDuration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(1f, 0f, t / FadeInDuration);
            FadeOverlay.color = new Color(0f, 0f, 0f, a);
            yield return null;
        }
        FadeOverlay.color         = new Color(0f, 0f, 0f, 0f);
        FadeOverlay.raycastTarget = false;
    }

    // ── Fade Out (ke hitam, lalu scene berganti) ──────────────────────────────
    private IEnumerator FadeOut()
    {
        if (FadeOverlay == null) yield break;

        FadeOverlay.raycastTarget = true;
        float t = 0f;
        while (t < FadeOutDuration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(0f, 1f, t / FadeOutDuration);
            FadeOverlay.color = new Color(0f, 0f, 0f, a);
            yield return null;
        }
        FadeOverlay.color = Color.black;

        // Unmute audio kembali saat sudah fade out
        AudioListener.volume = 1f;
        // GameManager akan unload scene ini secara otomatis
    }

    // ── Crossfade Tip ─────────────────────────────────────────────────────────
    private IEnumerator CrossfadeTip(string newTip)
    {
        if (TipText == null) yield break;
        float dur = 0.35f, t = 0f;

        while (t < dur) { t += Time.deltaTime; TipText.alpha = Mathf.Lerp(1f, 0f, t / dur); yield return null; }
        TipText.text  = newTip;
        TipText.alpha = 0f;
        t = 0f;
        while (t < dur) { t += Time.deltaTime; TipText.alpha = Mathf.Lerp(0f, 1f, t / dur); yield return null; }
        TipText.alpha = 1f;
    }
}