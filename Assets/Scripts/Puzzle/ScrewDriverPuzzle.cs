using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ScrewdriverPuzzle - 4 baut berbeda yang harus diputar satu per satu.
/// Setiap baut punya RectTransform sendiri. Player tahan klik untuk memutar
/// baut aktif. Setelah progress penuh, baut itu fade/hilang dan lanjut ke baut
/// berikutnya. Setelah 4 baut selesai -> OnPhaseCompleted.
/// </summary>
public class ScrewdriverPuzzle : MonoBehaviour
{
    [Header("Screws (4 baut, assign secara urut)")]
    [Tooltip("4 RectTransform baut. Diproses urut dari index 0 ke 3.")]
    public RectTransform[] ScrewImages = new RectTransform[4];
    [Tooltip("Highlight ring/glow di sekitar baut yang sedang aktif")]
    public Image[] ScrewHighlights = new Image[4];

    [Header("Progress UI")]
    public Slider ProgressSlider;
    [Tooltip("Label 'Baut 1/4', 'Baut 2/4', dst")]
    public Text   ScrewCountLabel;
    public Text   InstructionLabel;
    [Tooltip("Menyala saat player tahan klik")]
    public GameObject HoldIndicator;

    [Header("Feel Settings")]
    public float RotationSpeed    = 200f;
    [Tooltip("Progress per detik per baut saat di-hold (0..1)")]
    public float ProgressPerSecond = 0.3f;
    [Tooltip("Durasi baut fade out setelah selesai (detik)")]
    public float ScrewFadeOutDuration = 0.4f;

    [Header("Audio")]
    public AudioClip ScrewLoopSfx;
    public AudioClip ScrewDoneSfx;

    // Internal
    private int         _currentScrewIndex = 0;
    private float       _screwProgress     = 0f;
    private bool        _isHolding         = false;
    private bool        _isActive          = false;
    private bool        _phaseCompleted    = false;
    private bool        _transitioning     = false;
    private AudioSource _loopSource;

    public event System.Action OnPhaseCompleted;

    // ── Setup ─────────────────────────────────────────────────────────────────
    public void Activate()
    {
        _currentScrewIndex = 0;
        _screwProgress     = 0f;
        _isHolding         = false;
        _phaseCompleted    = false;
        _transitioning     = false;
        _isActive          = true;

        // Reset semua baut jadi visible
        for (int i = 0; i < ScrewImages.Length; i++)
        {
            if (ScrewImages[i] != null)
            {
                var cg = ScrewImages[i].GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 1f;
                ScrewImages[i].localRotation = Quaternion.identity;
                ScrewImages[i].gameObject.SetActive(true);
            }
            if (ScrewHighlights != null && i < ScrewHighlights.Length && ScrewHighlights[i] != null)
                ScrewHighlights[i].enabled = false;
        }

        if (ProgressSlider != null) ProgressSlider.value = 0f;
        if (HoldIndicator  != null) HoldIndicator.SetActive(false);

        UpdateLabels();
        HighlightCurrentScrew();

        // Loop SFX
        if (ScrewLoopSfx != null && _loopSource == null)
        {
            _loopSource             = gameObject.AddComponent<AudioSource>();
            _loopSource.clip        = ScrewLoopSfx;
            _loopSource.loop        = true;
            _loopSource.volume      = 0.5f;
            _loopSource.playOnAwake = false;
        }
    }

    public void Deactivate()
    {
        _isActive  = false;
        _isHolding = false;
        StopLoop();
    }

    // ── Update ────────────────────────────────────────────────────────────────
    void Update()
    {
        if (!_isActive || _phaseCompleted || _transitioning) return;

        bool holdingNow = Input.GetMouseButton(0);

        if (holdingNow && !_isHolding)  StartHold();
        if (!holdingNow && _isHolding)  StopHold();

        if (_isHolding) DoHoldTick();
    }

    private void StartHold()
    {
        _isHolding = true;
        if (HoldIndicator != null) HoldIndicator.SetActive(true);
        if (_loopSource   != null && !_loopSource.isPlaying) _loopSource.Play();
    }

    private void StopHold()
    {
        _isHolding = false;
        if (HoldIndicator != null) HoldIndicator.SetActive(false);
        StopLoop();
    }

    private void DoHoldTick()
    {
        // Putar visual baut aktif
        if (_currentScrewIndex < ScrewImages.Length && ScrewImages[_currentScrewIndex] != null)
            ScrewImages[_currentScrewIndex].Rotate(0f, 0f, -RotationSpeed * Time.deltaTime);

        _screwProgress += ProgressPerSecond * Time.deltaTime;
        _screwProgress  = Mathf.Clamp01(_screwProgress);

        if (ProgressSlider != null)
            ProgressSlider.value = _screwProgress;

        if (_screwProgress >= 1f)
            StartCoroutine(FinishCurrentScrew());
    }

    private IEnumerator FinishCurrentScrew()
    {
        _transitioning = true;
        _isHolding     = false;
        StopHold();

        if (ScrewDoneSfx != null) AudioManager.Instance?.PlaySFX(ScrewDoneSfx);

        // Highlight off baut selesai
        if (ScrewHighlights != null && _currentScrewIndex < ScrewHighlights.Length && ScrewHighlights[_currentScrewIndex] != null)
            ScrewHighlights[_currentScrewIndex].enabled = false;

        // Fade out baut yang selesai
        var screwRect = ScrewImages[_currentScrewIndex];
        if (screwRect != null)
        {
            var cg = screwRect.GetComponent<CanvasGroup>();
            if (cg == null) cg = screwRect.gameObject.AddComponent<CanvasGroup>();

            float t = 0f;
            while (t < ScrewFadeOutDuration)
            {
                t      += Time.deltaTime;
                cg.alpha = Mathf.Lerp(1f, 0f, t / ScrewFadeOutDuration);
                yield return null;
            }
            screwRect.gameObject.SetActive(false);
        }

        _currentScrewIndex++;
        _screwProgress  = 0f;
        _transitioning  = false;

        if (_currentScrewIndex >= ScrewImages.Length)
        {
            // Semua 4 baut selesai
            CompletePhase();
        }
        else
        {
            // Lanjut ke baut berikutnya
            if (ProgressSlider != null) ProgressSlider.value = 0f;
            UpdateLabels();
            HighlightCurrentScrew();
            _isActive = true;
        }
    }

    private void CompletePhase()
    {
        _phaseCompleted = true;
        _isActive       = false;

        if (InstructionLabel != null) InstructionLabel.text = "Semua baut selesai!";
        if (ScrewCountLabel  != null) ScrewCountLabel.text  = "4 / 4";

        GameEvents.ScrewdriverPhaseCompleted();
        OnPhaseCompleted?.Invoke();
    }

    private void UpdateLabels()
    {
        int total    = ScrewImages.Length;
        int current  = Mathf.Clamp(_currentScrewIndex + 1, 1, total);

        if (ScrewCountLabel  != null) ScrewCountLabel.text  = $"Baut {current} / {total}";
        if (InstructionLabel != null) InstructionLabel.text = $"Tahan klik untuk memutar baut {current}";
    }

    private void HighlightCurrentScrew()
    {
        if (ScrewHighlights == null) return;
        for (int i = 0; i < ScrewHighlights.Length; i++)
        {
            if (ScrewHighlights[i] == null) continue;
            ScrewHighlights[i].enabled = (i == _currentScrewIndex);
        }
    }

    private void StopLoop()
    {
        if (_loopSource != null && _loopSource.isPlaying) _loopSource.Stop();
    }
}