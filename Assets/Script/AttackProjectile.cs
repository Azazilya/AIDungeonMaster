using UnityEngine;

/// <summary>
/// Proyektil serangan dinamis:
/// - Jika tidak ada item di Crafting (serangan dasar Player): tampil bola energi putih/hijau bawaan ParticlesAttack.
/// - Jika ada item terpasang di Crafting (Batu, Ranting, Kristal, Belati, Pedang Melayang, Sabit Kematian, dll):
///   visual peluru otomatis berubah menjadi sprite item tersebut lengkap dengan gaya terbang (putar / bidik / parabola),
///   trail berwarna khas, aura Tier 2/3, serta efek impact spesial saat mengenai musuh (darah, pecahan kristal,
///   serpihan batu/kayu/tulang, percikan logam, ledakan arkana) & audio material!
/// </summary>
public class AttackProjectile : MonoBehaviour
{
    [Header("Parameter Proyektil")]
    [SerializeField] private float speed = 14f;
    [SerializeField] private float damage = 5f;
    [SerializeField] private float hitRadius = 0.50f;
    [SerializeField] private float maxLifetime = 4f;
    [Range(0f, 1f)]
    [SerializeField] private float critChance = 0.15f;
    [SerializeField] private float critMultiplier = 1.5f;

    [Header("Pengaturan Layer Visual (Selalu di Depan)")]
    [SerializeField] private int projectileSortingOrder = 25;
    [SerializeField] private float fixedZDepth = -1f;

    private static Material sharedTrailMaterial;

    private Transform targetTransform;
    private EnemyController targetEnemy;
    private Vector3 startPosition;
    private Vector3 lastKnownPosition;
    private Vector3 currentLinearPos;
    private float totalFlightDist = 1f;
    private float traveledDist = 0f;
    private Vector2 lastFlightDirection = Vector2.right;

    private bool hasHit = false;
    private ParticleSystem particleSystemComp;
    private TrailRenderer trailRenderer;

    // Visual peluru sesuai ItemData yang dipasang di Crafting
    private ItemData sourceItem;
    private ProjectileVisualProfile visualProfile;
    private Transform itemVisualRoot;
    private SpriteRenderer itemSpriteRenderer;
    private SpriteRenderer auraSpriteRenderer;
    private float currentSpinAngle = 0f;

    private void Awake()
    {
        particleSystemComp = GetComponent<ParticleSystem>();
        trailRenderer = GetComponent<TrailRenderer>();
        visualProfile = WeaponProjectileCatalog.GetDefaultProfile();
        ApplyForegroundRenderingOrder();
    }

    private void Start()
    {
        ApplyForegroundRenderingOrder();
        Destroy(gameObject, maxLifetime);
    }

    /// <summary>
    /// Memastikan proyektil, sprite item, aura, partikel, dan trail selalu dirender di PALING DEPAN
    /// agar tidak pernah tertutup background, benteng, gerbang, atau semak depan.
    /// </summary>
    private void ApplyForegroundRenderingOrder()
    {
        Vector3 pos = transform.position;
        pos.z = fixedZDepth;
        transform.position = pos;

        Renderer[] allRenderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in allRenderers)
        {
            if (r == null) continue;
            if (r == auraSpriteRenderer)
            {
                r.sortingOrder = projectileSortingOrder - 1;
            }
            else if (r == trailRenderer)
            {
                r.sortingOrder = projectileSortingOrder - 2;
            }
            else
            {
                r.sortingOrder = projectileSortingOrder;
            }
        }
    }

    /// <summary>
    /// Overload lama untuk kompatibilitas mundur (serangan dasar tanpa ItemData).
    /// </summary>
    public void Initialize(EnemyController enemy, float projectileSpeed, float projectileDamage)
    {
        Initialize(enemy, projectileSpeed, projectileDamage, null);
    }

    /// <summary>
    /// Inisialisasi proyektil dengan target musuh, kecepatan, damage, dan ItemData sumber untuk membentuk
    /// tampilan peluru & efek impact sesuai item yang dipasang di Crafting!
    /// </summary>
    public void Initialize(EnemyController enemy, float projectileSpeed, float projectileDamage, ItemData weaponItem)
    {
        sourceItem = weaponItem;
        visualProfile = WeaponProjectileCatalog.GetProfile(weaponItem);

        startPosition = new Vector3(transform.position.x, transform.position.y, fixedZDepth);
        currentLinearPos = startPosition;

        targetEnemy = enemy;
        if (enemy != null)
        {
            targetTransform = enemy.transform;
            lastKnownPosition = new Vector3(targetTransform.position.x, targetTransform.position.y, fixedZDepth);
        }
        else
        {
            lastKnownPosition = startPosition + Vector3.right * 8f;
        }

        totalFlightDist = Mathf.Max(0.5f, Vector2.Distance(startPosition, lastKnownPosition));
        traveledDist = 0f;
        speed = projectileSpeed * visualProfile.SpeedMultiplier;
        damage = projectileDamage;

        Vector2 initDir = (lastKnownPosition - startPosition);
        if (initDir.sqrMagnitude > 0.001f)
        {
            lastFlightDirection = initDir.normalized;
        }

        ConfigureItemVisuals(weaponItem);
        ApplyForegroundRenderingOrder();
    }

    private void ConfigureItemVisuals(ItemData item)
    {
        if (item == null || visualProfile.FlightStyle == ProjectileFlightStyle.DefaultOrb)
        {
            // Mode Serangan Dasar (tanpa senjata di Crafting): tetap pakai ParticlesAttack putih/glowing!
            return;
        }

        // Matikan bola putih ParticlesAttack bawaan agar sprite Batu / Ranting / Pedang / Kristal tampil murni & jernih!
        ParticleSystem[] allPs = GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < allPs.Length; i++)
        {
            if (allPs[i] != null)
            {
                allPs[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var psRend = allPs[i].GetComponent<ParticleSystemRenderer>();
                if (psRend != null) psRend.enabled = false;
            }
        }

        // Buat child visual sprite item
        GameObject visualGo = new GameObject("ItemBulletSprite");
        visualGo.transform.SetParent(transform, false);
        visualGo.transform.localPosition = Vector3.zero;
        itemVisualRoot = visualGo.transform;

        itemSpriteRenderer = visualGo.AddComponent<SpriteRenderer>();
        Sprite bulletSprite = item.Icon != null ? item.Icon : item.WorldDropSprite;
        if (bulletSprite != null)
        {
            itemSpriteRenderer.sprite = bulletSprite;
            itemSpriteRenderer.color = Color.white;

            // Normalisasi ukuran sprite secara presisi (mengatasi perbedaan resolusi 128px vs 512px)
            float maxDim = Mathf.Max(bulletSprite.bounds.size.x, bulletSprite.bounds.size.y);
            float normalizedScale = visualProfile.TargetWorldSize / Mathf.Max(0.01f, maxDim);
            itemVisualRoot.localScale = Vector3.one * normalizedScale;
        }
        else
        {
            itemSpriteRenderer.sprite = ProjectileImpactVFX.GetSoftGlowSprite();
            itemSpriteRenderer.color = visualProfile.PrimaryColor;
            itemVisualRoot.localScale = Vector3.one * visualProfile.TargetWorldSize;
        }
        itemSpriteRenderer.sortingOrder = projectileSortingOrder;

        // Aura bercahaya di belakang item untuk Kristal, Sihir, & Senjata Tier 2/3!
        if (visualProfile.HasAuraGlow)
        {
            GameObject auraGo = new GameObject("ItemBulletAura");
            auraGo.transform.SetParent(transform, false);
            auraGo.transform.localPosition = Vector3.zero;
            auraGo.transform.localScale = Vector3.one * (visualProfile.TargetWorldSize * 1.45f);

            auraSpriteRenderer = auraGo.AddComponent<SpriteRenderer>();
            auraSpriteRenderer.sprite = ProjectileImpactVFX.GetSoftGlowSprite();
            Color aCol = visualProfile.PrimaryColor;
            aCol.a = item.Tier == ItemTier.Tier3 ? 0.55f : 0.38f;
            auraSpriteRenderer.color = aCol;
            auraSpriteRenderer.sortingOrder = projectileSortingOrder - 1;
        }

        // Trail meluncur dinamis sesuai tema material / elemen item
        if (trailRenderer == null)
        {
            trailRenderer = gameObject.AddComponent<TrailRenderer>();
        }
        ConfigureTrailRenderer();

        // Set rotasi awal
        float baseAngle = Mathf.Atan2(lastFlightDirection.y, lastFlightDirection.x) * Mathf.Rad2Deg;
        if (visualProfile.FlightStyle == ProjectileFlightStyle.AimedDirect)
        {
            itemVisualRoot.localRotation = Quaternion.Euler(0f, 0f, baseAngle + visualProfile.SpriteAngleOffset);
        }
        else
        {
            currentSpinAngle = Random.Range(0f, 360f);
            itemVisualRoot.localRotation = Quaternion.Euler(0f, 0f, currentSpinAngle);
        }
    }

    private void ConfigureTrailRenderer()
    {
        if (trailRenderer == null) return;

        if (sharedTrailMaterial == null)
        {
            Shader sh = Shader.Find("Sprites/Default");
            if (sh != null) sharedTrailMaterial = new Material(sh);
        }

        if (sharedTrailMaterial != null)
        {
            trailRenderer.sharedMaterial = sharedTrailMaterial;
        }

        trailRenderer.time = visualProfile.TrailTime;
        trailRenderer.minVertexDistance = 0.06f;
        trailRenderer.startWidth = visualProfile.TrailWidth;
        trailRenderer.endWidth = 0.01f;
        trailRenderer.sortingOrder = projectileSortingOrder - 2;
        trailRenderer.Clear();

        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(visualProfile.PrimaryColor, 0f),
                new GradientColorKey(visualProfile.SecondaryColor, 0.55f),
                new GradientColorKey(visualProfile.SecondaryColor, 1f)
            },
            new[]
            {
                new GradientAlphaKey(visualProfile.HasAuraGlow ? 0.78f : 0.45f, 0f),
                new GradientAlphaKey(0.28f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        trailRenderer.colorGradient = grad;
    }

    private void Update()
    {
        if (hasHit) return;

        // Perbarui posisi target hidup
        if (targetTransform != null && targetEnemy != null && targetEnemy.CurrentState != EnemyState.Dead)
        {
            lastKnownPosition = new Vector3(targetTransform.position.x, targetTransform.position.y, fixedZDepth);
        }

        Vector3 prevWorldPos = transform.position;
        float step = speed * Time.deltaTime;
        currentLinearPos = Vector3.MoveTowards(currentLinearPos, lastKnownPosition, step);
        currentLinearPos.z = fixedZDepth;
        traveledDist += step;

        // Hitung lengkungan parabola lembut untuk item lempar (Batu, Ranting, Palu, Perisai)
        float progress = Mathf.Clamp01(traveledDist / Mathf.Max(0.5f, totalFlightDist));
        float arcOffsetY = visualProfile.ArcHeight > 0.01f
            ? Mathf.Sin(progress * Mathf.PI) * visualProfile.ArcHeight
            : 0f;

        Vector3 nextWorldPos = new Vector3(currentLinearPos.x, currentLinearPos.y + arcOffsetY, fixedZDepth);
        transform.position = nextWorldPos;

        Vector3 delta = nextWorldPos - prevWorldPos;
        if (delta.sqrMagnitude > 0.00001f)
        {
            lastFlightDirection = new Vector2(delta.x, delta.y).normalized;
        }

        // Update orientasi visual peluru
        if (itemVisualRoot != null)
        {
            if (visualProfile.FlightStyle == ProjectileFlightStyle.Spinning)
            {
                currentSpinAngle -= visualProfile.SpinSpeed * Time.deltaTime;
                itemVisualRoot.localRotation = Quaternion.Euler(0f, 0f, currentSpinAngle);
            }
            else if (visualProfile.FlightStyle == ProjectileFlightStyle.AimedDirect)
            {
                float angle = Mathf.Atan2(lastFlightDirection.y, lastFlightDirection.x) * Mathf.Rad2Deg;
                itemVisualRoot.localRotation = Quaternion.Euler(0f, 0f, angle + visualProfile.SpriteAngleOffset);
            }

            if (auraSpriteRenderer != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 18f) * 0.12f;
                auraSpriteRenderer.transform.localScale = Vector3.one * (visualProfile.TargetWorldSize * 1.45f * pulse);
            }
        }
        else if (delta.sqrMagnitude > 0.00001f)
        {
            // Mode DefaultOrb bawaan
            float angle = Mathf.Atan2(lastFlightDirection.y, lastFlightDirection.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        // Cek tumbukan dengan target
        if (Vector2.Distance(currentLinearPos, lastKnownPosition) <= hitRadius)
        {
            OnHit();
        }
    }

    private void OnHit()
    {
        if (hasHit) return;
        hasHit = true;

        bool isCrit = false;
        Vector3 impactPos = transform.position;

        // Berikan damage (dengan peluang Crit 15% = 1.5x damage) pada musuh jika masih hidup
        if (targetEnemy != null && targetEnemy.CurrentState != EnemyState.Dead)
        {
            impactPos = targetEnemy.transform.position;
            isCrit = damage >= 4f && Random.value <= critChance;
            float finalDamage = isCrit ? Mathf.Round(damage * critMultiplier) : damage;
            targetEnemy.TakeDamage(finalDamage, isCrit);
        }

        // 1. Munculkan Efek Visual Impact Spesial Sesuai Jenis Item (Darah, Pecahan Kristal, Serpihan Batu/Kayu, dll!)
        ProjectileImpactVFX.SpawnImpact(impactPos, lastFlightDirection, visualProfile, isCrit);

        // 2. Micro Camera Shake tipis untuk senjata berat Tier 2/3
        if (visualProfile.HitShakeIntensity > 0.005f)
        {
            CombatVisualFeedback.TriggerCameraShake(
                isCrit ? visualProfile.HitShakeIntensity * 1.45f : visualProfile.HitShakeIntensity,
                0.10f);
        }

        // 3. Putar Audio Impact Material & Crit dengan Stereo Panning berdasarkan posisi X!
        AudioManager.Instance?.PlayWeaponHitSFX(visualProfile.HitSound, isCrit, impactPos.x);

        // 4. Sembunyikan sprite & aura peluru seketika agar trail sempat memudar halus
        if (itemSpriteRenderer != null) itemSpriteRenderer.enabled = false;
        if (auraSpriteRenderer != null) auraSpriteRenderer.enabled = false;

        if (particleSystemComp != null)
        {
            particleSystemComp.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        if (trailRenderer != null)
        {
            trailRenderer.emitting = false;
            trailRenderer.autodestruct = true;
        }

        Destroy(gameObject, 0.28f);
    }
}
