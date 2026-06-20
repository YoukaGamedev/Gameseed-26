using UnityEngine;

/// <summary>
/// InventoryItemData - Definisi satu jenis item yang bisa disimpan di inventory.
/// Dibuat sebagai ScriptableObject asset (Create > Inventory > Item).
///
/// CONTOH ASSET YANG PERLU DIBUAT:
///   - Item_EsKrim       (Stackable = true,  Icon = es krim)
///   - Item_KasetBonus   (Stackable = false, Icon = kaset)
///   - Item_Obeng        (Stackable = false, Icon = obeng)
///   - Item_Tang         (Stackable = false, Icon = tang)
///
/// CARA PAKAI:
///   - Klik kanan di Project window -> Create -> Inventory -> Item
///   - Isi Id (unik, dipakai untuk lookup, misal "kaset_bonus")
///   - Isi DisplayName, Description, Icon
///   - Reference asset ini di CollectibleItem (untuk item yang bisa dipungut di dunia)
///     dan di InventorySystem kalau perlu daftar master semua item.
/// </summary>
[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item", order = 0)]
public class InventoryItemData : ScriptableObject
{
    [Tooltip("ID unik item, dipakai sebagai key internal (huruf kecil, tanpa spasi). Contoh: 'kaset_bonus'")]
    public string Id;

    [Tooltip("Nama yang ditampilkan di UI inventory")]
    public string DisplayName;

    [TextArea(2, 5)]
    [Tooltip("Deskripsi item, muncul saat slot di-klik")]
    public string Description;

    [Tooltip("Icon yang ditampilkan di slot grid inventory")]
    public Sprite Icon;

    [Tooltip("Kalau true, item ini bisa menumpuk jumlahnya (misal es krim x2). Kalau false, tiap pickup jadi entry baru / hanya bisa punya 1.")]
    public bool Stackable = false;

    [Tooltip("Kategori opsional, buat filter UI di masa depan kalau perlu (misal 'Tool', 'Quest', 'Food')")]
    public string Category = "Default";
}