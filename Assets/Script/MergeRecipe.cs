using UnityEngine;

[CreateAssetMenu(fileName = "NewMergeRecipe", menuName = "Master's Stash/Data/Merge Recipe")]
public class MergeRecipe : ScriptableObject
{
    [Header("Bahan Baku (Combo)")]
    [SerializeField] private ItemData materialA;
    [SerializeField] private ItemData materialB;

    [Header("Hasil Combo / Merge")]
    [SerializeField] private ItemData resultItem;

    public ItemData MaterialA => materialA;
    public ItemData MaterialB => materialB;
    public ItemData ResultItem => resultItem;

    /// <summary>
    /// Memeriksa apakah pasangan item cocok dengan resep combo ini (komutatif / A+B == B+A).
    /// </summary>
    public bool Matches(ItemData item1, ItemData item2)
    {
        if (item1 == null || item2 == null) return false;

        bool directMatch = (item1 == materialA && item2 == materialB);
        bool reverseMatch = (item1 == materialB && item2 == materialA);

        return directMatch || reverseMatch;
    }
}

