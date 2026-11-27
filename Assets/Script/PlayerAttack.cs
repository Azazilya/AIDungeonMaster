using System.Collections.Generic;
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    public static PlayerAttack Instance { get; private set; }

    [Header("ScriptableObject Tracking Stats")]
    [Tooltip("Asset PlayerStatsData untuk membaca base damage & attack speed aktif.")]
    [SerializeField] private PlayerStatsSO statsData;

    [Header("Referensi VFX Serangan")]
    [Tooltip("Prefab partikel serangan dasar (tarik Assets/VFX/ParticlesAttack ke sini).")]
    [SerializeField] private GameObject particlesAttackPrefab;

    [Tooltip("Titik awal proyektil partikel keluar. Jika kosong, otomatis memakai posisi Player.")]
    [SerializeField] private Transform firePoint;

    [Header("Pengaturan Serangan Dasar Player")]
    [Tooltip("Interval serangan dasar jika tidak ada senjata di slot Crafting.")]
    [SerializeField] private float attackInterval = 1.0f;

    [Tooltip("Damage per serangan dasar player (default 1 sesuai base stats).")]
    [SerializeField] private float attackDamage = 1.0f;

    [Tooltip("Kecepatan terbang partikel menuju musuh.")]
    [SerializeField] private float projectileSpeed = 14.0f;

    [Tooltip("Jarak jangkauan deteksi musuh.")]
    [SerializeField] private float attackRange = 25.0f;

    [Tooltip("Tag musuh yang dicari.")]
    [SerializeField] private string targetTag = "Enemy";

    // Dictionary untuk melacak cooldown masing-masing senjata yang terpasang di Crafting Grid
    private readonly Dictionary<int, float> weaponCooldownTimers = new Dictionary<int, float>();
    private float baseAttackTimer = 0f;

    // Target fokus prioritas saat pemain mengklik musuh tertentu di arena!
    private static EnemyController lockedTargetEnemy;

    public static EnemyController LockedTargetEnemy => lockedTargetEnemy;

    public static void SetLockedTarget(EnemyController enemy)
    {
        if (lockedTargetEnemy == enemy) return;

        EnemyController previous = lockedTargetEnemy;
        lockedTargetEnemy = enemy;

        if (previous != null) previous.SetFocusReticleVisible(false);
        if (lockedTargetEnemy != null) lockedTargetEnemy.SetFocusReticleVisible(true);
    }

    public static void ClearLockedTargetIfMatches(EnemyController enemy)
    {
        if (lockedTargetEnemy == enemy)
        {
            lockedTargetEnemy = null;
        }
    }

    private void Awake()
    {
        Instance = this;
        lockedTargetEnemy = null;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        lockedTargetEnemy = null;
    }

    private void Start()
    {
        if (firePoint == null)
        {
            firePoint = transform;
        }

        if (statsData == null && PlayerStatsManager.Instance != null)
        {
            statsData = PlayerStatsManager.Instance.StatsData;
        }
    }

    private void Update()
    {
        if (statsData == null && PlayerStatsManager.Instance != null)
        {
            statsData = PlayerStatsManager.Instance.StatsData;
        }

        // Bersihkan target terkunci jika musuh sudah mati / terhapus
        if (lockedTargetEnemy != null && (lockedTargetEnemy.CurrentState == EnemyState.Dead || lockedTargetEnemy.CurrentHealth <= 0f))
        {
            lockedTargetEnemy.SetFocusReticleVisible(false);
            lockedTargetEnemy = null;
        }

        // Ambil daftar senjata/item aktif yang terpasang di area Crafting / Weapon Grid
        List<GridSlotUI> craftSlots = InventoryGridManager.Instance != null ? InventoryGridManager.Instance.CraftingSlots : null;
        bool hasEquippedWeapon = false;
        bool appliedBaseDamageBonus = false;

        if (craftSlots != null && craftSlots.Count > 0)
        {
            for (int i = 0; i < craftSlots.Count; i++)
            {
                GridSlotUI slot = craftSlots[i];
                if (slot != null && !slot.IsEmpty && slot.ItemInSlot != null && !slot.ItemInSlot.IsBeingDestroyed && slot.ItemInSlot.CurrentItemData != null)
                {
                    ItemData weapon = slot.ItemInSlot.CurrentItemData;
                    if (!weapon.IsConsumable && (weapon.Category == ItemCategory.Weapon || weapon.BaseDamage > 0))
                    {
                        hasEquippedWeapon = true;
                        // Tambahkan Base Damage Player (1) ke slot senjata aktif pertama agar total output pas dengan Total Damage Stats
                        float extraBaseDmg = !appliedBaseDamageBonus ? (statsData != null ? statsData.BaseDamage : attackDamage) : 0f;
                        appliedBaseDamageBonus = true;
                        ProcessWeaponAttack(slot.SlotIndex, weapon, extraBaseDmg);
                    }
                }
            }
        }

        // Jika tidak ada item aktif sama sekali di crafting, jalankan serangan default player (peluru bola putih)
        if (!hasEquippedWeapon)
        {
            baseAttackTimer += Time.deltaTime;
            float atkSpeed = statsData != null ? statsData.TotalAttackSpeed : (PlayerStatsManager.Instance != null ? PlayerStatsManager.Instance.TotalAttackSpeed : 1f);
            float currentInterval = atkSpeed > 0.05f ? (1f / atkSpeed) : attackInterval;
            float currentDmg = statsData != null ? statsData.TotalDamage : (PlayerStatsManager.Instance != null ? PlayerStatsManager.Instance.TotalDamage : attackDamage);

            if (baseAttackTimer >= currentInterval)
            {
                baseAttackTimer = 0f;
                EnemyController target = FindPriorityTarget(attackRange);
                if (target != null)
                {
                    SpawnAttackParticle(target, currentDmg, null);
                }
            }
        }
    }

    /// <summary>
    /// Memproses loop serangan untuk masing-masing item/senjata yang aktif di slot crafting.
    /// </summary>
    private void ProcessWeaponAttack(int slotId, ItemData weapon, float extraBaseDamage)
    {
        if (!weaponCooldownTimers.ContainsKey(slotId))
        {
            weaponCooldownTimers[slotId] = 0f;
        }

        weaponCooldownTimers[slotId] += Time.deltaTime;

        float interval = weapon.AttackInterval > 0f ? weapon.AttackInterval : attackInterval;
        float range = weapon.AttackRange > 0f ? Mathf.Max(weapon.AttackRange, attackRange) : attackRange;
        float damage = (weapon.BaseDamage > 0f ? weapon.BaseDamage : attackDamage) + extraBaseDamage;

        if (weaponCooldownTimers[slotId] >= interval)
        {
            weaponCooldownTimers[slotId] = 0f;

            EnemyController target = FindPriorityTarget(range);
            if (target != null)
            {
                SpawnAttackParticle(target, damage, weapon);
            }
        }
    }

    /// <summary>
    /// Memprioritaskan musuh yang sedang diklik/dikunci pemain; jika tidak ada, cari musuh terdekat.
    /// </summary>
    public EnemyController FindPriorityTarget(float maxRange)
    {
        Vector3 playerPos = firePoint != null ? firePoint.position : transform.position;
        if (lockedTargetEnemy != null && lockedTargetEnemy.CurrentState != EnemyState.Dead && lockedTargetEnemy.CurrentHealth > 0f)
        {
            if (Vector2.Distance(playerPos, lockedTargetEnemy.transform.position) <= maxRange)
            {
                return lockedTargetEnemy;
            }
        }

        return FindNearestEnemy(maxRange);
    }

    /// <summary>
    /// Mencari musuh terdekat yang masih hidup dalam jangkauan jarak tertentu.
    /// </summary>
    public EnemyController FindNearestEnemy(float maxRange)
    {
        Vector3 playerPos = firePoint != null ? firePoint.position : transform.position;
        EnemyController closestEnemy = null;
        float shortestDistance = float.MaxValue;

        try
        {
            GameObject[] taggedEnemies = GameObject.FindGameObjectsWithTag(targetTag);
            foreach (GameObject obj in taggedEnemies)
            {
                if (obj == null) continue;

                EnemyController enemy = obj.GetComponent<EnemyController>();
                if (enemy == null || enemy.CurrentState == EnemyState.Dead || enemy.CurrentHealth <= 0f)
                {
                    continue;
                }

                float dist = Vector2.Distance(playerPos, obj.transform.position);
                if (dist <= maxRange && dist < shortestDistance)
                {
                    shortestDistance = dist;
                    closestEnemy = enemy;
                }
            }
        }
        catch (System.Exception) { }

        if (closestEnemy == null)
        {
            foreach (EnemyController enemy in EnemyController.AllEnemies)
            {
                if (enemy == null || enemy.CurrentState == EnemyState.Dead || enemy.CurrentHealth <= 0f)
                {
                    continue;
                }

                float dist = Vector2.Distance(playerPos, enemy.transform.position);
                if (dist <= maxRange && dist < shortestDistance)
                {
                    shortestDistance = dist;
                    closestEnemy = enemy;
                }
            }
        }

        return closestEnemy;
    }

    private void SpawnAttackParticle(EnemyController targetEnemy, float dmg, ItemData weapon)
    {
        GameObject prefabToUse = (weapon != null && weapon.AttackPrefab != null) ? weapon.AttackPrefab : particlesAttackPrefab;
        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
        // Kunci Z di -1 agar selalu di depan seluruh latar & musuh
        spawnPos.z = -1f;

        GameObject projectileObj;
        if (prefabToUse != null)
        {
            projectileObj = Instantiate(prefabToUse, spawnPos, Quaternion.identity);
        }
        else
        {
            projectileObj = new GameObject(weapon != null ? $"Bullet_{weapon.ItemName}" : "Bullet_Base");
            projectileObj.transform.position = spawnPos;
        }

        AttackProjectile projectile = projectileObj.GetComponent<AttackProjectile>();
        if (projectile == null)
        {
            projectile = projectileObj.AddComponent<AttackProjectile>();
        }

        projectile.Initialize(targetEnemy, projectileSpeed, dmg, weapon);

        // Mainkan suara luncuran khas sesuai jenis senjata / material!
        ProjectileVisualProfile profile = WeaponProjectileCatalog.GetProfile(weapon);
        AudioManager.Instance?.PlayWeaponShootSFX(profile.ShootSound, spawnPos.x);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 pos = firePoint != null ? firePoint.position : transform.position;
        Gizmos.DrawWireSphere(pos, attackRange);
    }
}
