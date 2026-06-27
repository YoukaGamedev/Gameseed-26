using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// InventoryUI - Menampilkan isi InventorySystem sebagai grid slot di dalam
/// pause menu. Setiap slot punya icon + jumlah (quantity), dan kalau di-klik
/// menampilkan deskripsi item di panel detail kecil.
///
/// CARA PAKAI:
///   - Attach ke GameObject panel inventory (child dari PauseMenu / Canvas)
///   - Assign SlotContainer (Transform dengan GridLayoutGroup) dan SlotPrefab
///     (prefab UI dengan komponen InventorySlotUI di root-nya)
///   - Assign DetailIcon, DetailName, DetailDescription untuk panel info
///   - PauseMenu akan memanggil Refresh() setiap kali inventory dibuka,
///     dan InventoryUI juga otomatis dengar GameEvents.OnInventoryChanged
///     supaya tetap sinkron kalau panel sedang terbuka saat item baru masuk.
/// </summary>
public class InventoryUI : MonoBehaviour
{
    [Header("Grid Slot")]
    [Tooltip("Parent Transform yang punya GridLayoutGroup, tempat slot di-spawn")]
    public Transform SlotContainer;
    [Tooltip("Prefab slot, harus punya komponen InventorySlotUI")]
    public InventorySlotUI SlotPrefab;
    [Tooltip("Berapa slot kosong minimal ditampilkan (estetika, opsional). 0 = hanya tampilkan slot terisi.")]
    public int MinEmptySlotsShown = 0;

    [Header("Detail Panel (muncul saat slot diklik)")]
    public GameObject DetailPanelRoot;
    public Image      DetailIcon;
    public Text       DetailName;
    public Text       DetailDescription;

    private readonly List<InventorySlotUI> _spawnedSlots = new List<InventorySlotUI>();

    void OnEnable()
    {
        GameEvents.OnInventoryChanged += Refresh;
        Refresh();

        if (DetailPanelRoot != null)
            DetailPanelRoot.SetActive(false);
    }

    void OnDisable()
    {
        GameEvents.OnInventoryChanged -= Refresh;
    }

    // ── Refresh tampilan grid berdasarkan isi InventorySystem ────────────────
    public void Refresh()
    {
        ClearSlots();

        if (InventorySystem.Instance == null || SlotContainer == null || SlotPrefab == null)
            return;

        foreach (var slotData in InventorySystem.Instance.Slots)
        {
            if (slotData == null || slotData.Item == null)
                continue;

            var slotUI = Instantiate(
                SlotPrefab,
                SlotContainer
            );

            slotUI.Setup(
                slotData,
                OnSlotClicked
            );

            _spawnedSlots.Add(slotUI);
        }

        // Slot kosong tambahan (opsional, kalau mau grid selalu terlihat penuh)
        int emptyToSpawn = Mathf.Max(0, MinEmptySlotsShown - _spawnedSlots.Count);
        for (int i = 0; i < emptyToSpawn; i++)
        {
            var slotUI = Instantiate(SlotPrefab, SlotContainer);
            slotUI.SetupEmpty();
            _spawnedSlots.Add(slotUI);
        }
    }

    private void ClearSlots()
    {
        for (int i = 0; i < _spawnedSlots.Count; i++)
        {
            if (_spawnedSlots[i] != null)
                Destroy(_spawnedSlots[i].gameObject);
        }
        _spawnedSlots.Clear();
    }

    // ── Klik slot -> tampilkan detail ─────────────────────────────────────────
    private void OnSlotClicked(InventorySlotData data)
    {
        if (data == null || data.Item == null)
        {
            if (DetailPanelRoot != null)
                DetailPanelRoot.SetActive(false);
            return;
        }

        if (DetailPanelRoot != null)
            DetailPanelRoot.SetActive(true);

        if (DetailIcon != null)
        {
            DetailIcon.sprite  = data.Item.Icon;
            DetailIcon.enabled = data.Item.Icon != null;
        }

        if (DetailName != null)
            DetailName.text = data.Item.DisplayName;

        if (DetailDescription != null)
            DetailDescription.text = data.Item.Description;
    }
}