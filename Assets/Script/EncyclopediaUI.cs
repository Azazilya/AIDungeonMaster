using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pengontrol UI Ensiklopedia / Codex Item & Kombinasi Crafting (Tier 1, Tier 2, Tier 3).
/// Sistem Discovery Terkunci & Tersimpan Permanen:
/// - Semua item, stats, dan kombinasi awalnya TERKUNCI (siluet gelap & '???').
/// - Tier 1 terbuka saat pemain mengambil drop material dari arena.
/// - Tier 2 & Tier 3 terbuka saat pemain berhasil meracik sendiri resepnya di papan Crafting.
/// </summary>
public class EncyclopediaUI : MonoBehaviour
{
    public static EncyclopediaUI Instance { get; private set; }

    [Header("Database Item per Tier")]
    [SerializeField] private List<ItemData> tier1Items = new List<ItemData>();
    [SerializeField] private List<ItemData> tier2Items = new List<ItemData>();
    [SerializeField] private List<ItemData> tier3Items = new List<ItemData>();

    [Header("Database Resep Kombinasi")]
    [SerializeField] private List<MergeRecipe> allRecipes = new List<MergeRecipe>();

    [Header("Aset Visual Dark-Gothic")]
    [SerializeField] private Sprite bookFrameSprite;
    [SerializeField] private Sprite slotFrameSprite;
    [SerializeField] private Sprite closeButtonSprite;
    [SerializeField] private TMP_FontAsset uiFont;

    [Header("Referensi Tombol & Container")]
    [SerializeField] private Button openEncyclopediaButton;
    [SerializeField] private RectTransform bookContainer;
    [SerializeField] private Button closeButton;

    // Runtime state
    private int currentTierIndex = 0; // 0 = Tier 1, 1 = Tier 2, 2 = Tier 3
    private ItemData selectedItem;
    private ItemData hoveredItem;
    private bool isBuilt = false;

    // Right Page UI
    private TextMeshProUGUI rightTitleText;
    private TextMeshProUGUI rightSubtitleText;
    private Button[] tabButtons = new Button[3];
    private Image[] tabBgImages = new Image[3];
    private TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[3];
    private RectTransform gridRoot;
    private GridLayoutGroup gridLayout;
    private Button prevPageButton;
    private Button nextPageButton;
    private TextMeshProUGUI pageIndicatorText;
    private readonly List<EncyclopediaSlotUI> spawnedSlots = new List<EncyclopediaSlotUI>();

    // Left Page UI (Detail + Stats + Kombinasi)
    private TextMeshProUGUI detailTierBadge;
    private TextMeshProUGUI detailModeBadge;
    private Image detailIconImage;
    private TextMeshProUGUI detailIconLockMark;
    private Image detailIconBorder;
    private TextMeshProUGUI detailNameText;
    private TextMeshProUGUI detailCategoryText;
    private TextMeshProUGUI detailDescText;

    private TextMeshProUGUI statDamageValue;
    private TextMeshProUGUI statAtkSpeedValue;
    private TextMeshProUGUI statDefenseValue;
    private TextMeshProUGUI statHealthValue;

    private TextMeshProUGUI recipeSectionHeader;
    private GameObject recipeFormulaRow;
    private Image matAIcon;
    private TextMeshProUGUI matAName;
    private Button matAButton;
    private Image matBIcon;
    private TextMeshProUGUI matBName;
    private Button matBButton;
    private Image resultIcon;
    private TextMeshProUGUI resultName;

    private TextMeshProUGUI extraCombosHeader;
    private TextMeshProUGUI extraCombosBody;

    private ItemData currentMatA;
    private ItemData currentMatB;

    // Palet Dark-Gothic (Kontras tinggi di atas perkamen sepia-taupe buku gothic)
    private static readonly Color ColParchmentLight = new Color(0.96f, 0.92f, 0.84f, 1f);
    private static readonly Color ColParchmentMuted = new Color(0.82f, 0.76f, 0.67f, 1f);
    private static readonly Color ColBannerSurface = new Color(0.10f, 0.085f, 0.08f, 0.90f);
    private static readonly Color ColCardSurface = new Color(0.11f, 0.095f, 0.09f, 0.88f);
    private static readonly Color ColCardBorder = new Color(0.32f, 0.25f, 0.18f, 0.90f);
    private static readonly Color ColTabActive = new Color(0.68f, 0.47f, 0.16f, 1f);
    private static readonly Color ColTabInactive = new Color(0.15f, 0.125f, 0.12f, 0.96f);
    private static readonly Color ColGold = new Color(0.99f, 0.82f, 0.34f, 1f);
    private static readonly Color ColCyan = new Color(0.46f, 0.86f, 0.99f, 1f);
    private static readonly Color ColGreen = new Color(0.55f, 0.94f, 0.60f, 1f);
    private static readonly Color ColCoral = new Color(0.99f, 0.52f, 0.48f, 1f);
    private static readonly Color ColLocked = new Color(0.58f, 0.53f, 0.49f, 1f);
    private static readonly Color ColNavNormal = new Color(0.16f, 0.13f, 0.12f, 0.96f);
    private static readonly Color ColNavDisabled = new Color(0.14f, 0.12f, 0.11f, 0.42f);

    public bool IsOpen => gameObject.activeInHierarchy;

    private void Awake()
    {
        Instance = this;
        SyncRecipesFromInventoryManager();
        WireOpenButton();
        EnsureBuilt();
    }

    private void Start()
    {
        SyncRecipesFromInventoryManager();
        WireOpenButton();
    }

    private void OnEnable()
    {
        Instance = this;
        transform.SetAsLastSibling();
        SyncRecipesFromInventoryManager();
        WireOpenButton();
        EnsureBuilt();

        CodexProgressManager.OnProgressChanged -= HandleCodexProgressChanged;
        CodexProgressManager.OnProgressChanged += HandleCodexProgressChanged;

        ShowTierPage(currentTierIndex);
    }

    private void OnDisable()
    {
        CodexProgressManager.OnProgressChanged -= HandleCodexProgressChanged;
    }

    private void OnDestroy()
    {
        CodexProgressManager.OnProgressChanged -= HandleCodexProgressChanged;
        if (Instance == this) Instance = null;
    }

    private void HandleCodexProgressChanged()
    {
        if (gameObject.activeInHierarchy && isBuilt)
        {
            ShowTierPage(currentTierIndex);
        }
    }

    public void OpenEncyclopedia()
    {
        if (InventoryGridManager.Instance != null && InventoryGridManager.Instance.IsInventoryOpen)
        {
            var invObj = GameObject.Find("PanelInventory");
            if (invObj != null) invObj.SetActive(false);
        }
        if (PlayerStatsUI.Instance != null && PlayerStatsUI.Instance.gameObject.activeSelf)
        {
            PlayerStatsUI.Instance.CloseStats();
        }

        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        AudioManager.Instance?.PlayPanelOpenSFX(true);
    }

    public void CloseEncyclopedia()
    {
        if (gameObject.activeSelf)
        {
            AudioManager.Instance?.PlayPanelOpenSFX(false);
        }
        gameObject.SetActive(false);
    }

    public void ToggleEncyclopedia()
    {
        if (gameObject.activeSelf) CloseEncyclopedia();
        else OpenEncyclopedia();
    }

    public void NextTierPage()
    {
        if (currentTierIndex < 2)
        {
            AudioManager.Instance?.PlayPageTurnSFX();
            ShowTierPage(currentTierIndex + 1);
        }
    }

    public void PrevTierPage()
    {
        if (currentTierIndex > 0)
        {
            AudioManager.Instance?.PlayPageTurnSFX();
            ShowTierPage(currentTierIndex - 1);
        }
    }

    public void ShowTierPage(int tierIndex)
    {
        EnsureBuilt();

        currentTierIndex = Mathf.Clamp(tierIndex, 0, 2);
        hoveredItem = null;

        List<ItemData> items = GetItemsForTier(currentTierIndex);
        int unlockedInTier = CodexProgressManager.CountUnlockedInList(items);

        // Update judul & progres halaman kanan per Grade
        switch (currentTierIndex)
        {
            case 0:
                rightTitleText.text = "TIER 1 — BAHAN DASAR";
                rightTitleText.color = EncyclopediaSlotUI.GetTierAccentColor(ItemTier.Tier1);
                rightSubtitleText.text = $"Terbuka: {unlockedInTier} / {items.Count}  •  Ambil drop musuh untuk membuka";
                break;
            case 1:
                rightTitleText.text = unlockedInTier > 0 ? "TIER 2 — KOMBINASI" : "TIER 2 — TERKUNCI";
                rightTitleText.color = unlockedInTier > 0 ? EncyclopediaSlotUI.GetTierAccentColor(ItemTier.Tier2) : ColLocked;
                rightSubtitleText.text = $"Terbuka: {unlockedInTier} / {items.Count}  •  Racik 2 item Tier 1 di Crafting";
                break;
            case 2:
                rightTitleText.text = unlockedInTier > 0 ? "TIER 3 — MASTERWORK" : "TIER 3 — TERKUNCI";
                rightTitleText.color = unlockedInTier > 0 ? EncyclopediaSlotUI.GetTierAccentColor(ItemTier.Tier3) : ColLocked;
                rightSubtitleText.text = $"Terbuka: {unlockedInTier} / {items.Count}  •  Racik 2 item Tier 2 di Crafting";
                break;
        }

        // Update tab T1 / T2 / T3 dengan counter progres penemuan masing-masing grade
        for (int i = 0; i < 3; i++)
        {
            var listI = GetItemsForTier(i);
            int uCount = CodexProgressManager.CountUnlockedInList(listI);
            bool active = (i == currentTierIndex);
            bool gradeHasDiscovery = (uCount > 0);

            if (tabBgImages[i] != null)
            {
                tabBgImages[i].color = active ? ColTabActive : ColTabInactive;
            }
            if (tabLabels[i] != null)
            {
                string prefix = gradeHasDiscovery ? $"T{i + 1}" : $"[T{i + 1}]";
                tabLabels[i].text = $"{prefix} ({uCount}/{listI.Count})";
                tabLabels[i].color = active ? Color.white : (gradeHasDiscovery ? ColParchmentLight : ColLocked);
                tabLabels[i].fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        // Update tombol Prev / Next
        if (prevPageButton != null)
        {
            prevPageButton.interactable = currentTierIndex > 0;
            var img = prevPageButton.GetComponent<Image>();
            if (img != null) img.color = currentTierIndex > 0 ? ColNavNormal : ColNavDisabled;
        }
        if (nextPageButton != null)
        {
            nextPageButton.interactable = currentTierIndex < 2;
            var img = nextPageButton.GetComponent<Image>();
            if (img != null) img.color = currentTierIndex < 2 ? ColNavNormal : ColNavDisabled;
        }
        if (pageIndicatorText != null)
        {
            pageIndicatorText.text = $"Halaman {currentTierIndex + 1} / 3";
        }

        // Bangun grid item (slot terkunci tampil siluet + '?')
        RebuildGridForItems(items);

        // Prioritaskan memilih item pertama yang sudah terbuka, atau slot pertama jika semua terkunci
        selectedItem = null;
        foreach (var it in items)
        {
            if (it != null && CodexProgressManager.IsItemUnlocked(it))
            {
                selectedItem = it;
                break;
            }
        }
        if (selectedItem == null && items.Count > 0)
        {
            selectedItem = items[0];
        }

        UpdateSlotSelectionHighlights();
        DisplayItemDetail(selectedItem, isHoverPreview: false);
    }

    private void SyncRecipesFromInventoryManager()
    {
        if (allRecipes == null) allRecipes = new List<MergeRecipe>();
        if (InventoryGridManager.Instance != null && InventoryGridManager.Instance.ComboRecipes != null)
        {
            foreach (var r in InventoryGridManager.Instance.ComboRecipes)
            {
                if (r != null && !allRecipes.Contains(r))
                {
                    allRecipes.Add(r);
                }
            }
        }
    }

    private void WireOpenButton()
    {
        if (openEncyclopediaButton == null)
        {
            var allObjs = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var go in allObjs)
            {
                if (go != null && go.name == "Ensiklopedia" && go.hideFlags == HideFlags.None)
                {
                    openEncyclopediaButton = go.GetComponent<Button>();
                    break;
                }
            }
        }

        if (openEncyclopediaButton != null && openEncyclopediaButton.onClick.GetPersistentEventCount() == 0)
        {
            openEncyclopediaButton.onClick.RemoveListener(OpenEncyclopedia);
            openEncyclopediaButton.onClick.AddListener(OpenEncyclopedia);
        }
    }

    private List<ItemData> GetItemsForTier(int tierIndex)
    {
        switch (tierIndex)
        {
            case 0: return tier1Items ?? new List<ItemData>();
            case 1: return tier2Items ?? new List<ItemData>();
            case 2: return tier3Items ?? new List<ItemData>();
            default: return new List<ItemData>();
        }
    }

    private void HandleSlotHoverEnter(ItemData item)
    {
        hoveredItem = item;
        AudioManager.Instance?.PlayButtonHoverSFX();
        DisplayItemDetail(item, isHoverPreview: true);
    }

    private void HandleSlotHoverExit(ItemData item)
    {
        if (hoveredItem == item)
        {
            hoveredItem = null;
            DisplayItemDetail(selectedItem, isHoverPreview: false);
        }
    }

    private void HandleSlotClick(ItemData item)
    {
        selectedItem = item;
        hoveredItem = null;
        AudioManager.Instance?.PlayButtonClickSFX();
        UpdateSlotSelectionHighlights();
        DisplayItemDetail(selectedItem, isHoverPreview: false);
    }

    private void JumpToItem(ItemData item)
    {
        if (item == null) return;
        int targetTierIdx = Mathf.Clamp((int)item.Tier - 1, 0, 2);
        if (targetTierIdx != currentTierIndex)
        {
            AudioManager.Instance?.PlayPageTurnSFX();
            ShowTierPage(targetTierIdx);
        }
        else
        {
            AudioManager.Instance?.PlayButtonClickSFX();
        }
        selectedItem = item;
        hoveredItem = null;
        UpdateSlotSelectionHighlights();
        DisplayItemDetail(item, isHoverPreview: false);
    }

    private void UpdateSlotSelectionHighlights()
    {
        foreach (var slot in spawnedSlots)
        {
            if (slot != null)
            {
                slot.SetSelected(slot.ItemData == selectedItem);
            }
        }
    }

    private void DisplayItemDetail(ItemData item, bool isHoverPreview)
    {
        if (item == null)
        {
            detailNameText.text = "Pilih Item";
            detailTierBadge.text = "";
            detailModeBadge.text = "";
            detailCategoryText.text = "";
            detailDescText.text = "Arahkan kursor atau klik salah satu item di halaman kanan.";
            statDamageValue.text = "-";
            statAtkSpeedValue.text = "-";
            statDefenseValue.text = "-";
            statHealthValue.text = "-";
            recipeFormulaRow.SetActive(false);
            extraCombosHeader.text = "";
            extraCombosBody.text = "";
            return;
        }

        bool isUnlocked = CodexProgressManager.IsItemUnlocked(item);
        Color tierCol = EncyclopediaSlotUI.GetTierAccentColor(item.Tier);
        string tierTitle = item.Tier == ItemTier.Tier1 ? "TIER 1 • BAHAN DASAR"
            : item.Tier == ItemTier.Tier2 ? "TIER 2 • KOMBINASI"
            : "TIER 3 • MASTERWORK";

        detailTierBadge.text = isUnlocked ? tierTitle : $"{tierTitle} [TERKUNCI]";
        detailTierBadge.color = isUnlocked ? tierCol : ColLocked;

        detailModeBadge.text = isHoverPreview ? "[PREVIEW KURSOR]" : "[TERPILIH]";
        detailModeBadge.color = isHoverPreview ? ColCyan : ColGold;

        // === MODE TERKUNCI: SEMBUNYIKAN NAMA, STATS, & RESEP ===
        if (!isUnlocked)
        {
            if (item.Icon != null)
            {
                detailIconImage.sprite = item.Icon;
                detailIconImage.color = new Color(0.05f, 0.04f, 0.06f, 0.94f);
            }
            else
            {
                detailIconImage.sprite = null;
                detailIconImage.color = new Color(0.08f, 0.07f, 0.09f, 0.95f);
            }
            if (detailIconLockMark != null) detailIconLockMark.gameObject.SetActive(true);
            if (detailIconBorder != null) detailIconBorder.color = ColLocked;

            detailNameText.text = "??? (TERKUNCI)";
            detailNameText.color = ColLocked;

            detailCategoryText.text = $"Grade Tier {(int)item.Tier}  •  Belum Ditemukan";
            detailDescText.text = item.Tier == ItemTier.Tier1
                ? "Bahan dasar ini belum pernah diambil. Kalahkan musuh lalu klik loot yang jatuh di arena untuk membuka data & stats-nya!"
                : item.Tier == ItemTier.Tier2
                    ? "Kombinasi Tier 2 belum ditemukan. Bereksperimenlah menggabungkan 2 bahan Tier 1 di Grid Crafting untuk membuka resep & stats-nya!"
                    : "Masterwork Tier 3 masih tersegel. Gabungkan 2 senjata Tier 2 di Grid Crafting untuk menemukan resep rahasia & stats-nya!";

            // Semua statistik disembunyikan sampai item ditemukan sendiri
            statDamageValue.text = "???";
            statDamageValue.color = ColLocked;
            statAtkSpeedValue.text = "???";
            statAtkSpeedValue.color = ColLocked;
            statDefenseValue.text = "???";
            statDefenseValue.color = ColLocked;
            statHealthValue.text = "???";
            statHealthValue.color = ColLocked;

            recipeSectionHeader.text = "CARA MEMBUKA ENTRI INI";
            recipeFormulaRow.SetActive(false);
            currentMatA = null;
            currentMatB = null;

            extraCombosHeader.rectTransform.offsetMax = new Vector2(-16f, -18f);
            extraCombosHeader.rectTransform.offsetMin = new Vector2(16f, 200f);
            extraCombosBody.rectTransform.offsetMax = new Vector2(-16f, -48f);
            extraCombosBody.rectTransform.offsetMin = new Vector2(16f, 14f);

            extraCombosHeader.text = "STATUS PENEMUAN: TERSEGEL";
            extraCombosBody.text = item.Tier == ItemTier.Tier1
                ? "• Sumber: <b>Drop Common dari Musuh</b> di Arena.\n• Ambil item ini ke Inventory untuk langsung menyimpan entri & stats-nya di Ensiklopedia."
                : item.Tier == ItemTier.Tier2
                    ? "• Sumber: <b>Resep Kombinasi Tier 1 + Tier 1</b>.\n• Seret 2 bahan Tier 1 saling menumpuk di Grid Crafting (kanan) untuk menemukan kombinasi ini.\n• Setelah berhasil diracik sekali, resep & stats akan tersimpan permanen!"
                    : "• Sumber: <b>Resep Masterwork Tier 2 + Tier 2</b>.\n• Gabungkan 2 senjata Tier 2 di Grid Crafting (kanan) untuk membuka Masterwork ini secara permanen!";
            return;
        }

        // === MODE TERBUKA (UNLOCKED): TAMPILKAN LENGKAP STATS & RESEP ===
        if (item.Icon != null)
        {
            detailIconImage.sprite = item.Icon;
            detailIconImage.color = Color.white;
        }
        else
        {
            detailIconImage.sprite = null;
            detailIconImage.color = item.DummyColor;
        }
        if (detailIconLockMark != null) detailIconLockMark.gameObject.SetActive(false);
        if (detailIconBorder != null) detailIconBorder.color = new Color(tierCol.r, tierCol.g, tierCol.b, 0.85f);

        detailNameText.text = item.ItemName;
        detailNameText.color = tierCol;

        string catLabel = item.Category == ItemCategory.Material ? "Material Dasar"
            : item.Category == ItemCategory.Weapon ? "Senjata Aktif"
            : "Relik Khusus";
        detailCategoryText.text = $"{catLabel}  •  Grid {item.GridSize.x}x{item.GridSize.y}";

        detailDescText.text = string.IsNullOrWhiteSpace(item.Description)
            ? "Pasang di Grid Crafting (kanan) untuk mengaktifkan efek statistiknya pada karakter."
            : item.Description;

        float atkPerSec = item.AttackInterval > 0f ? (1f / item.AttackInterval) : 0f;
        statDamageValue.text = item.BaseDamage > 0f ? $"+{item.BaseDamage:0.#}" : "0";
        statDamageValue.color = item.BaseDamage > 0f ? ColGold : ColParchmentMuted;

        statAtkSpeedValue.text = atkPerSec > 0f ? $"{atkPerSec:F2}/s  <size=14><color=#B5A898>({item.AttackInterval:0.##}s)</color></size>" : "-";
        statAtkSpeedValue.color = atkPerSec > 0f ? ColCyan : ColParchmentMuted;

        statDefenseValue.text = item.BonusDefense > 0f ? $"+{item.BonusDefense:0.#}" : "0";
        statDefenseValue.color = item.BonusDefense > 0f ? ColGreen : ColParchmentMuted;

        statHealthValue.text = item.BonusHealth > 0f ? $"+{item.BonusHealth:0.#} HP" : "0";
        statHealthValue.color = item.BonusHealth > 0f ? ColCoral : ColParchmentMuted;

        MergeRecipe craftingRecipe = FindRecipeProducing(item);
        List<MergeRecipe> usedInRecipes = FindRecipesUsing(item);

        bool hasFormula = craftingRecipe != null && craftingRecipe.MaterialA != null && craftingRecipe.MaterialB != null;
        if (hasFormula)
        {
            recipeSectionHeader.text = "RESEP KOMBINASI (TERSIMPAN)";
            recipeFormulaRow.SetActive(true);

            currentMatA = craftingRecipe.MaterialA;
            currentMatB = craftingRecipe.MaterialB;

            SetMiniSlot(matAIcon, matAName, currentMatA);
            SetMiniSlot(matBIcon, matBName, currentMatB);
            SetMiniSlot(resultIcon, resultName, item);

            extraCombosHeader.rectTransform.offsetMax = new Vector2(-16f, -140f);
            extraCombosHeader.rectTransform.offsetMin = new Vector2(16f, 94f);
            extraCombosBody.rectTransform.offsetMax = new Vector2(-16f, -166f);
            extraCombosBody.rectTransform.offsetMin = new Vector2(16f, 10f);
        }
        else
        {
            recipeSectionHeader.text = "SUMBER & KOMBINASI TURUNAN";
            recipeFormulaRow.SetActive(false);
            currentMatA = null;
            currentMatB = null;

            extraCombosHeader.rectTransform.offsetMax = new Vector2(-16f, -14f);
            extraCombosHeader.rectTransform.offsetMin = new Vector2(16f, 210f);
            extraCombosBody.rectTransform.offsetMax = new Vector2(-16f, -44f);
            extraCombosBody.rectTransform.offsetMin = new Vector2(16f, 12f);
        }

        // Daftar turunan: HANYA tampilkan resep yang hasilnya sudah dibuka pemain, selebihnya sensor '???' agar tidak spoiler!
        if (usedInRecipes.Count > 0)
        {
            string targetTierLabel = item.Tier == ItemTier.Tier1 ? "TIER 2" : "TIER 3";
            int discoveredDerived = 0;
            foreach (var r in usedInRecipes)
            {
                if (r != null && r.ResultItem != null && CodexProgressManager.IsItemUnlocked(r.ResultItem))
                {
                    discoveredDerived++;
                }
            }

            extraCombosHeader.text = item.Tier == ItemTier.Tier1
                ? $"DROP MUSUH  •  RESEP {targetTierLabel} DITEMUKAN ({discoveredDerived}/{usedInRecipes.Count}):"
                : $"UPGRADE KE {targetTierLabel} DITEMUKAN ({discoveredDerived}/{usedInRecipes.Count}):";

            var lines = new System.Text.StringBuilder();
            for (int i = 0; i < usedInRecipes.Count; i++)
            {
                MergeRecipe r = usedInRecipes[i];
                ItemData partner = (r.MaterialA == item) ? r.MaterialB : r.MaterialA;
                if (partner == null || r.ResultItem == null) continue;

                if (CodexProgressManager.IsItemUnlocked(r.ResultItem))
                {
                    string resHex = ColorUtility.ToHtmlStringRGB(EncyclopediaSlotUI.GetTierAccentColor(r.ResultItem.Tier));
                    lines.Append($"• + <color=#EFE5D2><b>{partner.ItemName}</b></color>  →  <color=#{resHex}><b>{r.ResultItem.ItemName}</b></color>");
                }
                else
                {
                    lines.Append("• + <color=#8F857A>???</color>  →  <color=#8F857A><i>??? (Racik di Crafting untuk membuka)</i></color>");
                }

                if (i < usedInRecipes.Count - 1) lines.Append("\n");
            }
            extraCombosBody.text = lines.ToString();
        }
        else if (item.Tier == ItemTier.Tier3)
        {
            extraCombosHeader.text = "STATUS TIER TERTINGGI";
            extraCombosBody.text = "<color=#FBBF24>★ Masterwork Final</color> — Kekuatan puncak di papan Crafting.";
        }
        else
        {
            extraCombosHeader.text = "";
            extraCombosBody.text = "";
        }
    }

    private void SetMiniSlot(Image icon, TextMeshProUGUI label, ItemData data)
    {
        if (data == null) return;
        if (icon != null)
        {
            icon.sprite = data.Icon;
            icon.color = data.Icon != null ? Color.white : data.DummyColor;
            icon.preserveAspect = true;
        }
        if (label != null)
        {
            label.text = data.ItemName;
            label.color = EncyclopediaSlotUI.GetTierAccentColor(data.Tier);
        }
    }

    private MergeRecipe FindRecipeProducing(ItemData result)
    {
        if (allRecipes == null || result == null) return null;
        foreach (var r in allRecipes)
        {
            if (r != null && r.ResultItem == result) return r;
        }
        return null;
    }

    private List<MergeRecipe> FindRecipesUsing(ItemData ingredient)
    {
        var list = new List<MergeRecipe>();
        if (allRecipes == null || ingredient == null) return list;
        foreach (var r in allRecipes)
        {
            if (r != null && (r.MaterialA == ingredient || r.MaterialB == ingredient))
            {
                list.Add(r);
            }
        }
        return list;
    }

    private void RebuildGridForItems(List<ItemData> items)
    {
        for (int i = gridRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(gridRoot.GetChild(i).gameObject);
        }
        spawnedSlots.Clear();

        int count = items.Count;
        if (count <= 6)
        {
            gridLayout.constraintCount = 3;
            gridLayout.cellSize = new Vector2(158f, 178f);
            gridLayout.spacing = new Vector2(22f, 24f);
        }
        else if (count <= 9)
        {
            gridLayout.constraintCount = 3;
            gridLayout.cellSize = new Vector2(142f, 146f);
            gridLayout.spacing = new Vector2(20f, 16f);
        }
        else if (count <= 15)
        {
            gridLayout.constraintCount = 5;
            gridLayout.cellSize = new Vector2(100f, 118f);
            gridLayout.spacing = new Vector2(12f, 16f);
        }
        else
        {
            gridLayout.constraintCount = 5;
            gridLayout.cellSize = new Vector2(96f, 108f);
            gridLayout.spacing = new Vector2(10f, 10f);
        }

        float iconPad = count <= 6 ? 24f : (count <= 9 ? 20f : 14f);
        float labelFontSize = count <= 6 ? 16f : (count <= 9 ? 14f : 12.5f);
        float lockFontSize = count <= 6 ? 48f : (count <= 9 ? 38f : 30f);

        foreach (ItemData item in items)
        {
            if (item == null) continue;
            bool unlocked = CodexProgressManager.IsItemUnlocked(item);

            GameObject slotGo = new GameObject($"Slot_{item.ItemName}", typeof(RectTransform));
            slotGo.transform.SetParent(gridRoot, false);

            Image highlightImg = CreateUIImage("Highlight", slotGo.transform, null, new Color(1f, 0.82f, 0.28f, 0.9f), false);
            Stretch(highlightImg.rectTransform, -4f, -4f, -4f, -4f);
            highlightImg.enabled = false;

            Image frameImg = CreateUIImage("Frame", slotGo.transform, slotFrameSprite, new Color(0.86f, 0.82f, 0.78f, 1f), true);
            frameImg.type = Image.Type.Simple;
            frameImg.preserveAspect = false;
            RectTransform frameRt = frameImg.rectTransform;
            frameRt.anchorMin = new Vector2(0f, 0.16f);
            frameRt.anchorMax = new Vector2(1f, 1f);
            frameRt.offsetMin = Vector2.zero;
            frameRt.offsetMax = Vector2.zero;

            Image iconImg = CreateUIImage("Icon", frameImg.transform, item.Icon, Color.white, false);
            iconImg.preserveAspect = true;
            Stretch(iconImg.rectTransform, iconPad, iconPad, iconPad, iconPad);

            // Overlay tanda '?' untuk item yang masih terkunci
            TextMeshProUGUI lockMark = CreateTMP("LockMark", frameImg.transform, "?", lockFontSize, FontStyles.Bold, new Color(0.90f, 0.78f, 0.50f, 0.90f), TextAlignmentOptions.Center);
            Stretch(lockMark.rectTransform, 0f, 0f, 0f, 0f);

            GameObject badgeBgObj = new GameObject("TierBadgeBg", typeof(RectTransform), typeof(Image));
            badgeBgObj.transform.SetParent(frameImg.transform, false);
            Image badgeBg = badgeBgObj.GetComponent<Image>();
            badgeBg.color = new Color(0.08f, 0.06f, 0.07f, 0.88f);
            badgeBg.raycastTarget = false;
            RectTransform bRt = badgeBg.rectTransform;
            bRt.anchorMin = new Vector2(0f, 1f);
            bRt.anchorMax = new Vector2(0f, 1f);
            bRt.pivot = new Vector2(0f, 1f);
            bRt.anchoredPosition = new Vector2(7f, -7f);
            bRt.sizeDelta = new Vector2(36f, 20f);

            TextMeshProUGUI badgeTmp = CreateTMP("BadgeText", badgeBgObj.transform, $"T{(int)item.Tier}", 11.5f, FontStyles.Bold, ColParchmentLight, TextAlignmentOptions.Center);
            Stretch(badgeTmp.rectTransform, 0f, 0f, 0f, 0f);

            Image labelBg = CreateUIImage("LabelBg", slotGo.transform, null, new Color(0.09f, 0.075f, 0.07f, 0.82f), false);
            RectTransform lbRt = labelBg.rectTransform;
            lbRt.anchorMin = new Vector2(0f, 0f);
            lbRt.anchorMax = new Vector2(1f, 0.17f);
            lbRt.offsetMin = Vector2.zero;
            lbRt.offsetMax = new Vector2(0f, 1f);

            TextMeshProUGUI labelTmp = CreateTMP("Label", labelBg.transform, unlocked ? item.ItemName : "???", labelFontSize, FontStyles.Bold, ColParchmentLight, TextAlignmentOptions.Center);
            labelTmp.textWrappingMode = TextWrappingModes.Normal;
            labelTmp.overflowMode = TextOverflowModes.Ellipsis;
            Stretch(labelTmp.rectTransform, 3f, 3f, 0f, 0f);

            EncyclopediaSlotUI slotComp = slotGo.AddComponent<EncyclopediaSlotUI>();
            slotComp.Setup(
                item,
                unlocked,
                frameImg,
                highlightImg,
                iconImg,
                lockMark,
                badgeTmp,
                labelTmp,
                HandleSlotHoverEnter,
                HandleSlotHoverExit,
                HandleSlotClick);

            spawnedSlots.Add(slotComp);
        }
    }

    private void EnsureBuilt()
    {
        if (isBuilt) return;

        RectTransform rootRt = GetComponent<RectTransform>();
        if (rootRt != null)
        {
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
        }

        Image backdropImg = GetComponent<Image>();
        if (backdropImg != null)
        {
            backdropImg.color = new Color(0.03f, 0.025f, 0.04f, 0.80f);
            backdropImg.raycastTarget = true;
        }

        if (uiFont == null) uiFont = TMP_Settings.defaultFontAsset;

        if (bookContainer == null)
        {
            Transform existingBook = transform.Find("BookContainer");
            if (existingBook != null)
            {
                bookContainer = existingBook.GetComponent<RectTransform>();
            }
            else
            {
                GameObject bookGo = new GameObject("BookContainer", typeof(RectTransform), typeof(Image));
                bookGo.transform.SetParent(transform, false);
                bookContainer = bookGo.GetComponent<RectTransform>();
                bookContainer.anchorMin = new Vector2(0.5f, 0.5f);
                bookContainer.anchorMax = new Vector2(0.5f, 0.5f);
                bookContainer.anchoredPosition = Vector2.zero;
                bookContainer.sizeDelta = new Vector2(1540f, 890f);
            }
        }

        Image bookImg = bookContainer.GetComponent<Image>();
        if (bookImg != null)
        {
            if (bookFrameSprite != null)
            {
                bookImg.sprite = bookFrameSprite;
                bookImg.color = Color.white;
                bookImg.type = Image.Type.Simple;
                bookImg.preserveAspect = true;
            }
            else
            {
                bookImg.color = new Color(0.18f, 0.14f, 0.12f, 0.98f);
            }
            bookImg.raycastTarget = true;
        }

        Transform oldPages = bookContainer.Find("CodexContent");
        if (oldPages != null) Destroy(oldPages.gameObject);

        GameObject contentRoot = new GameObject("CodexContent", typeof(RectTransform));
        contentRoot.transform.SetParent(bookContainer, false);
        Stretch(contentRoot.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);

        BuildLeftPage(contentRoot.transform);
        BuildRightPage(contentRoot.transform);
        EnsureCloseButton();

        isBuilt = true;
    }

    private void BuildLeftPage(Transform parent)
    {
        GameObject leftPage = new GameObject("LeftPage", typeof(RectTransform));
        leftPage.transform.SetParent(parent, false);
        RectTransform lpRt = leftPage.GetComponent<RectTransform>();
        lpRt.anchorMin = new Vector2(0.5f, 0.5f);
        lpRt.anchorMax = new Vector2(0.5f, 0.5f);
        lpRt.anchoredPosition = new Vector2(-345f, 0f);
        lpRt.sizeDelta = new Vector2(580f, 690f);

        Image topRibbon = CreateUIImage("TopRibbon", leftPage.transform, null, ColBannerSurface, false);
        PlaceTopFull(topRibbon.rectTransform, 0f, 34f);

        detailTierBadge = CreateTMP("TierBadge", topRibbon.transform, "TIER 1 • BAHAN DASAR", 15.5f, FontStyles.Bold, ColGold, TextAlignmentOptions.Left);
        RectTransform dtbRt = detailTierBadge.rectTransform;
        dtbRt.anchorMin = new Vector2(0f, 0f);
        dtbRt.anchorMax = new Vector2(0.70f, 1f);
        dtbRt.offsetMin = new Vector2(12f, 0f);
        dtbRt.offsetMax = Vector2.zero;

        detailModeBadge = CreateTMP("ModeBadge", topRibbon.transform, "[TERPILIH]", 13f, FontStyles.Bold, ColGold, TextAlignmentOptions.Right);
        RectTransform dmbRt = detailModeBadge.rectTransform;
        dmbRt.anchorMin = new Vector2(0.65f, 0f);
        dmbRt.anchorMax = new Vector2(1f, 1f);
        dmbRt.offsetMin = Vector2.zero;
        dmbRt.offsetMax = new Vector2(-12f, 0f);

        CreateDivider(leftPage.transform, -36f, 580f);

        GameObject headerRow = new GameObject("HeaderCard", typeof(RectTransform), typeof(Image));
        headerRow.transform.SetParent(leftPage.transform, false);
        Image headerBg = headerRow.GetComponent<Image>();
        headerBg.color = ColCardSurface;
        headerBg.raycastTarget = false;
        PlaceTopFull(headerRow.GetComponent<RectTransform>(), -46f, 152f);

        detailIconBorder = CreateUIImage("IconBorder", headerRow.transform, null, ColGold, false);
        RectTransform ibRt = detailIconBorder.rectTransform;
        ibRt.anchorMin = new Vector2(0f, 0.5f);
        ibRt.anchorMax = new Vector2(0f, 0.5f);
        ibRt.pivot = new Vector2(0f, 0.5f);
        ibRt.anchoredPosition = new Vector2(14f, 0f);
        ibRt.sizeDelta = new Vector2(124f, 124f);

        Image iconSlotBg = CreateUIImage("IconSlotBg", detailIconBorder.transform, slotFrameSprite, new Color(0.88f, 0.84f, 0.80f, 1f), false);
        Stretch(iconSlotBg.rectTransform, 3f, 3f, 3f, 3f);

        detailIconImage = CreateUIImage("ItemIcon", iconSlotBg.transform, null, Color.white, false);
        detailIconImage.preserveAspect = true;
        Stretch(detailIconImage.rectTransform, 14f, 14f, 14f, 14f);

        detailIconLockMark = CreateTMP("DetailLockMark", iconSlotBg.transform, "?", 52f, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
        Stretch(detailIconLockMark.rectTransform, 0f, 0f, 0f, 0f);
        detailIconLockMark.gameObject.SetActive(false);

        detailNameText = CreateTMP("ItemName", headerRow.transform, "Nama Item", 27f, FontStyles.Bold, ColParchmentLight, TextAlignmentOptions.Left);
        RectTransform dnRt = detailNameText.rectTransform;
        dnRt.anchorMin = new Vector2(0f, 1f);
        dnRt.anchorMax = new Vector2(1f, 1f);
        dnRt.pivot = new Vector2(0f, 1f);
        dnRt.anchoredPosition = new Vector2(154f, -14f);
        dnRt.sizeDelta = new Vector2(-168f, 38f);

        detailCategoryText = CreateTMP("ItemCategory", headerRow.transform, "Material Dasar", 15f, FontStyles.Bold, ColParchmentMuted, TextAlignmentOptions.Left);
        RectTransform dcRt = detailCategoryText.rectTransform;
        dcRt.anchorMin = new Vector2(0f, 1f);
        dcRt.anchorMax = new Vector2(1f, 1f);
        dcRt.pivot = new Vector2(0f, 1f);
        dcRt.anchoredPosition = new Vector2(154f, -52f);
        dcRt.sizeDelta = new Vector2(-168f, 24f);

        detailDescText = CreateTMP("ItemDesc", headerRow.transform, "", 15f, FontStyles.Italic, new Color(0.86f, 0.80f, 0.72f, 1f), TextAlignmentOptions.TopLeft);
        detailDescText.textWrappingMode = TextWrappingModes.Normal;
        RectTransform ddRt = detailDescText.rectTransform;
        ddRt.anchorMin = new Vector2(0f, 0f);
        ddRt.anchorMax = new Vector2(1f, 1f);
        ddRt.offsetMin = new Vector2(154f, 10f);
        ddRt.offsetMax = new Vector2(-14f, -80f);

        Image statsHdrBg = CreateUIImage("StatsHdrBg", leftPage.transform, null, ColBannerSurface, false);
        PlaceTopFull(statsHdrBg.rectTransform, -210f, 26f);
        TextMeshProUGUI statsTitle = CreateTMP("StatsTitle", statsHdrBg.transform, "STATISTIK ITEM (AKTIF DI SLOT CRAFTING)", 13.5f, FontStyles.Bold, ColGold, TextAlignmentOptions.Left);
        Stretch(statsTitle.rectTransform, 10f, 10f, 0f, 0f);

        GameObject statsGridObj = new GameObject("StatsGrid", typeof(RectTransform));
        statsGridObj.transform.SetParent(leftPage.transform, false);
        PlaceTopFull(statsGridObj.GetComponent<RectTransform>(), -242f, 136f);

        statDamageValue = CreateStatTile(statsGridObj.transform, "DAMAGE", new Vector2(0f, 0.52f), new Vector2(0.485f, 1f), ColGold);
        statAtkSpeedValue = CreateStatTile(statsGridObj.transform, "ATTACK SPEED", new Vector2(0.515f, 0.52f), new Vector2(1f, 1f), ColCyan);
        statDefenseValue = CreateStatTile(statsGridObj.transform, "DEFENSE", new Vector2(0f, 0f), new Vector2(0.485f, 0.48f), ColGreen);
        statHealthValue = CreateStatTile(statsGridObj.transform, "BONUS MAX HP", new Vector2(0.515f, 0f), new Vector2(1f, 0.48f), ColCoral);

        Image recHdrBg = CreateUIImage("RecipeHdrBg", leftPage.transform, null, ColBannerSurface, false);
        PlaceTopFull(recHdrBg.rectTransform, -392f, 26f);
        recipeSectionHeader = CreateTMP("RecipeHeader", recHdrBg.transform, "RESEP KOMBINASI", 13.5f, FontStyles.Bold, ColGold, TextAlignmentOptions.Left);
        Stretch(recipeSectionHeader.rectTransform, 10f, 10f, 0f, 0f);

        GameObject recipeCard = new GameObject("RecipeCard", typeof(RectTransform), typeof(Image));
        recipeCard.transform.SetParent(leftPage.transform, false);
        Image rcBg = recipeCard.GetComponent<Image>();
        rcBg.color = ColCardSurface;
        rcBg.raycastTarget = false;
        RectTransform rcRt = recipeCard.GetComponent<RectTransform>();
        rcRt.anchorMin = new Vector2(0f, 0f);
        rcRt.anchorMax = new Vector2(1f, 1f);
        rcRt.offsetMin = Vector2.zero;
        rcRt.offsetMax = new Vector2(0f, -424f);

        recipeFormulaRow = new GameObject("FormulaRow", typeof(RectTransform));
        recipeFormulaRow.transform.SetParent(recipeCard.transform, false);
        PlaceTopFull(recipeFormulaRow.GetComponent<RectTransform>(), -12f, 122f);

        CreateFormulaSlot(recipeFormulaRow.transform, -195f, out matAIcon, out matAName, out matAButton, true);
        if (matAButton != null) matAButton.onClick.AddListener(() => JumpToItem(currentMatA));

        TextMeshProUGUI plusTmp = CreateTMP("Plus", recipeFormulaRow.transform, "+", 36f, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
        PlaceCentered(plusTmp.rectTransform, -98f, 10f, 44f, 48f);

        CreateFormulaSlot(recipeFormulaRow.transform, 0f, out matBIcon, out matBName, out matBButton, true);
        if (matBButton != null) matBButton.onClick.AddListener(() => JumpToItem(currentMatB));

        TextMeshProUGUI eqTmp = CreateTMP("Equals", recipeFormulaRow.transform, "=", 36f, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
        PlaceCentered(eqTmp.rectTransform, 98f, 10f, 44f, 48f);

        CreateFormulaSlot(recipeFormulaRow.transform, 195f, out resultIcon, out resultName, out _, false);

        extraCombosHeader = CreateTMP("ExtraHeader", recipeCard.transform, "", 13.5f, FontStyles.Bold, ColGold, TextAlignmentOptions.Left);
        RectTransform ehRt = extraCombosHeader.rectTransform;
        ehRt.anchorMin = new Vector2(0f, 0f);
        ehRt.anchorMax = new Vector2(1f, 1f);
        ehRt.offsetMin = new Vector2(16f, 92f);
        ehRt.offsetMax = new Vector2(-16f, -142f);

        extraCombosBody = CreateTMP("ExtraBody", recipeCard.transform, "", 15.5f, FontStyles.Normal, ColParchmentLight, TextAlignmentOptions.TopLeft);
        extraCombosBody.textWrappingMode = TextWrappingModes.Normal;
        extraCombosBody.lineSpacing = 6f;
        RectTransform ebRt = extraCombosBody.rectTransform;
        ebRt.anchorMin = new Vector2(0f, 0f);
        ebRt.anchorMax = new Vector2(1f, 1f);
        ebRt.offsetMin = new Vector2(16f, 12f);
        ebRt.offsetMax = new Vector2(-16f, -168f);
    }

    private void BuildRightPage(Transform parent)
    {
        GameObject rightPage = new GameObject("RightPage", typeof(RectTransform));
        rightPage.transform.SetParent(parent, false);
        RectTransform rpRt = rightPage.GetComponent<RectTransform>();
        rpRt.anchorMin = new Vector2(0.5f, 0.5f);
        rpRt.anchorMax = new Vector2(0.5f, 0.5f);
        rpRt.anchoredPosition = new Vector2(345f, 0f);
        rpRt.sizeDelta = new Vector2(580f, 690f);

        Image rightBanner = CreateUIImage("RightHeaderBanner", rightPage.transform, null, ColBannerSurface, false);
        PlaceTopFull(rightBanner.rectTransform, 0f, 60f);

        rightTitleText = CreateTMP("RightTitle", rightBanner.transform, "TIER 1 — BAHAN DASAR", 24f, FontStyles.Bold, ColParchmentLight, TextAlignmentOptions.Center);
        PlaceTopFull(rightTitleText.rectTransform, -4f, 32f);

        rightSubtitleText = CreateTMP("RightSubtitle", rightBanner.transform, "Terbuka: 0 / 6", 13.5f, FontStyles.Italic, ColParchmentMuted, TextAlignmentOptions.Center);
        PlaceTopFull(rightSubtitleText.rectTransform, -35f, 20f);

        GameObject tabBar = new GameObject("TierTabBar", typeof(RectTransform));
        tabBar.transform.SetParent(rightPage.transform, false);
        PlaceTopFull(tabBar.GetComponent<RectTransform>(), -66f, 44f);

        string[] tabNames = { "T1 (0/6)", "T2 (0/15)", "T3 (0/9)" };
        float tabW = 180f;
        float startX = -192f;
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            GameObject tabGo = new GameObject($"Tab_T{i + 1}", typeof(RectTransform), typeof(Image), typeof(Button));
            tabGo.transform.SetParent(tabBar.transform, false);
            RectTransform tRt = tabGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 0.5f);
            tRt.anchorMax = new Vector2(0.5f, 0.5f);
            tRt.anchoredPosition = new Vector2(startX + i * 192f, 0f);
            tRt.sizeDelta = new Vector2(tabW, 42f);

            Image tImg = tabGo.GetComponent<Image>();
            tImg.color = ColTabInactive;
            tabBgImages[i] = tImg;

            Button tBtn = tabGo.GetComponent<Button>();
            tBtn.targetGraphic = tImg;
            AudioManager.MarkCustomAudioButton(tBtn, true);
            tBtn.onClick.AddListener(() =>
            {
                if (idx != currentTierIndex) AudioManager.Instance?.PlayPageTurnSFX();
                else AudioManager.Instance?.PlayButtonClickSFX();
                ShowTierPage(idx);
            });
            tabButtons[i] = tBtn;

            TextMeshProUGUI tTmp = CreateTMP("Label", tabGo.transform, tabNames[i], 16f, FontStyles.Bold, ColParchmentLight, TextAlignmentOptions.Center);
            Stretch(tTmp.rectTransform, 4f, 4f, 2f, 2f);
            tabLabels[i] = tTmp;
        }

        CreateDivider(rightPage.transform, -118f, 580f);

        GameObject gridPanel = new GameObject("ItemGridPanel", typeof(RectTransform), typeof(Image));
        gridPanel.transform.SetParent(rightPage.transform, false);
        Image gpBg = gridPanel.GetComponent<Image>();
        gpBg.color = new Color(0.08f, 0.065f, 0.06f, 0.55f);
        gpBg.raycastTarget = false;
        RectTransform gpRt = gridPanel.GetComponent<RectTransform>();
        gpRt.anchorMin = new Vector2(0f, 0f);
        gpRt.anchorMax = new Vector2(1f, 1f);
        gpRt.offsetMin = new Vector2(0f, 76f);
        gpRt.offsetMax = new Vector2(0f, -128f);

        GameObject gridObj = new GameObject("ItemGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        gridObj.transform.SetParent(gridPanel.transform, false);
        gridRoot = gridObj.GetComponent<RectTransform>();
        Stretch(gridRoot, 14f, 14f, 14f, 14f);

        gridLayout = gridObj.GetComponent<GridLayoutGroup>();
        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.childAlignment = TextAnchor.MiddleCenter;
        gridLayout.startCorner = GridLayoutGroup.Corner.UpperLeft;
        gridLayout.startAxis = GridLayoutGroup.Axis.Horizontal;

        GameObject navBar = new GameObject("PageNavBar", typeof(RectTransform));
        navBar.transform.SetParent(rightPage.transform, false);
        RectTransform navRt = navBar.GetComponent<RectTransform>();
        navRt.anchorMin = new Vector2(0f, 0f);
        navRt.anchorMax = new Vector2(1f, 0f);
        navRt.pivot = new Vector2(0.5f, 0f);
        navRt.anchoredPosition = new Vector2(0f, 14f);
        navRt.sizeDelta = new Vector2(0f, 48f);

        prevPageButton = CreateNavButton(navBar.transform, "PrevButton", "◄  PREV", new Vector2(-195f, 0f), PrevTierPage);
        nextPageButton = CreateNavButton(navBar.transform, "NextButton", "NEXT  ►", new Vector2(195f, 0f), NextTierPage);
        AudioManager.MarkCustomAudioButton(prevPageButton, true);
        AudioManager.MarkCustomAudioButton(nextPageButton, true);

        Image pageIndBg = CreateUIImage("PageIndicatorBg", navBar.transform, null, ColBannerSurface, false);
        PlaceCentered(pageIndBg.rectTransform, 0f, 0f, 186f, 40f);
        pageIndicatorText = CreateTMP("PageIndicator", pageIndBg.transform, "Halaman 1 / 3", 16.5f, FontStyles.Bold, ColParchmentLight, TextAlignmentOptions.Center);
        Stretch(pageIndicatorText.rectTransform, 4f, 4f, 0f, 0f);

        Image hintBg = CreateUIImage("HintBg", rightPage.transform, null, new Color(0.09f, 0.075f, 0.07f, 0.72f), false);
        RectTransform hbRt = hintBg.rectTransform;
        hbRt.anchorMin = new Vector2(0f, 0f);
        hbRt.anchorMax = new Vector2(1f, 0f);
        hbRt.pivot = new Vector2(0.5f, 0f);
        hbRt.anchoredPosition = new Vector2(0f, -14f);
        hbRt.sizeDelta = new Vector2(0f, 24f);

        TextMeshProUGUI hintTmp = CreateTMP("Hint", hintBg.transform, "Temukan item & racik resep sendiri di Crafting untuk membuka stats permanen", 12.5f, FontStyles.Italic, ColParchmentLight, TextAlignmentOptions.Center);
        Stretch(hintTmp.rectTransform, 4f, 4f, 0f, 0f);
    }

    private void EnsureCloseButton()
    {
        if (closeButton == null)
        {
            Transform existingX = bookContainer.Find("CloseButton");
            if (existingX != null)
            {
                closeButton = existingX.GetComponent<Button>();
            }
            else
            {
                GameObject xGo = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
                xGo.transform.SetParent(bookContainer, false);
                RectTransform xRt = xGo.GetComponent<RectTransform>();
                xRt.anchorMin = new Vector2(0.5f, 0.5f);
                xRt.anchorMax = new Vector2(0.5f, 0.5f);
                xRt.anchoredPosition = new Vector2(705f, 385f);
                xRt.sizeDelta = new Vector2(88f, 88f);

                Image xImg = xGo.GetComponent<Image>();
                if (closeButtonSprite != null)
                {
                    xImg.sprite = closeButtonSprite;
                    xImg.color = Color.white;
                    xImg.preserveAspect = true;
                }
                else
                {
                    xImg.color = new Color(0.65f, 0.14f, 0.14f, 1f);
                    TextMeshProUGUI xTxt = CreateTMP("XText", xGo.transform, "X", 34f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
                    Stretch(xTxt.rectTransform, 0f, 0f, 0f, 0f);
                }

                closeButton = xGo.GetComponent<Button>();
                closeButton.targetGraphic = xImg;
            }
        }

        if (closeButton != null)
        {
            closeButton.transform.SetAsLastSibling();
            if (closeButton.onClick.GetPersistentEventCount() == 0)
            {
                closeButton.onClick.RemoveListener(CloseEncyclopedia);
                closeButton.onClick.AddListener(CloseEncyclopedia);
            }
        }
    }

    [ContextMenu("Unlock All Codex Items (Testing)")]
    public void DebugUnlockAllCodex()
    {
        var all = new List<ItemData>();
        if (tier1Items != null) all.AddRange(tier1Items);
        if (tier2Items != null) all.AddRange(tier2Items);
        if (tier3Items != null) all.AddRange(tier3Items);
        CodexProgressManager.UnlockAll(all);
    }

    [ContextMenu("Reset Codex Progress (Lock All)")]
    public void DebugResetCodex()
    {
        CodexProgressManager.ResetAll();
    }

    private TextMeshProUGUI CreateStatTile(Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Color accent)
    {
        GameObject tile = new GameObject($"Stat_{label}", typeof(RectTransform), typeof(Image));
        tile.transform.SetParent(parent, false);
        Image bg = tile.GetComponent<Image>();
        bg.color = ColCardSurface;
        bg.raycastTarget = false;

        RectTransform rt = tile.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image bar = CreateUIImage("AccentBar", tile.transform, null, accent, false);
        RectTransform barRt = bar.rectTransform;
        barRt.anchorMin = new Vector2(0f, 0.15f);
        barRt.anchorMax = new Vector2(0f, 0.85f);
        barRt.pivot = new Vector2(0f, 0.5f);
        barRt.anchoredPosition = new Vector2(6f, 0f);
        barRt.sizeDelta = new Vector2(4f, 0f);

        TextMeshProUGUI lbl = CreateTMP("Label", tile.transform, label, 13f, FontStyles.Bold, ColParchmentMuted, TextAlignmentOptions.Left);
        RectTransform lRt = lbl.rectTransform;
        lRt.anchorMin = new Vector2(0f, 0.55f);
        lRt.anchorMax = new Vector2(1f, 1f);
        lRt.offsetMin = new Vector2(18f, 0f);
        lRt.offsetMax = new Vector2(-10f, -6f);

        TextMeshProUGUI val = CreateTMP("Value", tile.transform, "+0", 22f, FontStyles.Bold, accent, TextAlignmentOptions.Left);
        RectTransform vRt = val.rectTransform;
        vRt.anchorMin = new Vector2(0f, 0f);
        vRt.anchorMax = new Vector2(1f, 0.6f);
        vRt.offsetMin = new Vector2(18f, 4f);
        vRt.offsetMax = new Vector2(-10f, 0f);

        return val;
    }

    private void CreateFormulaSlot(Transform parent, float posX, out Image iconImg, out TextMeshProUGUI nameTxt, out Button clickBtn, bool clickable)
    {
        GameObject holder = new GameObject("FormulaSlot", typeof(RectTransform));
        holder.transform.SetParent(parent, false);
        PlaceCentered(holder.GetComponent<RectTransform>(), posX, 0f, 140f, 116f);

        Image frame = CreateUIImage("Frame", holder.transform, slotFrameSprite, new Color(0.88f, 0.84f, 0.80f, 1f), clickable);
        PlaceCentered(frame.rectTransform, 0f, 12f, 82f, 82f);

        iconImg = CreateUIImage("Icon", frame.transform, null, Color.white, false);
        iconImg.preserveAspect = true;
        Stretch(iconImg.rectTransform, 11f, 11f, 11f, 11f);

        if (clickable)
        {
            clickBtn = frame.gameObject.AddComponent<Button>();
            clickBtn.targetGraphic = frame;
        }
        else
        {
            clickBtn = null;
        }

        nameTxt = CreateTMP("Name", holder.transform, "", 13.5f, FontStyles.Bold, ColParchmentLight, TextAlignmentOptions.Center);
        nameTxt.textWrappingMode = TextWrappingModes.Normal;
        RectTransform nRt = nameTxt.rectTransform;
        nRt.anchorMin = new Vector2(0f, 0f);
        nRt.anchorMax = new Vector2(1f, 0f);
        nRt.pivot = new Vector2(0.5f, 0f);
        nRt.anchoredPosition = Vector2.zero;
        nRt.sizeDelta = new Vector2(0f, 30f);
    }

    private Button CreateNavButton(Transform parent, string name, string text, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(170f, 44f);

        Image img = go.GetComponent<Image>();
        img.color = ColNavNormal;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        TextMeshProUGUI tmp = CreateTMP("Label", go.transform, text, 17f, FontStyles.Bold, ColParchmentLight, TextAlignmentOptions.Center);
        Stretch(tmp.rectTransform, 4f, 4f, 2f, 2f);

        return btn;
    }

    private void CreateDivider(Transform parent, float topY, float width)
    {
        Image line = CreateUIImage("Divider", parent, null, ColCardBorder, false);
        RectTransform rt = line.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, topY);
        rt.sizeDelta = new Vector2(width, 2f);
    }

    private Image CreateUIImage(string name, Transform parent, Sprite sprite, Color color, bool raycast)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    private TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void Stretch(RectTransform rt, float left, float right, float top, float bottom)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    private static void PlaceTopFull(RectTransform rt, float y, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(0f, h);
    }

    private static void PlaceCentered(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }
}
