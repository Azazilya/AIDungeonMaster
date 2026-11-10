using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [Header("Referensi VFX Serangan")]
    [Tooltip("Prefab partikel serangan (tarik Assets/VFX/ParticlesAttack ke sini).")]
    [SerializeField] private GameObject particlesAttackPrefab;

    [Tooltip("Titik awal proyektil partikel keluar. Jika kosong, otomatis memakai posisi Player.")]
    [SerializeField] private Transform firePoint;

    [Header("Pengaturan Serangan")]
    [Tooltip("Interval serangan player (default 1 detik sesuai permintaan).")]
    [SerializeField] private float attackInterval = 1.0f;

    [Tooltip("Damage per serangan (default 5 agar musuh HP 10 mati dalam 2x hit).")]
    [SerializeField] private float attackDamage = 5.0f;

    [Tooltip("Kecepatan terbang partikel menuju musuh.")]
    [SerializeField] private float projectileSpeed = 14.0f;

    [Tooltip("Jarak jangkauan deteksi musuh.")]
    [SerializeField] private float attackRange = 25.0f;

    [Tooltip("Tag musuh yang dicari.")]
    [SerializeField] private string targetTag = "Enemy";

    private Coroutine attackRoutine;

    private void Start()
    {
        if (firePoint == null)
        {
            firePoint = transform;
        }

        attackRoutine = StartCoroutine(AttackLoopRoutine());
    }

    private IEnumerator AttackLoopRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(attackInterval);

            EnemyController nearestEnemy = FindNearestEnemy();
            if (nearestEnemy != null)
            {
                SpawnAttackParticle(nearestEnemy);
            }
        }
    }

    /// <summary>
    /// Mencari musuh terdekat yang memiliki tag "Enemy" (dengan fallback ke EnemyController.AllEnemies).
    /// </summary>
    public EnemyController FindNearestEnemy()
    {
        Vector3 playerPos = firePoint != null ? firePoint.position : transform.position;
        EnemyController closestEnemy = null;
        float shortestDistance = float.MaxValue;

        // 1. Prioritas utama: cari berdasarkan tag "Enemy"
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

                float dist = Vector2.Distance(playerPos, enemy.transform.position);
                if (dist <= attackRange && dist < shortestDistance)
                {
                    shortestDistance = dist;
                    closestEnemy = enemy;
                }
            }
        }
        catch (System.Exception)
        {
            // Tag belum dibuat di Unity editor, lewati dan gunakan fallback
        }

        // 2. Fallback: jika pencarian tag kosong, gunakan registry EnemyController.AllEnemies
        if (closestEnemy == null)
        {
            foreach (EnemyController enemy in EnemyController.AllEnemies)
            {
                if (enemy == null || enemy.CurrentState == EnemyState.Dead || enemy.CurrentHealth <= 0f)
                {
                    continue;
                }

                float dist = Vector2.Distance(playerPos, enemy.transform.position);
                if (dist <= attackRange && dist < shortestDistance)
                {
                    shortestDistance = dist;
                    closestEnemy = enemy;
                }
            }
        }

        return closestEnemy;
    }

    private void SpawnAttackParticle(EnemyController targetEnemy)
    {
        if (particlesAttackPrefab == null)
        {
            Debug.LogWarning("[PlayerAttack] Prefab ParticlesAttack belum di-assign di Inspector!");
            return;
        }

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
        GameObject projectileObj = Instantiate(particlesAttackPrefab, spawnPos, Quaternion.identity);

        // Pasang komponen AttackProjectile pada VFX instan
        AttackProjectile projectile = projectileObj.GetComponent<AttackProjectile>();
        if (projectile == null)
        {
            projectile = projectileObj.AddComponent<AttackProjectile>();
        }

        // Arahkan terbang menuju musuh terdekat dengan damage 5
        projectile.Initialize(targetEnemy, projectileSpeed, attackDamage);

        Debug.Log($"[PlayerAttack] Menembakkan ParticlesAttack ke {targetEnemy.gameObject.name} (Jarak: {Vector2.Distance(spawnPos, targetEnemy.transform.position):F1}m)");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 pos = firePoint != null ? firePoint.position : transform.position;
        Gizmos.DrawWireSphere(pos, attackRange);
    }
}

