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

    [Tooltip("Daftar slot UI di dalam inventory.")]
    [SerializeField] private List<GridSlotUI> gridSlots = new List<GridSlotUI>();

    [Header("Resep Combo / Merge")]
    [Tooltip("Daftar resep penggabungan item (misal: Batu + Batu, Ranting + Ranting, Batu + Ranting).")]
    [SerializeField] private List<MergeRecipe> comboRecipes = new List<MergeRecipe>();

    [Header("Prefab Item UI (Opsional)")]
    [Tooltip("Prefab UI untuk item di dalam slot. Jika kosong, script otomatis membuat UI dummy dinamis.")]
    [SerializeField] private GameObject draggableItemPrefab;

    public bool IsInventoryOpen => inventoryPanel != null && inventoryPanel.activeInHierarchy;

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

        AutoLoadRecipesIfEmpty();
    }

    /// <summary>
    /// Mencari dan mendaftarkan seluruh kotak slot grid (Grid 1-1, Grid 1-2, dll) di bawah PanelInventory.
    /// </summary>
    public void InitializeSlots()
    {
        if (gridSlots.Count > 0) return;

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

        if (inventoryPanel != null)
        {
            // Ambil seluruh slot anak yang bernama "Grid " atau memiliki RectTransform
            GridSlotUI[] existingSlots = inventoryPanel.GetComponentsInChildren<GridSlotUI>(true);
            if (existingSlots.Length > 0)
            {
                gridSlots.AddRange(existingSlots);
            }
            else
            {
                // Pasang otomatis komponen GridSlotUI ke seluruh tombol grid
                int index = 0;
                foreach (Transform child in inventoryPanel.transform)
                {
                    if (child.name.StartsWith("Grid"))
                    {
                        GridSlotUI slot = child.gameObject.GetComponent<GridSlotUI>();
                        if (slot == null)
                        {
                            slot = child.gameObject.AddComponent<GridSlotUI>();
                        }
                        slot.Setup(index++);
                        gridSlots.Add(slot);
                    }
                }
            }
        }

        Debug.Log($"[InventoryGridManager] Terdaftar {gridSlots.Count} slot grid.");
    }

    /// <summary>
    /// Menambahkan item hasil loot ke slot pertama yang masih kosong di inventory.
    /// </summary>
    public bool TryAddItem(ItemData item)
    {
        if (item == null) return false;

        if (gridSlots.Count == 0)
        {
            InitializeSlots();
        }

        GridSlotUI emptySlot = GetFirstEmptySlot();
        if (emptySlot == null)
        {
            Debug.LogWarning("[InventoryGridManager] Inventory Penuh!");
            return false;
        }

        SpawnItemInSlot(item, emptySlot);
        return true;
    }

    private GridSlotUI GetFirstEmptySlot()
    {
        foreach (var slot in gridSlots)
        {
            if (slot != null && slot.IsEmpty)
            {
                return slot;
            }
        }
        return null;
    }

    /// <summary>
    /// Menangani interaksi drop: jika slot kosong maka pindah, jika terisi maka cek combo/merge atau swap.
    /// </summary>
    public void HandleItemDrop(DraggableItemUI incomingItem, GridSlotUI targetSlot)
    {
        if (incomingItem == null || targetSlot == null) return;

        GridSlotUI originSlot = incomingItem.CurrentSlot;
        if (originSlot == targetSlot) return; // Drop di slot sendiri

        // Kasus 1: Slot target kosong -> Langsung Pindahkan
        if (targetSlot.IsEmpty)
        {
            if (originSlot != null) originSlot.ClearSlot();
            targetSlot.SetItem(incomingItem);
            return;
        }

        // Kasus 2: Slot target sudah ada item -> Evaluasi Combo / Resep Penggabungan
        DraggableItemUI targetItem = targetSlot.ItemInSlot;
        MergeRecipe matchedRecipe = FindRecipe(incomingItem.CurrentItemData, targetItem.CurrentItemData);

        if (matchedRecipe != null && matchedRecipe.ResultItem != null)
        {
            // === COMBO / MERGE BERHASIL ===
            ItemData resultItem = matchedRecipe.ResultItem;
            Debug.Log($"[InventoryGridManager] COMBO BERHASIL! {incomingItem.CurrentItemData.ItemName} + {targetItem.CurrentItemData.ItemName} = {resultItem.ItemName}");

            if (originSlot != null) originSlot.ClearSlot();
            targetSlot.ClearSlot();

            Destroy(incomingItem.gameObject);
            Destroy(targetItem.gameObject);

            // Munculkan item hasil combo di slot target
            SpawnItemInSlot(resultItem, targetSlot);
        }
        else
        {
            // === TIDAK ADA RESEP -> SWAP POSISI ===
            if (originSlot != null)
            {
                originSlot.SetItem(targetItem);
            }
            targetSlot.SetItem(incomingItem);
        }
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
        if (comboRecipes.Count > 0) return;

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

    private void SpawnItemInSlot(ItemData item, GridSlotUI slot)
    {
        GameObject itemObj = null;

        if (draggableItemPrefab != null)
        {
            itemObj = Instantiate(draggableItemPrefab, slot.transform);
        }
        else
        {
            // Buat objek dummy dinamis jika belum ada prefab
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
        GameObject obj = new GameObject($"Item_{item.ItemName}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.1f, 0.1f);
        rt.anchorMax = new Vector2(0.9f, 0.9f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = obj.GetComponent<Image>();
        img.color = item.DummyColor;

        // Teks Nama Item
        GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(obj.transform, false);

        RectTransform textRt = textObj.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        tmp.text = item.ItemName;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 18;
        tmp.color = Color.white;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 10;
        tmp.fontSizeMax = 20;

        return obj;
    }

    public void AddComboRecipe(MergeRecipe recipe)
    {
        if (recipe != null && !comboRecipes.Contains(recipe))
        {
            comboRecipes.Add(recipe);
        }
    }
}

