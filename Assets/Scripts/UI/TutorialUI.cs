using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TutorialUI : MonoBehaviour
{
    [Header("Animation")]
    public UIAnimator TutorialAnimator;

    [Header("Audio")]
    [Tooltip("Sound saat satu step tutorial selesai")]
    public AudioClip StepCompleteSound;

    [Tooltip("AudioSource untuk memutar sound tutorial")]
    public AudioSource AudioSource;

    [System.Serializable]
    public class TutorialStep
    {
        [Tooltip("Teks instruksi yang ditampilkan, misal 'Tekan W untuk berjalan maju'")]
        public string InstructionText;

        [Tooltip("Jenis input yang harus dideteksi untuk menyelesaikan step ini")]
        public InputCheckType CheckType;

        [Tooltip("Khusus untuk CheckType = KeyPressed, key yang harus ditekan")]
        public KeyCode RequiredKey = KeyCode.None;
    }

    public enum InputCheckType
    {
        MoveForward,    // Input.GetAxisRaw("Vertical") > threshold
        MoveAny,        // Vertical atau Horizontal != 0
        LookAround,     // mouse delta X/Y melebihi threshold
        KeyPressed,     // tombol spesifik (misal Space untuk lompat)
        ManualConfirm   // tombol "Mengerti" / klik untuk lanjut (fallback)
    }

    [Header("UI References")]
    [Tooltip("Root panel tutorial (yang di-enable/disable)")]
    public GameObject PanelRoot;
    [Tooltip("Text untuk menampilkan instruksi step saat ini")]
    public Text       StepLabel;
    [Tooltip("Opsional: progress dot/indicator, misal 'Step 1/3'")]
    public Text       ProgressLabel;
    [Tooltip("Opsional: tombol skip seluruh tutorial")]
    public Button     SkipButton;

    [Header("Tutorial Steps")]
    [Tooltip("Urutan step tutorial. Edit di Inspector sesuai kebutuhan.")]
    public List<TutorialStep> Steps = new List<TutorialStep>
    {
        new TutorialStep { InstructionText = "Tekan W untuk berjalan maju",            CheckType = InputCheckType.MoveForward },
        new TutorialStep { InstructionText = "Tekan A / D untuk berjalan menyamping",  CheckType = InputCheckType.MoveAny },
        new TutorialStep { InstructionText = "Gerakkan Mouse untuk melihat sekitar",   CheckType = InputCheckType.LookAround },
    };

    [Header("Detection Settings")]
    [Tooltip("Minimal nilai axis dianggap 'bergerak' (hindari noise kecil)")]
    public float MoveThreshold = 0.15f;
    [Tooltip("Minimal total delta mouse (akumulasi) dalam unit Input.GetAxis untuk dianggap 'sudah melihat sekitar'")]
    public float LookThreshold = 6f;
    [Tooltip("Delay kecil sebelum tutorial mulai (biar transisi dari cutscene halus)")]
    public float StartDelay = 0.3f;
    [Tooltip("Delay singkat antar step setelah satu step selesai, biar tidak langsung loncat")]
    public float DelayBetweenSteps = 0.4f;

    [Header("Auto Start")]
    [Tooltip("Kalau true, tutorial otomatis mulai begitu IntroCutscene selesai (GameEvents.OnCutsceneCompleted)")]
    public bool AutoStartAfterCutscene = true;

    // Internal
    private int   _currentStepIndex = -1;
    private float _lookAccumulator  = 0f;
    private bool  _tutorialActive   = false;
    private bool  _tutorialFinished = false;

    // ── Lifecycle ─────────────────────────────────────────────────────────────
    void OnEnable()
    {
        if (AutoStartAfterCutscene)
            GameEvents.OnCutsceneCompleted += StartTutorial;

        if (SkipButton != null)
            SkipButton.onClick.AddListener(SkipTutorial);

        Debug.Log($"[TutorialUI] OnEnable. AutoStart={AutoStartAfterCutscene}, " +
                  $"PanelRoot={(PanelRoot != null ? "OK" : "NULL!")}, " +
                  $"StepLabel={(StepLabel != null ? "OK" : "NULL!")}");
    }

    void OnDisable()
    {
        GameEvents.OnCutsceneCompleted -= StartTutorial;

        if (SkipButton != null)
            SkipButton.onClick.RemoveListener(SkipTutorial);
    }

    void Start()
    {
        // Panel HARUS tersembunyi di awal — baru muncul saat StartTutorial()
        // dipanggil (setelah cutscene selesai). Tidak auto-show di sini.
        if (TutorialAnimator != null)
        {
            TutorialAnimator.HideImmediate();
        }
        else if (PanelRoot != null)
        {
            PanelRoot.SetActive(false);
        }
    }

    private void Update()
    {
        if (!_tutorialActive) return;

        // Tekan E untuk skip seluruh tutorial
        if (Input.GetKeyDown(KeyCode.E))
        {
            Debug.Log("[TutorialUI] Tutorial di-skip dengan tombol E");
            SkipTutorial();
        }
    }

    // ── Public Entry Point ───────────────────────────────────────────────────
    /// <summary>Panggil ini setelah IntroCutscene selesai (HandControlToPlayer aktif).</summary>
    public void StartTutorial()
    {
        Debug.Log($"[TutorialUI] StartTutorial() dipanggil. _tutorialActive={_tutorialActive}, _tutorialFinished={_tutorialFinished}");

        if (_tutorialActive || _tutorialFinished) return;
        StartCoroutine(RunTutorialRoutine());
    }

    /// <summary>Skip seluruh tutorial langsung ke selesai.</summary>
    public void SkipTutorial()
    {
        if (_tutorialFinished) return;

        StopAllCoroutines();
        _tutorialActive = false;
        StartCoroutine(FinishTutorialRoutine());
    }

    // ── Main Routine ──────────────────────────────────────────────────────────
    private IEnumerator RunTutorialRoutine()
    {
        _tutorialActive = true;
        Debug.Log("[TutorialUI] RunTutorialRoutine() mulai.");

        if (StartDelay > 0f)
            yield return new WaitForSeconds(StartDelay);

        // ── Tampilkan panel dengan animasi, dan TUNGGU sampai selesai ─────────
        yield return StartCoroutine(ShowPanelRoutine());

        for (int i = 0; i < Steps.Count; i++)
        {
            _currentStepIndex = i;
            var step = Steps[i];

            ShowStep(step, i);

            // Reset akumulator khusus untuk step LookAround
            _lookAccumulator = 0f;

            // Tunggu sampai input yang diminta benar-benar terjadi
            yield return StartCoroutine(WaitForStepCompletion(step));

            if (DelayBetweenSteps > 0f)
                yield return new WaitForSeconds(DelayBetweenSteps);
        }

        yield return StartCoroutine(FinishTutorialRoutine());
    }

    private IEnumerator ShowPanelRoutine()
    {
        if (TutorialAnimator != null)
        {
            bool done = false;
            TutorialAnimator.Show(() => done = true);
            yield return new WaitUntil(() => done);
            Debug.Log("[TutorialUI] TutorialAnimator.Show() selesai.");
        }
        else if (PanelRoot != null)
        {
            PanelRoot.SetActive(true);
            Debug.Log("[TutorialUI] PanelRoot.SetActive(true) dipanggil (tanpa animator).");
        }
        else
        {
            Debug.LogWarning("[TutorialUI] PanelRoot/TutorialAnimator belum diassign di Inspector! Panel tidak akan terlihat.");
        }
    }

    private void ShowStep(TutorialStep step, int index)
    {
        Debug.Log($"[TutorialUI] ShowStep {index}: \"{step.InstructionText}\" (CheckType={step.CheckType})");

        if (StepLabel != null)
            StepLabel.text = step.InstructionText;
        else
            Debug.LogWarning("[TutorialUI] StepLabel belum diassign di Inspector!");

        if (ProgressLabel != null)
            ProgressLabel.text = $"{index + 1} / {Steps.Count}";
    }

    private IEnumerator WaitForStepCompletion(TutorialStep step)
    {
        bool done = false;

        while (!done)
        {
            switch (step.CheckType)
            {
                case InputCheckType.MoveForward:
                    if (Input.GetAxisRaw("Vertical") > MoveThreshold)
                        done = true;
                    break;

                case InputCheckType.MoveAny:
                    if (Mathf.Abs(Input.GetAxisRaw("Vertical")) > MoveThreshold ||
                        Mathf.Abs(Input.GetAxisRaw("Horizontal")) > MoveThreshold)
                        done = true;
                    break;

                case InputCheckType.LookAround:
                    float mx = Input.GetAxis("Mouse X");
                    float my = Input.GetAxis("Mouse Y");

                    _lookAccumulator += Mathf.Abs(mx) + Mathf.Abs(my);

                    if (_lookAccumulator >= LookThreshold)
                        done = true;
                    break;

                case InputCheckType.KeyPressed:
                    if (Input.GetKeyDown(step.RequiredKey))
                        done = true;
                    break;

                case InputCheckType.ManualConfirm:
                    if (Input.GetMouseButtonDown(0))
                        done = true;
                    break;
            }

            yield return null;
        }

        // Mainkan sound setelah step selesai
        if (StepCompleteSound != null)
        {
            AudioManager.Instance?.PlaySFX(StepCompleteSound);
        }

        Debug.Log($"[TutorialUI] Step {_currentStepIndex + 1} selesai");
    }

    /// <summary>
    /// Menyembunyikan panel dengan animasi (TUNGGU selesai), lalu broadcast
    /// GameEvents.TutorialCompleted(). Dipakai baik untuk alur normal maupun skip.
    /// </summary>
    private IEnumerator FinishTutorialRoutine()
    {
        _tutorialActive   = false;
        _tutorialFinished = true;

        if (TutorialAnimator != null)
        {
            bool done = false;
            TutorialAnimator.Hide(() => done = true);
            yield return new WaitUntil(() => done);
            Debug.Log("[TutorialUI] TutorialAnimator.Hide() selesai.");
        }
        else if (PanelRoot != null)
        {
            PanelRoot.SetActive(false);
        }

        // Beritahu sistem lain (ObjectiveSystem) bahwa tutorial sudah kelar.
        // Dipanggil SETELAH animasi hide selesai supaya panel objective tidak
        // tumpang-tindih dengan panel tutorial yang masih beranimasi keluar.
        Debug.Log("[TutorialUI] Memanggil GameEvents.TutorialCompleted()");
        GameEvents.TutorialCompleted();
    }
}