using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// IntroCutscene - Cutscene singkat saat game scene pertama kali dimuat.
/// Urutan:
///   1. Fade in dari hitam
///   2. Kamera melihat ke atas (pitch tinggi)
///   3. Tween kamera turun ke posisi normal POV player (pitch 0)
///   4. Tween kecil pan kiri-kanan untuk feel cinematic
///   5. Serahkan kontrol ke FirstPersonController
///   6. Broadcast GameEvents.CutsceneCompleted() -> memicu TutorialUI otomatis
///
/// CARA PAKAI:
///   - Attach ke GameObject manapun di scene Game (misal: Player atau CameraRoot)
///   - Assign field di Inspector
///   - Pastikan FirstPersonController.CanMove = false saat cutscene (auto)
///
/// TWEEN: Menggunakan coroutine manual dengan AnimationCurve
/// (tidak butuh DOTween atau library eksternal)
/// </summary>
public class IntroCutscene : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Transform CameraRoot yang dirotasi (child dari Player)")]
    public Transform CameraRoot;
    [Tooltip("Fade overlay hitam fullscreen di Canvas game scene")]
    public Image     FadeOverlay;

    [Header("Cutscene Settings")]
    [Tooltip("Pitch awal kamera saat scene muncul (derajat, positif = lihat ke atas)")]
    public float StartPitch      = -75f;   // negatif = atas di Unity (X rotation)
    [Tooltip("Pitch akhir / POV normal player")]
    public float EndPitch        = 0f;
    [Tooltip("Sedikit pan horizontal untuk feel sinematik")]
    public float PanYaw          = 8f;
    [Tooltip("Durasi fade in dari hitam (detik)")]
    public float FadeInDuration  = 1.2f;
    [Tooltip("Delay setelah fade in sebelum kamera mulai bergerak")]
    public float DelayBeforeMove = 0.6f;
    [Tooltip("Durasi kamera bergerak dari atas ke POV normal")]
    public float TweenDuration   = 2.8f;
    [Tooltip("Curve untuk tween kamera — S-curve untuk feel natural")]
    public AnimationCurve TweenCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Player Control")]
    [Tooltip("Kalau true, lock cursor dan aktifkan kontrol setelah cutscene")]
    public bool HandControlToPlayer = true;

    [Header("Audio")]
    [Tooltip("Ambient/music yang dimulai saat cutscene (opsional)")]
    public AudioClip IntroAmbient;
    [Tooltip("Delay mulai audio dari awal scene")]
    public float     AudioDelay   = 0.5f;

    // ── Private ───────────────────────────────────────────────────────────────
    private bool _played = false;

    // ── Init ──────────────────────────────────────────────────────────────────
    void Start()
    {
        if (_played) return;

        // Disable player control
        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = false;
            FirstPersonController.Instance.CanLook = false;
            FirstPersonController.Instance.LockCursor(false);
        }

        // Set posisi awal kamera (lihat ke atas)
        if (CameraRoot != null)
        {
            var euler   = CameraRoot.localEulerAngles;
            euler.x     = StartPitch;
            euler.y     = PanYaw * 0.5f;   // mulai dari sedikit ke kiri
            euler.z     = 0f;
            CameraRoot.localEulerAngles = euler;
        }

        // Pastikan overlay hitam
        if (FadeOverlay != null)
        {
            FadeOverlay.color         = Color.black;
            FadeOverlay.raycastTarget = true;
            FadeOverlay.gameObject.SetActive(true);
        }

        StartCoroutine(PlayCutscene());
    }

    // ── Main Cutscene Coroutine ───────────────────────────────────────────────
    private IEnumerator PlayCutscene()
    {
        _played = true;

        // ── 1. Fade in dari hitam ─────────────────────────────────────────────
        yield return StartCoroutine(FadeTo(0f, FadeInDuration));

        // ── 2. Delay sebentar — biarkan player melihat dunia ──────────────────
        if (IntroAmbient != null)
        {
            yield return new WaitForSeconds(AudioDelay);
            AudioManager.Instance?.PlayAmbient(IntroAmbient);
        }
        yield return new WaitForSeconds(DelayBeforeMove);

        // ── 3. Tween kamera dari atas ke POV normal ───────────────────────────
        yield return StartCoroutine(TweenCamera());

        // ── 4. Serahkan kontrol ke player ─────────────────────────────────────
        if (HandControlToPlayer)
        {
            yield return new WaitForSeconds(0.1f);
            if (FirstPersonController.Instance != null)
            {
                FirstPersonController.Instance.CanMove = true;
                FirstPersonController.Instance.CanLook = true;
                FirstPersonController.Instance.LockCursor(true);
            }
        }

        // ── 5. Broadcast: cutscene selesai ─────────────────────────────────────
        // Memicu TutorialUI (dan sistem lain yang dengarkan) secara otomatis.
        Debug.Log("[IntroCutscene] Cutscene selesai, memanggil GameEvents.CutsceneCompleted()");
        GameEvents.CutsceneCompleted();
    }

    // ── Tween Camera Coroutine ────────────────────────────────────────────────
    private IEnumerator TweenCamera()
    {
        if (CameraRoot == null) yield break;

        float startPitch = StartPitch;
        float endPitch   = EndPitch;
        float startYaw   = PanYaw * 0.5f;   // mulai sedikit ke kiri
        float endYaw     = 0f;              // berakhir di tengah

        float elapsed = 0f;

        while (elapsed < TweenDuration)
        {
            elapsed += Time.deltaTime;
            float t  = Mathf.Clamp01(elapsed / TweenDuration);
            float n  = TweenCurve.Evaluate(t);   // apply easing

            // Interpolasi pitch (X) dan yaw lokal (Y)
            float pitch = Mathf.LerpUnclamped(startPitch, endPitch, n);
            float yaw   = Mathf.LerpUnclamped(startYaw,   endYaw,   n);

            CameraRoot.localEulerAngles = new Vector3(pitch, yaw, 0f);

            yield return null;
        }

        // Pastikan posisi akhir persis
        CameraRoot.localEulerAngles = new Vector3(endPitch, 0f, 0f);
    }

    // ── Fade Overlay ──────────────────────────────────────────────────────────
    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        if (FadeOverlay == null) yield break;

        float startAlpha = FadeOverlay.color.a;
        float t          = 0f;

        FadeOverlay.gameObject.SetActive(true);
        FadeOverlay.raycastTarget = true;

        while (t < duration)
        {
            t += Time.deltaTime;
            float a            = Mathf.Lerp(startAlpha, targetAlpha, t / duration);
            FadeOverlay.color  = new Color(0f, 0f, 0f, a);
            yield return null;
        }

        FadeOverlay.color = new Color(0f, 0f, 0f, targetAlpha);

        if (targetAlpha <= 0.01f)
        {
            FadeOverlay.raycastTarget = false;
        }
    }

    // ── Public: Skip Cutscene ─────────────────────────────────────────────────
    /// <summary>Panggil untuk skip cutscene langsung ke kontrol player.</summary>
    public void SkipCutscene()
    {
        StopAllCoroutines();

        if (FadeOverlay != null)
        {
            FadeOverlay.color         = new Color(0f, 0f, 0f, 0f);
            FadeOverlay.raycastTarget = false;
        }

        if (CameraRoot != null)
            CameraRoot.localEulerAngles = new Vector3(EndPitch, 0f, 0f);

        if (HandControlToPlayer && FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = true;
            FirstPersonController.Instance.CanLook = true;
            FirstPersonController.Instance.LockCursor(true);
        }

        // Tetap broadcast event meski di-skip, supaya tutorial tetap jalan
        Debug.Log("[IntroCutscene] Invoke Event");
        GameEvents.CutsceneCompleted();
    }

    // ── Gizmos ────────────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        if (CameraRoot == null) return;
        // Visualisasi arah awal kamera
        Gizmos.color = Color.yellow;
        var startDir = Quaternion.Euler(StartPitch, PanYaw * 0.5f, 0f) * Vector3.forward;
        Gizmos.DrawRay(CameraRoot.position, startDir * 3f);

        // Visualisasi arah akhir kamera
        Gizmos.color = Color.green;
        var endDir = Quaternion.Euler(EndPitch, 0f, 0f) * Vector3.forward;
        Gizmos.DrawRay(CameraRoot.position, endDir * 3f);
    }
}