using UnityEngine;
using UnityEngine.EventSystems;

public enum SlotType
{
    Inventory,  // Slot penyimpanan normal (Grid 1-1 s/d Grid 5-5)
    Crafting    // Slot crafting / active weapon grid (UIequipment 1-1 s/d 3-3)
}

public class GridSlotUI : MonoBehaviour, IDropHandler
{
    [SerializeField] private int slotIndex;
    [SerializeField] private SlotType slotType = SlotType.Inventory;
    private DraggableItemUI itemInSlot;

    public int SlotIndex => slotIndex;
    public SlotType Type => slotType;
    public DraggableItemUI ItemInSlot => itemInSlot;
    public bool IsEmpty => itemInSlot == null;

    public void Setup(int index, SlotType type = SlotType.Inventory)
    {
        slotIndex = index;
        slotType = type;
    }

    public void SetItem(DraggableItemUI item)
    {
        itemInSlot = item;
        if (item != null)
        {
            item.SetCurrentSlot(this);
        }
    }

    public void ClearSlot()
    {
        itemInSlot = null;
    }

    /// <summary>
    /// Menangkap saat item di-drop ke atas slot ini.
    /// </summary>
    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null) return;

        DraggableItemUI draggedItem = eventData.pointerDrag.GetComponentInParent<DraggableItemUI>();
        if (draggedItem != null && InventoryGridManager.Instance != null)
        {
            InventoryGridManager.Instance.HandleItemDrop(draggedItem, this);
        }
    }
}
