using System;
using System.Collections.Generic;
using UnityEngine;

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

    public float DropChance => dropChance;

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

