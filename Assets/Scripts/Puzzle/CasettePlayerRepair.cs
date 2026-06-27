using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// CassettePlayerRepair - Interactable tape player dengan sistem puzzle 2 fase.
/// Mengimplementasikan highlight crosshair dan prompt UI seperti InteractableObject,
/// tapi menggunakan OnTriggerEnter + Raycast hybrid supaya bisa detect hover.
///
/// FLOW:
///   Player hover ke TV -> crosshair highlight + prompt muncul
///   Player tekan E -> cek inventory obeng + tang
///     Tidak punya -> debug prompt spesifik (kurang obeng / tang / keduanya)
///     Punya -> buka puzzle panel
///   Fase 1: ScrewdriverPuzzle (4 baut satu-satu)
///   Transisi: animasi casing terbuka
///   Fase 2: WirePuzzle (sambungkan kabel warna)
///   Selesai -> GameEvents.RepairPuzzleCompleted()
/// </summary>
public class CassettePlayerRepair : MonoBehaviour
{
    [Header("Interaction")]
    public string  PlayerTag    = "Player";
    public KeyCode InteractKey  = KeyCode.E;
    public float   InteractRange = 2.8f;
    [Tooltip("Tag kamera player untuk raycast hover detection")]
    public string  CameraTag    = "MainCamera";

    [Header("Prompt UI")]
    [Tooltip("CanvasGroup prompt (sama seperti InteractionSystem punya)")]
    public CanvasGroup PromptGroup;
    public TMPro.TextMeshProUGUI PromptKeyText;
    public TMPro.TextMeshProUGUI PromptLabelText;
    public string  PromptText   = "Benerin Tape Player";
    public float   PromptFadeSpeed = 8f;

    [Header("Crosshair")]
    [Tooltip("Image crosshair yang warnanya berubah saat hover")]
    public Image CrosshairImage;
    public Color CrosshairNormal = new Color(1f, 1f, 1f, 0.8f);
    public Color CrosshairHover  = new Color(1f, 1f, 0.3f, 1f);

    [Header("Highlight")]
    [Tooltip("Renderer tape player untuk emission highlight saat di-hover")]
    public Renderer[] HighlightRenderers;
    private MaterialPropertyBlock _mpb;
    private static readonly int _emissionID = Shader.PropertyToID("_EmissionColor");

    [Header("Puzzle Panel")]
    public UIAnimator PuzzleAnimator;
    public GameObject PuzzlePanelRoot;

    [Header("Phases")]
    public ScrewdriverPuzzle ScrewdriverPhase;
    public WirePuzzle        WirePhase;

    [Header("Casing Animation")]
    [Tooltip("Transform penutup/casing tape player yang animasinya terbuka ke bawah")]
    public Transform CasingTransform;
    [Tooltip("Rotasi target casing saat terbuka (misal X = 90 untuk buka ke bawah)")]
    public Vector3   CasingOpenRotation  = new Vector3(90f, 0f, 0f);
    [Tooltip("Durasi animasi casing terbuka (detik)")]
    public float     CasingAnimDuration  = 0.8f;

    [Header("Phase Transition UI")]
    public Text      PhaseLabel;
    public UIAnimator PhaseTransitionAnimator;
    public Text      PhaseTransitionLabel;
    public float     PhaseTransitionDuration = 1.5f;

    [Header("Completion UI")]
    public UIAnimator CompletionAnimator;
    public float      CompletionDisplayDuration = 2.0f;

    [Header("Inventory Check")]
    public string ScrewdriverItemId = "obeng";
    public string PliersItemId      = "tang";

    [Header("Audio")]
    public AudioClip OpenPuzzleSfx;
    public AudioClip CasingOpenSfx;
    public AudioClip PhaseTransitionSfx;
    public AudioClip AllDoneSfx;

    // Internal
    private bool   _puzzleOpen      = false;
    private bool   _repairComplete  = false;
    private bool   _isHovered       = false;
    private float  _promptAlpha     = 0f;
    private Camera _playerCamera;

    // ── Init ──────────────────────────────────────────────────────────────────
    void Awake()
    {
        _mpb = new MaterialPropertyBlock();

        // Sembunyikan panel puzzle di awal
        if (PuzzleAnimator != null)   PuzzleAnimator.HideImmediate();
        else if (PuzzlePanelRoot != null) PuzzlePanelRoot.SetActive(false);

        if (ScrewdriverPhase != null) ScrewdriverPhase.gameObject.SetActive(false);
        if (WirePhase        != null) WirePhase.gameObject.SetActive(false);

        if (PhaseTransitionAnimator != null) PhaseTransitionAnimator.HideImmediate();
        if (CompletionAnimator      != null) CompletionAnimator.HideImmediate();

        if (PromptGroup != null) PromptGroup.alpha = 0f;
    }

    void Start()
    {
        // Cari kamera player
        var camGO = GameObject.FindWithTag(CameraTag);
        if (camGO != null) _playerCamera = camGO.GetComponent<Camera>();
        if (_playerCamera == null) _playerCamera = Camera.main;
    }

    // ── Update: Hover detection via raycast ───────────────────────────────────
    void Update()
    {
        if (_repairComplete) return;

        DetectHover();
        AnimatePrompt();

        if (_isHovered && !_puzzleOpen && Input.GetKeyDown(InteractKey))
            TryOpenPuzzle();

        if (_puzzleOpen && Input.GetKeyDown(KeyCode.Escape))
            ClosePuzzle(cancelled: true);
    }

    private void DetectHover()
    {
        if (_playerCamera == null || _puzzleOpen) { SetHover(false); return; }

        Ray ray = new Ray(_playerCamera.transform.position, _playerCamera.transform.forward);
        bool hit = Physics.Raycast(ray, out RaycastHit hitInfo, InteractRange);

        bool hovering = hit && (hitInfo.collider.gameObject == gameObject ||
                                hitInfo.collider.transform.IsChildOf(transform));
        SetHover(hovering);
    }

    private void SetHover(bool hover)
    {
        if (_isHovered == hover) return;
        _isHovered = hover;

        // Crosshair
        if (CrosshairImage != null)
            CrosshairImage.color = hover ? CrosshairHover : CrosshairNormal;

        // Emission highlight
        Color emitColor = hover ? new Color(0.25f, 0.25f, 0.05f) : Color.black;
        if (HighlightRenderers != null)
        {
            foreach (var r in HighlightRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(_emissionID, emitColor);
                r.SetPropertyBlock(_mpb);
            }
        }

        // Prompt text
        if (PromptLabelText != null) PromptLabelText.text = PromptText;
        if (PromptKeyText   != null) PromptKeyText.text   = "[E]";
    }

    private void AnimatePrompt()
    {
        float target = (_isHovered && !_puzzleOpen && !_repairComplete) ? 1f : 0f;
        _promptAlpha = Mathf.Lerp(_promptAlpha, target, PromptFadeSpeed * Time.deltaTime);
        if (PromptGroup != null) PromptGroup.alpha = _promptAlpha;
    }

    // ── Cek Inventory & Buka Puzzle ───────────────────────────────────────────
    private void TryOpenPuzzle()
    {
        var inv       = InventorySystem.Instance;
        bool hasObeng = inv != null && inv.HasItem(ScrewdriverItemId);
        bool hasTang  = inv != null && inv.HasItem(PliersItemId);

        if (!hasObeng && !hasTang)
        {
            Debug.Log("[CassettePlayerRepair] Player tidak punya obeng DAN tang.");
            GameEvents.InteractPromptChanged(true, "Kamu butuh obeng dan tang dulu!");
            GameEvents.CassettePlayerBroken();
            StartCoroutine(HidePromptAfterDelay(2.5f));
            return;
        }
        if (!hasObeng)
        {
            Debug.Log("[CassettePlayerRepair] Player tidak punya obeng.");
            GameEvents.InteractPromptChanged(true, "Kamu butuh obeng untuk membuka bautnya!");
            StartCoroutine(HidePromptAfterDelay(2.5f));
            return;
        }
        if (!hasTang)
        {
            Debug.Log("[CassettePlayerRepair] Player tidak punya tang (pliers).");
            GameEvents.InteractPromptChanged(true, "Kamu butuh tang untuk menyambung kabelnya!");
            StartCoroutine(HidePromptAfterDelay(2.5f));
            return;
        }

        OpenPuzzle();
    }

    private void OpenPuzzle()
    {
        _puzzleOpen = true;
        SetHover(false);

        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = false;
            FirstPersonController.Instance.CanLook = false;
            FirstPersonController.Instance.LockCursor(false);
        }

        if (OpenPuzzleSfx != null) AudioManager.Instance?.PlaySFX(OpenPuzzleSfx);
        GameEvents.RepairPuzzleStarted();

        StartCoroutine(OpenPuzzleRoutine());
    }

    private IEnumerator OpenPuzzleRoutine()
    {
        // Tampilkan panel puzzle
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

        StartScrewdriverPhase();
    }

    // ── Fase 1: Obeng (4 baut) ────────────────────────────────────────────────
    private void StartScrewdriverPhase()
    {
        if (PhaseLabel != null) PhaseLabel.text = "Fase 1 / 2  —  Buka Baut Casing";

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
        StartCoroutine(CasingOpenThenTransition());
    }

    // ── Animasi Casing Terbuka ────────────────────────────────────────────────
    private IEnumerator CasingOpenThenTransition()
    {
        // Animasi casing tape player terbuka ke bawah
        if (CasingTransform != null)
        {
            if (CasingOpenSfx != null) AudioManager.Instance?.PlaySFX(CasingOpenSfx);

            Quaternion startRot = CasingTransform.localRotation;
            Quaternion endRot   = Quaternion.Euler(CasingOpenRotation);
            float t = 0f;

            while (t < CasingAnimDuration)
            {
                t += Time.deltaTime;
                float n = Mathf.SmoothStep(0f, 1f, t / CasingAnimDuration);
                CasingTransform.localRotation = Quaternion.Lerp(startRot, endRot, n);
                yield return null;
            }

            CasingTransform.localRotation = endRot;
        }

        yield return StartCoroutine(TransitionToWirePhase());
    }

    // ── Transisi ke Fase 2 ────────────────────────────────────────────────────
    private IEnumerator TransitionToWirePhase()
    {
        if (PhaseTransitionSfx != null) AudioManager.Instance?.PlaySFX(PhaseTransitionSfx);

        if (ScrewdriverPhase != null) ScrewdriverPhase.gameObject.SetActive(false);

        if (PhaseTransitionAnimator != null)
        {
            if (PhaseTransitionLabel != null)
                PhaseTransitionLabel.text = "Casing terbuka! Sambungkan kabel sesuai warna.";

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

        StartWirePhase();
    }

    // ── Fase 2: Wire Puzzle ───────────────────────────────────────────────────
    private void StartWirePhase()
    {
        if (PhaseLabel != null) PhaseLabel.text = "Fase 2 / 2  —  Sambungkan Kabel";

        if (WirePhase != null)
        {
            WirePhase.gameObject.SetActive(true);
            WirePhase.OnPhaseCompleted += HandleWireDone;
            WirePhase.Activate();
        }
    }

    private void HandleWireDone()
    {
        if (WirePhase != null)
        {
            WirePhase.OnPhaseCompleted -= HandleWireDone;
            WirePhase.Deactivate();
        }
        StartCoroutine(CompleteRepairRoutine());
    }

    // ── Selesai ───────────────────────────────────────────────────────────────
    private IEnumerator CompleteRepairRoutine()
    {
        _repairComplete = true;

        if (AllDoneSfx != null) AudioManager.Instance?.PlaySFX(AllDoneSfx);
        if (PhaseLabel  != null) PhaseLabel.text = "Tape player berhasil diperbaiki!";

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

        if (ScrewdriverPhase != null) { ScrewdriverPhase.Deactivate(); ScrewdriverPhase.gameObject.SetActive(false); }
        if (WirePhase        != null) { WirePhase.Deactivate();        WirePhase.gameObject.SetActive(false); }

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

        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = true;
            FirstPersonController.Instance.CanLook = true;
            FirstPersonController.Instance.LockCursor(true);
        }

        if (cancelled) GameEvents.RepairPuzzleCancelled();
    }

    private IEnumerator HidePromptAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        GameEvents.InteractPromptChanged(false, "");
    }
}