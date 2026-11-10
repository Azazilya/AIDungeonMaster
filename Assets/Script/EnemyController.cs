using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyState
{
    Walking,
    Attacking,
    Dead
}

[RequireComponent(typeof(Collider2D))]
public class EnemyController : MonoBehaviour
{
    // Registry statis seluruh musuh yang aktif di arena
    public static readonly List<EnemyController> AllEnemies = new List<EnemyController>();

    [Header("Movement")]
    [Tooltip("Kecepatan gerak musuh.")]
    [SerializeField] private float moveSpeed = 2f;
    [Tooltip("Target yang dituju (misal: Benteng / Target / GateDungeon).")]
    [SerializeField] private Transform target;
    [Tooltip("Jarak henti sebelum mulai menyerang.")]
    [SerializeField] private float attackRange = 0.5f;

    [Header("Stats")]
    [Tooltip("HP musuh. Diset ke 10 agar mati dalam 2x hit (damage player 5).")]
    [SerializeField] private float maxHealth = 10f;
    [Tooltip("Damage yang diberikan ke benteng per hit.")]
    [SerializeField] private float attackDamage = 5f;
    [SerializeField] private float attackInterval = 1.5f;

    [Header("Visual Feedback")]
    [SerializeField] private Color hitColor = Color.white;
    [SerializeField] private float hitFlashDuration = 0.1f;

    [Header("Loot Drop System")]
    [Tooltip("Loot Table untuk mengatur peluang drop dan tier item.")]
    [SerializeField] private LootTable lootTable;
    [Tooltip("Prefab objek loot di world (LootItem). Jika kosong, otomatis membuat objek dinamis.")]
    [SerializeField] private GameObject lootItemPrefab;
    [Tooltip("Peluang drop cadangan jika LootTable tidak diisi (0 = tidak pernah, 1 = selalu drop).")]
    [Range(0f, 1f)]
    [SerializeField] private float fallbackDropChance = 0.75f;
    [Tooltip("Daftar item cadangan yang bisa di-drop jika LootTable kosong.")]
    [SerializeField] private List<ItemData> fallbackDropList = new List<ItemData>();

    private float currentHealth;
    private EnemyState currentState = EnemyState.Walking;
    private float nextAttackTime = 0f;
    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private Collider2D col;
    private CastleHealth targetCastleHealth;

    // Titik henti diagonal di area Target biru
    private Vector3 destinationPoint;
    private bool destinationCalculated = false;

    // Events untuk integrasi dengan WaveSpawner & UI
    public event Action<EnemyController> OnDeath;
    public event Action<float, float> OnHealthChanged; // (currentHealth, maxHealth)

    public EnemyState CurrentState => currentState;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public Vector3 DestinationPoint => destinationPoint;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }

        col = GetComponent<Collider2D>();
    }

    private void OnEnable()
    {
        if (!AllEnemies.Contains(this))
        {
            AllEnemies.Add(this);
        }
    }

    private void OnDisable()
    {
        AllEnemies.Remove(this);
    }

    private void Start()
    {
        currentHealth = maxHealth;
        currentState = EnemyState.Walking;

        // Jika target belum diset oleh Spawner, cari otomatis berdasarkan nama "Target"
        if (target == null)
        {
            GameObject foundTarget = GameObject.Find("Target");
            if (foundTarget != null)
            {
                target = foundTarget.transform;
            }
        }

        UpdateTargetHealthReference();
        CalculateTargetDestination();
    }

    private void UpdateTargetHealthReference()
    {
        if (target != null)
        {
            targetCastleHealth = target.GetComponent<CastleHealth>();
            if (targetCastleHealth == null)
            {
                targetCastleHealth = target.GetComponentInParent<CastleHealth>();
            }
        }

        if (targetCastleHealth == null)
        {
            targetCastleHealth = CastleHealth.Instance;
        }
    }

    /// <summary>
    /// Inisialisasi target gerakan dan scaling stat untuk Regular, Mini Boss, Boss, atau World Boss.
    /// </summary>
    public void Initialize(Transform targetTransform, float healthMultiplier = 1f, float speedMultiplier = 1f, float damageMultiplier = 1f, float scaleMultiplier = 1f, Color? tintColor = null)
    {
        target = targetTransform;
        maxHealth *= healthMultiplier;
        currentHealth = maxHealth;
        moveSpeed *= speedMultiplier;
        attackDamage *= damageMultiplier;

        if (scaleMultiplier != 1f)
        {
            transform.localScale *= scaleMultiplier;
        }

        if (tintColor.HasValue)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                originalColor = tintColor.Value;
                spriteRenderer.color = originalColor;
            }
        }

        UpdateTargetHealthReference();
        CalculateTargetDestination();
    }

    /// <summary>
    /// Menghitung koordinat target secara presisi pada batas sprite bar biru (Target).
    /// Musuh akan bergerak diagonal ("nyerong") dan mendarat PAS di area Target biru.
    /// </summary>
    public void CalculateTargetDestination()
    {
        if (target == null)
        {
            destinationPoint = transform.position + Vector3.left * 15f;
            destinationCalculated = true;
            return;
        }

        Vector3 targetCenter = target.position;
        float stopX = targetCenter.x;
        float destY = targetCenter.y;

        // Cek SpriteRenderer pada target biru untuk mendapatkan batas ketinggian (bounds)
        SpriteRenderer targetSr = target.GetComponent<SpriteRenderer>();
        if (targetSr != null)
        {
            Bounds bounds = targetSr.bounds;

            // Berhenti tepat di tepi kanan target biru
            stopX = bounds.max.x + (attackRange * 0.5f);

            // Batasi sumbu Y agar PAS berada di dalam rentang ketinggian bar biru
            float padding = Mathf.Min(0.25f, bounds.extents.y * 0.2f);
            float minY = bounds.min.y + padding;
            float maxY = bounds.max.y - padding;

            // Clamp koordinat Y dari titik spawn musuh ke dalam rentang bar biru
            destY = Mathf.Clamp(transform.position.y, minY, maxY);
        }
        else
        {
            stopX = targetCenter.x + attackRange;
            destY = targetCenter.y;
        }

        destinationPoint = new Vector3(stopX, destY, transform.position.z);
        destinationCalculated = true;
    }

    private void Update()
    {
        if (currentState == EnemyState.Dead) return;

        if (!destinationCalculated)
        {
            CalculateTargetDestination();
        }

        // Hitung jarak ke titik tujuan (2D: X dan Y)
        float distanceToDestination = Vector2.Distance(transform.position, destinationPoint);

        if (distanceToDestination > 0.05f)
        {
            currentState = EnemyState.Walking;
            // Bergerak secara diagonal ("nyerong") menuju titik target yang presisi di bar biru
            transform.position = Vector3.MoveTowards(transform.position, destinationPoint, moveSpeed * Time.deltaTime);
        }
        else
        {
            // Sudah sampai PAS DI TARGET
            currentState = EnemyState.Attacking;
            HandleAttack();
        }
    }

    private void HandleAttack()
    {
        if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackInterval;
            ExecuteAttack();
        }
    }

    private void ExecuteAttack()
    {
        if (targetCastleHealth == null)
        {
            UpdateTargetHealthReference();
        }

        if (targetCastleHealth != null)
        {
            targetCastleHealth.TakeDamage(attackDamage);
            Debug.Log($"[Enemy] {gameObject.name} menyerang benteng! Damage: {attackDamage}");
        }
        else
        {
            Debug.LogWarning($"[Enemy] {gameObject.name} menyerang tapi CastleHealth tidak ditemukan!");
        }
    }

    public void TakeDamage(float amount)
    {
        if (currentState == EnemyState.Dead) return;

        currentHealth -= amount;
        Debug.Log($"[Enemy] {gameObject.name} terkena hit! Damage: {amount} | Sisa HP: {currentHealth}/{maxHealth}");
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        StartCoroutine(FlashWhiteRoutine());

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private IEnumerator FlashWhiteRoutine()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = hitColor;
            yield return new WaitForSeconds(hitFlashDuration);
            spriteRenderer.color = originalColor;
        }
    }

    public void Die()
    {
        if (currentState == EnemyState.Dead) return;

        currentState = EnemyState.Dead;
        currentHealth = 0f;

        if (col != null) col.enabled = false;

        // Jatuhkan loot di titik kematian musuh
        TrySpawnLootDrop();

        // Beritahu WaveSpawner bahwa musuh ini telah dikalahkan
        OnDeath?.Invoke(this);

        // Hapus dari list AllEnemies
        AllEnemies.Remove(this);

        // Hancurkan game object
        Destroy(gameObject);
    }

    private void TrySpawnLootDrop()
    {
        ItemData dropItem = null;

        if (lootTable != null)
        {
            dropItem = lootTable.RollDrop();
        }
        else if (fallbackDropList != null && fallbackDropList.Count > 0)
        {
            if (UnityEngine.Random.value <= fallbackDropChance)
            {
                dropItem = fallbackDropList[UnityEngine.Random.Range(0, fallbackDropList.Count)];
            }
        }

        if (dropItem != null)
        {
            SpawnLootItemInWorld(dropItem);
        }
    }

    private void SpawnLootItemInWorld(ItemData item)
    {
        GameObject lootObj = null;

        // Cek pengaman ketat: jika lootItemPrefab berisi prefab Enemy, jangan dipakai!
        bool isInvalidPrefab = lootItemPrefab != null && (lootItemPrefab.GetComponent<EnemyController>() != null || lootItemPrefab.name.Contains("Enemy"));

        if (lootItemPrefab != null && !isInvalidPrefab)
        {
            lootObj = Instantiate(lootItemPrefab, transform.position, Quaternion.identity);
        }
        else
        {
            // Dynamic fallback: buat objek loot murni
            lootObj = new GameObject($"Loot_{item.ItemName}", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(LootItem));
            lootObj.transform.position = transform.position;
            lootObj.transform.localScale = new Vector3(0.6f, 0.6f, 1f);

            CircleCollider2D circle = lootObj.GetComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.5f;
        }

        LootItem loot = lootObj.GetComponent<LootItem>();
        if (loot == null)
        {
            loot = lootObj.AddComponent<LootItem>();
        }

        loot.Initialize(item);
        Debug.Log($"[EnemyController] {gameObject.name} menjatuhkan loot: {item.ItemName}!");
    }

    private void OnDestroy()
    {
        AllEnemies.Remove(this);

        if (currentState != EnemyState.Dead)
        {
            OnDeath?.Invoke(this);
        }
    }

    // Fitur Debug: Klik musuh di Scene/Game View untuk langsung mengalahkannya saat testing
    private void OnMouseDown()
    {
        // 1. Abaikan klik jika kursor berada di atas elemen UI Canvas
        if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        // 2. Abaikan klik jika PanelInventory sedang terbuka di layar
        if (InventoryGridManager.Instance != null && InventoryGridManager.Instance.IsInventoryOpen)
        {
            return;
        }

        TakeDamage(maxHealth);
    }

    private void OnDrawGizmosSelected()
    {
        if (destinationCalculated)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, destinationPoint);
            Gizmos.DrawWireSphere(destinationPoint, 0.2f);
        }
    }
}
