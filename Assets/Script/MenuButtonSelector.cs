using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Memberikan feedback visual hover/select pada tombol Main Menu (scale pop, highlight warna,
/// dan mengarahkan indikator panah arcane MainMenuController ke tombol yang aktif).
/// </summary>
public class MenuButtonSelector : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private float hoverScale = 1.07f;
    [SerializeField] private float scaleSpeed = 14f;
    [SerializeField] private Color normalTextColor = new Color(0.92f, 0.88f, 0.82f, 1f);
    [SerializeField] private Color highlightTextColor = new Color(1f, 0.85f, 0.35f, 1f);
    [SerializeField] private Color normalImageColor = new Color(0.88f, 0.86f, 0.90f, 1f);
    [SerializeField] private Color highlightImageColor = Color.white;

    private MainMenuController controller;
    private RectTransform rectTransform;
    private Image buttonImage;
    private TextMeshProUGUI labelText;
    private Vector3 baseScale = Vector3.one;
    private bool isHighlighted = false;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        buttonImage = GetComponent<Image>();
        labelText = GetComponentInChildren<TextMeshProUGUI>(true);
        baseScale = transform.localScale;
    }

    public void Initialize(MainMenuController menuController)
    {
        controller = menuController;
    }

    private void Update()
    {
        Vector3 targetScale = isHighlighted ? baseScale * hoverScale : baseScale;
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * scaleSpeed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        SetHighlight(true);
        AudioManager.Instance?.PlayButtonHoverSFX();
        if (controller != null && rectTransform != null)
        {
            controller.SetHighlightedButton(rectTransform);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHighlight(false);
    }

    public void OnSelect(BaseEventData eventData)
    {
        SetHighlight(true);
        AudioManager.Instance?.PlayButtonHoverSFX();
        if (controller != null && rectTransform != null)
        {
            controller.SetHighlightedButton(rectTransform);
        }
    }

    public void OnDeselect(BaseEventData eventData)
    {
        SetHighlight(false);
    }

    private void SetHighlight(bool active)
    {
        isHighlighted = active;
        if (buttonImage != null)
        {
            buttonImage.color = active ? highlightImageColor : normalImageColor;
        }
        if (labelText != null)
        {
            labelText.color = active ? highlightTextColor : normalTextColor;
        }
    }
}
