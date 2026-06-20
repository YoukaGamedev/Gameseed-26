using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HouseSceneInitializer - Script yang ada di scene rumah.
/// Bertugas melakukan fade in setelah scene selesai dimuat
/// (melanjutkan fade out yang dilakukan HouseEntranceTrigger di scene kota),
/// lalu menyerahkan kontrol ke player dan broadcast event scene siap.
///
/// CARA PAKAI:
///   - Attach ke GameObject "SceneInitializer" di scene rumah
///   - Assign FadeOverlay (Image hitam fullscreen, BUKAN yang dari scene lain —
///     harus ada objek Canvas tersendiri di scene rumah)
///   - Assign PlayerSpawnPoint kalau player butuh di-teleport ke posisi awal
///
/// PENTING: Player GameObject (dengan InventorySystem, dll) adalah DontDestroyOnLoad
/// sehingga tetap ada saat scene rumah dimuat. Script ini tinggal menyesuaikan
/// posisi dan fade in saja.
/// </summary>
public class HouseSceneInitializer : MonoBehaviour
{
    [Header("Fade In")]
    [Tooltip("Image hitam fullscreen di Canvas scene rumah (mulai dari alpha = 1 / hitam penuh)")]
    public Image FadeOverlay;
    [Tooltip("Durasi fade in dari hitam ke scene terlihat (detik)")]
    public float FadeInDuration = 0.8f;
    [Tooltip("Delay kecil setelah scene muat sebelum fade in mulai (biar load selesai dulu)")]
    public float StartDelay = 0.1f;

    [Header("Player Spawn")]
    [Tooltip("Transform posisi awal player saat muncul di scene rumah (opsional)")]
    public Transform PlayerSpawnPoint;

    [Header("Objective")]
    [Tooltip("Kalau true, otomatis trigger GameEvents.PlayerArrivedHome() setelah fade in selesai")]
    public bool AutoTriggerArrival = true;

    void Start()
    {
        // Pastikan overlay mulai hitam penuh (melanjutkan fade out scene sebelumnya)
        if (FadeOverlay != null)
        {
            FadeOverlay.color = new Color(0f, 0f, 0f, 1f);
            FadeOverlay.gameObject.SetActive(true);
            FadeOverlay.raycastTarget = true;
        }

        // Teleport player ke spawn point kalau ada
        if (PlayerSpawnPoint != null && FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.transform.position = PlayerSpawnPoint.position;
            FirstPersonController.Instance.transform.rotation = PlayerSpawnPoint.rotation;
        }

        // Matikan kontrol player dulu selama fade in
        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = false;
            FirstPersonController.Instance.CanLook = false;
            FirstPersonController.Instance.LockCursor(false);
        }

        StartCoroutine(InitRoutine());
    }

    private IEnumerator InitRoutine()
    {
        if (StartDelay > 0f)
            yield return new WaitForSeconds(StartDelay);

        // Fade in dari hitam
        yield return StartCoroutine(FadeTo(0f, FadeInDuration));

        // Scene siap — sembunyikan overlay
        if (FadeOverlay != null)
        {
            FadeOverlay.raycastTarget = false;
        }

        // Kembalikan kontrol player
        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = true;
            FirstPersonController.Instance.CanLook = true;
            FirstPersonController.Instance.LockCursor(true);
        }

        // Broadcast event
        GameEvents.HouseSceneReady();

        if (AutoTriggerArrival)
            GameEvents.PlayerArrivedHome();
    }

    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        if (FadeOverlay == null) yield break;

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
}