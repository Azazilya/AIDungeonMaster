using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryGridManager : MonoBehaviour
{
    public static InventoryGridManager Instance { get; private set; }

    [Header("Panel Inventory UI")]
    [Tooltip("Panel utama inventory (PanelInventory).")]
    [SerializeField] private GameObject inventoryPanel;

    [Tooltip("Daftar slot UI di dalam inventory storage (5x5 Grid).")]
    [SerializeField] private List<GridSlotUI> inventorySlots = new List<GridSlotUI>();

    [Tooltip("Daftar slot UI di dalam area crafting / weapon grid (3x3 UIequipment).")]
    [SerializeField] private List<GridSlotUI> craftingSlots = new List<GridSlotUI>();

    [Header("Resep Combo / Merge")]
    [Tooltip("Daftar resep penggabungan item (misal: Batu + Batu, Ranting + Ranting, Batu + Ranting).")]
    [SerializeField] private List<MergeRecipe> comboRecipes = new List<MergeRecipe>();

    [Header("Prefab Item UI (Opsional)")]
    [Tooltip("Prefab UI untuk item di dalam slot. Jika kosong, script otomatis membuat UI dummy dinamis.")]
    [SerializeField] private GameObject draggableItemPrefab;

    [Header("ScriptableObject Tracking Stats")]
    [Tooltip("Asset PlayerStatsData untuk langsung memperbarui stats saat item di-assign ke Crafting.")]
    [SerializeField] private PlayerStatsSO playerStatsData;

    [Header("Tombol Next Wave & Auto Sort")]
    [SerializeField] private Button nextWaveButton;
    [SerializeField] private Button autoSortButton;

    public bool IsInventoryOpen => inventoryPanel != null && inventoryPanel.activeInHierarchy;
    public List<GridSlotUI> InventorySlots => inventorySlots;
    public List<GridSlotUI> CraftingSlots => craftingSlots;
    public IReadOnlyList<MergeRecipe> ComboRecipes => comboRecipes;

    public event Action<ItemData> OnItemMerged;
    public event Action<ItemData> OnItemCollected;
    public event Action OnEquipmentChanged;

    public void NotifyEquipmentChanged()
    {
        OnEquipmentChanged?.Invoke();

        // Sinkronisasi langsung ke PlayerStatsManager / PlayerStatsSO agar tracking di Inspector selalu live
        if (PlayerStatsManager.Instance != null)
        {
            PlayerStatsManager.Instance.RecalculateStats();
        }
        else if (playerStatsData != null)
        {
            List<ItemData> equipped = new List<ItemData>();
            foreach (var slot in craftingSlots)
            {
                if (slot != null && !slot.IsEmpty && slot.ItemInSlot != null && !slot.ItemInSlot.IsBeingDestroyed && slot.ItemInSlot.CurrentItemData != null)
                {
                    equipped.Add(slot.ItemInSlot.CurrentItemData);
                }
            }
            playerStatsData.RecalculateFromItems(equipped);
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitializeSlots();
    }

    private void Start()
    {
        FindPanelReferences();
        FindNextWaveButton();
        WireAutoSortButton();
        AutoLoadRecipesIfEmpty();
    }

    private void WireAutoSortButton()
    {
        if (autoSortButton == null && inventoryPanel != null)
        {
            Transform t = inventoryPanel.transform.Find("AutoSortButton");
            if (t != null)
            {
                autoSortButton = t.GetComponent<Button>();
            }
        }

        if (autoSortButton != null && autoSortButton.onClick.GetPersistentEventCount() == 0)
        {
            autoSortButton.onClick.RemoveListener(SortAndCompactInventory);
            autoSortButton.onClick.AddListener(SortAndCompactInventory);
        }
    }

    /// <summary>
    /// Merapikan & memadatkan seluruh item di Storage Inventory (5x5) tanpa menyentuh Grid Crafting (3x3).
    /// Celah kosong bekas drag langsung terisi padat dari slot pertama, dikelompokkan berdasarkan:
    /// Tier 3 -> Tier 2 -> Tier 1 (alfabet agar item kembar bersebelahan) lalu Health Potion (Heavy -> Minor -> Small).
    /// </summary>
    public void SortAndCompactInventory()
    {
        if (inventorySlots == null || inventorySlots.Count == 0)
        {
            InitializeSlots();
        }

        var collected = new List<DraggableItemUI>();
        foreach (var slot in inventorySlots)
        {
            if (slot == null) continue;
            if (!slot.IsEmpty && slot.ItemInSlot != null && !slot.ItemInSlot.IsBeingDestroyed)
            {
                collected.Add(slot.ItemInSlot);
            }
            slot.ClearSlot();
        }

        if (collected.Count == 0)
        {
            AudioManager.Instance?.PlayLockedSFX();
            TutorialManager.ShowToast("Inventory kosong — tidak ada item untuk dirapikan.");
            return;
        }

        collected.Sort((a, b) =>
        {
            ItemData da = a.CurrentItemData;
            ItemData db = b.CurrentItemData;
            if (da == null && db == null) return 0;
            if (da == null) return 1;
            if (db == null) return -1;

            // Non-consumable (Senjata & Material) di depan, Health Potion di belakang
            int consCmp = da.IsConsumable.CompareTo(db.IsConsumable);
            if (consCmp != 0) return consCmp;

            if (da.IsConsumable)
            {
                // Potion: Heal terbesar dulu (Heavy 100 -> Minor 50 -> Small 10)
                int healCmp = db.HealAmount.CompareTo(da.HealAmount);
                if (healCmp != 0) return healCmp;
            }
            else
            {
                // Senjata/Material: Tier tertinggi dulu (T3 -> T2 -> T1)
                int tierCmp = ((int)db.Tier).CompareTo((int)da.Tier);
                if (tierCmp != 0) return tierCmp;
            }

            // Item sama berkumpul bersebelahan berdasarkan nama agar mudah di-merge
            return string.Compare(da.ItemName, db.ItemName, StringComparison.OrdinalIgnoreCase);
        });

        for (int i = 0; i < collected.Count && i < inventorySlots.Count; i++)
        {
            inventorySlots[i].SetItem(collected[i]);
        }

        AudioManager.Instance?.PlayAutoSortSFX();
        TutorialManager.ShowToast($"✦ Inventory dirapikan ({collected.Count} item)!");
        Debug.Log($"[InventoryGridManager] Auto-Sort selesai: {collected.Count} item dipadatkan & diurutkan.");
    }

    private bool wasInventoryOpen = false;

    private void Update()
    {
        // Kunci tombol Next Wave saat panel Inventory sedang dibuka oleh pemain
        if (nextWaveButton == null)
        {
            FindNextWaveButton();
        }

        bool isOpen = IsInventoryOpen;
        if (isOpen != wasInventoryOpen)
        {
            AudioManager.Instance?.PlayPanelOpenSFX(isOpen);
            if (isOpen && inventoryPanel != null)
            {
                // Pastikan PanelInventory selalu tampil paling depan di atas seluruh tombol HUD
                inventoryPanel.transform.SetAsLastSibling();
            }
        }
        wasInventoryOpen = isOpen;

        bool isAnyModalOpen = isOpen || (EncyclopediaUI.Instance != null && EncyclopediaUI.Instance.IsOpen);
        if (nextWaveButton != null)
        {
            bool shouldBeInteractable = !isAnyModalOpen;
            if (nextWaveButton.interactable != shouldBeInteractable)
            {
                nextWaveButton.interactable = shouldBeInteractable;
            }
        }
    }

    private void FindPanelReferences()
    {
        if (inventoryPanel == null)
        {
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas != null)
            {
                Transform panelTransform = canvas.transform.Find("PanelInventory");
                if (panelTransform != null)
                {
                    inventoryPanel = panelTransform.gameObject;
                }
            }

            if (inventoryPanel == null)
            {
                var allObjs = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (var obj in allObjs)
                {
                    if (obj.name == "PanelInventory" && obj.hideFlags == HideFlags.None)
                    {
                        inventoryPanel = obj;
                        break;
                    }
                }
            }
        }
    }

    private void FindNextWaveButton()
    {
        if (nextWaveButton == null)
        {
            GameObject btnObj = GameObject.Find("NextWaveButton");
            if (btnObj != null)
            {
                nextWaveButton = btnObj.GetComponent<Button>();
            }
        }
    }

    /// <summary>
    /// Mencari dan menginisialisasi seluruh slot Grid Storage (5x5) dan Crafting Slots (3x3).
    /// Menggunakan pencarian hierarki menyeluruh (GetComponentsInChildren) agar slot di dalam BG maupun Craft selalu terdeteksi.
    /// </summary>
    public void InitializeSlots()
    {
        FindPanelReferences();

        if (inventoryPanel == null)
        {
            Debug.LogError("[InventoryGridManager] PanelInventory belum ditemukan!");
            return;
        }

        var allTransforms = inventoryPanel.GetComponentsInChildren<Transform>(true);

        // 1. Inisialisasi Storage Slots (Grid 1-1 s/d Grid 5-5 di bawah BG)
        if (inventorySlots == null) inventorySlots = new List<GridSlotUI>();
        if (inventorySlots.Count == 0)
        {
            var gridTransforms = new List<Transform>();
            foreach (Transform t in allTransforms)
            {
                if (t != null && t.name.StartsWith("Grid"))
                {
                    gridTransforms.Add(t);
                }
            }

            // Urutkan nama slot agar rapi teratur Grid 1-1 s/d Grid 5-5
            gridTransforms.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));

            int gridIndex = 0;
            foreach (Transform t in gridTransforms)
            {
                GridSlotUI slot = t.gameObject.GetComponent<GridSlotUI>();
                if (slot == null)
                {
                    slot = t.gameObject.AddComponent<GridSlotUI>();
                }
                slot.Setup(gridIndex++, SlotType.Inventory);
                inventorySlots.Add(slot);
            }
        }

        // 2. Inisialisasi Crafting Slots (UIequipment 1-1 s/d 3-3 di bawah Craft)
        if (craftingSlots == null) craftingSlots = new List<GridSlotUI>();
        if (craftingSlots.Count == 0)
        {
            var craftTransforms = new List<Transform>();
            foreach (Transform t in allTransforms)
            {
                if (t != null && t.name.StartsWith("UIequipment"))
                {
                    craftTransforms.Add(t);
                }
            }

            craftTransforms.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));

            int craftIndex = 0;
            foreach (Transform t in craftTransforms)
            {
                GridSlotUI slot = t.gameObject.GetComponent<GridSlotUI>();
                if (slot == null)
                {
                    slot = t.gameObject.AddComponent<GridSlotUI>();
                }
                slot.Setup(craftIndex++, SlotType.Crafting);
                craftingSlots.Add(slot);
            }
        }

        Debug.Log($"[InventoryGridManager] Terdaftar {inventorySlots.Count} Storage Slots dan {craftingSlots.Count} Crafting Slots.");
    }

    /// <summary>
    /// Menambahkan item hasil loot yang diklik di tanah langsung ke slot Storage pertama yang kosong.
    /// </summary>
    public bool TryAddItem(ItemData item)
    {
        if (item == null) return false;

        if (inventorySlots.Count == 0)
        {
            InitializeSlots();
        }

        GridSlotUI emptySlot = GetFirstEmptyStorageSlot();
        if (emptySlot == null)
        {
            Debug.LogWarning("[InventoryGridManager] Inventory Storage Penuh! Harap kosongkan atau pindahkan ke crafting.");
            return false;
        }

        SpawnItemInSlot(item, emptySlot);

        // Buka item di Ensiklopedia secara permanen (untuk bahan Tier 1 & item non-consumable)
        if (!item.IsConsumable)
        {
            bool newlyUnlocked = CodexProgressManager.UnlockItem(item);
            if (newlyUnlocked)
            {
                AudioManager.Instance?.PlayCodexUnlockSFX();
                TutorialManager.ShowToast($"✦ ENSIKLOPEDIA TERBUKA: {item.ItemName}!");
            }
        }

        OnItemCollected?.Invoke(item);
        Debug.Log($"[InventoryGridManager] Item {item.ItemName} masuk ke slot storage {emptySlot.name}!");
        return true;
    }

    private GridSlotUI GetFirstEmptyStorageSlot()
    {
        foreach (var slot in inventorySlots)
        {
            if (slot != null && slot.IsEmpty)
            {
                return slot;
            }
        }
        return null;
    }

    /// <summary>
    /// Menangani interaksi drop:
    /// - Jika drop di Crafting: cek combo/merge jika slot terisi, atau tempatkan jika kosong.
    /// - Jika drop di Storage: hanya tukar posisi (swap), tidak bisa merge di storage!
    /// </summary>
    public void HandleItemDrop(DraggableItemUI incomingItem, GridSlotUI targetSlot)
    {
        if (incomingItem == null || targetSlot == null) return;

        GridSlotUI originSlot = incomingItem.CurrentSlot;
        if (originSlot == targetSlot)
        {
            incomingItem.SetCurrentSlot(originSlot);
            return; // Drop di slot yang sama, kembalikan posisi rapi
        }

        // Cegah item Consumable (Health Potion) ditempatkan ke Grid Crafting (kanan)
        if (targetSlot.Type == SlotType.Crafting && incomingItem.CurrentItemData != null && incomingItem.CurrentItemData.IsConsumable)
        {
            if (originSlot != null) incomingItem.SetCurrentSlot(originSlot);
            AudioManager.Instance?.PlayLockedSFX();
            TutorialManager.ShowToast("♥ Potion digunakan dari Inventory — klik 2× pada botol untuk meminumnya!");
            return;
        }

        // Kasus 1: Slot target kosong -> Langsung Pindahkan
        if (targetSlot.IsEmpty)
        {
            if (originSlot != null) originSlot.ClearSlot();
            targetSlot.SetItem(incomingItem);
            AudioManager.Instance?.PlayItemPlaceSFX(targetSlot.Type == SlotType.Crafting);
            Debug.Log($"[InventoryGridManager] Pindah item {incomingItem.CurrentItemData?.ItemName} ke {targetSlot.Type} ({targetSlot.name}).");
            NotifyEquipmentChanged();
            return;
        }

        // Kasus 2: Slot target sudah terisi
        DraggableItemUI targetItem = targetSlot.ItemInSlot;

        // Aturan Khusus: Merge HANYA bisa dilakukan di area Crafting!
        if (targetSlot.Type == SlotType.Crafting && targetItem != null)
        {
            MergeRecipe matchedRecipe = FindRecipe(incomingItem.CurrentItemData, targetItem.CurrentItemData);
            if (matchedRecipe != null && matchedRecipe.ResultItem != null)
            {
                // === MERGE / COMBO BERHASIL DI AREA CRAFTING ===
                ItemData resultItem = matchedRecipe.ResultItem;
                Debug.Log($"[InventoryGridManager] CRAFTING SUKSES! {incomingItem.CurrentItemData.ItemName} + {targetItem.CurrentItemData.ItemName} = {resultItem.ItemName}");

                if (originSlot != null) originSlot.ClearSlot();
                targetSlot.ClearSlot();

                // Tandai flag agar OnEndDrag tidak mengakses GameObject yang dihancurkan
                incomingItem.IsBeingDestroyed = true;
                targetItem.IsBeingDestroyed = true;

                Destroy(incomingItem.gameObject);
                Destroy(targetItem.gameObject);

                // Munculkan hasil gabungan di slot crafting + VFX Merge Spark Emas/Ungu!
                SpawnItemInSlot(resultItem, targetSlot);
                CombatVisualFeedback.SpawnMergeSparkUI(targetSlot.GetComponent<RectTransform>(), resultItem.Tier);

                // Simpan resep & item hasil racikan sendiri ke Ensiklopedia secara permanen!
                bool newlyDiscovered = CodexProgressManager.UnlockItem(resultItem);
                if (newlyDiscovered)
                {
                    AudioManager.Instance?.PlayCodexUnlockSFX();
                    TutorialManager.ShowToast($"✦ RESEP BARU TERSIMPAN: {resultItem.ItemName} (Tier {(int)resultItem.Tier})!");
                }

                OnItemMerged?.Invoke(resultItem);
                AudioManager.Instance?.PlayMergeSFX(resultItem.Tier == ItemTier.Tier3);
                NotifyEquipmentChanged();
                return;
            }
        }

        // === JIKA BUKAN RESEP / DI AREA STORAGE -> SWAP POSISI ===
        if (originSlot != null && targetItem != null)
        {
            originSlot.SetItem(targetItem);
        }
        targetSlot.SetItem(incomingItem);
        AudioManager.Instance?.PlayItemPlaceSFX(targetSlot.Type == SlotType.Crafting);
        Debug.Log($"[InventoryGridManager] Swap posisi antara {incomingItem.CurrentItemData?.ItemName} dan {targetItem?.CurrentItemData?.ItemName}.");
        NotifyEquipmentChanged();
    }

    /// <summary>
    /// Mengambil seluruh senjata yang sedang aktif dipasang di Crafting Slots (UIequipment).
    /// Digunakan oleh PlayerAttack untuk menembakkan serangan senjata.
    /// </summary>
    public List<ItemData> GetEquippedWeapons()
    {
        List<ItemData> activeWeapons = new List<ItemData>();
        foreach (var slot in craftingSlots)
        {
            if (slot != null && !slot.IsEmpty && slot.ItemInSlot != null && slot.ItemInSlot.CurrentItemData != null)
            {
                ItemData item = slot.ItemInSlot.CurrentItemData;
                if (item.Category == ItemCategory.Weapon || item.BaseDamage > 0)
                {
                    activeWeapons.Add(item);
                }
            }
        }
        return activeWeapons;
    }

    private MergeRecipe FindRecipe(ItemData itemA, ItemData itemB)
    {
        if (comboRecipes == null || comboRecipes.Count == 0)
        {
            AutoLoadRecipesIfEmpty();
        }

        foreach (var recipe in comboRecipes)
        {
            if (recipe != null && recipe.Matches(itemA, itemB))
            {
                return recipe;
            }
        }
        return null;
    }

    private void AutoLoadRecipesIfEmpty()
    {
        if (comboRecipes == null) comboRecipes = new List<MergeRecipe>();

        var allRecipes = Resources.FindObjectsOfTypeAll<MergeRecipe>();
        if (allRecipes != null && allRecipes.Length > 0)
        {
            foreach (var r in allRecipes)
            {
                if (r != null && !comboRecipes.Contains(r))
                {
                    comboRecipes.Add(r);
                }
            }
        }
        Debug.Log($"[InventoryGridManager] Memuat {comboRecipes.Count} resep combo.");
    }

    public void SpawnItemInSlot(ItemData item, GridSlotUI slot)
    {
        GameObject itemObj = null;

        if (draggableItemPrefab != null)
        {
            itemObj = Instantiate(draggableItemPrefab, slot.transform);
        }
        else
        {
            itemObj = CreateDynamicDummyItemUI(item, slot.transform);
        }

        DraggableItemUI draggable = itemObj.GetComponent<DraggableItemUI>();
        if (draggable == null)
        {
            draggable = itemObj.AddComponent<DraggableItemUI>();
        }

        draggable.Initialize(item, slot);
        slot.SetItem(draggable);
    }

    private GameObject CreateDynamicDummyItemUI(ItemData item, Transform parent)
    {
        GameObject obj = new GameObject($"Item_{item.ItemName}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(DraggableItemUI));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(80f, 80f);
        rt.anchoredPosition = Vector2.zero;
        rt.localScale = Vector3.one;

        Image img = obj.GetComponent<Image>();
        img.raycastTarget = true;
        if (item.Icon != null)
        {
            img.sprite = item.Icon;
            img.color = Color.white;
            img.preserveAspect = true;
        }
        else
        {
            img.color = item.DummyColor;
        }

        CanvasGroup cg = obj.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.blocksRaycasts = true;
        }

        // Teks Nama Item
        GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(obj.transform, false);

        RectTransform textRt = textObj.GetComponent<RectTransform>();
        textRt.anchorMin = new Vector2(0f, 0f);
        textRt.anchorMax = new Vector2(1f, 0.35f);
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        tmp.text = item.ItemName;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 14;
        tmp.color = item.IsConsumable
            ? new Color(1f, 0.42f, 0.46f, 1f)               // Merah rubi untuk Health Potion
            : item.Tier switch
            {
                ItemTier.Tier3 => new Color(1f, 0.85f, 0.25f, 1f), // Emas untuk Tier 3
                ItemTier.Tier2 => new Color(0.55f, 0.92f, 1f, 1f), // Biru muda untuk Tier 2
                _ => Color.white                                   // Putih untuk Tier 1
            };
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 8;
        tmp.fontSizeMax = 16;
        tmp.fontStyle = FontStyles.Bold;
        tmp.raycastTarget = false; // Nonaktifkan agar tidak menghalangi event klik dan drag item!

        return obj;
    }
}
