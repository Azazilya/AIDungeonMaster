using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Satu kotak item di dalam grid EnsiklopediaPanel.
/// Mendukung status TERKUNCI (siluet gelap + '?') dan TERBUKA (penuh warna),
/// serta Hover (IPointerEnter/Exit) dan Click (IPointerClick) untuk menampilkan detail & stats.
/// </summary>
public class EncyclopediaSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    private ItemData itemData;
    private bool isUnlocked;
    private Image frameImage;
    private Image highlightOutline;
    private Image iconImage;
    private TextMeshProUGUI lockOverlayText;
    private TextMeshProUGUI badgeText;
    private TextMeshProUGUI nameLabel;

    private Action<ItemData> onHoverEnter;
    private Action<ItemData> onHoverExit;
    private Action<ItemData> onClick;

    private Color normalFrameColor = new Color(0.86f, 0.82f, 0.78f, 1f);
    private Color lockedFrameColor = new Color(0.42f, 0.39f, 0.38f, 1f);
    private Color hoverFrameColor = new Color(1f, 0.92f, 0.65f, 1f);
    private Color selectedFrameColor = new Color(1f, 0.84f, 0.35f, 1f);

    private bool isSelected;
    private bool isHovered;

    public ItemData ItemData => itemData;
    public bool IsUnlocked => isUnlocked;

    public void Setup(
        ItemData data,
        bool unlocked,
        Image frame,
        Image highlight,
        Image icon,
        TextMeshProUGUI lockOverlay,
        TextMeshProUGUI badge,
        TextMeshProUGUI label,
        Action<ItemData> hoverEnterCallback,
        Action<ItemData> hoverExitCallback,
        Action<ItemData> clickCallback)
    {
        itemData = data;
        isUnlocked = unlocked;
        frameImage = frame;
        highlightOutline = highlight;
        iconImage = icon;
        lockOverlayText = lockOverlay;
        badgeText = badge;
        nameLabel = label;

        onHoverEnter = hoverEnterCallback;
        onHoverExit = hoverExitCallback;
        onClick = clickCallback;

        if (iconImage != null && data != null)
        {
            if (data.Icon != null)
            {
                iconImage.sprite = data.Icon;
                iconImage.color = isUnlocked ? Color.white : new Color(0.05f, 0.04f, 0.06f, 0.92f);
            }
            else
            {
                iconImage.sprite = null;
                iconImage.color = isUnlocked ? data.DummyColor : new Color(0.08f, 0.07f, 0.09f, 0.95f);
            }
            iconImage.preserveAspect = true;
        }

        if (lockOverlayText != null)
        {
            lockOverlayText.gameObject.SetActive(!isUnlocked);
        }

        if (badgeText != null && data != null)
        {
            badgeText.text = isUnlocked ? $"T{(int)data.Tier}" : "LCK";
            badgeText.color = isUnlocked ? GetTierAccentColor(data.Tier) : new Color(0.65f, 0.58f, 0.52f, 0.9f);
        }

        if (nameLabel != null && data != null)
        {
            nameLabel.text = isUnlocked ? data.ItemName : "???";
            nameLabel.color = isUnlocked ? new Color(0.96f, 0.92f, 0.84f, 1f) : new Color(0.62f, 0.57f, 0.52f, 1f);
        }

        isSelected = false;
        isHovered = false;
        UpdateVisualState();
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        UpdateVisualState();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        UpdateVisualState();
        if (itemData != null)
        {
            onHoverEnter?.Invoke(itemData);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        UpdateVisualState();
        if (itemData != null)
        {
            onHoverExit?.Invoke(itemData);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (itemData != null)
        {
            onClick?.Invoke(itemData);
        }
    }

    private void UpdateVisualState()
    {
        if (frameImage != null)
        {
            if (isSelected)
                frameImage.color = isUnlocked ? selectedFrameColor : new Color(0.75f, 0.65f, 0.50f, 1f);
            else if (isHovered)
                frameImage.color = isUnlocked ? hoverFrameColor : new Color(0.62f, 0.56f, 0.50f, 1f);
            else
                frameImage.color = isUnlocked ? normalFrameColor : lockedFrameColor;
        }

        if (highlightOutline != null)
        {
            if (isSelected)
            {
                highlightOutline.enabled = true;
                highlightOutline.color = isUnlocked
                    ? new Color(1f, 0.82f, 0.28f, 0.92f)
                    : new Color(0.75f, 0.64f, 0.52f, 0.78f);
            }
            else if (isHovered)
            {
                highlightOutline.enabled = true;
                highlightOutline.color = new Color(0.85f, 0.72f, 0.98f, 0.75f);
            }
            else
            {
                highlightOutline.enabled = false;
            }
        }

        transform.localScale = (isHovered || isSelected) ? Vector3.one * 1.05f : Vector3.one;
    }

    public static Color GetTierAccentColor(ItemTier tier)
    {
        switch (tier)
        {
            case ItemTier.Tier1: return new Color(0.92f, 0.87f, 0.76f, 1f);
            case ItemTier.Tier2: return new Color(0.49f, 0.83f, 0.99f, 1f);
            case ItemTier.Tier3: return new Color(0.99f, 0.76f, 0.25f, 1f);
            default: return Color.white;
        }
    }
}
