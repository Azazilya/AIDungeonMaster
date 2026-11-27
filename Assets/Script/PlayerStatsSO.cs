using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ScriptableObject pusat untuk tracking & konfigurasi seluruh statistik Player / Benteng.
/// Memungkinkan inspeksi LIVE di Unity Inspector saat Play Mode (Base Stats, Bonus Crafting,
/// Total Stats, serta daftar Item yang sedang aktif terpasang di Crafting Grid).
/// </summary>
[CreateAssetMenu(fileName = "PlayerStatsData", menuName = "Master's Stash/Data/Player Stats")]
public class PlayerStatsSO : ScriptableObject
{
    [Header("Base Stats (Default Awal = 1, HP = 100)")]
    [SerializeField] private float baseMaxHealth = 100f;
    [SerializeField] private float baseDefense = 1f;
    [SerializeField] private float baseDamage = 1f;
    [SerializeField] private float baseAttackSpeed = 1.0f;

    [Header("Bonus Stats dari Crafting Grid (Live Tracking)")]
    [SerializeField] private float bonusMaxHealth = 0f;
    [SerializeField] private float bonusDefense = 0f;
    [SerializeField] private float bonusDamage = 0f;
    [SerializeField] private float bonusAttackSpeed = 0f;

    [Header("Total Active Stats (Live Tracking)")]
    [SerializeField] private float currentHealth = 100f;
    [SerializeField] private float totalMaxHealth = 100f;
    [SerializeField] private float totalDefense = 1f;
    [SerializeField] private float totalDamage = 1f;
    [SerializeField] private float totalAttackSpeed = 1.0f;

    [Header("Item Terpasang di Crafting Grid (Live Tracking)")]
    [SerializeField] private List<ItemData> equippedCraftingItems = new List<ItemData>();

    // Public Getters
    public float BaseMaxHealth => baseMaxHealth;
    public float BaseDefense => baseDefense;
    public float BaseDamage => baseDamage;
    public float BaseAttackSpeed => baseAttackSpeed;

    public float BonusMaxHealth => bonusMaxHealth;
    public float BonusDefense => bonusDefense;
    public float BonusDamage => bonusDamage;
    public float BonusAttackSpeed => bonusAttackSpeed;

    public float CurrentHealth => currentHealth;
    public float TotalMaxHealth => totalMaxHealth;
    public float TotalDefense => totalDefense;
    public float TotalDamage => totalDamage;
    public float TotalAttackSpeed => totalAttackSpeed;
    public IReadOnlyList<ItemData> EquippedCraftingItems => equippedCraftingItems;

    /// <summary>Dipicu saat item di Crafting berubah dan total stats dihitung ulang.</summary>
    public event Action OnStatsChanged;

    /// <summary>Dipicu saat Current HP atau Max HP berubah (terpisah dari OnStatsChanged untuk mencegah rekursi).</summary>
    public event Action<float, float> OnHealthUpdated;

    /// <summary>
    /// Mereset nilai runtime saat mulai Play Mode agar tidak membawa sisa data sesi sebelumnya.
    /// </summary>
    public void ResetRuntimeStats()
    {
        if (equippedCraftingItems == null)
        {
            equippedCraftingItems = new List<ItemData>();
        }
        else
        {
            equippedCraftingItems.Clear();
        }

        bonusMaxHealth = 0f;
        bonusDefense = 0f;
        bonusDamage = 0f;
        bonusAttackSpeed = 0f;

        totalMaxHealth = baseMaxHealth;
        currentHealth = baseMaxHealth;
        totalDefense = baseDefense;
        totalDamage = baseDamage;
        totalAttackSpeed = baseAttackSpeed;
    }

    /// <summary>
    /// Menghitung ulang seluruh bonus dan total stats dari daftar item yang sedang terpasang di Crafting Grid.
    /// </summary>
    public void RecalculateFromItems(IEnumerable<ItemData> craftingItems)
    {
        if (equippedCraftingItems == null)
        {
            equippedCraftingItems = new List<ItemData>();
        }
        equippedCraftingItems.Clear();

        float accDmg = 0f;
        float accDef = 0f;
        float accHp = 0f;
        float accAtkSpeed = 0f;
        int activeWeaponCount = 0;

        if (craftingItems != null)
        {
            foreach (ItemData item in craftingItems)
            {
                if (item == null) continue;

                equippedCraftingItems.Add(item);
                accDmg += item.BaseDamage;
                accDef += item.BonusDefense;
                accHp += item.BonusHealth;

                if (item.AttackInterval > 0f)
                {
                    accAtkSpeed += (1f / item.AttackInterval);
                    activeWeaponCount++;
                }
            }
        }

        bonusDamage = accDmg;
        bonusDefense = accDef;
        bonusMaxHealth = accHp;

        totalDamage = baseDamage + bonusDamage;
        totalDefense = baseDefense + bonusDefense;
        totalMaxHealth = baseMaxHealth + bonusMaxHealth;

        if (activeWeaponCount > 0)
        {
            totalAttackSpeed = accAtkSpeed;
            bonusAttackSpeed = totalAttackSpeed - baseAttackSpeed;
        }
        else
        {
            totalAttackSpeed = baseAttackSpeed;
            bonusAttackSpeed = 0f;
        }

        // Pastikan currentHealth tidak melampaui totalMaxHealth jika item HP dilepas
        if (currentHealth > totalMaxHealth)
        {
            currentHealth = totalMaxHealth;
        }

        OnStatsChanged?.Invoke();
    }

    /// <summary>
    /// Menyinkronkan nilai HP aktual dari CastleHealth ke ScriptableObject untuk tracking di Inspector & UI.
    /// </summary>
    public void SyncHealth(float curHp, float maxHp)
    {
        currentHealth = Mathf.Clamp(curHp, 0f, Mathf.Max(1f, maxHp));
        if (maxHp > 0f)
        {
            totalMaxHealth = maxHp;
        }
        OnHealthUpdated?.Invoke(currentHealth, totalMaxHealth);
    }
}
