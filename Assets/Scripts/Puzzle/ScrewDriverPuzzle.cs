using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ScrewdriverPuzzle - Mini-game 2D fase pertama perbaikan tape player.
/// Interaksi: TAHAN klik kiri (hold) untuk memutar baut secara progresif.
///            Lepas klik = baut berhenti berputar, tapi progress TIDAK mundur.
///            Tahan lagi untuk lanjut memutar.
///
/// KOMPONEN UI YANG DIBUTUHKAN (assign di Inspector):
///   - ScrewImage        : Image/Sprite baut yang diputar secara visual
///   - ProgressSlider    : Slider (0..1) menunjukkan seberapa jauh baut sudah dikendurkan
///   - InstructionLabel  : Text "Tahan klik untuk mengendurkan baut"
///   - HoldIndicator     : Image/GameObject yang glow/aktif saat player sedang tahan klik
///
/// DIPANGGIL OLEH: CassettePlayerRepair.StartScrewdriverPhase()
/// SELESAI SAAT  : _progress >= 1f -> OnPhaseCompleted() dipanggil
/// </summary>
public class ScrewdriverPuzzle : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Sprite baut yang akan diputar secara visual saat player tahan klik")]
    public RectTransform ScrewImage;
    [Tooltip("Slider 0..1 yang menunjukkan progress baut dikendurkan")]
    public Slider        ProgressSlider;
    [Tooltip("Teks instruksi di bawah puzzle")]
    public Text          InstructionLabel;
    [Tooltip("Opsional: image/panel yang menyala saat player sedang tahan klik")]
    public GameObject    HoldIndicator;
    [Tooltip("Opsional: berapa baut yang harus dikendurkan (jumlah simpan progress terpisah). Default = 1.")]
    public int           ScrewCount = 1;

    [Header("Feel Settings")]
    [Tooltip("Kecepatan rotasi visual baut (derajat per detik) saat di-hold")]
    public float RotationSpeed    = 180f;
    [Tooltip("Kecepatan progress bertambah saat di-hold (0..1 per detik). ScrewCount baut = progress per baut = 1/ScrewCount")]
    public float ProgressPerSecond = 0.25f;
    [Tooltip("Suara loop saat baut diputar")]
    public AudioClip ScrewLoopSfx;
    [Tooltip("Suara saat satu baut selesai dikendurkan")]
    public AudioClip ScrewDoneSfx;

    // Internal
    private float     _progress       = 0f;
    private bool      _isHolding      = false;
    private bool      _isActive        = false;
    private bool      _phaseCompleted  = false;
    private int       _screwsDone      = 0;
    private float     _progressPerScrew;
    private AudioSource _loopSource;

    public event System.Action OnPhaseCompleted;

    // ── Setup ─────────────────────────────────────────────────────────────────
    public void Activate()
    {
        _progress         = 0f;
        _screwsDone       = 0;
        _phaseCompleted   = false;
        _isActive         = true;
        _progressPerScrew = 1f / Mathf.Max(1, ScrewCount);

        if (ProgressSlider != null) ProgressSlider.value = 0f;
        if (HoldIndicator  != null) HoldIndicator.SetActive(false);
        if (ScrewImage     != null) ScrewImage.localRotation = Quaternion.identity;

        if (InstructionLabel != null)
            InstructionLabel.text = ScrewCount > 1
                ? $"Tahan klik untuk mengendurkan baut ({ScrewCount} baut)"
                : "Tahan klik untuk mengendurkan baut";

        // Siapkan AudioSource loop
        if (ScrewLoopSfx != null)
        {
            _loopSource = gameObject.AddComponent<AudioSource>();
            _loopSource.clip   = ScrewLoopSfx;
            _loopSource.loop   = true;
            _loopSource.volume = 0.6f;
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
        if (!_isActive || _phaseCompleted) return;

        bool holdingNow = Input.GetMouseButton(0);

        // Transisi holding state
        if (holdingNow && !_isHolding)  StartHold();
        if (!holdingNow && _isHolding)  StopHold();

        if (_isHolding)
            DoHoldTick();
    }

    private void StartHold()
    {
        _isHolding = true;
        if (HoldIndicator != null) HoldIndicator.SetActive(true);
        if (_loopSource   != null) _loopSource.Play();
    }

    private void StopHold()
    {
        _isHolding = false;
        if (HoldIndicator != null) HoldIndicator.SetActive(false);
        StopLoop();
    }

    private void DoHoldTick()
    {
        float delta = ProgressPerSecond * Time.deltaTime;

        // Rotasi visual baut
        if (ScrewImage != null)
            ScrewImage.Rotate(0f, 0f, -RotationSpeed * Time.deltaTime);

        // Progress keseluruhan
        _progress = Mathf.Clamp01(_progress + delta);
        if (ProgressSlider != null)
            ProgressSlider.value = _progress;

        // Cek apakah satu baut selesai
        int screwsDoneNow = Mathf.FloorToInt(_progress / _progressPerScrew);
        if (screwsDoneNow > _screwsDone)
        {
            _screwsDone = screwsDoneNow;
            OnScrewDone();
        }

        // Cek apakah semua baut selesai
        if (_progress >= 1f)
            CompletePhase();
    }

    private void OnScrewDone()
    {
        if (ScrewDoneSfx != null)
            AudioManager.Instance?.PlaySFX(ScrewDoneSfx);

        if (InstructionLabel != null && _screwsDone < ScrewCount)
            InstructionLabel.text = $"Baut {_screwsDone}/{ScrewCount} selesai! Lanjutkan...";
    }

    private void CompletePhase()
    {
        _phaseCompleted = true;
        _isHolding      = false;
        _isActive       = false;

        StopLoop();

        if (HoldIndicator != null) HoldIndicator.SetActive(false);
        if (InstructionLabel != null) InstructionLabel.text = "Baut selesai dikendurkan!";

        GameEvents.ScrewdriverPhaseCompleted();
        OnPhaseCompleted?.Invoke();
    }

    private void StopLoop()
    {
        if (_loopSource != null && _loopSource.isPlaying)
            _loopSource.Stop();
    }
}