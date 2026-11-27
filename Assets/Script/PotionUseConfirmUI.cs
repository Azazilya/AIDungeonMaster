using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel konfirmasi Dark-Gothic saat pemain klik 2x (double-click) pada Health Potion di Inventory.
/// Menjelaskan fungsi potion, preview pemulihan HP Benteng, serta tombol Gunakan / Batal.
/// </summary>
public class PotionUseConfirmUI : MonoBehaviour
{
    public static PotionUseConfirmUI Instance { get; private set; }

    private GameObject panelRoot;
    private Image potionIconImage;
    private TextMeshProUGUI potionTitleText;
    private TextMeshProUGUI potionDescText;
    private TextMeshProUGUI hpPreviewText;
    private Button confirmButton;
    private TextMeshProUGUI confirmButtonLabel;
    private Button cancelButton;

    private DraggableItemUI pendingPotionUI;

    private static readonly Color ColBackdrop = new Color(0.02f, 0.015f, 0.03f, 0.78f);
    private static readonly Color ColFrameOuter = new Color(0.36f, 0.27f, 0.18f, 1f);
    private static readonly Color ColPanelBg = new Color(0.11f, 0.09f, 0.09f, 0.98f);
    private static readonly Color ColCardBg = new Color(0.16f, 0.13f, 0.12f, 0.96f);
    private static readonly Color ColRuby = new Color(0.95f, 0.30f, 0.34f, 1f);
    private static readonly Color ColGold = new Color(0.99f, 0.82f, 0.35f, 1f);
    private static readonly Color ColParchment = new Color(0.95f, 0.90f, 0.82f, 1f);
    private static readonly Color ColMuted = new Color(0.76f, 0.70f, 0.62f, 1f);
    private static readonly Color ColConfirmBtn = new Color(0.18f, 0.52f, 0.28f, 1f);
    private static readonly Color ColCancelBtn = new Color(0.36f, 0.16f, 0.16f, 1f);

    public static void ShowConfirm(DraggableItemUI potionUI)
    {
        if (potionUI == null || potionUI.CurrentItemData == null || !potionUI.CurrentItemData.IsConsumable)
        {
            return;
        }

        EnsureInstance();
        if (Instance != null)
        {
            Instance.OpenForPotion(potionUI);
        }
    }

    private static void EnsureInstance()
    {
        if (Instance != null) return;

        Instance = FindFirstObjectByType<PotionUseConfirmUI>(FindObjectsInactive.Include);
        if (Instance != null) return;

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject go = new GameObject("PotionConfirmPanel", typeof(RectTransform), typeof(Image), typeof(PotionUseConfirmUI));
        go.transform.SetParent(canvas.transform, false);
        Instance = go.GetComponent<PotionUseConfirmUI>();
        Instance.BuildUI();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (panelRoot == null)
        {
            BuildUI();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void BuildUI()
    {
        panelRoot = gameObject;
        RectTransform rootRt = GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        Image dimImg = GetComponent<Image>();
        dimImg.color = ColBackdrop;
        dimImg.raycastTarget = true;

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        // Outer border plate
        GameObject borderGo = new GameObject("DialogBorder", typeof(RectTransform), typeof(Image));
        borderGo.transform.SetParent(transform, false);
        RectTransform bRt = borderGo.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0.5f, 0.5f);
        bRt.anchorMax = new Vector2(0.5f, 0.5f);
        bRt.anchoredPosition = Vector2.zero;
        bRt.sizeDelta = new Vector2(640f, 410f);
        borderGo.GetComponent<Image>().color = ColFrameOuter;

        // Inner dark gothic dialog box
        GameObject boxGo = new GameObject("DialogBox", typeof(RectTransform), typeof(Image));
        boxGo.transform.SetParent(borderGo.transform, false);
        RectTransform boxRt = boxGo.GetComponent<RectTransform>();
        boxRt.anchorMin = Vector2.zero;
        boxRt.anchorMax = Vector2.one;
        boxRt.offsetMin = new Vector2(4f, 4f);
        boxRt.offsetMax = new Vector2(-4f, -4f);
        boxGo.GetComponent<Image>().color = ColPanelBg;

        // Header Ribbon
        GameObject hdrGo = new GameObject("Header", typeof(RectTransform), typeof(Image));
        hdrGo.transform.SetParent(boxGo.transform, false);
        RectTransform hdrRt = hdrGo.GetComponent<RectTransform>();
        hdrRt.anchorMin = new Vector2(0f, 1f);
        hdrRt.anchorMax = new Vector2(1f, 1f);
        hdrRt.pivot = new Vector2(0.5f, 1f);
        hdrRt.anchoredPosition = Vector2.zero;
        hdrRt.sizeDelta = new Vector2(0f, 56f);
        hdrGo.GetComponent<Image>().color = new Color(0.18f, 0.09f, 0.10f, 1f);

        TextMeshProUGUI hdrTxt = CreateTMP("HeaderText", hdrGo.transform, font, "KONFIRMASI PENGGUNAAN POTION", 22f, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
        Stretch(hdrTxt.rectTransform, 12f, 12f, 0f, 0f);

        // Info Card (Icon kiri + Nama & Fungsi kanan)
        GameObject cardGo = new GameObject("PotionCard", typeof(RectTransform), typeof(Image));
        cardGo.transform.SetParent(boxGo.transform, false);
        RectTransform cRt = cardGo.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);
        cRt.anchoredPosition = new Vector2(0f, -72f);
        cRt.sizeDelta = new Vector2(-40f, 148f);
        cardGo.GetComponent<Image>().color = ColCardBg;

        // Icon Frame
        GameObject iconFrameGo = new GameObject("IconFrame", typeof(RectTransform), typeof(Image));
        iconFrameGo.transform.SetParent(cardGo.transform, false);
        RectTransform ifRt = iconFrameGo.GetComponent<RectTransform>();
        ifRt.anchorMin = new Vector2(0f, 0.5f);
        ifRt.anchorMax = new Vector2(0f, 0.5f);
        ifRt.pivot = new Vector2(0f, 0.5f);
        ifRt.anchoredPosition = new Vector2(18f, 0f);
        ifRt.sizeDelta = new Vector2(114f, 114f);
        iconFrameGo.GetComponent<Image>().color = new Color(0.08f, 0.065f, 0.07f, 1f);

        GameObject iconGo = new GameObject("PotionIcon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(iconFrameGo.transform, false);
        potionIconImage = iconGo.GetComponent<Image>();
        potionIconImage.preserveAspect = true;
        potionIconImage.raycastTarget = false;
        Stretch(potionIconImage.rectTransform, 10f, 10f, 10f, 10f);

        potionTitleText = CreateTMP("PotionTitle", cardGo.transform, font, "Health Potion", 24f, FontStyles.Bold, ColRuby, TextAlignmentOptions.Left);
        RectTransform ptRt = potionTitleText.rectTransform;
        ptRt.anchorMin = new Vector2(0f, 1f);
        ptRt.anchorMax = new Vector2(1f, 1f);
        ptRt.pivot = new Vector2(0f, 1f);
        ptRt.anchoredPosition = new Vector2(148f, -16f);
        ptRt.sizeDelta = new Vector2(-164f, 34f);

        potionDescText = CreateTMP("PotionDesc", cardGo.transform, font, "", 16.5f, FontStyles.Normal, ColParchment, TextAlignmentOptions.TopLeft);
        potionDescText.textWrappingMode = TextWrappingModes.Normal;
        RectTransform pdRt = potionDescText.rectTransform;
        pdRt.anchorMin = new Vector2(0f, 0f);
        pdRt.anchorMax = new Vector2(1f, 1f);
        pdRt.offsetMin = new Vector2(148f, 12f);
        pdRt.offsetMax = new Vector2(-16f, -54f);

        // Preview HP Box
        GameObject hpBoxGo = new GameObject("HpPreviewBox", typeof(RectTransform), typeof(Image));
        hpBoxGo.transform.SetParent(boxGo.transform, false);
        RectTransform hpRt = hpBoxGo.GetComponent<RectTransform>();
        hpRt.anchorMin = new Vector2(0f, 1f);
        hpRt.anchorMax = new Vector2(1f, 1f);
        hpRt.pivot = new Vector2(0.5f, 1f);
        hpRt.anchoredPosition = new Vector2(0f, -234f);
        hpRt.sizeDelta = new Vector2(-40f, 64f);
        hpBoxGo.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.09f, 0.95f);

        hpPreviewText = CreateTMP("HpPreviewText", hpBoxGo.transform, font, "", 18f, FontStyles.Bold, ColParchment, TextAlignmentOptions.Center);
        hpPreviewText.textWrappingMode = TextWrappingModes.Normal;
        Stretch(hpPreviewText.rectTransform, 12f, 12f, 4f, 4f);

        // Action Buttons Row
        confirmButton = CreateButton("ConfirmButton", boxGo.transform, font, "GUNAKAN", new Vector2(-132f, 46f), new Vector2(236f, 52f), ColConfirmBtn, out confirmButtonLabel);
        confirmButton.onClick.AddListener(OnConfirmUse);

        cancelButton = CreateButton("CancelButton", boxGo.transform, font, "BATAL", new Vector2(132f, 46f), new Vector2(236f, 52f), ColCancelBtn, out _);
        cancelButton.onClick.AddListener(CloseDialog);

        panelRoot.SetActive(false);
    }

    private void OpenForPotion(DraggableItemUI potionUI)
    {
        pendingPotionUI = potionUI;
        ItemData data = potionUI.CurrentItemData;

        if (potionIconImage != null)
        {
            potionIconImage.sprite = data.Icon;
            potionIconImage.color = data.Icon != null ? Color.white : data.DummyColor;
        }

        potionTitleText.text = data.ItemName;

        string tierText = data.HealAmount >= 100f ? "Eliksir Langka (1% Drop)"
            : data.HealAmount >= 50f ? "Ramuan Menengah (5% Drop)"
            : "Ramuan Dasar (10% Drop)";

        potionDescText.text = $"<b>Fungsi:</b> Memulihkan <color=#7CFC00><b>+{Mathf.RoundToInt(data.HealAmount)} HP</b></color> Benteng secara instan.\n<color=#B8AC9B><i>{tierText} — Item akan habis setelah diminum.</i></color>";

        float curHp = CastleHealth.Instance != null ? CastleHealth.Instance.CurrentHealth : 100f;
        float maxHp = CastleHealth.Instance != null ? CastleHealth.Instance.MaxHealth : 100f;
        float afterHp = Mathf.Min(maxHp, curHp + data.HealAmount);
        float actualGain = Mathf.Max(0f, afterHp - curHp);

        if (actualGain <= 0.01f)
        {
            hpPreviewText.text = $"HP Benteng Saat Ini: <b>{Mathf.CeilToInt(curHp)} / {Mathf.CeilToInt(maxHp)}</b>\n<color=#FBBF24>HP sudah penuh! Kamu bisa menyimpan potion ini untuk nanti.</color>";
        }
        else
        {
            hpPreviewText.text = $"HP Benteng: <b>{Mathf.CeilToInt(curHp)}/{Mathf.CeilToInt(maxHp)}</b>  →  <color=#7CFC00><b>{Mathf.CeilToInt(afterHp)}/{Mathf.CeilToInt(maxHp)} (+{Mathf.RoundToInt(actualGain)} HP)</b></color>";
        }

        confirmButtonLabel.text = $"GUNAKAN (+{Mathf.RoundToInt(data.HealAmount)} HP)";

        panelRoot.SetActive(true);
        transform.SetAsLastSibling();
    }

    private void OnConfirmUse()
    {
        if (pendingPotionUI != null && !pendingPotionUI.IsBeingDestroyed && pendingPotionUI.CurrentItemData != null)
        {
            ItemData potion = pendingPotionUI.CurrentItemData;
            float healVal = potion.HealAmount;

            if (CastleHealth.Instance != null && healVal > 0f)
            {
                CastleHealth.Instance.Heal(healVal);
                AudioManager.Instance?.PlayPotionSFX();
            }

            // Hapus potion dari slot Inventory
            if (pendingPotionUI.CurrentSlot != null)
            {
                pendingPotionUI.CurrentSlot.ClearSlot();
            }

            pendingPotionUI.IsBeingDestroyed = true;
            Destroy(pendingPotionUI.gameObject);

            if (InventoryGridManager.Instance != null)
            {
                InventoryGridManager.Instance.NotifyEquipmentChanged();
            }

            TutorialManager.ShowToast($"♥ {potion.ItemName} digunakan! +{Mathf.RoundToInt(healVal)} HP Benteng dipulihkan!");
            Debug.Log($"[PotionUseConfirmUI] Menggunakan {potion.ItemName}, memulihkan +{healVal} HP.");
        }

        CloseDialog();
    }

    public void CloseDialog()
    {
        bool wasOpen = panelRoot != null && panelRoot.activeSelf;
        pendingPotionUI = null;
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
        if (wasOpen)
        {
            AudioManager.Instance?.PlayPanelOpenSFX(false);
        }
    }

    private static Button CreateButton(string name, Transform parent, TMP_FontAsset font, string label, Vector2 anchoredPos, Vector2 size, Color bgColor, out TextMeshProUGUI labelTmp)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        img.color = bgColor;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;

        labelTmp = CreateTMP("Label", go.transform, font, label, 18f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        Stretch(labelTmp.rectTransform, 6f, 6f, 0f, 0f);

        return btn;
    }

    private static TextMeshProUGUI CreateTMP(string name, Transform parent, TMP_FontAsset font, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void Stretch(RectTransform rt, float l, float r, float t, float b)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b);
        rt.offsetMax = new Vector2(-r, -t);
    }
}
