using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// HouseEntranceTrigger - Trigger area di scene kota/outdoor yang memicu
/// transisi ke scene rumah saat player memasukinya.
///
/// FLOW:
///   1. Player masuk trigger collider
///   2. Fade out layar ke hitam (pakai FadeOverlay, sama seperti IntroCutscene)
///   3. Broadcast GameEvents.PlayerEnteringHouse()
///   4. SceneManager.LoadScene(HouseSceneName)
///   5. Scene rumah mendeteksi via HouseSceneInitializer, lakukan fade in
///
/// CARA PAKAI:
///   - Attach ke GameObject invisible (trigger collider) di pintu rumah
///   - Assign FadeOverlay (Image fullscreen hitam, sama yang dipakai IntroCutscene)
///   - Isi HouseSceneName sesuai nama scene di Build Settings
///   - Pastikan scene rumah sudah ditambahkan di File > Build Settings
///
/// SYARAT OBJECTIVE:
///   Kalau RequireKaset = true, trigger hanya aktif jika player punya item
///   dengan Id "kaset_bonus" di inventory (sudah beli es krim dan dapat kaset).
/// </summary>
[RequireComponent(typeof(Collider))]
public class HouseEntranceTrigger : MonoBehaviour
{
    [Header("Scene")]
    [Tooltip("Nama scene rumah persis seperti di Build Settings")]
    public string HouseSceneName = "House";

    [Header("Player")]
    public string PlayerTag = "Player";

    [Header("Syarat Masuk (opsional)")]
    [Tooltip("Kalau true, player harus punya kaset dulu di inventory sebelum bisa masuk rumah")]
    public bool  RequireKaset     = true;
    [Tooltip("Id item kaset di InventoryItemData (harus sama persis)")]
    public string KasetItemId     = "kaset_bonus";
    [Tooltip("Pesan yang muncul saat player belum punya kaset")]
    public string NotYetPromptText = "Kamu belum punya kaset. Cari dulu!";

    [Header("Fade Overlay")]
    [Tooltip("Image fullscreen hitam untuk fade (reuse dari IntroCutscene / Canvas utama)")]
    public Image FadeOverlay;
    [Tooltip("Durasi fade out sebelum load scene (detik)")]
    public float FadeOutDuration = 0.8f;

    [Header("Audio")]
    [Tooltip("Suara pintu terbuka / masuk rumah (opsional)")]
    public AudioClip DoorSfx;

    // Internal
    private bool _triggered = false;

    // ── Trigger ───────────────────────────────────────────────────────────────
    void OnTriggerEnter(Collider other)
    {
        if (_triggered || !other.CompareTag(PlayerTag)) return;

        // Cek syarat inventory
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

    // ── Transition Coroutine ──────────────────────────────────────────────────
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

        // Broadcast: player mau masuk rumah
        GameEvents.PlayerEnteringHouse();

        // Fade out ke hitam
        yield return StartCoroutine(FadeTo(1f, FadeOutDuration));

        // Load scene rumah
        SceneManager.LoadScene(HouseSceneName);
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