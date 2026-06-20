using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// PliersPuzzle - Mini-game 2D fase kedua perbaikan tape player.
/// Interaksi: KLIK BERULANG (mash klik kiri) untuk menarik sesuatu yang
///            nyangkut (pita kaset/sampah) keluar dari mekanisme tape player.
///            Setiap klik = progress bertambah sedikit.
///            Ada "resistansi" kecil: kalau tidak klik selama ReverseDuration
///            detik, progress mundur sedikit (biar berasa kayak narik beneran).
///
/// KOMPONEN UI YANG DIBUTUHKAN (assign di Inspector):
///   - TanggledObject    : RectTransform gambar pita/sampah yang bergerak keluar
///   - ProgressSlider    : Slider 0..1 menunjukkan seberapa jauh sudah tertarik
///   - InstructionLabel  : Text "Klik berulang untuk menarik keluar!"
///   - ClickFlash        : Image yang flash sebentar setiap klik valid
///
/// DIPANGGIL OLEH: CassettePlayerRepair.StartPliersPhase()
/// SELESAI SAAT  : _progress >= 1f -> OnPhaseCompleted() dipanggil
/// </summary>
public class PliersPuzzle : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("RectTransform gambar benda yang ditarik keluar (pita/sampah) - digeser tiap klik")]
    public RectTransform TanggledObject;
    [Tooltip("Slider 0..1 progress tarikan")]
    public Slider        ProgressSlider;
    [Tooltip("Teks instruksi")]
    public Text          InstructionLabel;
    [Tooltip("Opsional: Image yang brief flash tiap klik valid")]
    public Image         ClickFlash;

    [Header("Tangled Object Move")]
    [Tooltip("Posisi awal TanggledObject (saat progress = 0)")]
    public Vector2 ObjectStartPosition = new Vector2(0f, 0f);
    [Tooltip("Posisi akhir TanggledObject (saat progress = 1, benda sudah ketarik keluar)")]
    public Vector2 ObjectEndPosition   = new Vector2(200f, 0f);

    [Header("Feel Settings")]
    [Tooltip("Progress yang ditambahkan per klik (0..1)")]
    public float ProgressPerClick  = 0.08f;
    [Tooltip("Berapa detik setelah klik terakhir sebelum progress mulai mundur")]
    public float ReverseDelay      = 0.8f;
    [Tooltip("Kecepatan progress mundur per detik kalau player tidak klik")]
    public float ReverseSpeed      = 0.05f;
    [Tooltip("Durasi flash effect per klik (detik)")]
    public float FlashDuration     = 0.08f;

    [Header("Audio")]
    public AudioClip ClickSfx;
    public AudioClip CompleteSfx;

    // Internal
    private float   _progress        = 0f;
    private bool    _isActive        = false;
    private bool    _phaseCompleted  = false;
    private float   _timeSinceClick  = 0f;
    private float   _flashTimer      = 0f;

    public event System.Action OnPhaseCompleted;

    // ── Setup ─────────────────────────────────────────────────────────────────
    public void Activate()
    {
        _progress       = 0f;
        _phaseCompleted = false;
        _isActive       = true;
        _timeSinceClick = ReverseDelay + 1f;   // mulai bisa mundur dari awal (0 jadi tidak mundur karena 0)

        if (ProgressSlider != null) ProgressSlider.value = 0f;
        if (InstructionLabel != null) InstructionLabel.text = "Klik berulang untuk menarik keluar!";
        if (ClickFlash != null)
        {
            var c = ClickFlash.color;
            c.a = 0f;
            ClickFlash.color = c;
        }

        // Set posisi awal object
        if (TanggledObject != null)
            TanggledObject.anchoredPosition = ObjectStartPosition;
    }

    public void Deactivate()
    {
        _isActive = false;
    }

    // ── Update ────────────────────────────────────────────────────────────────
    void Update()
    {
        if (!_isActive || _phaseCompleted) return;

        _timeSinceClick += Time.deltaTime;

        // Klik = tambah progress
        if (Input.GetMouseButtonDown(0))
        {
            HandleClick();
        }

        // Reverse: progress mundur pelan kalau sudah terlalu lama tidak klik
        if (_timeSinceClick > ReverseDelay && _progress > 0f)
        {
            _progress = Mathf.Max(0f, _progress - ReverseSpeed * Time.deltaTime);
            UpdateVisuals();
        }

        // Flash timer
        if (_flashTimer > 0f)
        {
            _flashTimer -= Time.deltaTime;
            if (ClickFlash != null)
            {
                var c = ClickFlash.color;
                c.a = Mathf.Clamp01(_flashTimer / FlashDuration);
                ClickFlash.color = c;
            }

            if (_flashTimer <= 0f && ClickFlash != null)
            {
                var c = ClickFlash.color;
                c.a = 0f;
                ClickFlash.color = c;
            }
        }
    }

    private void HandleClick()
    {
        _timeSinceClick = 0f;
        _progress = Mathf.Clamp01(_progress + ProgressPerClick);

        if (ClickSfx != null)
            AudioManager.Instance?.PlaySFX(ClickSfx);

        // Flash
        _flashTimer = FlashDuration;

        UpdateVisuals();

        // Update instruksi berdasarkan progress
        if (InstructionLabel != null)
        {
            int pct = Mathf.RoundToInt(_progress * 100f);
            if (_progress < 0.5f)
                InstructionLabel.text = "Klik berulang untuk menarik keluar!";
            else if (_progress < 0.9f)
                InstructionLabel.text = $"Hampir! Terus klik! ({pct}%)";
            else
                InstructionLabel.text = "Sebentar lagi!";
        }

        if (_progress >= 1f)
            CompletePhase();
    }

    private void UpdateVisuals()
    {
        if (ProgressSlider != null)
            ProgressSlider.value = _progress;

        if (TanggledObject != null)
            TanggledObject.anchoredPosition =
                Vector2.Lerp(ObjectStartPosition, ObjectEndPosition, _progress);
    }

    private void CompletePhase()
    {
        _phaseCompleted = true;
        _isActive       = false;

        if (CompleteSfx != null)
            AudioManager.Instance?.PlaySFX(CompleteSfx);

        if (InstructionLabel != null)
            InstructionLabel.text = "Berhasil! Benda sudah tertarik keluar.";

        // Pastikan visual posisi akhir
        if (TanggledObject != null)
            TanggledObject.anchoredPosition = ObjectEndPosition;
        if (ProgressSlider != null)
            ProgressSlider.value = 1f;

        GameEvents.PliersPhaseCompleted();
        OnPhaseCompleted?.Invoke();
    }
}