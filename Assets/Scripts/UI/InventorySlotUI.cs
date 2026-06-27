using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// InventorySlotUI - Komponen untuk satu slot grid di InventoryUI.
/// Attach ke root prefab slot (misal "InventorySlot_Prefab").
///
/// STRUKTUR PREFAB YANG DISARANKAN:
///   InventorySlot_Prefab (Button + InventorySlotUI)
///     ├─ Icon (Image)
///     └─ QuantityLabel (Text, pojok kanan bawah, misal "x3")
/// </summary>
[RequireComponent(typeof(Button))]
public class InventorySlotUI : MonoBehaviour
{
    [Header("References")]
    public Image Icon;
    [Tooltip("Label kecil jumlah item, contoh 'x3'. Disembunyikan otomatis kalau quantity <= 1.")]
    public Text  QuantityLabel;
    [Tooltip("Opsional: visual khusus untuk slot kosong (misal background transparan/redup)")]
    public GameObject EmptyVisual;

    private Button _button;
    private InventorySlotData _data;
    private System.Action<InventorySlotData> _onClicked;

    void Awake()
    {
        _button = GetComponent<Button>();
        _button.onClick.AddListener(HandleClick);
    }

    /// <summary>Isi slot dengan data item dan daftarkan callback klik.</summary>
    public void Setup(InventorySlotData data, System.Action<InventorySlotData> onClicked)
    {
        _data      = data;
        _onClicked = onClicked;

        bool hasItem = data != null && data.Item != null;

        if (Icon != null)
        {
            Icon.enabled = hasItem && data.Item.Icon != null;
            Icon.sprite  = hasItem ? data.Item.Icon : null;
        }

        if (QuantityLabel != null)
        {
            bool showQuantity = hasItem && data.Item.Stackable && data.Quantity > 1;
            QuantityLabel.gameObject.SetActive(showQuantity);
            if (showQuantity)
                QuantityLabel.text = $"x{data.Quantity}";
        }

        if (EmptyVisual != null)
            EmptyVisual.SetActive(!hasItem);

        if (_button == null)
            _button = GetComponent<Button>();

        if (_button != null)
            _button.interactable = hasItem;
    }

    /// <summary>Set slot ini sebagai slot kosong (placeholder estetika grid).</summary>
    public void SetupEmpty()
    {
        Setup(null, null);
    }

    private void HandleClick()
    {
        if (_data == null) return;
        _onClicked?.Invoke(_data);
    }
}