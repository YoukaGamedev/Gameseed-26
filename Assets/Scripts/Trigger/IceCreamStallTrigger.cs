using System.Collections;
using UnityEngine;

/// <summary>
/// IceCreamStallTrigger - Trigger collider untuk area kedai es krim.
/// Script ini hanya mengurus deteksi area enter/exit dan logika beli.
/// Item masuk inventory via InventorySystem, semua komunikasi via GameEvents.
///
/// CARA PAKAI:
///   - Attach ke GameObject kedai es krim, pastikan Collider Is Trigger = true
///   - Assign EsKrimItemData dan KasetItemData di Inspector
///   - Untuk interaksi E yang lebih kompleks (dialog sebelum beli), attach
///     InteractableObject terpisah di counter/NPC kasir dengan Mode = DialogThenCollect
/// </summary>
[RequireComponent(typeof(Collider))]
public class IceCreamStallTrigger : MonoBehaviour
{
    [Header("Setup")]
    public string  PlayerTag   = "Player";
    public KeyCode InteractKey = KeyCode.E;

    [Header("Inventory Items")]
    [Tooltip("Item es krim — masuk inventory saat beli")]
    public InventoryItemData EsKrimItemData;
    [Tooltip("Item kaset bonus — masuk inventory setelah RewardDelay")]
    public InventoryItemData KasetItemData;

    [Header("Prompt UI (opsional)")]
    public GameObject InteractPromptUI;
    public string     PromptText = "Tekan E untuk beli es krim";

    [Header("Timing")]
    public float PurchaseDuration  = 1f;
    public float RewardDelay       = 0.5f;
    public bool  PurchaseOnlyOnce  = true;

    [Header("Audio")]
    public AudioClip PurchaseSfx;
    public AudioClip RewardSfx;

    // Internal
    private bool _playerInside       = false;
    private bool _hasPurchased       = false;
    private bool _objectiveTriggered = false;
    private bool _isPurchasing       = false;

    // ── Trigger ───────────────────────────────────────────────────────────────
    public void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(PlayerTag)) return;
        if (_hasPurchased && PurchaseOnlyOnce) return;

        _playerInside = true;

        if (!_objectiveTriggered)
        {
            _objectiveTriggered = true;
            GameEvents.PlayerReachedIceCreamStall();
        }

        SetPromptVisible(true);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(PlayerTag)) return;

        _playerInside = false;
        GameEvents.PlayerLeftIceCreamStall();
        SetPromptVisible(false);
    }

    // ── Update ────────────────────────────────────────────────────────────────
    void Update()
    {
        if (!_playerInside)                    return;
        if (_hasPurchased && PurchaseOnlyOnce) return;
        if (_isPurchasing)                     return;

        if (Input.GetKeyDown(InteractKey))
            StartCoroutine(PurchaseRoutine());
    }

    private IEnumerator PurchaseRoutine()
    {
        _isPurchasing = true;
        SetPromptVisible(false);

        yield return new WaitForSeconds(PurchaseDuration);

        Purchase();
        _isPurchasing = false;
    }

    // ── Purchase ──────────────────────────────────────────────────────────────
    public void Purchase()
    {
        _hasPurchased = true;
        SetPromptVisible(false);

        if (PurchaseSfx != null)
            AudioManager.Instance?.PlaySFX(PurchaseSfx);

        if (EsKrimItemData != null && InventorySystem.Instance != null)
            InventorySystem.Instance.AddItem(EsKrimItemData, 1);

        GameEvents.IceCreamPurchased();

        GiveRewardKaset();
    }

    private void GiveRewardKaset()
    {
        if (RewardSfx != null)
            AudioManager.Instance?.PlaySFX(RewardSfx);

        if (KasetItemData != null && InventorySystem.Instance != null)
            InventorySystem.Instance.AddItem(KasetItemData, 1);

        GameEvents.BonusKasetReceived();
        GameEvents.ItemCollected(KasetItemData != null ? KasetItemData.Id : "kaset_bonus");
    }

    // ── Prompt ────────────────────────────────────────────────────────────────
    void SetPromptVisible(bool visible)
    {
        if (InteractPromptUI != null)
            InteractPromptUI.SetActive(visible);

        GameEvents.InteractPromptChanged(visible, visible ? PromptText : "");
    }
}