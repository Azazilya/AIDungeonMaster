using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mengelola sinkronisasi statistik Player/Benteng dengan ScriptableObject PlayerStatsSO
/// serta grid Crafting (InventoryGridManager).
/// </summary>
public class PlayerStatsManager : MonoBehaviour
{
    private static PlayerStatsManager _instance;
    public static PlayerStatsManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<PlayerStatsManager>();
                if (_instance == null)
                {
                    GameObject obj = new GameObject("#PlayerStatsManager");
                    _instance = obj.AddComponent<PlayerStatsManager>();
                }
            }
            return _instance;
        }
    }

    [Header("ScriptableObject Tracking Stats")]
    [Tooltip("Asset PlayerStatsData untuk tracking live di Inspector dan koneksi ke UI & Combat.")]
    [SerializeField] private PlayerStatsSO statsData;

    public PlayerStatsSO StatsData
    {
        get
        {
            EnsureStatsData();
            return statsData;
        }
    }

    public float BaseDamage => StatsData.BaseDamage;
    public float BaseDefense => StatsData.BaseDefense;
    public float BaseAttackSpeed => StatsData.BaseAttackSpeed;
    public float BaseHealth => StatsData.BaseMaxHealth;

    public float BonusDamage => StatsData.BonusDamage;
    public float BonusDefense => StatsData.BonusDefense;
    public float BonusHealth => StatsData.BonusMaxHealth;

    public float TotalDamage => StatsData.TotalDamage;
    public float TotalDefense => StatsData.TotalDefense;
    public float TotalAttackSpeed => StatsData.TotalAttackSpeed;
    public float TotalMaxHealth => StatsData.TotalMaxHealth;

    public event Action OnStatsUpdated;

    private bool isRecalculating = false;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this);
            return;
        }
        _instance = this;

        EnsureStatsData();
        statsData.ResetRuntimeStats();
    }

    private void Start()
    {
        EnsureStatsData();

        if (InventoryGridManager.Instance != null)
        {
            InventoryGridManager.Instance.OnEquipmentChanged -= RecalculateStats;
            InventoryGridManager.Instance.OnEquipmentChanged += RecalculateStats;

            InventoryGridManager.Instance.OnItemMerged -= HandleItemMerged;
            InventoryGridManager.Instance.OnItemMerged += HandleItemMerged;
        }

        RecalculateStats();
    }

    private void OnDestroy()
    {
        if (InventoryGridManager.Instance != null)
        {
            InventoryGridManager.Instance.OnEquipmentChanged -= RecalculateStats;
            InventoryGridManager.Instance.OnItemMerged -= HandleItemMerged;
        }

        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void HandleItemMerged(ItemData mergedItem)
    {
        RecalculateStats();
    }

    private void EnsureStatsData()
    {
        if (statsData != null) return;

        // Cari asset PlayerStatsSO yang sudah ada di proyek/memori
        var existing = Resources.FindObjectsOfTypeAll<PlayerStatsSO>();
        if (existing != null && existing.Length > 0)
        {
            statsData = existing[0];
            return;
        }

        // Fallback runtime instance agar tidak pernah null
        statsData = ScriptableObject.CreateInstance<PlayerStatsSO>();
        statsData.name = "RuntimePlayerStatsData";
        statsData.ResetRuntimeStats();
    }

    /// <summary>
    /// Menghitung ulang seluruh stats berdasarkan item yang aktif terpasang di Crafting Slots (kanan),
    /// lalu memperbarui PlayerStatsSO, CastleHealth, dan seluruh subscriber UI.
    /// </summary>
    public void RecalculateStats()
    {
        if (isRecalculating) return;
        isRecalculating = true;

        try
        {
            EnsureStatsData();

            List<ItemData> equippedItems = new List<ItemData>();
            if (InventoryGridManager.Instance != null && InventoryGridManager.Instance.CraftingSlots != null)
            {
                foreach (GridSlotUI slot in InventoryGridManager.Instance.CraftingSlots)
                {
                    if (slot != null && !slot.IsEmpty && slot.ItemInSlot != null && !slot.ItemInSlot.IsBeingDestroyed && slot.ItemInSlot.CurrentItemData != null)
                    {
                        equippedItems.Add(slot.ItemInSlot.CurrentItemData);
                    }
                }
            }

            statsData.RecalculateFromItems(equippedItems);

            // Sinkronkan kapasitas Max HP ke CastleHealth tanpa memicu rekursi
            if (CastleHealth.Instance != null)
            {
                CastleHealth.Instance.SetMaxHealth(statsData.TotalMaxHealth);
            }

            Debug.Log($"[PlayerStatsManager] Stats aktif ({equippedItems.Count} item di Crafting) -> HP: {statsData.CurrentHealth}/{statsData.TotalMaxHealth}, Def: {statsData.TotalDefense}, Dmg: {statsData.TotalDamage}, AtkSpd: {statsData.TotalAttackSpeed:F2}/s");
            OnStatsUpdated?.Invoke();
        }
        finally
        {
            isRecalculating = false;
        }
    }
}
