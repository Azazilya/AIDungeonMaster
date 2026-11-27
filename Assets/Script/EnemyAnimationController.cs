using UnityEngine;

/// <summary>
/// Komponen modular pengontrol animasi 2D 60 FPS (Walking & Attack) untuk seluruh prefab musuh
/// (Enemy Melee, Enemy Mage, Enemy Rogue, Mini Boss, Boss, dan World Boss).
///
/// Arsitektur terpisah:
/// - Logika deteksi jarak ke Gate & pemilihan state berjalan di script ini.
/// - Pergerakan kurva 60 FPS & transisi state diatur sepenuhnya oleh Animator Controller (.controller)
///   dan Animation Clips (.anim) di Unity tanpa bergantung pada sprite sheet / rig tertentu.
/// </summary>
public class EnemyAnimationController : MonoBehaviour
{
    [Header("Referensi Modular")]
    [Tooltip("Animator yang mengendalikan klip Walking & Attack 60 FPS (disarankan pada child VisualPivot).")]
    [SerializeField] private Animator enemyAnimator;

    [Tooltip("Referensi opsional ke EnemyController. Jika kosong, akan dicari otomatis di GameObject ini.")]
    [SerializeField] private EnemyController enemyController;

    [Tooltip("Target Gate yang dituju (opsional jika sudah diset di EnemyController).")]
    [SerializeField] private Transform gateTarget;

    [Header("Pengaturan Deteksi & Tempo Animasi")]
    [Tooltip("Jarak serang cadangan ke Gate jika EnemyController tidak ditemukan.")]
    [SerializeField] private float fallbackAttackDistance = 1.0f;

    [Tooltip("Kecepatan putar dasar Animator (1.0 = normal). Sesuaikan untuk tempo tiap kelas musuh.")]
    [SerializeField] private float baseAnimationSpeed = 1.0f;

    [Tooltip("Skala kecepatan Walking terhadap MoveSpeed musuh (0 = kecepatan klip tetap).")]
    [SerializeField] private float walkSpeedScale = 1.0f;

    // Hash parameter Animator (lebih hemat performa daripada string setiap frame)
    private static readonly int HashIsWalking = Animator.StringToHash("IsWalking");
    private static readonly int HashIsAttacking = Animator.StringToHash("IsAttacking");
    private static readonly int HashAttackTrigger = Animator.StringToHash("Attack");
    private static readonly int HashMoveSpeed = Animator.StringToHash("MoveSpeed");

    private bool hasIsWalkingParam;
    private bool hasIsAttackingParam;
    private bool hasAttackTriggerParam;
    private bool hasMoveSpeedParam;

    private bool lastIsAttacking = false;
    private bool isInitialized = false;

    public Animator EnemyAnimator => enemyAnimator;

    private void Awake()
    {
        ResolveReferences();
        CacheAnimatorParameters();
    }

    private void OnEnable()
    {
        ResolveReferences();
        CacheAnimatorParameters();

        if (enemyController != null)
        {
            enemyController.OnAttackExecuted -= HandleAttackExecuted;
            enemyController.OnAttackExecuted += HandleAttackExecuted;
            enemyController.OnDeath -= HandleEnemyDeath;
            enemyController.OnDeath += HandleEnemyDeath;
        }
    }

    private void Start()
    {
        ResolveReferences();
        CacheAnimatorParameters();

        if (enemyAnimator != null)
        {
            enemyAnimator.speed = Mathf.Max(0.1f, baseAnimationSpeed);
            ApplyWalkingState();
        }
        isInitialized = true;
    }

    private void OnDisable()
    {
        if (enemyController != null)
        {
            enemyController.OnAttackExecuted -= HandleAttackExecuted;
            enemyController.OnDeath -= HandleEnemyDeath;
        }
    }

    private void Update()
    {
        // Pengaman ketat: hentikan pemrosesan jika Animator hilang atau musuh sudah mati
        if (enemyAnimator == null || !enemyAnimator.isActiveAndEnabled) return;
        if (enemyController != null && enemyController.CurrentState == EnemyState.Dead)
        {
            SetBoolSafe(HashIsWalking, hasIsWalkingParam, false);
            SetBoolSafe(HashIsAttacking, hasIsAttackingParam, false);
            return;
        }

        if (!isInitialized)
        {
            CacheAnimatorParameters();
            isInitialized = true;
        }

        bool shouldAttack = EvaluateInAttackRange();

        // Update kecepatan animasi Walking secara halus
        float speedFactor = walkSpeedScale > 0f ? Mathf.Clamp(baseAnimationSpeed * walkSpeedScale, 0.4f, 2.5f) : baseAnimationSpeed;
        SetFloatSafe(HashMoveSpeed, hasMoveSpeedParam, shouldAttack ? 0f : speedFactor);

        if (shouldAttack)
        {
            if (!lastIsAttacking)
            {
                ApplyAttackState(triggerSwing: true);
            }
        }
        else
        {
            if (lastIsAttacking)
            {
                ApplyWalkingState();
            }
            else
            {
                SetBoolSafe(HashIsWalking, hasIsWalkingParam, true);
                SetBoolSafe(HashIsAttacking, hasIsAttackingParam, false);
            }
        }
    }

    /// <summary>
    /// Menentukan apakah musuh sudah masuk jarak serang di dekat Gate.
    /// Memprioritaskan state akurat dari EnemyController, dengan fallback jarak langsung ke gateTarget.
    /// </summary>
    private bool EvaluateInAttackRange()
    {
        if (enemyController != null)
        {
            if (enemyController.CurrentState == EnemyState.Attacking)
            {
                return true;
            }
            if (enemyController.CurrentState == EnemyState.Walking)
            {
                return false;
            }
        }

        // Fallback mandiri jika digunakan tanpa EnemyController
        Transform targetRef = gateTarget != null ? gateTarget : (enemyController != null ? enemyController.GateTarget : null);
        if (targetRef == null) return false;

        float dist = Vector2.Distance(transform.position, targetRef.position);
        float range = enemyController != null ? enemyController.AttackRange : fallbackAttackDistance;
        return dist <= Mathf.Max(0.1f, range);
    }

    private void ApplyWalkingState()
    {
        lastIsAttacking = false;
        SetBoolSafe(HashIsAttacking, hasIsAttackingParam, false);
        SetBoolSafe(HashIsWalking, hasIsWalkingParam, true);
    }

    private void ApplyAttackState(bool triggerSwing)
    {
        lastIsAttacking = true;
        SetBoolSafe(HashIsWalking, hasIsWalkingParam, false);
        SetBoolSafe(HashIsAttacking, hasIsAttackingParam, true);

        if (triggerSwing && hasAttackTriggerParam && enemyAnimator != null)
        {
            enemyAnimator.SetTrigger(HashAttackTrigger);
        }
    }

    /// <summary>
    /// Dipanggil setiap kali EnemyController mengeksekusi pukulan ke Gate agar animasi Attack tersinkronisasi.
    /// </summary>
    private void HandleAttackExecuted()
    {
        if (enemyAnimator == null || !enemyAnimator.isActiveAndEnabled) return;
        if (enemyController != null && enemyController.CurrentState == EnemyState.Dead) return;

        ApplyAttackState(triggerSwing: true);
    }

    private void HandleEnemyDeath(EnemyController deadEnemy)
    {
        if (enemyAnimator == null) return;
        SetBoolSafe(HashIsWalking, hasIsWalkingParam, false);
        SetBoolSafe(HashIsAttacking, hasIsAttackingParam, false);
    }

    /// <summary>
    /// Memungkinkan assign target Gate secara dinamis saat spawn.
    /// </summary>
    public void SetGateTarget(Transform target)
    {
        gateTarget = target;
    }

    private void ResolveReferences()
    {
        if (enemyController == null)
        {
            enemyController = GetComponent<EnemyController>();
        }

        if (enemyAnimator == null)
        {
            // Cari Animator pada child VisualPivot terlebih dahulu, lalu pada root sendiri
            enemyAnimator = GetComponentInChildren<Animator>(true);
        }

        if (gateTarget == null && enemyController != null)
        {
            gateTarget = enemyController.GateTarget;
        }
    }

    private void CacheAnimatorParameters()
    {
        hasIsWalkingParam = false;
        hasIsAttackingParam = false;
        hasAttackTriggerParam = false;
        hasMoveSpeedParam = false;

        if (enemyAnimator == null || enemyAnimator.runtimeAnimatorController == null) return;

        AnimatorControllerParameter[] parameters = enemyAnimator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            int hash = parameters[i].nameHash;
            if (hash == HashIsWalking) hasIsWalkingParam = true;
            else if (hash == HashIsAttacking) hasIsAttackingParam = true;
            else if (hash == HashAttackTrigger) hasAttackTriggerParam = true;
            else if (hash == HashMoveSpeed) hasMoveSpeedParam = true;
        }
    }

    private void SetBoolSafe(int hash, bool exists, bool value)
    {
        if (exists && enemyAnimator != null && enemyAnimator.runtimeAnimatorController != null)
        {
            enemyAnimator.SetBool(hash, value);
        }
    }

    private void SetFloatSafe(int hash, bool exists, float value)
    {
        if (exists && enemyAnimator != null && enemyAnimator.runtimeAnimatorController != null)
        {
            enemyAnimator.SetFloat(hash, value);
        }
    }
}
