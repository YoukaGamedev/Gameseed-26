using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// InventorySystem - Manager inventory global (singleton, persist antar scene).
/// Menyimpan daftar item yang dimiliki player (es krim, kaset, tang, obeng, dll).
///
/// PENTING: GameObject yang menempelkan script ini HARUS ada dari scene awal
/// dan ditandai DontDestroyOnLoad, supaya inventory tidak hilang saat pindah
/// scene dari area kota ke scene rumah.
///
/// CARA PAKAI:
///   - Attach ke GameObject kosong bernama "InventorySystem" di scene PERTAMA
///     (scene kota / scene yang dimuat duluan).
///   - Script otomatis DontDestroyOnLoad dirinya sendiri di Awake().
///   - Dari script lain, panggil:
///       InventorySystem.Instance.AddItem(itemData, 1);
///       InventorySystem.Instance.HasItem("obeng");
///       InventorySystem.Instance.RemoveItem("obeng", 1);
///   - InventoryUI mendengarkan GameEvents.OnInventoryChanged untuk refresh tampilan.
/// </summary>
public class InventorySystem : MonoBehaviour
{
    public static InventorySystem Instance { get; private set; }

    [Header("Debug (opsional)")]
    [Tooltip("Kalau true, tampilkan log setiap kali item ditambah/dihapus")]
    public bool LogChanges = true;

    private readonly List<InventorySlotData> _slots = new List<InventorySlotData>();

    public IReadOnlyList<InventorySlotData> Slots => _slots;

    // ── Singleton + persist antar scene ─────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ── Public API: Add ──────────────────────────────────────────────────────
    /// <summary>Tambahkan item ke inventory. Kalau Stackable dan sudah ada, quantity ditambah.</summary>
    public void AddItem(InventoryItemData item, int quantity = 1)
    {
        if (item == null)
        {
            Debug.LogError("AddItem: item NULL");
            return;
        }

        if (quantity <= 0)
            quantity = 1;

        Debug.Log(
            $"ADD ITEM => " +
            $"ID:{item.Id} | " +
            $"NAME:{item.DisplayName} | " +
            $"QTY:{quantity}"
        );

        InventorySlotData existing = FindSlot(item.Id);

        if (existing != null && item.Stackable)
        {
            existing.Quantity += quantity;

            Debug.Log(
                $"STACK => {item.DisplayName} " +
                $"TOTAL:{existing.Quantity}"
            );
        }
        else
        {
            InventorySlotData newSlot =
                new InventorySlotData(item, quantity);

            _slots.Add(newSlot);

            Debug.Log(
                $"NEW SLOT => {item.DisplayName}"
            );
        }

        BroadcastChanged();
    }

    // ── Public API: Remove ───────────────────────────────────────────────────
    /// <summary>Hapus sejumlah quantity item berdasarkan Id. Return true kalau berhasil (cukup stok).</summary>
    public bool RemoveItem(string itemId, int quantity = 1)
    {
        var slot = FindSlot(itemId);
        if (slot == null || slot.Quantity < quantity)
            return false;

        slot.Quantity -= quantity;
        if (slot.Quantity <= 0)
            _slots.Remove(slot);

        BroadcastChanged();
        LogIfNeeded($"-{quantity} {itemId}");
        return true;
    }

    // ── Public API: Query ────────────────────────────────────────────────────
    public bool HasItem(string itemId, int minQuantity = 1)
    {
        var slot = FindSlot(itemId);
        return slot != null && slot.Quantity >= minQuantity;
    }

    public int GetQuantity(string itemId)
    {
        var slot = FindSlot(itemId);
        return slot?.Quantity ?? 0;
    }

    // ── Internal Helper ──────────────────────────────────────────────────────
    private InventorySlotData FindSlot(string itemId)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Item != null && _slots[i].Item.Id == itemId)
                return _slots[i];
        }
        return null;
    }

    private void BroadcastChanged()
    {
        GameEvents.InventoryChanged();
    }

    private void LogIfNeeded(string message)
    {
        if (LogChanges)
            Debug.Log($"[InventorySystem] {message}");
    }
}