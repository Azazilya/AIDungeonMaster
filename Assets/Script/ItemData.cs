using UnityEngine;

public enum ItemCategory
{
    Material,   // Bahan baku (Kayu, Batu, Besi, Kertas, Kristal, Tulang)
    Weapon,     // Senjata aktif (Ketapel, Belati Besi, Ballista, dll)
    Relic,      // Item pasif / boss drops
    Consumable  // Item sekali pakai (Small / Minor / Heavy Health Potion)
}

public enum ItemRarity
{
    Common,
    Uncommon,
    Rare
}

public enum ItemTier
{
    Tier1 = 1,  // Bahan Dasar (Common Drop)
    Tier2 = 2,  // Gabungan Tier 1 + Tier 1
    Tier3 = 3   // Masterwork (Gabungan Tier 2 + Tier 2)
}

[CreateAssetMenu(fileName = "NewItemData", menuName = "Master's Stash/Data/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Identitas Item")]
    [SerializeField] private string itemID;
    [SerializeField] private string itemName;
    [TextArea(2, 4)]
    [SerializeField] private string description;
    [SerializeField] private ItemTier tier = ItemTier.Tier1;
    [SerializeField] private ItemCategory category = ItemCategory.Material;
    [SerializeField] private ItemRarity rarity = ItemRarity.Common;
    [SerializeField] private Sprite icon;

    [Header("Dummy Visual (Jika Belum Ada Sprite)")]
    [Tooltip("Warna penanda item jika sprite masih dummy.")]
    [SerializeField] private Color dummyColor = Color.gray;

    [Header("Dimensi Grid")]
    [Tooltip("Dimensi item dalam grid (X = Kolom/Lebar, Y = Baris/Tinggi). Default 1x1.")]
    [SerializeField] private Vector2Int gridSize = Vector2Int.one;

    [Header("Visual Drop di Battlefield")]
    [Tooltip("Sprite saat item jatuh sebagai loot di arena pertarungan.")]
    [SerializeField] private Sprite worldDropSprite;

    [Header("Parameter Auto-Combat (Khusus Weapon)")]
    [Tooltip("Prefab proyektil atau VFX serangan yang akan ditembakkan benteng saat item ada di Active Slot.")]
    [SerializeField] private GameObject attackPrefab;
    [SerializeField] private float baseDamage = 10f;
    [SerializeField] private float attackInterval = 1.5f;
    [SerializeField] private float attackRange = 12f;

    [Header("Bonus Stats Player")]
    [Tooltip("Bonus pertahanan yang diberikan ke benteng/player saat item terpasang di Equipment.")]
    [SerializeField] private float bonusDefense = 0f;
    [Tooltip("Bonus HP maksimum yang ditambahkan saat item terpasang di Equipment.")]
    [SerializeField] private float bonusHealth = 0f;

    [Header("Consumable (Health Potion)")]
    [Tooltip("Jumlah HP Benteng yang dipulihkan saat item Consumable digunakan (klik 2x di Inventory).")]
    [SerializeField] private float healAmount = 0f;

    // Public Getters
    public string ItemID => itemID;
    public string ItemName => itemName;
    public string Description => description;
    public ItemTier Tier => tier;
    public ItemCategory Category => category;
    public ItemRarity Rarity => rarity;
    public Sprite Icon => icon;
    public Color DummyColor => dummyColor;
    public Sprite WorldDropSprite => worldDropSprite != null ? worldDropSprite : icon;
    public Vector2Int GridSize => gridSize;
    public GameObject AttackPrefab => attackPrefab;
    public float BaseDamage => baseDamage;
    public float AttackInterval => attackInterval;
    public float AttackRange => attackRange;
    public float BonusDefense => bonusDefense;
    public float BonusHealth => bonusHealth;
    public float HealAmount => healAmount;
    public bool IsConsumable => category == ItemCategory.Consumable || healAmount > 0f;
}
