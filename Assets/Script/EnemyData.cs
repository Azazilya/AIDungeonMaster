using UnityEngine;

public enum EnemyArchetype
{
    Melee,
    Rogue,
    Mage,
    Boss
}

[CreateAssetMenu(fileName = "NewEnemyData", menuName = "Master's Stash/Data/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Identitas Musuh")]
    [SerializeField] private string enemyName;
    [SerializeField] private EnemyArchetype archetype = EnemyArchetype.Melee;
    [SerializeField] private GameObject prefab;
    [SerializeField] private Sprite icon;

    [Header("Stat Tempur Dasar")]
    [SerializeField] private float maxHealth = 15f;
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float attackDamage = 5f;
    [SerializeField] private float attackInterval = 1.5f;
    [SerializeField] private float attackRange = 0.8f;

    [Header("Loot Drop")]
    [SerializeField] private LootTable lootTable;
    [Range(0f, 1f)]
    [SerializeField] private float dropChance = 0.15f;

    public string EnemyName => enemyName;
    public EnemyArchetype Archetype => archetype;
    public GameObject Prefab => prefab;
    public Sprite Icon => icon;
    public float MaxHealth => maxHealth;
    public float MoveSpeed => moveSpeed;
    public float AttackDamage => attackDamage;
    public float AttackInterval => attackInterval;
    public float AttackRange => attackRange;
    public LootTable LootTable => lootTable;
    public float DropChance => dropChance;
}
