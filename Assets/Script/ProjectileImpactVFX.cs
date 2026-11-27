using System.Collections;
using UnityEngine;

/// <summary>
/// Sistem VFX Impact World-Space 2D untuk setiap jenis peluru item:
/// - BloodSlash / BloodPierce: Sayatan pedang menyala + semburan tetesan darah jatuh dengan gravitasi!
/// - CrystalShatter / ObsidianShatter: Kepingan prisma kristal terpecah berkeping-keping + kilatan bintang + shockwave ring!
/// - CrystalBloodSlash: Kombo brutal sayatan darah + pecahan kristal berkilau (Pedang Kristal & Tombak Aether)!
/// - ReaperSoulBlood: Tebasan sabit sabit merah-ungu raksasa + darah gelap + asap jiwa!
/// - StoneChip / WoodSplinter / MetalSpark / BoneShard / PaperTalisman / RuneEnergy / NecroCurse / ArcaneNova!
/// - Death Shadow Puff & Enemy Click Target Ripple!
/// Semua dirender di sortingOrder 26-29 agar selalu tajam di depan musuh & Foreground!
/// </summary>
public class ProjectileImpactVFX : MonoBehaviour
{
    private static ProjectileImpactVFX instance;

    private static Sprite softGlowSprite;
    private static Sprite ringSprite;
    private static Sprite bloodDropSprite;
    private static Sprite slashArcSprite;
    private static Sprite crystalShardSprite;
    private static Sprite rockChunkSprite;
    private static Sprite woodSplinterSprite;
    private static Sprite paperScrapSprite;
    private static Sprite sparkNeedleSprite;
    private static Sprite targetReticleSprite;

    private static readonly Color ColBloodBright = new Color(0.88f, 0.08f, 0.12f, 1f);
    private static readonly Color ColBloodDark = new Color(0.46f, 0.03f, 0.07f, 1f);
    private static readonly Color ColBloodSlashCore = new Color(1f, 0.84f, 0.84f, 1f);

    private static ProjectileImpactVFX EnsureInstance()
    {
        if (instance != null) return instance;
        GameObject go = new GameObject("#ProjectileImpactVFX");
        instance = go.AddComponent<ProjectileImpactVFX>();
        return instance;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public static void SpawnImpact(Vector3 worldPos, Vector2 flightDir, ProjectileVisualProfile profile, bool isCrit)
    {
        ProjectileImpactVFX mgr = EnsureInstance();
        if (mgr == null) return;

        Vector3 pos = new Vector3(worldPos.x, worldPos.y, -1.1f);
        Vector2 dir = flightDir.sqrMagnitude > 0.001f ? flightDir.normalized : Vector2.right;
        float scale = profile.EffectScale * (isCrit ? 1.32f : 1.0f);

        switch (profile.ImpactType)
        {
            case ProjectileImpactType.BloodSlash:
                mgr.PlayBloodSlashVFX(pos, dir, profile.PrimaryColor, scale, doubleSlash: scale >= 1.35f, isCrit);
                break;

            case ProjectileImpactType.BloodPierce:
                mgr.PlayBloodPierceVFX(pos, dir, profile.PrimaryColor, scale, isCrit);
                break;

            case ProjectileImpactType.CrystalShatter:
                mgr.PlayCrystalShatterVFX(pos, dir, profile.PrimaryColor, profile.SecondaryColor, scale, isCrit);
                break;

            case ProjectileImpactType.CrystalBloodSlash:
                mgr.PlayBloodSlashVFX(pos, dir, profile.SecondaryColor, scale * 0.95f, doubleSlash: scale >= 1.35f, isCrit);
                mgr.PlayCrystalShatterVFX(pos, dir, profile.PrimaryColor, Color.white, scale * 0.95f, isCrit);
                break;

            case ProjectileImpactType.ReaperSoulBlood:
                mgr.PlayReaperScytheVFX(pos, dir, profile.PrimaryColor, profile.SecondaryColor, scale, isCrit);
                break;

            case ProjectileImpactType.ObsidianShatter:
                mgr.PlayObsidianShatterVFX(pos, dir, profile.PrimaryColor, profile.SecondaryColor, scale, isCrit);
                break;

            case ProjectileImpactType.StoneChip:
                mgr.PlayDebrisBurstVFX(pos, dir, GetRockChunkSprite(), new Color(0.58f, 0.59f, 0.63f, 1f), new Color(0.36f, 0.37f, 0.40f, 1f), 9, scale, 4.8f, 11f, withDust: true);
                break;

            case ProjectileImpactType.WoodSplinter:
                mgr.PlayDebrisBurstVFX(pos, dir, GetWoodSplinterSprite(), new Color(0.64f, 0.42f, 0.22f, 1f), new Color(0.45f, 0.28f, 0.14f, 1f), 10, scale, 5.2f, 10f, withDust: true);
                break;

            case ProjectileImpactType.MetalSpark:
                mgr.PlayMetalSparkVFX(pos, dir, profile.PrimaryColor, profile.SecondaryColor, scale, isCrit);
                break;

            case ProjectileImpactType.BoneShard:
                mgr.PlayDebrisBurstVFX(pos, dir, GetWoodSplinterSprite(), new Color(0.95f, 0.91f, 0.80f, 1f), new Color(0.72f, 0.67f, 0.58f, 1f), 10, scale, 5.0f, 11f, withDust: true);
                break;

            case ProjectileImpactType.PaperTalisman:
                mgr.PlayPaperTalismanVFX(pos, dir, profile.PrimaryColor, profile.SecondaryColor, scale);
                break;

            case ProjectileImpactType.RuneEnergy:
                mgr.PlayArcaneBurstVFX(pos, profile.PrimaryColor, profile.SecondaryColor, scale, ringCount: 2, sparkCount: 12);
                break;

            case ProjectileImpactType.NecroCurse:
                mgr.PlayArcaneBurstVFX(pos, profile.PrimaryColor, profile.SecondaryColor, scale, ringCount: 2, sparkCount: 14);
                mgr.PlayDebrisBurstVFX(pos, dir, GetSoftGlowSprite(), profile.PrimaryColor, profile.SecondaryColor, 7, scale * 0.9f, 2.4f, -1.8f, withDust: false);
                break;

            case ProjectileImpactType.ArcaneNova:
                mgr.PlayArcaneBurstVFX(pos, profile.PrimaryColor, profile.SecondaryColor, scale * 1.15f, ringCount: 3, sparkCount: 20);
                break;

            default:
                mgr.PlayArcaneBurstVFX(pos, profile.PrimaryColor, profile.SecondaryColor, scale * 0.72f, ringCount: 1, sparkCount: 7);
                break;
        }

        // Tambahan kilatan bintang emas saat Critical Hit!
        if (isCrit)
        {
            mgr.StartCoroutine(mgr.AnimateExpandingRing(pos, new Color(1f, 0.85f, 0.25f, 0.92f), 0.18f, 1.35f * scale, 0.26f, 29));
        }
    }

    public static void SpawnDeathPuff(Vector3 worldPos, bool isBoss)
    {
        ProjectileImpactVFX mgr = EnsureInstance();
        if (mgr == null) return;

        Vector3 pos = new Vector3(worldPos.x, worldPos.y, -1.05f);
        float scale = isBoss ? 1.85f : 1.0f;
        int count = isBoss ? 22 : 11;

        Color smokeCol = isBoss ? new Color(0.55f, 0.10f, 0.24f, 0.88f) : new Color(0.16f, 0.12f, 0.22f, 0.85f);
        Color soulCol = isBoss ? new Color(1f, 0.78f, 0.24f, 0.95f) : new Color(0.68f, 0.34f, 0.96f, 0.85f);

        mgr.StartCoroutine(mgr.AnimateExpandingRing(pos, soulCol, 0.25f, 1.6f * scale, isBoss ? 0.45f : 0.28f, 26));
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float spd = Random.Range(0.9f, 3.2f) * scale;
            Vector2 vel = new Vector2(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd + 0.9f);
            Color c = (i % 3 == 0) ? soulCol : smokeCol;
            float sz = Random.Range(0.32f, 0.70f) * scale;
            mgr.SpawnParticle(pos, GetSoftGlowSprite(), c, vel, gravity: -1.6f, spin: 0f, startSize: sz, endSize: sz * 0.15f, duration: Random.Range(0.35f, 0.65f), sortingOrder: 26);
        }
    }

    public static void SpawnEnemyClickRipple(Vector3 worldPos, Color tint)
    {
        ProjectileImpactVFX mgr = EnsureInstance();
        if (mgr == null) return;
        Vector3 pos = new Vector3(worldPos.x, worldPos.y, -1.08f);
        mgr.StartCoroutine(mgr.AnimateExpandingRing(pos, tint, 0.32f, 1.25f, 0.28f, 28));
    }

    #region Bespoke Impact VFX Routines

    private void PlayBloodSlashVFX(Vector3 pos, Vector2 dir, Color accentCol, float scale, bool doubleSlash, bool isCrit)
    {
        float baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        // 1. Goresan sabit tebasan menyala tajam
        StartCoroutine(AnimateSlashArc(pos, baseAngle + Random.Range(-22f, 22f), ColBloodSlashCore, ColBloodBright, 1.15f * scale, 0.18f));
        if (doubleSlash || isCrit)
        {
            StartCoroutine(AnimateSlashArc(pos, baseAngle + 72f + Random.Range(-15f, 15f), accentCol, ColBloodBright, 1.25f * scale, 0.22f));
        }

        // 2. Semburan tetesan darah (menciprat ke arah tebasan + menyebar melengkung turun karena gravitasi!)
        int dropCount = Mathf.Clamp(Mathf.RoundToInt(11 * scale), 8, 22);
        Sprite drop = GetBloodDropSprite();
        for (int i = 0; i < dropCount; i++)
        {
            float spread = Random.Range(-75f, 75f);
            float rad = (baseAngle + spread) * Mathf.Deg2Rad;
            float spd = Random.Range(2.4f, 6.8f) * scale;
            Vector2 vel = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * spd + new Vector2(0f, Random.Range(0.8f, 2.5f));
            Color col = Color.Lerp(ColBloodDark, ColBloodBright, Random.Range(0.25f, 1f));
            float sz = Random.Range(0.16f, 0.36f) * scale;
            SpawnParticle(pos, drop, col, vel, gravity: 11.5f, spin: 0f, startSize: sz, endSize: sz * 0.45f, duration: Random.Range(0.28f, 0.52f), sortingOrder: 28, alignVelocity: true);
        }

        // 3. Kabut percikan darah halus di titik luka
        for (int i = 0; i < 3; i++)
        {
            Vector2 vel = Random.insideUnitCircle * (1.2f * scale);
            SpawnParticle(pos, GetSoftGlowSprite(), new Color(0.72f, 0.05f, 0.09f, 0.65f), vel, gravity: 1.5f, spin: 0f, startSize: 0.45f * scale, endSize: 0.85f * scale, duration: 0.24f, sortingOrder: 26);
        }
    }

    private void PlayBloodPierceVFX(Vector3 pos, Vector2 dir, Color trailTint, float scale, bool isCrit)
    {
        float baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        // Kilatan tusukan tembus
        StartCoroutine(AnimateExpandingRing(pos, trailTint, 0.14f, 0.85f * scale, 0.18f, 27));

        // Semprotan darah terarah tembus ke belakang tubuh musuh (spray cone sempit dan kencang)
        int dropCount = Mathf.Clamp(Mathf.RoundToInt(10 * scale), 7, 18);
        Sprite drop = GetBloodDropSprite();
        for (int i = 0; i < dropCount; i++)
        {
            float spread = Random.Range(-36f, 36f);
            float rad = (baseAngle + spread) * Mathf.Deg2Rad;
            float spd = Random.Range(3.6f, 8.2f) * scale;
            Vector2 vel = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * spd + new Vector2(0f, Random.Range(0.4f, 1.8f));
            Color col = (i % 4 == 0) ? trailTint : Color.Lerp(ColBloodDark, ColBloodBright, Random.value);
            float sz = Random.Range(0.14f, 0.30f) * scale;
            SpawnParticle(pos, drop, col, vel, gravity: 11f, spin: 0f, startSize: sz, endSize: sz * 0.35f, duration: Random.Range(0.26f, 0.48f), sortingOrder: 28, alignVelocity: true);
        }

        if (isCrit)
        {
            StartCoroutine(AnimateSlashArc(pos, baseAngle, ColBloodSlashCore, trailTint, 1.0f * scale, 0.16f));
        }
    }

    private void PlayCrystalShatterVFX(Vector3 pos, Vector2 dir, Color primaryCol, Color secondaryCol, float scale, bool isCrit)
    {
        // 1. Kilatan bintang kristal & shockwave prisma
        SpawnParticle(pos, GetSoftGlowSprite(), Color.white, Vector2.zero, 0f, 0f, 0.72f * scale, 0.05f, 0.18f, 29);
        StartCoroutine(AnimateExpandingRing(pos, primaryCol, 0.16f, 1.35f * scale, 0.28f, 27));

        // 2. Belasan kepingan prisma kristal terpecah meledak ke segala arah & berputar berkilau!
        int shardCount = Mathf.Clamp(Mathf.RoundToInt(13 * scale), 10, 22);
        Sprite shard = GetCrystalShardSprite();
        for (int i = 0; i < shardCount; i++)
        {
            float angle = (i / (float)shardCount) * Mathf.PI * 2f + Random.Range(-0.24f, 0.24f);
            float spd = Random.Range(2.8f, 7.4f) * scale;
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spd + dir * 1.1f + new Vector2(0f, Random.Range(0.6f, 2.2f));
            Color col = (i % 3 == 0) ? Color.white : Color.Lerp(primaryCol, secondaryCol, Random.value);
            float sz = Random.Range(0.20f, 0.42f) * scale;
            float spin = Random.Range(-720f, 720f);
            SpawnParticle(pos, shard, col, vel, gravity: 10.5f, spin: spin, startSize: sz, endSize: sz * 0.20f, duration: Random.Range(0.32f, 0.58f), sortingOrder: 28);
        }

        // 3. Percikan kilau putih kristal
        int glintCount = isCrit ? 8 : 5;
        for (int i = 0; i < glintCount; i++)
        {
            Vector2 vel = Random.insideUnitCircle * (3.6f * scale);
            SpawnParticle(pos, GetSparkNeedleSprite(), Color.white, vel, gravity: 1.5f, spin: Random.Range(-360f, 360f), startSize: 0.24f * scale, endSize: 0.04f, duration: 0.28f, sortingOrder: 29);
        }
    }

    private void PlayObsidianShatterVFX(Vector3 pos, Vector2 dir, Color crimsonRune, Color obsidianDark, float scale, bool isCrit)
    {
        // Shockwave gempa merah-gelap + pecahan batu kristal obsidian tajam!
        StartCoroutine(AnimateExpandingRing(pos, crimsonRune, 0.22f, 1.75f * scale, 0.34f, 27));
        StartCoroutine(AnimateExpandingRing(pos, new Color(1f, 0.78f, 0.28f, 0.9f), 0.14f, 1.15f * scale, 0.22f, 28));

        Sprite shard = GetCrystalShardSprite();
        int count = Mathf.Clamp(Mathf.RoundToInt(15 * scale), 12, 24);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float spd = Random.Range(2.6f, 7.2f) * scale;
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spd + new Vector2(0f, 1.5f);
            Color col = (i % 3 == 0) ? crimsonRune : obsidianDark;
            float sz = Random.Range(0.24f, 0.46f) * scale;
            SpawnParticle(pos, shard, col, vel, gravity: 12f, spin: Random.Range(-600f, 600f), startSize: sz, endSize: sz * 0.25f, duration: Random.Range(0.34f, 0.60f), sortingOrder: 28);
        }
    }

    private void PlayReaperScytheVFX(Vector3 pos, Vector2 dir, Color crimsonMagenta, Color violetSoul, float scale, bool isCrit)
    {
        float baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        // 2 tebasan sabit melengkung dramatis merah-magenta & ungu maut
        StartCoroutine(AnimateSlashArc(pos, baseAngle + 28f, Color.white, crimsonMagenta, 1.55f * scale, 0.24f));
        StartCoroutine(AnimateSlashArc(pos, baseAngle - 36f, crimsonMagenta, violetSoul, 1.45f * scale, 0.28f));
        StartCoroutine(AnimateExpandingRing(pos, violetSoul, 0.20f, 1.55f * scale, 0.30f, 27));

        // Semburan darah gelap + asap jiwa ungu terhisap ke atas
        Sprite drop = GetBloodDropSprite();
        int drops = Mathf.Clamp(Mathf.RoundToInt(14 * scale), 12, 24);
        for (int i = 0; i < drops; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float spd = Random.Range(2.6f, 7.2f) * scale;
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spd + new Vector2(0f, 1.6f);
            Color col = (i % 3 == 0) ? crimsonMagenta : Color.Lerp(ColBloodDark, ColBloodBright, Random.value);
            float sz = Random.Range(0.18f, 0.38f) * scale;
            SpawnParticle(pos, drop, col, vel, gravity: 11f, spin: 0f, startSize: sz, endSize: sz * 0.35f, duration: Random.Range(0.30f, 0.55f), sortingOrder: 28, alignVelocity: true);
        }

        for (int i = 0; i < 8; i++)
        {
            Vector2 vel = new Vector2(Random.Range(-1.8f, 1.8f), Random.Range(1.2f, 3.6f)) * scale;
            SpawnParticle(pos, GetSoftGlowSprite(), violetSoul, vel, gravity: -2.2f, spin: 0f, startSize: 0.34f * scale, endSize: 0.05f, duration: Random.Range(0.36f, 0.62f), sortingOrder: 27);
        }
    }

    private void PlayDebrisBurstVFX(Vector3 pos, Vector2 dir, Sprite sprite, Color colA, Color colB, int baseCount, float scale, float speedScale, float gravity, bool withDust)
    {
        int count = Mathf.Clamp(Mathf.RoundToInt(baseCount * scale), 6, 18);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float spd = Random.Range(1.8f, speedScale) * scale;
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spd + dir * 0.8f + new Vector2(0f, Random.Range(0.8f, 2.2f));
            Color c = Color.Lerp(colA, colB, Random.value);
            float sz = Random.Range(0.18f, 0.36f) * scale;
            SpawnParticle(pos, sprite, c, vel, gravity: gravity, spin: Random.Range(-700f, 700f), startSize: sz, endSize: sz * 0.30f, duration: Random.Range(0.28f, 0.52f), sortingOrder: 28);
        }

        if (withDust)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector2 vel = Random.insideUnitCircle * (1.4f * scale) + Vector2.up * 0.6f;
                Color dust = new Color(colA.r, colA.g, colA.b, 0.45f);
                SpawnParticle(pos, GetSoftGlowSprite(), dust, vel, gravity: -0.5f, spin: 0f, startSize: 0.36f * scale, endSize: 0.78f * scale, duration: 0.30f, sortingOrder: 26);
            }
        }
    }

    private void PlayMetalSparkVFX(Vector3 pos, Vector2 dir, Color metalCol, Color sparkGold, float scale, bool isCrit)
    {
        StartCoroutine(AnimateExpandingRing(pos, sparkGold, 0.16f, 1.25f * scale, 0.24f, 27));
        SpawnParticle(pos, GetSoftGlowSprite(), Color.white, Vector2.zero, 0f, 0f, 0.58f * scale, 0.05f, 0.14f, 29);

        int count = Mathf.Clamp(Mathf.RoundToInt(13 * scale), 9, 22);
        Sprite needle = GetSparkNeedleSprite();
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float spd = Random.Range(3.5f, 8.5f) * scale;
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spd + new Vector2(0f, 1.2f);
            Color c = (i % 3 == 0) ? Color.white : Color.Lerp(sparkGold, metalCol, Random.value * 0.5f);
            float sz = Random.Range(0.18f, 0.34f) * scale;
            SpawnParticle(pos, needle, c, vel, gravity: 13f, spin: 0f, startSize: sz, endSize: sz * 0.15f, duration: Random.Range(0.20f, 0.38f), sortingOrder: 28, alignVelocity: true);
        }
    }

    private void PlayPaperTalismanVFX(Vector3 pos, Vector2 dir, Color parchmentCol, Color inkCol, float scale)
    {
        StartCoroutine(AnimateExpandingRing(pos, inkCol, 0.12f, 0.95f * scale, 0.24f, 27));
        Sprite paper = GetPaperScrapSprite();
        int count = Mathf.Clamp(Mathf.RoundToInt(9 * scale), 6, 15);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float spd = Random.Range(1.4f, 3.8f) * scale;
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spd + new Vector2(0f, 1.2f);
            Color c = (i % 3 == 0) ? inkCol : parchmentCol;
            float sz = Random.Range(0.18f, 0.32f) * scale;
            SpawnParticle(pos, paper, c, vel, gravity: 2.8f, spin: Random.Range(-540f, 540f), startSize: sz, endSize: sz * 0.35f, duration: Random.Range(0.35f, 0.62f), sortingOrder: 28);
        }
    }

    private void PlayArcaneBurstVFX(Vector3 pos, Color colA, Color colB, float scale, int ringCount, int sparkCount)
    {
        SpawnParticle(pos, GetSoftGlowSprite(), Color.white, Vector2.zero, 0f, 0f, 0.55f * scale, 0.04f, 0.16f, 29);

        for (int r = 0; r < ringCount; r++)
        {
            Color rc = (r % 2 == 0) ? colA : colB;
            StartCoroutine(AnimateExpandingRing(pos, rc, 0.15f + r * 0.08f, (1.05f + r * 0.42f) * scale, 0.24f + r * 0.08f, 27));
        }

        int total = Mathf.Clamp(Mathf.RoundToInt(sparkCount * scale), 6, 26);
        Sprite glow = GetSoftGlowSprite();
        for (int i = 0; i < total; i++)
        {
            float angle = (i / (float)total) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
            float spd = Random.Range(2.0f, 5.4f) * scale;
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spd;
            Color c = (i % 3 == 0) ? Color.white : ((i % 2 == 0) ? colA : colB);
            float sz = Random.Range(0.18f, 0.36f) * scale;
            SpawnParticle(pos, glow, c, vel, gravity: 0.8f, spin: Random.Range(-300f, 300f), startSize: sz, endSize: 0.03f, duration: Random.Range(0.24f, 0.46f), sortingOrder: 28);
        }
    }

    #endregion

    #region Particle & Coroutine Runners

    private void SpawnParticle(
        Vector3 pos, Sprite sprite, Color color, Vector2 initialVelocity,
        float gravity, float spin, float startSize, float endSize,
        float duration, int sortingOrder, bool alignVelocity = false)
    {
        GameObject go = new GameObject("VfxP");
        go.transform.position = pos;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        StartCoroutine(RunParticleRoutine(go.transform, sr, initialVelocity, gravity, spin, startSize, endSize, duration, alignVelocity));
    }

    private IEnumerator RunParticleRoutine(
        Transform tr, SpriteRenderer sr, Vector2 vel, float gravity, float spin,
        float startSize, float endSize, float duration, bool alignVelocity)
    {
        float elapsed = 0f;
        Color baseCol = sr.color;
        float angleZ = Random.Range(0f, 360f);

        while (elapsed < duration && tr != null)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / duration);

            vel.y -= gravity * dt;
            vel *= Mathf.Clamp01(1f - 1.8f * dt); // drag udara ringan
            tr.position += new Vector3(vel.x * dt, vel.y * dt, 0f);

            if (alignVelocity && vel.sqrMagnitude > 0.01f)
            {
                float a = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg;
                tr.rotation = Quaternion.Euler(0f, 0f, a);
            }
            else if (Mathf.Abs(spin) > 0.1f)
            {
                angleZ += spin * dt;
                tr.rotation = Quaternion.Euler(0f, 0f, angleZ);
            }

            float sz = Mathf.Lerp(startSize, endSize, t);
            tr.localScale = Vector3.one * sz;

            float alpha = t < 0.55f ? baseCol.a : Mathf.Lerp(baseCol.a, 0f, (t - 0.55f) / 0.45f);
            sr.color = new Color(baseCol.r, baseCol.g, baseCol.b, alpha);

            yield return null;
        }

        if (tr != null) Destroy(tr.gameObject);
    }

    private IEnumerator AnimateSlashArc(Vector3 pos, float angleDeg, Color coreCol, Color outerCol, float maxScale, float duration)
    {
        GameObject go = new GameObject("VfxSlashArc");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSlashArcSprite();
        sr.color = coreCol;
        sr.sortingOrder = 29;

        float elapsed = 0f;
        while (elapsed < duration && go != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - (1f - t) * (1f - t);

            float sx = Mathf.Lerp(maxScale * 0.45f, maxScale * 1.35f, ease);
            float sy = Mathf.Lerp(maxScale * 1.15f, maxScale * 0.65f, ease);
            go.transform.localScale = new Vector3(sx, sy, 1f);

            Color c = Color.Lerp(coreCol, outerCol, t * 0.75f);
            c.a = (1f - t) * 0.96f;
            sr.color = c;

            yield return null;
        }

        if (go != null) Destroy(go);
    }

    private IEnumerator AnimateExpandingRing(Vector3 pos, Color col, float startScale, float endScale, float duration, int sortingOrder)
    {
        GameObject go = new GameObject("VfxRing");
        go.transform.position = pos;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetRingSprite();
        sr.color = col;
        sr.sortingOrder = sortingOrder;

        float elapsed = 0f;
        while (elapsed < duration && go != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - (1f - t) * (1f - t);
            go.transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, ease);
            sr.color = new Color(col.r, col.g, col.b, (1f - t) * col.a);
            yield return null;
        }

        if (go != null) Destroy(go);
    }

    #endregion

    #region Procedural Cached High-Craft Sprites

    public static Sprite GetSoftGlowSprite()
    {
        if (softGlowSprite != null) return softGlowSprite;
        int sz = 64;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color[] cols = new Color[sz * sz];
        float half = sz * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                cols[y * sz + x] = new Color(1f, 1f, 1f, a * a);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        softGlowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return softGlowSprite;
    }

    public static Sprite GetRingSprite()
    {
        if (ringSprite != null) return ringSprite;
        int sz = 96;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color[] cols = new Color[sz * sz];
        float half = sz * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.80f) * 9.5f);
                cols[y * sz + x] = new Color(1f, 1f, 1f, ring * ring);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        ringSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return ringSprite;
    }

    public static Sprite GetTargetReticleSprite()
    {
        if (targetReticleSprite != null) return targetReticleSprite;
        int sz = 128;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color[] cols = new Color[sz * sz];
        float half = sz * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.78f) * 14f);
                // 4 takik bidik kompas (N/S/E/W)
                bool notchH = Mathf.Abs(dy) < 0.08f && d > 0.58f && d < 0.96f;
                bool notchV = Mathf.Abs(dx) < 0.08f && d > 0.58f && d < 0.96f;
                float a = Mathf.Clamp01(ring + ((notchH || notchV) ? 0.95f : 0f));
                cols[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        targetReticleSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return targetReticleSprite;
    }

    private static Sprite GetBloodDropSprite()
    {
        if (bloodDropSprite != null) return bloodDropSprite;
        int sz = 48;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color[] cols = new Color[sz * sz];
        float half = sz * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                // Bentuk tetesan darah memanjang ke arah gerak (+X = kepala bulat, -X = ekor runcing)
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                float widthAtX = nx > 0f ? Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx)) * 0.62f
                                         : Mathf.Clamp01((1f + nx) * 0.78f) * 0.62f;
                float dist = Mathf.Abs(ny) / Mathf.Max(0.001f, widthAtX);
                float a = (nx > -0.95f && nx < 0.98f && dist < 1f) ? Mathf.Clamp01((1f - dist) * 2.4f) : 0f;
                float shine = (nx > 0.1f && nx < 0.5f && ny > 0.08f && ny < 0.32f) ? 1.25f : 1f;
                cols[y * sz + x] = new Color(Mathf.Min(1f, shine), Mathf.Min(1f, shine), Mathf.Min(1f, shine), a);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        bloodDropSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return bloodDropSprite;
    }

    private static Sprite GetSlashArcSprite()
    {
        if (slashArcSprite != null) return slashArcSprite;
        int sz = 128;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color[] cols = new Color[sz * sz];
        float half = sz * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                // Sabit tajam melengkung (crescent blade slash)
                float dOuter = Mathf.Sqrt(nx * nx + ny * ny);
                float dInner = Mathf.Sqrt((nx + 0.24f) * (nx + 0.24f) + ny * ny);
                bool inside = dOuter < 0.92f && dInner > 0.72f && nx > -0.25f;
                float a = 0f;
                if (inside)
                {
                    float edgeOut = Mathf.Clamp01((0.92f - dOuter) * 10f);
                    float edgeIn = Mathf.Clamp01((dInner - 0.72f) * 8f);
                    float tipFade = Mathf.Clamp01(1f - Mathf.Abs(ny) * 0.95f);
                    a = Mathf.Clamp01(edgeOut * edgeIn * (0.4f + tipFade * 0.85f));
                }
                cols[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        slashArcSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return slashArcSprite;
    }

    private static Sprite GetCrystalShardSprite()
    {
        if (crystalShardSprite != null) return crystalShardSprite;
        int sz = 48;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color[] cols = new Color[sz * sz];
        float half = sz * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                // Kepingan prisma berlian bersisi tajam dengan highlight putih di tepi atas
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                float diamond = Mathf.Abs(nx) * 1.65f + Mathf.Abs(ny) * 1.05f;
                if (diamond <= 0.95f)
                {
                    float facet = (nx + ny > 0.05f) ? 1.0f : 0.72f;
                    float rim = diamond > 0.76f ? 1.0f : facet;
                    cols[y * sz + x] = new Color(rim, rim, rim, 1f);
                }
                else
                {
                    cols[y * sz + x] = Color.clear;
                }
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        crystalShardSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return crystalShardSprite;
    }

    private static Sprite GetRockChunkSprite()
    {
        if (rockChunkSprite != null) return rockChunkSprite;
        int sz = 40;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color[] cols = new Color[sz * sz];
        float half = sz * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                float ang = Mathf.Atan2(ny, nx);
                float jag = 0.72f + 0.16f * Mathf.Sin(ang * 5f + 0.6f) + 0.08f * Mathf.Cos(ang * 3f);
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                if (d <= jag)
                {
                    float shade = Mathf.Clamp01(0.65f + (ny - nx) * 0.3f);
                    cols[y * sz + x] = new Color(shade, shade, shade, 1f);
                }
                else
                {
                    cols[y * sz + x] = Color.clear;
                }
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        rockChunkSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return rockChunkSprite;
    }

    private static Sprite GetWoodSplinterSprite()
    {
        if (woodSplinterSprite != null) return woodSplinterSprite;
        int sz = 48;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color[] cols = new Color[sz * sz];
        float half = sz * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                float maxY = (1f - Mathf.Abs(nx)) * 0.34f;
                if (Mathf.Abs(nx) < 0.92f && Mathf.Abs(ny) <= maxY)
                {
                    float shade = ny > 0f ? 1f : 0.72f;
                    cols[y * sz + x] = new Color(shade, shade, shade, 1f);
                }
                else
                {
                    cols[y * sz + x] = Color.clear;
                }
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        woodSplinterSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return woodSplinterSprite;
    }

    private static Sprite GetPaperScrapSprite()
    {
        if (paperScrapSprite != null) return paperScrapSprite;
        int sz = 40;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color[] cols = new Color[sz * sz];
        float half = sz * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                if (Mathf.Abs(nx) < 0.72f && Mathf.Abs(ny) < 0.52f)
                {
                    float edge = (Mathf.Abs(nx) > 0.58f || Mathf.Abs(ny) > 0.40f) ? 0.78f : 1f;
                    cols[y * sz + x] = new Color(edge, edge, edge, 1f);
                }
                else
                {
                    cols[y * sz + x] = Color.clear;
                }
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        paperScrapSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return paperScrapSprite;
    }

    private static Sprite GetSparkNeedleSprite()
    {
        if (sparkNeedleSprite != null) return sparkNeedleSprite;
        int sz = 48;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color[] cols = new Color[sz * sz];
        float half = sz * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                float d = Mathf.Abs(nx) * 1.05f + Mathf.Abs(ny) * 3.8f;
                float a = Mathf.Clamp01((1f - d) * 1.8f);
                cols[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        sparkNeedleSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return sparkNeedleSprite;
    }

    #endregion
}
