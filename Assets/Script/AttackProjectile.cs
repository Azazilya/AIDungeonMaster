using UnityEngine;

public class AttackProjectile : MonoBehaviour
{
    [Header("Parameter Proyektil")]
    [SerializeField] private float speed = 14f;
    [SerializeField] private float damage = 5f;
    [SerializeField] private float hitRadius = 0.4f;
    [SerializeField] private float maxLifetime = 4f;

    private Transform targetTransform;
    private EnemyController targetEnemy;
    private Vector3 lastKnownPosition;
    private bool hasHit = false;
    private ParticleSystem particleSystemComp;
    private TrailRenderer trailRenderer;

    private void Awake()
    {
        particleSystemComp = GetComponent<ParticleSystem>();
        trailRenderer = GetComponent<TrailRenderer>();
    }

    private void Start()
    {
        // Timeout pengaman agar proyektil tidak bocor jika tidak mengenai target
        Destroy(gameObject, maxLifetime);
    }

    /// <summary>
    /// Inisialisasi proyektil dengan target musuh, kecepatan, dan besaran damage.
    /// </summary>
    public void Initialize(EnemyController enemy, float projectileSpeed, float projectileDamage)
    {
        targetEnemy = enemy;
        if (enemy != null)
        {
            targetTransform = enemy.transform;
            lastKnownPosition = targetTransform.position;
        }

        speed = projectileSpeed;
        damage = projectileDamage;
    }

    private void Update()
    {
        if (hasHit) return;

        // Ambil posisi target yang dituju
        if (targetTransform != null && targetEnemy != null && targetEnemy.CurrentState != EnemyState.Dead)
        {
            lastKnownPosition = targetTransform.position;
        }

        // Rotasikan proyektil menghadap arah gerakan
        Vector3 direction = (lastKnownPosition - transform.position).normalized;
        if (direction != Vector3.zero)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }

        // Terbang menuju posisi target
        transform.position = Vector3.MoveTowards(transform.position, lastKnownPosition, speed * Time.deltaTime);

        // Cek jika sudah mencapai target
        if (Vector2.Distance(transform.position, lastKnownPosition) <= hitRadius)
        {
            OnHit();
        }
    }

    private void OnHit()
    {
        if (hasHit) return;
        hasHit = true;

        // Berikan damage pada musuh jika masih hidup
        if (targetEnemy != null && targetEnemy.CurrentState != EnemyState.Dead)
        {
            targetEnemy.TakeDamage(damage);
        }

        // Matikan emisi partikel dan trail agar fade out halus
        if (particleSystemComp != null)
        {
            particleSystemComp.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        if (trailRenderer != null)
        {
            trailRenderer.autodestruct = true;
        }

        // Hancurkan objek setelah efek partikel selesai memudar
        Destroy(gameObject, 0.35f);
    }
}

