using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup), typeof(RectTransform))]
public class DraggableItemUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Data Item")]
    [SerializeField] private ItemData itemData;

    [Header("Visual Components")]
    [SerializeField] private Image itemImage;
    [SerializeField] private TextMeshProUGUI itemText;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Canvas canvas;
    private GridSlotUI currentSlot;
    private Transform originalParent;
    private Vector2 originalPosition;

    public ItemData CurrentItemData => itemData;
    public GridSlotUI CurrentSlot => currentSlot;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        canvas = GetComponentInParent<Canvas>();

        if (itemImage == null) itemImage = GetComponent<Image>();
        if (itemText == null) itemText = GetComponentInChildren<TextMeshProUGUI>();
    }

    public void Initialize(ItemData data, GridSlotUI slot)
    {
        itemData = data;
        SetCurrentSlot(slot);
        UpdateVisuals();
    }

    public void SetCurrentSlot(GridSlotUI slot)
    {
        currentSlot = slot;
        if (slot != null)
        {
            transform.SetParent(slot.transform, false);
            rectTransform.anchoredPosition = Vector2.zero;
        }
    }

    public void UpdateVisuals()
    {
        if (itemData == null) return;

        // Dummy UI: Jika belum ada icon, gunakan warna dummy dan label teks
        if (itemImage != null)
        {
            if (itemData.Icon != null)
            {
                itemImage.sprite = itemData.Icon;
                itemImage.color = Color.white;
            }
            else
            {
                itemImage.sprite = null;
                itemImage.color = itemData.DummyColor;
            }
        }

        if (itemText != null)
        {
            itemText.text = itemData.ItemName;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (canvas == null) canvas = GetComponentInParent<Canvas>();

        originalParent = transform.parent;
        originalPosition = rectTransform.anchoredPosition;

        // Nonaktifkan raycast blocks agar IDropHandler pada slot di bawahnya dapat mendeteksi drop
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.75f;

        // Naikkan ke root canvas agar dirender di atas semua elemen UI lain saat ditarik
        transform.SetParent(canvas.transform, true);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (canvas != null)
        {
            rectTransform.anchoredPosition += eventData.delta / canvas.scaleFactor;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;

        // Kembalikan ke parent/slot saat ini
        if (currentSlot != null)
        {
            transform.SetParent(currentSlot.transform, false);
            rectTransform.anchoredPosition = Vector2.zero;
        }
        else if (originalParent != null)
        {
            transform.SetParent(originalParent, false);
            rectTransform.anchoredPosition = originalPosition;
        }
    }
}

