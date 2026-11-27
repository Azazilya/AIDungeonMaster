using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Menangani fungsi tombol Recycle di dalam PanelInventory:
/// Ketika pemain melakukan drag item dari inventory/equipment dan menjatuhkannya (drop)
/// ke area tombol Recycle, item tersebut akan langsung dihapus/dihancurkan secara bersih,
/// dan seluruh stats tempur dihitung ulang seketika.
/// </summary>
[RequireComponent(typeof(Image))]
public class RecycleBinUI : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
{
    public static RecycleBinUI Instance { get; private set; }

    [Header("Visual Feedback")]
    [SerializeField] private Image binImage;
    [SerializeField] private Color highlightColor = new Color(1f, 0.4f, 0.4f, 1f); // Merah muda saat disorot

    private Color originalColor = Color.white;
    private Vector3 originalScale = Vector3.one;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInit()
    {
        var allObjs = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (var obj in allObjs)
        {
            if (obj.name == "Recycle" && obj.hideFlags == HideFlags.None)
            {
                if (obj.GetComponent<RecycleBinUI>() == null)
                {
                    obj.AddComponent<RecycleBinUI>();
                }
                break;
            }
        }
    }

    private void Awake()
    {
        Instance = this;
        if (binImage == null) binImage = GetComponent<Image>();
        if (binImage != null)
        {
            binImage.raycastTarget = true;
            originalColor = binImage.color;
        }
        originalScale = transform.localScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Berikan feedback visual jika ada item yang sedang di-drag melintas
        if (eventData.dragging && eventData.pointerDrag != null)
        {
            transform.localScale = originalScale * 1.15f;
            if (binImage != null) binImage.color = highlightColor;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ResetVisuals();
    }

    public void OnDrop(PointerEventData eventData)
    {
        ResetVisuals();

        if (eventData.pointerDrag == null) return;

        DraggableItemUI draggedItem = eventData.pointerDrag.GetComponentInParent<DraggableItemUI>();
        if (draggedItem != null)
        {
            RecycleItem(draggedItem);
        }
    }

    public void RecycleItem(DraggableItemUI item)
    {
        if (item == null || item.IsBeingDestroyed) return;

        string itemName = item.CurrentItemData != null ? item.CurrentItemData.ItemName : item.name;

        // 1. Kosongkan slot asal item
        GridSlotUI originSlot = item.CurrentSlot;
        if (originSlot != null)
        {
            originSlot.ClearSlot();
        }

        // 2. Tandai flag dan hancurkan GameObject
        item.IsBeingDestroyed = true;
        Destroy(item.gameObject);
        AudioManager.Instance?.PlayRecycleSFX();

        // 3. Notifikasi perubahan peralatan & hitung ulang stats
        if (InventoryGridManager.Instance != null)
        {
            InventoryGridManager.Instance.NotifyEquipmentChanged();
        }

        Debug.Log($"[RecycleBinUI] Item '{itemName}' berhasil di-recycle/dihancurkan dari slot {(originSlot != null ? originSlot.name : "Unknown")}!");
    }

    private void ResetVisuals()
    {
        transform.localScale = originalScale;
        if (binImage != null)
        {
            binImage.color = originalColor;
        }
    }
}
