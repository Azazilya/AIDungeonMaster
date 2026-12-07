using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public enum EnemyState
{
    Walking,
    Attacking,
    Dead
}

[RequireComponent(typeof(Collider2D))]
public class EnemyController : MonoBehaviour, IPointerClickHandler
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
    [SerializeField] private float fallbackDropChance = 0.22f;
    [Tooltip("Daftar item cadangan yang bisa di-drop jika LootTable kosong.")]
    [SerializeField] private List<ItemData> fallbackDropList = new List<ItemData>();

    [Header("Debug / Testing")]
    [Tooltip("Jika false (default), klik musuh TIDAK lagi instant-kill agar combat murni taktis berbasis crafting.")]
    [SerializeField] private bool allowDebugOneTapKill = false;

    // Pity counter anti-RNG kering: jika 4 musuh mati tanpa drop, musuh ke-5 dijamin drop 1 item
    private static int consecutiveNoDropKills = 0;
    private const int PityDropThreshold = 4;
    private bool isBossUnit = false;
    private EnemyArchetype enemyArchetype = EnemyArchetype.Melee;
    private GameObject focusReticleObj;
    private float clickPulseTimer = 0f;
    private Vector3 capturedBaseScale = Vector3.one;
    private bool baseScaleCaptured = false;
    private float lastClickProcessedTime = -1f;

    // Status Stun & Knockback (Gargoyle Breath Active Skill)
    private float stunTimer = 0f;
    private float knockbackTimer = 0f;
    private float knockbackDuration = 0.25f;
    private Vector3 knockbackStartPos;
    private Vector3 knockbackEndPos;
    private GameObject stunAuraObj;
    private static readonly Color ColStunTint = new Color(0.86f, 0.52f, 1f, 1f);

    public bool IsStunned => stunTimer > 0f;

    private float currentHealth;
    private EnemyState currentState = EnemyState.Walking;
    private float nextAttackTime = 0f;
    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private Collider2D col;
    private CastleHealth targetCastleHealth;
    private EnemyHealthBar healthBar;

    // Titik henti diagonal di area Target biru
    private Vector3 destinationPoint;
    private bool destinationCalculated = false;

    // Events untuk integrasi dengan WaveSpawner, UI, & EnemyAnimationController
    public event Action<EnemyController> OnDeath;
    public event Action<float, float> OnHealthChanged; // (currentHealth, maxHealth)
    public event Action OnAttackExecuted;

    public EnemyState CurrentState => currentState;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float MoveSpeed => moveSpeed;
    public float AttackRange => attackRange;
    public Transform GateTarget => target;
    public Vector3 DestinationPoint => destinationPoint;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
        }
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
            UpdateDepthSortingOrder();
        }

        DetectArchetypeFromName();
        col = GetComponent<Collider2D>();
    }

    private void DetectArchetypeFromName()
    {
        string n = gameObject.name.ToLowerInvariant();
        if (n.Contains("rogue")) enemyArchetype = EnemyArchetype.Rogue;
        else if (n.Contains("mage")) enemyArchetype = EnemyArchetype.Mage;
        else enemyArchetype = EnemyArchetype.Melee;
    }

    /// <summary>
    /// Menerapkan statistik dari ScriptableObject EnemyData (Mage, Rogue, Melee) ke musuh ini.
    /// </summary>
    public void ApplyEnemyData(EnemyData data)
    {
        if (data == null) return;

        enemyArchetype = data.Archetype;
        maxHealth = data.MaxHealth;
        currentHealth = maxHealth;
        moveSpeed = data.MoveSpeed;
        attackDamage = data.AttackDamage;
        attackInterval = data.AttackInterval;
        attackRange = data.AttackRange;
        fallbackDropChance = data.DropChance;

        if (data.LootTable != null)
        {
            lootTable = data.LootTable;
        }
    }

    private void UpdateDepthSortingOrder()
    {
        // Musuh selalu di depan Background (-1) & Gate (1), tetapi SELALU di BELAKANG Foreground FG (16-17), Loot (20), & Bullet (25)
        int order = Mathf.Clamp(7 + Mathf.RoundToInt((-1.2f - transform.position.y) * 2f), 6, 14);
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = order;
        }
        // Sinkronkan juga semua child SpriteRenderer (untuk rig animasi multi-part / VisualPivot)
        var childRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < childRenderers.Length; i++)
        {
            if (childRenderers[i] != null && childRenderers[i] != spriteRenderer)
            {
                childRenderers[i].sortingOrder = order;
            }
        }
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
        EnsureHealthBar();
    }

    private void EnsureHealthBar()
    {
        if (healthBar == null)
        {
            healthBar = GetComponent<EnemyHealthBar>();
            if (healthBar == null)
            {
                healthBar = gameObject.AddComponent<EnemyHealthBar>();
            }
            healthBar.Initialize(this, isBossUnit);
        }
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
        capturedBaseScale = transform.localScale;
        baseScaleCaptured = true;

        if (tintColor.HasValue)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
            if (spriteRenderer != null)
            {
                originalColor = tintColor.Value;
                spriteRenderer.color = originalColor;
            }
        }

        EnemyAnimationController animCtrl = GetComponent<EnemyAnimationController>();
        if (animCtrl != null)
        {
            animCtrl.SetGateTarget(targetTransform);
        }

        UpdateTargetHealthReference();
        CalculateTargetDestination();
        EnsureHealthBar();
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

        // Proses Knockback dorongan mundur (misal dari Gargoyle Breath)
        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.deltaTime;
            float p = 1f - Mathf.Clamp01(knockbackTimer / Mathf.Max(0.01f, knockbackDuration));
            float easeOut = 1f - (1f - p) * (1f - p);
            Vector3 nextPos = Vector3.Lerp(knockbackStartPos, knockbackEndPos, easeOut);
            nextPos.z = 0f;
            transform.position = nextPos;
            UpdateDepthSortingOrder();
            UpdateStunVisuals();
            UpdateClickFeedbackVisuals();
            CheckDirectPointerClickFallback();
            return;
        }

        // Proses Stun (musuh terhenti & tidak bisa menyerang gerbang)
        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            UpdateStunVisuals();
            if (stunTimer <= 0f)
            {
                ClearStunVisuals();
            }
            UpdateClickFeedbackVisuals();
            CheckDirectPointerClickFallback();
            return;
        }

        // Hitung jarak ke titik tujuan (2D: X dan Y)
        float distanceToDestination = Vector2.Distance(transform.position, destinationPoint);

        if (distanceToDestination > 0.05f)
        {
            currentState = EnemyState.Walking;
            // Bergerak secara diagonal ("nyerong") menuju titik target di depan gerbang
            Vector3 nextPos = Vector3.MoveTowards(transform.position, destinationPoint, moveSpeed * Time.deltaTime);
            nextPos.z = 0f;
            transform.position = nextPos;
            UpdateDepthSortingOrder();
        }
        else
        {
            // Sudah sampai PAS DI TARGET
            currentState = EnemyState.Attacking;
            HandleAttack();
        }

        UpdateClickFeedbackVisuals();
        CheckDirectPointerClickFallback();
    }

    private void UpdateClickFeedbackVisuals()
    {
        if (focusReticleObj != null && focusReticleObj.activeSelf)
        {
            focusReticleObj.transform.Rotate(0f, 0f, -65f * Time.unscaledDeltaTime);
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 7f) * 0.08f;
            focusReticleObj.transform.localScale = Vector3.one * (1.25f * pulse);
        }

        if (clickPulseTimer > 0f)
        {
            clickPulseTimer -= Time.unscaledDeltaTime;
            if (!baseScaleCaptured)
            {
                capturedBaseScale = transform.localScale;
                baseScaleCaptured = true;
            }
            float t = Mathf.Clamp01(clickPulseTimer / 0.14f);
            transform.localScale = capturedBaseScale * (1f + Mathf.Sin(t * Mathf.PI) * 0.10f);
            if (clickPulseTimer <= 0f)
            {
                transform.localScale = capturedBaseScale;
            }
        }
    }

    public void SetFocusReticleVisible(bool visible)
    {
        if (!visible)
        {
            if (focusReticleObj != null) focusReticleObj.SetActive(false);
            return;
        }

        if (focusReticleObj == null)
        {
            focusReticleObj = new GameObject("TargetFocusReticle");
            focusReticleObj.transform.SetParent(transform, false);
            focusReticleObj.transform.localPosition = new Vector3(0f, 0f, -0.2f);
            SpriteRenderer sr = focusReticleObj.AddComponent<SpriteRenderer>();
            sr.sprite = ProjectileImpactVFX.GetTargetReticleSprite();
            sr.color = isBossUnit ? new Color(1f, 0.78f, 0.18f, 0.92f) : new Color(0.96f, 0.18f, 0.22f, 0.90f);
            sr.sortingOrder = 15;
        }
        focusReticleObj.SetActive(true);
    }

    /// <summary>
    /// Memberikan efek Stun, dorongan mundur (Knockback), dan damage api (dipakai oleh Active Skill Gargoyle Breath).
    /// Boss memiliki resistensi bobot alami namun tetap terhenti & terdorong mundur dengan gagah!
    /// </summary>
    public void ApplyStunAndKnockback(float duration, float pushDistanceX, float flameDamage)
    {
        if (currentState == EnemyState.Dead) return;

        float effStun = isBossUnit ? duration * 0.65f : duration;
        float effPush = isBossUnit ? pushDistanceX * 0.45f : pushDistanceX;

        stunTimer = Mathf.Max(stunTimer, effStun);
        knockbackStartPos = transform.position;
        float clampedTargetX = Mathf.Min(9.2f, transform.position.x + effPush);
        knockbackEndPos = new Vector3(clampedTargetX, transform.position.y, 0f);
        knockbackDuration = 0.26f;
        knockbackTimer = knockbackDuration;

        // Tunda serangan gerbang berikutnya sampai stun benar-benar berakhir
        nextAttackTime = Mathf.Max(nextAttackTime, Time.time + effStun + 0.35f);

        EnsureStunVisuals();

        if (flameDamage > 0f)
        {
            TakeDamage(flameDamage, isCrit: false);
        }
    }

    private void EnsureStunVisuals()
    {
        if (stunAuraObj == null)
        {
            stunAuraObj = new GameObject("GargoyleStunHalo");
            stunAuraObj.transform.SetParent(transform, false);
            stunAuraObj.transform.localPosition = new Vector3(0f, 0.95f, -0.25f);
            SpriteRenderer sr = stunAuraObj.AddComponent<SpriteRenderer>();
            sr.sprite = ProjectileImpactVFX.GetRingSprite();
            sr.color = new Color(0.78f, 0.28f, 1f, 0.95f);
            sr.sortingOrder = 26;
        }
        stunAuraObj.SetActive(true);
    }

    private void UpdateStunVisuals()
    {
        if (stunAuraObj != null && stunAuraObj.activeSelf)
        {
            stunAuraObj.transform.Rotate(0f, 0f, 180f * Time.deltaTime);
            float pulse = 0.72f + Mathf.Sin(Time.time * 14f) * 0.16f;
            stunAuraObj.transform.localScale = new Vector3(pulse, pulse * 0.48f, 1f);
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.Lerp(originalColor, ColStunTint, 0.45f + 0.25f * Mathf.Sin(Time.time * 16f));
        }
    }

    private void ClearStunVisuals()
    {
        if (stunAuraObj != null) stunAuraObj.SetActive(false);
        if (spriteRenderer != null) spriteRenderer.color = originalColor;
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
            OnAttackExecuted?.Invoke();
            targetCastleHealth.TakeDamage(attackDamage);

            // Micro Camera Shake + Gate Hit Red Vignette Flash (skala sesuai bobot kelas musuh!)
            if (isBossUnit)
            {
                bool isHugeBoss = gameObject.name.Contains("WORLDBOSS") || (gameObject.name.Contains("_BOSS") && !gameObject.name.Contains("MINIBOSS"));
                CombatVisualFeedback.TriggerCameraShake(isHugeBoss ? 0.34f : 0.21f, isHugeBoss ? 0.38f : 0.26f);
                CombatVisualFeedback.TriggerGateHitFlash(isHugeBoss ? 0.60f : 0.46f);
            }
            else
            {
                CombatVisualFeedback.TriggerCameraShake(0.07f, 0.12f);
                CombatVisualFeedback.TriggerGateHitFlash(0.32f);
            }

            Debug.Log($"[Enemy] {gameObject.name} menyerang benteng! Damage: {attackDamage}");
        }
        else
        {
            Debug.LogWarning($"[Enemy] {gameObject.name} menyerang tapi CastleHealth tidak ditemukan!");
        }
    }

    public void TakeDamage(float amount, bool isCrit = false)
    {
        if (currentState == EnemyState.Dead) return;

        currentHealth -= amount;
        Debug.Log($"[Enemy] {gameObject.name} terkena hit! Damage: {amount}{(isCrit ? " [CRIT!]" : "")} | Sisa HP: {currentHealth}/{maxHealth}");
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        EnsureHealthBar();
        if (healthBar != null)
        {
            healthBar.RefreshHealth(currentHealth, maxHealth);
        }

        // Munculkan Floating Damage Number / Crit Pop-up
        CombatVisualFeedback.SpawnDamageNumber(transform.position, amount, isCrit);
        if (isCrit && isBossUnit)
        {
            CombatVisualFeedback.TriggerCameraShake(0.06f, 0.08f);
        }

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
        SetFocusReticleVisible(false);
        PlayerAttack.ClearLockedTargetIfMatches(this);

        // Efek suara & debu bayangan saat musuh tumbang!
        AudioManager.Instance?.PlayEnemyDeathSFX(isBossUnit, transform.position.x);
        ProjectileImpactVFX.SpawnDeathPuff(transform.position, isBossUnit);

        // Jatuhkan loot di titik kematian musuh
        TrySpawnLootDrop();

        // Beritahu WaveSpawner & Boss HP Bar bahwa musuh ini telah dikalahkan
        CombatVisualFeedback.UnregisterBoss(this);
        OnDeath?.Invoke(this);

        // Hapus dari list AllEnemies
        AllEnemies.Remove(this);

        // Hancurkan game object
        Destroy(gameObject);
    }

    public void SetBossUnit(bool boss, float healthOverride = 0f)
    {
        isBossUnit = boss;
        if (healthOverride > 0f)
        {
            maxHealth = healthOverride;
            currentHealth = maxHealth;
        }

        if (boss)
        {
            CombatVisualFeedback.RegisterBoss(this);
        }

        EnsureHealthBar();
        if (healthBar != null)
        {
            healthBar.SetBossStyle(boss);
            healthBar.RefreshHealth(currentHealth, maxHealth, instant: true);
        }
    }

    public static void ResetDropPityCounter()
    {
        consecutiveNoDropKills = 0;
    }

    private void TrySpawnLootDrop()
    {
        ItemData dropItem = null;
        bool forceGuaranteedDrop = isBossUnit || consecutiveNoDropKills >= PityDropThreshold;

        if (lootTable != null)
        {
            dropItem = lootTable.RollDrop();
            if (dropItem == null && forceGuaranteedDrop)
            {
                // Paksa drop dari daftar common/fallback jika pity tercapai atau musuh adalah Boss
                for (int attempt = 0; attempt < 25 && dropItem == null; attempt++)
                {
                    dropItem = lootTable.RollDrop();
                }
            }
        }

        if (dropItem == null && fallbackDropList != null && fallbackDropList.Count > 0)
        {
            if (forceGuaranteedDrop || UnityEngine.Random.value <= fallbackDropChance)
            {
                dropItem = fallbackDropList[UnityEngine.Random.Range(0, fallbackDropList.Count)];
            }
        }

        bool spawnedMaterial = false;
        if (dropItem != null)
        {
            consecutiveNoDropKills = 0;
            SpawnLootItemInWorld(dropItem, Vector3.zero);
            spawnedMaterial = true;
        }
        else
        {
            consecutiveNoDropKills++;
        }

        // Roll Health Potion secara independen (Heavy 1%, Minor 5%, Small 10%)
        if (lootTable != null)
        {
            ItemData potionDrop = lootTable.RollPotionDrop();
            if (potionDrop != null)
            {
                Vector3 offset = spawnedMaterial ? new Vector3(0.55f, 0.25f, 0f) : Vector3.zero;
                SpawnLootItemInWorld(potionDrop, offset);
            }
        }
    }

    private void SpawnLootItemInWorld(ItemData item, Vector3 positionOffset)
    {
        GameObject lootObj = null;
        Vector3 spawnPos = transform.position + positionOffset;

        // Cek pengaman ketat: jika lootItemPrefab berisi prefab Enemy, jangan dipakai!
        bool isInvalidPrefab = lootItemPrefab != null && (lootItemPrefab.GetComponent<EnemyController>() != null || lootItemPrefab.name.Contains("Enemy"));

        if (lootItemPrefab != null && !isInvalidPrefab)
        {
            lootObj = Instantiate(lootItemPrefab, spawnPos, Quaternion.identity);
        }
        else
        {
            // Dynamic fallback: buat objek loot murni
            lootObj = new GameObject($"Loot_{item.ItemName}", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(LootItem));
            lootObj.transform.position = spawnPos;
            lootObj.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

            CircleCollider2D circle = lootObj.GetComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.8f;
        }

        LootItem loot = lootObj.GetComponent<LootItem>();
        if (loot == null)
        {
            loot = lootObj.AddComponent<LootItem>();
        }

        loot.Initialize(item);
        AudioManager.Instance?.PlayLootDropSFX(spawnPos.x);
        Debug.Log($"[EnemyController] {gameObject.name} menjatuhkan loot: {item.ItemName}!");
    }

    private void OnDestroy()
    {
        CombatVisualFeedback.UnregisterBoss(this);
        AllEnemies.Remove(this);

        if (currentState != EnemyState.Dead)
        {
            OnDeath?.Invoke(this);
        }
    }

    /// <summary>
    /// Interaksi klik/tap musuh (kompatibel penuh PC Mouse & Android Touchscreen — New Input System + Legacy):
    /// Mengunci musuh ini sebagai Target Prioritas serangan Dungeon Master + memainkan SFX khas kelas musuh
    /// (Melee / Rogue / Mage / Boss) + efek visual target ripple!
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData != null && eventData.button != PointerEventData.InputButton.Left && eventData.pointerId < 0) return;
        HandleEnemyClicked(eventData != null ? (Vector2?)eventData.position : null);
    }

    private void OnMouseDown()
    {
        HandleEnemyClicked(null);
    }

    private static readonly List<RaycastResult> UiRaycastBuffer = new List<RaycastResult>();

    private static bool IsScreenPointOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        PointerEventData ped = new PointerEventData(EventSystem.current) { position = screenPos };
        UiRaycastBuffer.Clear();
        EventSystem.current.RaycastAll(ped, UiRaycastBuffer);
        for (int i = 0; i < UiRaycastBuffer.Count; i++)
        {
            if (UiRaycastBuffer[i].module is UnityEngine.UI.GraphicRaycaster)
            {
                return true;
            }
        }
        return false;
    }

    private void CheckDirectPointerClickFallback()
    {
        if (currentState == EnemyState.Dead || Time.timeScale <= 0.001f) return;

        bool clickedThisFrame = false;
        bool isTouchInput = false;
        Vector2 screenPos = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            clickedThisFrame = true;
            screenPos = Mouse.current.position.ReadValue();
        }
        else if (Touchscreen.current != null)
        {
            if (Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                clickedThisFrame = true;
                isTouchInput = true;
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
            }
            else
            {
                var touches = Touchscreen.current.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    if (touches[i].press.wasPressedThisFrame)
                    {
                        clickedThisFrame = true;
                        isTouchInput = true;
                        screenPos = touches[i].position.ReadValue();
                        break;
                    }
                }
            }
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            clickedThisFrame = true;
            isTouchInput = true;
            screenPos = Input.GetTouch(0).position;
        }
        else if (Input.GetMouseButtonDown(0))
        {
            clickedThisFrame = true;
            screenPos = Input.mousePosition;
        }
#endif
        if (!clickedThisFrame) return;
        if (IsScreenPointOverUI(screenPos)) return;
        if (InventoryGridManager.Instance != null && InventoryGridManager.Instance.IsInventoryOpen) return;

        Camera mainCam = Camera.main;
        if (mainCam == null) return;
        Vector2 pointerWorld = mainCam.ScreenToWorldPoint(screenPos);

        // Prioritaskan klik/tap LootItem jika ada loot di posisi sentuhan/kursor!
        float checkRadius = isTouchInput ? 0.30f : 0.06f;
        Collider2D[] hits = Physics2D.OverlapCircleAll(pointerWorld, checkRadius);
        bool hitSelf = false;
        foreach (var h in hits)
        {
            if (h == null) continue;
            if (h.GetComponent<LootItem>() != null) return;
            if (h == col) hitSelf = true;
        }

        if (hitSelf)
        {
            HandleEnemyClicked(screenPos);
        }
    }

    private void HandleEnemyClicked(Vector2? explicitScreenPos = null)
    {
        if (currentState == EnemyState.Dead) return;
        if (Time.unscaledTime - lastClickProcessedTime < 0.06f) return;
        lastClickProcessedTime = Time.unscaledTime;

        Vector2 screenPos;
        bool hasScreenPos = explicitScreenPos.HasValue;
        if (hasScreenPos)
        {
            screenPos = explicitScreenPos.Value;
        }
        else
        {
            screenPos = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                hasScreenPos = true;
            }
            else if (Mouse.current != null)
            {
                screenPos = Mouse.current.position.ReadValue();
                hasScreenPos = true;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0)
            {
                screenPos = Input.GetTouch(0).position;
                hasScreenPos = true;
            }
            else
            {
                screenPos = Input.mousePosition;
                hasScreenPos = true;
            }
#endif
        }

        // 1. Abaikan klik/tap jika berada di atas elemen UI Canvas
        if (hasScreenPos && IsScreenPointOverUI(screenPos))
        {
            return;
        }
        if (!hasScreenPos && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        // 2. Abaikan klik jika PanelInventory sedang terbuka di layar
        if (InventoryGridManager.Instance != null && InventoryGridManager.Instance.IsInventoryOpen)
        {
            return;
        }

        // 3. Prioritaskan klik/tap loot jika ada loot di titik sentuhan/kursor
        Camera mainCam = Camera.main;
        if (mainCam != null && hasScreenPos)
        {
            Vector2 pointerWorld = mainCam.ScreenToWorldPoint(screenPos);
            Collider2D[] hits = Physics2D.OverlapCircleAll(pointerWorld, 0.25f);
            foreach (var hit in hits)
            {
                if (hit != null && hit.GetComponent<LootItem>() != null)
                {
                    return; // Pemain sedang mencoba mengklik/tap loot!
                }
            }
        }

        // 4. Kunci target prioritas + SFX khas kelas musuh + visual ripple!
        PlayerAttack.SetLockedTarget(this);
        AudioManager.Instance?.PlayEnemyClickSFX(enemyArchetype, isBossUnit, transform.position.x);
        Color rippleCol = isBossUnit
            ? new Color(1f, 0.78f, 0.22f, 0.95f)
            : (enemyArchetype == EnemyArchetype.Mage ? new Color(0.75f, 0.36f, 1f, 0.9f) : new Color(0.95f, 0.22f, 0.26f, 0.9f));
        ProjectileImpactVFX.SpawnEnemyClickRipple(transform.position, rippleCol);

        if (!baseScaleCaptured)
        {
            capturedBaseScale = transform.localScale;
            baseScaleCaptured = true;
        }
        clickPulseTimer = 0.14f;

        if (allowDebugOneTapKill)
        {
            TakeDamage(maxHealth);
        }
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
