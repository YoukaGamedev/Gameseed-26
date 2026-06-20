using System.Collections;
using UnityEngine;

/// <summary>
/// IceCreamStallTrigger - Trigger collider untuk area kedai es krim.
///
/// FLOW:
///   1. Player MASUK trigger collider -> GameEvents.PlayerReachedIceCreamStall()
///      + tampilkan prompt "Tekan E untuk beli es krim"
///   2. Selama player di DALAM area, tekan E -> Purchase()
///      -> GameEvents.IceCreamPurchased()
///      -> beri reward kaset bonus -> GameEvents.BonusKasetReceived()
///   3. Player KELUAR trigger -> GameEvents.PlayerLeftIceCreamStall()
///      + sembunyikan prompt (kalau belum beli)
///
/// CARA PAKAI:
///   - Attach ke GameObject kedai es krim (atau child-nya)
///   - Pastikan ada Collider dengan "Is Trigger" = true
///   - Pastikan Player punya tag "Player" (atau ganti PlayerTag di Inspector)
///   - Assign InteractPromptUI kalau mau script ini langsung kontrol UI prompt,
///     ATAU biarkan kosong dan dengarkan GameEvents.OnInteractPromptChanged
///     dari script UI terpisah.
/// </summary>
[RequireComponent(typeof(Collider))]
public class IceCreamStallTrigger : MonoBehaviour
{
    [Header("Setup")]
    [Tooltip("Tag GameObject player")]
    public string PlayerTag = "Player";
    [Tooltip("Tombol untuk membeli es krim saat berada di dalam area")]
    public KeyCode InteractKey = KeyCode.E;

    [Header("Prompt UI (opsional, kalau mau dikontrol langsung dari sini)")]
    [Tooltip("GameObject UI prompt 'Tekan E untuk beli es krim', boleh dikosongkan")]
    public GameObject InteractPromptUI;
    [Tooltip("Teks yang ditampilkan pada prompt")]
    public string PromptText = "Tekan E untuk beli es krim";

    [Header("Reward")]
    [Tooltip("Delay sebelum reward kaset diberikan setelah pembelian (detik)")]
    public float RewardDelay = 0.5f;
    [Tooltip("Hanya bisa beli sekali (true) atau berkali-kali (false, buat testing)")]
    public bool  PurchaseOnlyOnce = true;

    [Header("Purchase")]
    public float PurchaseDuration = 1f;

    [Header("Audio (opsional)")]
    public AudioClip PurchaseSfx;
    public AudioClip RewardSfx;

    // Internal
    private bool _playerInside  = false;
    private bool _hasPurchased  = false;
    private bool _objectiveTriggered = false;
    private bool _isPurchasing;

    // ── Trigger Enter/Exit ────────────────────────────────────────────────────
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(PlayerTag))
            return;

        if (_hasPurchased && PurchaseOnlyOnce)
            return;

        _playerInside = true;

        if (!_objectiveTriggered)
        {
            _objectiveTriggered = true;
            GameEvents.PlayerReachedIceCreamStall();
        }

        SetPromptVisible(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(PlayerTag)) return;

        _playerInside = false;

        GameEvents.PlayerLeftIceCreamStall();
        SetPromptVisible(false);
    }

    // ── Update: dengarkan input beli ─────────────────────────────────────────
    private void Update()
    {
        if (!_playerInside)
            return;

        if (_hasPurchased && PurchaseOnlyOnce)
            return;

        if (_isPurchasing)
            return;

        if (Input.GetKeyDown(InteractKey))
        {
            StartCoroutine(PurchaseRoutine());
        }
    }

    private IEnumerator PurchaseRoutine()
    {
        _isPurchasing = true;

        SetPromptVisible(false);

        yield return new WaitForSeconds(PurchaseDuration);

        Purchase();

        _isPurchasing = false;
    }

    // ── Purchase Logic ────────────────────────────────────────────────────────
    private void Purchase()
    {
        _hasPurchased = true;

        SetPromptVisible(false);

        if (PurchaseSfx != null)
            AudioManager.Instance?.PlaySFX(PurchaseSfx);

        GameEvents.IceCreamPurchased();

        // Beri reward kaset setelah sedikit delay (biar ada "jeda" terasa natural)
        if (RewardDelay > 0f)
            Invoke(nameof(GiveRewardKaset), RewardDelay);
        else
            GiveRewardKaset();
    }

    private void GiveRewardKaset()
    {
        if (RewardSfx != null)
            AudioManager.Instance?.PlaySFX(RewardSfx);

        GameEvents.BonusKasetReceived();
    }

    // ── Prompt Helper ────────────────────────────────────────────────────────
    private void SetPromptVisible(bool visible)
    {
        if (InteractPromptUI != null)
            InteractPromptUI.SetActive(visible);

        // Broadcast juga lewat event, supaya UI terpisah (kalau ada) bisa dengarkan
        GameEvents.InteractPromptChanged(visible, PromptText);
    }
}