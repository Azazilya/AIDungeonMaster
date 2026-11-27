using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup), typeof(RectTransform))]
public class DraggableItemUI : MonoBehaviour, IPointerDownHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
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
    private float lastClickUnscaledTime = -10f;
    private const float DoubleClickThreshold = 0.40f;

    public ItemData CurrentItemData => itemData;
    public GridSlotUI CurrentSlot => currentSlot;
    public bool IsBeingDestroyed { get; set; } = false;

    private void Awake()
    {
        EnsureInitialized();
    }

    /// <summary>
    /// Memastikan seluruh komponen referensi UI terinisialisasi dengan aman,
    /// bahkan saat GameObject diinstansiasi di bawah parent yang sedang non-aktif (seperti PanelInventory saat tertutup).
    /// </summary>
    public void EnsureInitialized()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (rectTransform == null) rectTransform = gameObject.AddComponent<RectTransform>();

        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        if (canvas == null) canvas = GetComponentInParent<Canvas>(true);

        if (itemImage == null) itemImage = GetComponent<Image>();
        if (itemText == null) itemText = GetComponentInChildren<TextMeshProUGUI>(true);

        if (itemImage != null) itemImage.raycastTarget = true;
        if (canvasGroup != null) canvasGroup.blocksRaycasts = true;
    }

    public void Initialize(ItemData data, GridSlotUI slot)
    {
        EnsureInitialized();
        itemData = data;
        SetCurrentSlot(slot);
        UpdateVisuals();
    }

    public void SetCurrentSlot(GridSlotUI slot)
    {
        EnsureInitialized();
        currentSlot = slot;
        if (slot != null)
        {
            transform.SetParent(slot.transform, false);
            if (rectTransform != null)
            {
                rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                rectTransform.pivot = new Vector2(0.5f, 0.5f);
                rectTransform.sizeDelta = new Vector2(80f, 80f);
                rectTransform.anchoredPosition = Vector2.zero;
                rectTransform.localScale = Vector3.one;
            }
        }
    }

    public void UpdateVisuals()
    {
        EnsureInitialized();
        if (itemData == null) return;

        // Visual Icon Item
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
            itemText.raycastTarget = false;
        }
    }

    /// <summary>
    /// Event pointer down wajib dihandle agar sistem EventSystem Unity New Input System langsung mengenali inisiasi drag.
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        // Event receiver untuk EventSystem drag initiation
    }

    /// <summary>
    /// Mendeteksi klik 2x (double-click) pada item Consumable (Health Potion) di Inventory
    /// untuk memunculkan panel konfirmasi penggunaan & penjelasan fungsinya.
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (IsBeingDestroyed || eventData.dragging || itemData == null) return;
        if (eventData.button != PointerEventData.InputButton.Left) return;

        if (!itemData.IsConsumable) return;

        float now = Time.unscaledTime;
        bool isDoubleClick = eventData.clickCount >= 2 || (now - lastClickUnscaledTime <= DoubleClickThreshold);
        lastClickUnscaledTime = now;

        if (isDoubleClick)
        {
            lastClickUnscaledTime = -10f; // Reset agar klik ke-3 tidak memicu dua kali
            AudioManager.Instance?.PlayPanelOpenSFX(true);
            PotionUseConfirmUI.ShowConfirm(this);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (IsBeingDestroyed) return;
        EnsureInitialized();
        AudioManager.Instance?.PlayItemPickupSFX();
        if (canvas == null) canvas = GetComponentInParent<Canvas>(true);

        originalParent = transform.parent;
        if (rectTransform != null)
        {
            originalPosition = rectTransform.anchoredPosition;
            // Kunci ukuran 80x80 agar tidak membesar saat dipindah ke root Canvas
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.sizeDelta = new Vector2(80f, 80f);
        }

        // Nonaktifkan raycast blocks dan image raycast agar IDropHandler pada slot di bawahnya dapat mendeteksi drop secara presisi
        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.alpha = 0.8f;
        }
        if (itemImage != null)
        {
            itemImage.raycastTarget = false;
        }

        // Naikkan ke root canvas dan render di paling depan di atas seluruh window
        if (canvas != null)
        {
            transform.SetParent(canvas.transform, true);
            transform.SetAsLastSibling();
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (IsBeingDestroyed) return;
        if (canvas != null && rectTransform != null)
        {
            // Posisikan item tepat di bawah kursor mouse secara presisi
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvas.transform as RectTransform,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
            {
                rectTransform.localPosition = localPoint;
            }
            else
            {
                rectTransform.position = eventData.position;
            }
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (this == null || gameObject == null || IsBeingDestroyed) return;
        EnsureInitialized();

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
            canvasGroup.alpha = 1f;
        }
        if (itemImage != null)
        {
            itemImage.raycastTarget = true;
        }

        // Kembalikan ke slot saat ini
        if (currentSlot != null)
        {
            SetCurrentSlot(currentSlot);
        }
        else if (originalParent != null)
        {
            transform.SetParent(originalParent, false);
            if (rectTransform != null) rectTransform.anchoredPosition = originalPosition;
        }

        // Perbarui stats jika item dipindahkan
        if (InventoryGridManager.Instance != null)
        {
            InventoryGridManager.Instance.NotifyEquipmentChanged();
        }
    }

    /// <summary>
    /// Jika item di-drop langsung di atas item ini (misal di slot crafting untuk merge),
    /// teruskan event drop ke slot saat ini agar logika merge / swap langsung berjalan mulus.
    /// </summary>
    public void OnDrop(PointerEventData eventData)
    {
        if (currentSlot != null)
        {
            currentSlot.OnDrop(eventData);
        }
    }
}

