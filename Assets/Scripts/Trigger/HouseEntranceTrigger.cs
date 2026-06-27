using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// HouseEntranceTrigger - Trigger area di scene kota yang memicu transisi
/// ke scene rumah dengan loading screen via GameManager.
///
/// FLOW:
///   1. Player masuk trigger -> cek syarat inventory (kaset)
///   2. Fade out ke hitam
///   3. GameManager.LoadScene(HouseSceneName) dipanggil
///      -> GameManager load LoadingScene terlebih dahulu
///      -> LoadingScreenUI subscribe ke GameManager.OnLoadingProgress & OnGameLoaded
///      -> GameManager async load HouseSceneName di background
///      -> progress di-broadcast ke LoadingScreenUI lewat GameManager.OnLoadingProgress
///      -> Selesai -> GameManager.OnGameLoaded -> LoadingScreenUI fade out -> scene aktif
/// </summary>
[RequireComponent(typeof(Collider))]
public class HouseEntranceTrigger : MonoBehaviour
{
    [Header("Scene")]
    [Tooltip("Build index scene rumah di File > Build Settings. Lihat urutan list scene di sana.")]
    public int HouseSceneBuildIndex = 3;
    [Tooltip("Nama scene (untuk referensi/debug saja, tidak dipakai untuk load)")]
    public string HouseSceneName = "House";

    [Header("Player")]
    public string PlayerTag = "Player";

    [Header("Syarat Masuk (opsional)")]
    [Tooltip("Kalau true, player harus punya kaset dulu di inventory sebelum bisa masuk rumah")]
    public bool   RequireKaset     = true;
    [Tooltip("Id item kaset di InventoryItemData (harus sama persis)")]
    public string KasetItemId      = "kaset_bonus";
    [Tooltip("Pesan yang muncul saat player belum punya kaset")]
    public string NotYetPromptText = "Kamu belum punya kaset. Cari dulu!";

    [Header("Fade Overlay")]
    [Tooltip("Image fullscreen hitam untuk fade out sebelum loading screen muncul")]
    public Image FadeOverlay;
    [Tooltip("Durasi fade out ke hitam sebelum GameManager.LoadScene dipanggil (detik)")]
    public float FadeOutDuration = 0.6f;

    [Header("Audio")]
    public AudioClip DoorSfx;

    // Internal
    private bool _triggered = false;

    // ── Trigger ───────────────────────────────────────────────────────────────
    void OnTriggerEnter(Collider other)
    {
        if (_triggered || !other.CompareTag(PlayerTag)) return;

        if (RequireKaset && InventorySystem.Instance != null)
        {
            if (!InventorySystem.Instance.HasItem(KasetItemId))
            {
                GameEvents.InteractPromptChanged(true, NotYetPromptText);
                StartCoroutine(HidePromptAfterDelay(2.5f));
                return;
            }
        }

        _triggered = true;
        StartCoroutine(TransitionRoutine());
    }

    // ── Transition ────────────────────────────────────────────────────────────
    private IEnumerator TransitionRoutine()
    {
        // Matikan kontrol player selama transisi
        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = false;
            FirstPersonController.Instance.CanLook = false;
        }

        if (DoorSfx != null)
            AudioManager.Instance?.PlaySFX(DoorSfx);

        GameEvents.PlayerEnteringHouse();

        // Fade out ke hitam dulu sebelum loading screen muncul
        yield return StartCoroutine(FadeTo(1f, FadeOutDuration));

        if (HouseSceneBuildIndex >= 0)
        {
            GameManager.Instance?.LoadGame(HouseSceneBuildIndex);
        }
        else
        {
            Debug.LogError($"[HouseEntranceTrigger] HouseSceneBuildIndex belum diisi di Inspector!");
        }
    }

    // ── Fade Helper ───────────────────────────────────────────────────────────
    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        if (FadeOverlay == null) yield break;

        FadeOverlay.gameObject.SetActive(true);
        FadeOverlay.raycastTarget = true;

        float startAlpha = FadeOverlay.color.a;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(startAlpha, targetAlpha, t / duration);
            FadeOverlay.color = new Color(0f, 0f, 0f, a);
            yield return null;
        }

        FadeOverlay.color = new Color(0f, 0f, 0f, targetAlpha);
    }

    private IEnumerator HidePromptAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        GameEvents.InteractPromptChanged(false, "");
    }
}