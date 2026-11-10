using UnityEngine;
using UnityEngine.EventSystems;

public class GridSlotUI : MonoBehaviour, IDropHandler
{
    [SerializeField] private int slotIndex;
    private DraggableItemUI itemInSlot;

    public int SlotIndex => slotIndex;
    public DraggableItemUI ItemInSlot => itemInSlot;
    public bool IsEmpty => itemInSlot == null;

    public void Setup(int index)
    {
        slotIndex = index;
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

        DraggableItemUI draggedItem = eventData.pointerDrag.GetComponent<DraggableItemUI>();
        if (draggedItem != null && InventoryGridManager.Instance != null)
        {
            InventoryGridManager.Instance.HandleItemDrop(draggedItem, this);
        }
    }
}

