using UnityEngine;

/// <summary>
/// CollectibleItem - Mekanik pickup item di dunia 3D.
/// Player mendekati item -> prompt "Tekan E untuk ambil [nama]" muncul
/// -> Player tekan E -> item masuk InventorySystem, GameObject ini dinonaktifkan.
///
/// CARA PAKAI:
///   - Attach ke GameObject item di dunia (misal obeng di atas meja)
///   - Pastikan ada Collider dengan "Is Trigger" = true di GameObject ini
///     (ATAU gunakan radius sphere detection via OverlapSphere, pilih mode di Inspector)
///   - Assign ItemData (ScriptableObject InventoryItemData yang sudah dibuat)
///   - PromptUI: assign GameObject UI prompt, ATAU biarkan kosong dan
///     dengarkan GameEvents.OnInteractPromptChanged dari UI terpisah.
///
/// SPECIAL ITEMS:
///   Kalau ItemData.Id == "obeng" -> juga fire GameEvents.ScrewdriverCollected()
///   Kalau ItemData.Id == "tang"  -> juga fire GameEvents.PliersCollected()
///   Kalau ItemData.Id == "kaset_bonus" -> juga fire GameEvents.BonusKasetReceived()
///   Ini supaya ObjectiveSystem bisa dengarkan event spesifik tanpa harus
///   parsing string Id dari OnInventoryChanged.
/// </summary>
[RequireComponent(typeof(Collider))]
public class CollectibleItem : MonoBehaviour
{
    [Header("Item Data")]
    [Tooltip("ScriptableObject definisi item ini (Id, nama, icon, deskripsi)")]
    public InventoryItemData ItemData;
    [Tooltip("Berapa quantity yang ditambahkan saat dipungut")]
    public int Quantity = 1;

    [Header("Interact")]
    [Tooltip("Tag player untuk deteksi trigger")]
    public string PlayerTag = "Player";
    public KeyCode InteractKey = KeyCode.E;

    [Header("Prompt UI (opsional)")]
    [Tooltip("GameObject UI prompt, boleh kosong — kalau kosong pakai GameEvents.OnInteractPromptChanged")]
    public GameObject PromptUI;

    [Header("Visual Feedback")]
    [Tooltip("Opsional: hapus/nonaktifkan parent object kalau ini beda dari object utama")]
    public GameObject ObjectToDeactivate;
    [Tooltip("Opsional: efek partikel/animasi saat dipungut")]
    public GameObject PickupVfx;

    [Header("Audio")]
    public AudioClip PickupSfx;

    // Internal
    private bool _playerNearby  = false;
    private bool _collected     = false;

    // ── Trigger ───────────────────────────────────────────────────────────────
    void OnTriggerEnter(Collider other)
    {
        if (_collected || !other.CompareTag(PlayerTag)) return;

        _playerNearby = true;

        string promptText = ItemData != null
            ? $"Tekan E untuk ambil {ItemData.DisplayName}"
            : "Tekan E untuk ambil";

        SetPromptVisible(true, promptText);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(PlayerTag)) return;

        _playerNearby = false;
        SetPromptVisible(false, "");
    }

    // ── Update: cek input ─────────────────────────────────────────────────────
    void Update()
    {
        if (_collected || !_playerNearby) return;

        if (Input.GetKeyDown(InteractKey))
            Collect();
    }

    // ── Collect Logic ─────────────────────────────────────────────────────────
    private void Collect()
    {
        if (_collected) return;
        _collected = true;

        SetPromptVisible(false, "");

        // Tambah ke inventory
        if (ItemData != null && InventorySystem.Instance != null)
            InventorySystem.Instance.AddItem(ItemData, Quantity);

        // SFX
        if (PickupSfx != null)
            AudioManager.Instance?.PlaySFX(PickupSfx);

        // VFX
        if (PickupVfx != null)
            Instantiate(PickupVfx, transform.position, Quaternion.identity);

        // Broadcast event umum
        if (ItemData != null)
            GameEvents.ItemCollected(ItemData.Id);

        // Broadcast event spesifik berdasarkan Id
        BroadcastSpecificEvent();

        // Nonaktifkan object di dunia
        var target = ObjectToDeactivate != null ? ObjectToDeactivate : gameObject;
        target.SetActive(false);
    }

    private void BroadcastSpecificEvent()
    {
        if (ItemData == null) return;

        switch (ItemData.Id)
        {
            case "obeng":
                GameEvents.ScrewdriverCollected();
                break;
            case "tang":
                GameEvents.PliersCollected();
                break;
            case "kaset_bonus":
                GameEvents.BonusKasetReceived();
                break;
        }
    }

    // ── Prompt Helper ─────────────────────────────────────────────────────────
    private void SetPromptVisible(bool visible, string text)
    {
        if (PromptUI != null)
            PromptUI.SetActive(visible);

        GameEvents.InteractPromptChanged(visible, text);
    }

    // ── Gizmo (biar keliatan trigger-nya di editor) ───────────────────────────
    void OnDrawGizmos()
    {
        var col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.color = new Color(0f, 1f, 0.5f, 0.25f);
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}