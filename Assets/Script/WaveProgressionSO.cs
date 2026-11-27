using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class WaveDefinition
{
    public int waveNumber = 1;
    public string waveTitle = "Regular Wave";
    public WaveTier waveTier = WaveTier.Regular;

    [Header("Jumlah & Tempo Spawn")]
    public int totalEnemies = 4;
    public float spawnInterval = 2.0f;

    [Header("Multiplier Stat Musuh")]
    public float hpMultiplier = 1.0f;
    public float damageMultiplier = 1.0f;
    public float speedMultiplier = 1.0f;

    [Header("Bobot Komposisi Musuh (Melee / Rogue / Mage)")]
    [Range(0f, 100f)] public float meleeWeight = 60f;
    [Range(0f, 100f)] public float rogueWeight = 40f;
    [Range(0f, 100f)] public float mageWeight = 0f;

    [Header("Override Boss HP (Opsional, 0 = gunakan prefab * hpMult)")]
    public float bossHealthOverride = 0f;
}

/// <summary>
/// ScriptableObject proyeksi balancing Wave 1 sampai Wave 20.
/// Memudahkan desainer melacak & mengubah kurva jumlah musuh, tempo spawn,
/// komposisi (Melee/Rogue/Mage), serta lonjakan Mini Boss (W5, W10, W15) & Boss (W20).
/// </summary>
[CreateAssetMenu(fileName = "WaveProgression_1to20", menuName = "Master's Stash/Data/Wave Progression")]
public class WaveProgressionSO : ScriptableObject
{
    [Header("Konfigurasi Proyeksi Wave 1 - 20")]
    [SerializeField] private List<WaveDefinition> waves = new List<WaveDefinition>();

    public IReadOnlyList<WaveDefinition> Waves => waves;

    public WaveDefinition GetWaveDefinition(int waveNumber)
    {
        if (waves != null)
        {
            for (int i = 0; i < waves.Count; i++)
            {
                if (waves[i] != null && waves[i].waveNumber == waveNumber)
                {
                    return waves[i];
                }
            }
        }
        return null;
    }

    public EnemyArchetype RollArchetype(WaveDefinition def)
    {
        if (def == null) return EnemyArchetype.Melee;

        float total = Mathf.Max(0.01f, def.meleeWeight + def.rogueWeight + def.mageWeight);
        float roll = UnityEngine.Random.Range(0f, total);

        if (roll < def.meleeWeight) return EnemyArchetype.Melee;
        if (roll < def.meleeWeight + def.rogueWeight) return EnemyArchetype.Rogue;
        return EnemyArchetype.Mage;
    }
}
