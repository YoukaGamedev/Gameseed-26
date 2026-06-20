using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// CassettePlayerRepair - Orchestrator untuk keseluruhan mini-game perbaikan
/// tape player. Mengelola urutan fase linear:
///   Fase 1: Obeng (ScrewdriverPuzzle) - kendurkan baut/buka casing
///   Fase 2: Tang  (PliersPuzzle)      - cabut pita/sampah yang nyangkut
///   Selesai: tape player bisa dipakai -> GameEvents.RepairPuzzleCompleted()
///
/// FLOW LENGKAP:
///   1. Player mendekati TV/tape player (trigger area dengan script ini)
///   2. Player tekan E -> cek inventory: punya obeng DAN tang?
///      Kalau tidak -> tampilkan prompt peringatan, puzzle tidak dibuka
///   3. Kalau punya -> buka PuzzlePanel (UIAnimator.Show)
///   4. Mulai ScrewdriverPuzzle (Fase 1)
///   5. Obeng selesai -> brief transisi -> mulai PliersPuzzle (Fase 2)
///   6. Tang selesai -> animasi selesai -> GameEvents.RepairPuzzleCompleted()
///   7. PuzzlePanel ditutup (UIAnimator.Hide)
///
/// CARA PAKAI:
///   - Attach ke GameObject TV/tape player di scene rumah
///   - Pastikan ada Collider trigger di area depan TV
///   - Assign PuzzlePanel (root panel 2D puzzle), ScrewdriverPuzzle, PliersPuzzle
///   - Assign PhaseLabel (text "Fase 1/2: Obeng", dll)
/// </summary>
[RequireComponent(typeof(Collider))]
public class CassettePlayerRepair : MonoBehaviour
{
    [Header("Puzzle Panel")]
    [Tooltip("UIAnimator root panel puzzle 2D (fullscreen atau overlay)")]
    public UIAnimator PuzzleAnimator;
    [Tooltip("Kalau tidak ada UIAnimator, root GameObject panel puzzle")]
    public GameObject PuzzlePanelRoot;

    [Header("Phases")]
    public ScrewdriverPuzzle ScrewdriverPhase;
    public PliersPuzzle      PliersPhase;

    [Header("Phase Transition UI")]
    [Tooltip("Label nama fase saat ini, misal 'Fase 1 / 2 — Obeng'")]
    public Text  PhaseLabel;
    [Tooltip("Panel/overlay transisi antar fase (optional, tampil sebentar lalu hilang)")]
    public UIAnimator PhaseTransitionAnimator;
    [Tooltip("Text di panel transisi, misal 'Casing terbuka! Sekarang gunakan tang.'")]
    public Text  PhaseTransitionLabel;
    [Tooltip("Durasi panel transisi ditampilkan sebelum fase berikutnya mulai (detik)")]
    public float PhaseTransitionDuration = 1.5f;

    [Header("Completion UI")]
    [Tooltip("Panel sukses setelah semua fase selesai")]
    public UIAnimator CompletionAnimator;
    [Tooltip("Durasi panel sukses ditampilkan sebelum puzzle ditutup")]
    public float CompletionDisplayDuration = 2.0f;

    [Header("Inventory Check")]
    [Tooltip("Id obeng di InventoryItemData")]
    public string ScrewdriverItemId = "obeng";
    [Tooltip("Id tang di InventoryItemData")]
    public string PliersItemId      = "tang";
    [Tooltip("Pesan kalau player belum punya semua tool")]
    public string MissingToolsText  = "Kamu butuh obeng dan tang dulu!";

    [Header("Player & Trigger")]
    public string  PlayerTag   = "Player";
    public KeyCode InteractKey = KeyCode.E;

    [Header("Prompt UI")]
    public GameObject PromptUI;
    public string     PromptText = "Tekan E untuk benerin tape player";

    [Header("Audio")]
    public AudioClip OpenPuzzleSfx;
    public AudioClip PhaseTransitionSfx;
    public AudioClip AllDoneSfx;

    // Internal
    private bool _playerNearby   = false;
    private bool _puzzleOpen     = false;
    private bool _repairComplete = false;
    private int  _currentPhase   = 0;  // 0=belum mulai, 1=obeng, 2=tang, 3=selesai

    // ── Trigger ───────────────────────────────────────────────────────────────
    void OnTriggerEnter(Collider other)
    {
        if (_repairComplete || !other.CompareTag(PlayerTag)) return;
        _playerNearby = true;
        SetPromptVisible(true);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(PlayerTag)) return;
        _playerNearby = false;
        SetPromptVisible(false);
    }

    // ── Update: input interaksi ───────────────────────────────────────────────
    void Update()
    {
        if (!_playerNearby || _puzzleOpen || _repairComplete) return;

        if (Input.GetKeyDown(InteractKey))
            TryOpenPuzzle();

        // Escape menutup puzzle saat sedang buka
        if (_puzzleOpen && Input.GetKeyDown(KeyCode.Escape))
            ClosePuzzle(cancelled: true);
    }

    // ── Buka Puzzle ───────────────────────────────────────────────────────────
    private void TryOpenPuzzle()
    {
        var inv = InventorySystem.Instance;

        bool hasObeng = inv != null && inv.HasItem(ScrewdriverItemId);
        bool hasTang  = inv != null && inv.HasItem(PliersItemId);

        if (!hasObeng || !hasTang)
        {
            // Belum lengkap — tampilkan pesan
            GameEvents.InteractPromptChanged(true, MissingToolsText);
            StartCoroutine(HidePromptAfterDelay(2.5f));
            GameEvents.CassettePlayerBroken();
            return;
        }

        OpenPuzzle();
    }

    private void OpenPuzzle()
    {
        _puzzleOpen = true;
        SetPromptVisible(false);

        if (OpenPuzzleSfx != null)
            AudioManager.Instance?.PlaySFX(OpenPuzzleSfx);

        // Matikan kontrol player selama puzzle
        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = false;
            FirstPersonController.Instance.CanLook = false;
            FirstPersonController.Instance.LockCursor(false);
        }

        GameEvents.RepairPuzzleStarted();

        // Tampilkan panel puzzle
        StartCoroutine(OpenPuzzleRoutine());
    }

    private IEnumerator OpenPuzzleRoutine()
    {
        if (PuzzleAnimator != null)
        {
            bool shown = false;
            PuzzleAnimator.Show(() => shown = true);
            yield return new WaitUntil(() => shown);
        }
        else if (PuzzlePanelRoot != null)
        {
            PuzzlePanelRoot.SetActive(true);
        }

        // Sembunyikan fase tang dulu (akan aktif setelah fase obeng selesai)
        if (PliersPhase != null)
            PliersPhase.gameObject.SetActive(false);

        StartScrewdriverPhase();
    }

    // ── Fase 1: Obeng ─────────────────────────────────────────────────────────
    private void StartScrewdriverPhase()
    {
        _currentPhase = 1;

        if (PhaseLabel != null)
            PhaseLabel.text = "Fase 1 / 2  —  Kendurkan Baut";

        if (ScrewdriverPhase != null)
        {
            ScrewdriverPhase.gameObject.SetActive(true);
            ScrewdriverPhase.OnPhaseCompleted += HandleScrewdriverDone;
            ScrewdriverPhase.Activate();
        }
    }

    private void HandleScrewdriverDone()
    {
        if (ScrewdriverPhase != null)
        {
            ScrewdriverPhase.OnPhaseCompleted -= HandleScrewdriverDone;
            ScrewdriverPhase.Deactivate();
        }

        StartCoroutine(TransitionToPliersPhase());
    }

    // ── Transisi Obeng -> Tang ────────────────────────────────────────────────
    private IEnumerator TransitionToPliersPhase()
    {
        if (PhaseTransitionSfx != null)
            AudioManager.Instance?.PlaySFX(PhaseTransitionSfx);

        // Sembunyikan panel obeng
        if (ScrewdriverPhase != null)
            ScrewdriverPhase.gameObject.SetActive(false);

        // Tampilkan panel transisi kalau ada
        if (PhaseTransitionAnimator != null)
        {
            if (PhaseTransitionLabel != null)
                PhaseTransitionLabel.text = "Casing terbuka! Sekarang gunakan tang untuk mencabut benda yang nyangkut.";

            bool shown = false;
            PhaseTransitionAnimator.Show(() => shown = true);
            yield return new WaitUntil(() => shown);
            yield return new WaitForSeconds(PhaseTransitionDuration);

            bool hidden = false;
            PhaseTransitionAnimator.Hide(() => hidden = true);
            yield return new WaitUntil(() => hidden);
        }
        else
        {
            yield return new WaitForSeconds(0.5f);
        }

        StartPliersPhase();
    }

    // ── Fase 2: Tang ──────────────────────────────────────────────────────────
    private void StartPliersPhase()
    {
        _currentPhase = 2;

        if (PhaseLabel != null)
            PhaseLabel.text = "Fase 2 / 2  —  Cabut Benda Nyangkut";

        if (PliersPhase != null)
        {
            PliersPhase.gameObject.SetActive(true);
            PliersPhase.OnPhaseCompleted += HandlePliersDone;
            PliersPhase.Activate();
        }
    }

    private void HandlePliersDone()
    {
        if (PliersPhase != null)
        {
            PliersPhase.OnPhaseCompleted -= HandlePliersDone;
            PliersPhase.Deactivate();
        }

        StartCoroutine(CompleteRepairRoutine());
    }

    // ── Selesai ───────────────────────────────────────────────────────────────
    private IEnumerator CompleteRepairRoutine()
    {
        _currentPhase   = 3;
        _repairComplete = true;

        if (AllDoneSfx != null)
            AudioManager.Instance?.PlaySFX(AllDoneSfx);

        if (PhaseLabel != null)
            PhaseLabel.text = "Tape player berhasil diperbaiki!";

        // Tampilkan completion panel kalau ada
        if (CompletionAnimator != null)
        {
            bool shown = false;
            CompletionAnimator.Show(() => shown = true);
            yield return new WaitUntil(() => shown);
            yield return new WaitForSeconds(CompletionDisplayDuration);

            bool hidden = false;
            CompletionAnimator.Hide(() => hidden = true);
            yield return new WaitUntil(() => hidden);
        }
        else
        {
            yield return new WaitForSeconds(CompletionDisplayDuration);
        }

        ClosePuzzle(cancelled: false);

        GameEvents.RepairPuzzleCompleted();
    }

    // ── Tutup Puzzle ──────────────────────────────────────────────────────────
    private void ClosePuzzle(bool cancelled)
    {
        _puzzleOpen = false;

        // Nonaktifkan sub-panels yang masih aktif
        if (ScrewdriverPhase != null)
        {
            ScrewdriverPhase.Deactivate();
            ScrewdriverPhase.gameObject.SetActive(false);
        }
        if (PliersPhase != null)
        {
            PliersPhase.Deactivate();
            PliersPhase.gameObject.SetActive(false);
        }

        StartCoroutine(ClosePuzzleRoutine(cancelled));
    }

    private IEnumerator ClosePuzzleRoutine(bool cancelled)
    {
        if (PuzzleAnimator != null)
        {
            bool hidden = false;
            PuzzleAnimator.Hide(() => hidden = true);
            yield return new WaitUntil(() => hidden);
        }
        else if (PuzzlePanelRoot != null)
        {
            PuzzlePanelRoot.SetActive(false);
        }

        // Kembalikan kontrol player
        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = true;
            FirstPersonController.Instance.CanLook = true;
            FirstPersonController.Instance.LockCursor(true);
        }

        if (cancelled)
            GameEvents.RepairPuzzleCancelled();
    }

    // ── Helper ────────────────────────────────────────────────────────────────
    private void SetPromptVisible(bool visible)
    {
        if (PromptUI != null)
            PromptUI.SetActive(visible);

        GameEvents.InteractPromptChanged(visible, PromptText);
    }

    private IEnumerator HidePromptAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        GameEvents.InteractPromptChanged(false, "");
    }
}