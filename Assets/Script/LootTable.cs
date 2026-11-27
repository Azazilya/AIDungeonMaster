using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PotionDropEntry
{
    public ItemData potionItem;
    [Range(0f, 1f)]
    public float dropChance = 0.10f;
}

[CreateAssetMenu(fileName = "NewLootTable", menuName = "Master's Stash/Data/Loot Table")]
public class LootTable : ScriptableObject
{
    [Header("Peluang Drop Global")]
    [Tooltip("Peluang apakah musuh menjatuhkan item sama sekali (0.0 = tidak pernah, 1.0 = pasti drop).")]
    [Range(0f, 1f)]
    [SerializeField] private float dropChance = 0.75f;

    [Header("Bobot Tier Drop")]
    [Tooltip("Bobot kemungkinan tier Common (default: 70%).")]
    [SerializeField] private float commonWeight = 70f;
    [Tooltip("Bobot kemungkinan tier Uncommon (default: 25%).")]
    [SerializeField] private float uncommonWeight = 25f;
    [Tooltip("Bobot kemungkinan tier Rare (default: 5%).")]
    [SerializeField] private float rareWeight = 5f;

    [Header("Daftar Item Per Tier")]
    [Tooltip("Daftar item tier Common (misal: Batu, Ranting).")]
    [SerializeField] private List<ItemData> commonDrops = new List<ItemData>();

    [Tooltip("Daftar item tier Uncommon.")]
    [SerializeField] private List<ItemData> uncommonDrops = new List<ItemData>();

    [Tooltip("Daftar item tier Rare.")]
    [SerializeField] private List<ItemData> rareDrops = new List<ItemData>();

    [Header("Health Potion Drops (Small 10%, Minor 5%, Heavy 1%)")]
    [Tooltip("Daftar Health Potion yang diundi secara terpisah saat musuh gugur. Urutkan dari yang paling langka (Heavy -> Minor -> Small).")]
    [SerializeField] private List<PotionDropEntry> potionDrops = new List<PotionDropEntry>();

    public float DropChance => dropChance;
    public IReadOnlyList<PotionDropEntry> PotionDrops => potionDrops;

    /// <summary>
    /// Mengundi drop Health Potion secara independen (Heavy 1%, Minor 5%, Small 10%).
    /// Mengecek dari dropChance terkecil (paling langka) agar peluang Heavy & Minor tetap akurat.
    /// </summary>
    public ItemData RollPotionDrop()
    {
        if (potionDrops == null || potionDrops.Count == 0) return null;

        // Salin dan urutkan dari peluang terkecil ke terbesar (1% -> 5% -> 10%)
        var sorted = new List<PotionDropEntry>(potionDrops);
        sorted.Sort((a, b) =>
        {
            float ca = a != null ? a.dropChance : 1f;
            float cb = b != null ? b.dropChance : 1f;
            return ca.CompareTo(cb);
        });

        foreach (var entry in sorted)
        {
            if (entry == null || entry.potionItem == null || entry.dropChance <= 0f) continue;
            if (UnityEngine.Random.value <= entry.dropChance)
            {
                return entry.potionItem;
            }
        }

        return null;
    }

    /// <summary>
    /// Mengundi apakah drop terjadi dan item apa yang dijatuhkan berdasarkan tier.
    /// Mengembalikan null jika tidak ada drop.
    /// </summary>
    public ItemData RollDrop()
    {
        // 1. Cek apakah musuh ini menjatuhkan loot
        if (UnityEngine.Random.value > dropChance)
        {
            return null; // Tidak ada drop
        }

        // 2. Tentukan tier berdasarkan bobot
        float totalWeight = commonWeight + uncommonWeight + rareWeight;
        if (totalWeight <= 0f) return null;

        float roll = UnityEngine.Random.Range(0f, totalWeight);

        if (roll <= commonWeight)
        {
            return GetRandomItem(commonDrops) ?? GetFallbackItem();
        }
        else if (roll <= commonWeight + uncommonWeight)
        {
            return GetRandomItem(uncommonDrops) ?? GetRandomItem(commonDrops) ?? GetFallbackItem();
        }
        else
        {
            return GetRandomItem(rareDrops) ?? GetRandomItem(uncommonDrops) ?? GetRandomItem(commonDrops) ?? GetFallbackItem();
        }
    }

    private ItemData GetRandomItem(List<ItemData> list)
    {
        if (list == null || list.Count == 0) return null;
        return list[UnityEngine.Random.Range(0, list.Count)];
    }

    private ItemData GetFallbackItem()
    {
        if (commonDrops.Count > 0) return commonDrops[0];
        if (uncommonDrops.Count > 0) return uncommonDrops[0];
        if (rareDrops.Count > 0) return rareDrops[0];
        return null;
    }
}

