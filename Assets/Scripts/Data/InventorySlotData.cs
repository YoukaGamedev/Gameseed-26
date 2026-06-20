/// <summary>
/// InventorySlotData - Representasi satu slot terisi di inventory runtime.
/// Bukan ScriptableObject — ini cuma data biasa yang dipegang InventorySystem.
/// </summary>
[System.Serializable]
public class InventorySlotData
{
    public InventoryItemData Item;
    public int Quantity;

    public InventorySlotData(InventoryItemData item, int quantity)
    {
        Item     = item;
        Quantity = quantity;
    }
}