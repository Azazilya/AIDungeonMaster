using UnityEngine;

public enum ItemCategory
{
    Material,   // Bahan baku (Kayu, Batu, Besi, Mana Crystal, dll)
    Weapon,     // Senjata aktif (Balok Keras, Ketapel, Magic Wand, Flying Sword, dll)
    Relic       // Item pasif / boss drops
}

public enum ItemRarity
{
    Common,
    Uncommon,
    Rare
}

[CreateAssetMenu(fileName = "NewItemData", menuName = "Master's Stash/Data/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Identitas Item")]
    [SerializeField] private string itemID;
    [SerializeField] private string itemName;
    [TextArea(2, 4)]
    [SerializeField] private string description;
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

    // Public Getters
    public string ItemID => itemID;
    public string ItemName => itemName;
    public string Description => description;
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
}
