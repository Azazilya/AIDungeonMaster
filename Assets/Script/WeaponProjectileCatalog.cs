using System;
using System.Collections.Generic;
using UnityEngine;

public enum ProjectileFlightStyle
{
    DefaultOrb,     // Serangan dasar player tanpa item di crafting (bola energi putih/hijau)
    Spinning,       // Berputar di udara (Batu, Ranting, Kapak, Palu, Sabit, Perisai, Cakram, dll)
    AimedDirect     // Ujung senjata menghadap langsung arah target (Pedang, Belati, Tombak, Panah, Kristal, Sihir)
}

public enum ProjectileImpactType
{
    DefaultArcane,      // Percikan energi default (tanpa item)
    StoneChip,          // Pecahan kerikil batu + kepulan debu
    WoodSplinter,       // Serpihan kayu patah
    MetalSpark,         // Percikan api baja + benturan logam
    PaperTalisman,      // Robekan kertas perkamen & tinta mistis
    CrystalShatter,     // Kepingan prisma kristal terpecah berkilau!
    BoneShard,          // Serpihan tulang retak + debu pucat
    BloodSlash,         // Sayatan pedang/kapak + semburan darah!
    BloodPierce,        // Tusukan panah/balista + cipratan darah tajam!
    CrystalBloodSlash,  // Kombo tebasan darah + pecahan kristal berkilau! (Pedang Kristal, Tombak Aether)
    ReaperSoulBlood,    // Tebasan sabit maut merah-ungu + darah gelap + asap jiwa! (Sabit Kematian)
    ObsidianShatter,    // Pecahan kristal obsidian hitam + gelombang rune merah! (Benteng Obsidian)
    RuneEnergy,         // Ledakan cincin rune cyan/biru + percikan sihir (Batu Rune, Cakram Rune, Tongkat Jimat)
    NecroCurse,         // Kabut jiwa hijau-ungu + serpihan tengkorak (Tongkat Tengkorak)
    ArcaneNova          // Ledakan bintang arkana ungu-emas megah (Grimoire Arkana)
}

public enum WeaponShootSoundType
{
    Arcane,
    ThrowHeavy,
    ThrowLight,
    Blade,
    Bow,
    Crystal
}

public enum WeaponHitSoundType
{
    Arcane,
    BloodSlash,
    CrystalShatter,
    StoneCrack,
    WoodSmash,
    MetalClang,
    BoneCrack,
    CrystalBlood
}

public struct ProjectileVisualProfile
{
    public ProjectileFlightStyle FlightStyle;
    public ProjectileImpactType ImpactType;
    public WeaponShootSoundType ShootSound;
    public WeaponHitSoundType HitSound;

    public float SpriteAngleOffset; // Sudut koreksi sprite agar ujungnya menunjuk ke kanan (0 deg)
    public float SpinSpeed;         // Kecepatan putar (derajat/detik) untuk gaya Spinning
    public float TargetWorldSize;   // Ukuran standar di dunia game (menyamakan resolusi ikon 128px-512px)
    public float ArcHeight;         // Lengkungan lemparan parabola (0 = lurus tajam)
    public float SpeedMultiplier;   // Pengali kecepatan terbang proyektil
    public float TrailWidth;
    public float TrailTime;
    public bool HasAuraGlow;
    public float EffectScale;       // Skala besar efek ledakan/darah/pecahan saat mengenai musuh
    public float HitShakeIntensity; // Getaran kamera tipis khusus senjata berat Tier 2/3

    public Color PrimaryColor;
    public Color SecondaryColor;
}

/// <summary>
/// Katalog lengkap konfigurasi visual peluru, gaya terbang, efek impact (darah, pecahan kristal,
/// serpihan kayu, batu, percikan baja, sihir arkana), dan profil audio untuk SELURUH 30 item
/// Tier 1, Tier 2, dan Tier 3.
/// </summary>
public static class WeaponProjectileCatalog
{
    private static readonly Dictionary<string, ProjectileVisualProfile> Profiles = BuildCatalog();

    public static ProjectileVisualProfile GetDefaultProfile()
    {
        return new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.DefaultOrb,
            ImpactType = ProjectileImpactType.DefaultArcane,
            ShootSound = WeaponShootSoundType.Arcane,
            HitSound = WeaponHitSoundType.Arcane,
            SpriteAngleOffset = 0f,
            SpinSpeed = 0f,
            TargetWorldSize = 0.55f,
            ArcHeight = 0f,
            SpeedMultiplier = 1.0f,
            TrailWidth = 0.14f,
            TrailTime = 0.14f,
            HasAuraGlow = false,
            EffectScale = 0.85f,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.85f, 1f, 0.90f, 1f),
            SecondaryColor = new Color(0.50f, 0.96f, 0.65f, 1f)
        };
    }

    public static ProjectileVisualProfile GetProfile(ItemData item)
    {
        if (item == null) return GetDefaultProfile();

        if (!string.IsNullOrEmpty(item.ItemID) && Profiles.TryGetValue(item.ItemID.Trim(), out var byId))
        {
            return byId;
        }

        string key = NormalizeKey(item.ItemName);
        if (!string.IsNullOrEmpty(key) && Profiles.TryGetValue(key, out var byName))
        {
            return byName;
        }

        // Fallback pintar berdasarkan kata kunci nama & tier jika di masa depan ada item baru
        string lower = (item.ItemName + " " + item.ItemID).ToLowerInvariant();
        float tierSize = item.Tier == ItemTier.Tier3 ? 0.96f : (item.Tier == ItemTier.Tier2 ? 0.78f : 0.60f);
        float tierFx = item.Tier == ItemTier.Tier3 ? 1.35f : (item.Tier == ItemTier.Tier2 ? 1.05f : 0.80f);

        if (lower.Contains("kristal") || lower.Contains("crystal") || lower.Contains("aether"))
        {
            return new ProjectileVisualProfile
            {
                FlightStyle = ProjectileFlightStyle.AimedDirect,
                ImpactType = lower.Contains("pedang") || lower.Contains("tombak") ? ProjectileImpactType.CrystalBloodSlash : ProjectileImpactType.CrystalShatter,
                ShootSound = WeaponShootSoundType.Crystal,
                HitSound = lower.Contains("pedang") || lower.Contains("tombak") ? WeaponHitSoundType.CrystalBlood : WeaponHitSoundType.CrystalShatter,
                SpriteAngleOffset = -45f,
                SpinSpeed = 0f,
                TargetWorldSize = tierSize,
                ArcHeight = 0f,
                SpeedMultiplier = 1.2f,
                TrailWidth = 0.16f,
                TrailTime = 0.18f,
                HasAuraGlow = true,
                EffectScale = tierFx,
                HitShakeIntensity = item.Tier == ItemTier.Tier3 ? 0.05f : 0f,
                PrimaryColor = new Color(0.76f, 0.34f, 1f, 1f),
                SecondaryColor = new Color(0.42f, 0.90f, 1f, 1f)
            };
        }

        if (lower.Contains("pedang") || lower.Contains("belati") || lower.Contains("sabit") || lower.Contains("kapak") || lower.Contains("cleaver") || lower.Contains("tombak"))
        {
            return new ProjectileVisualProfile
            {
                FlightStyle = ProjectileFlightStyle.AimedDirect,
                ImpactType = ProjectileImpactType.BloodSlash,
                ShootSound = WeaponShootSoundType.Blade,
                HitSound = WeaponHitSoundType.BloodSlash,
                SpriteAngleOffset = -45f,
                SpinSpeed = 0f,
                TargetWorldSize = tierSize,
                ArcHeight = 0f,
                SpeedMultiplier = 1.25f,
                TrailWidth = 0.16f,
                TrailTime = 0.16f,
                HasAuraGlow = item.Tier != ItemTier.Tier1,
                EffectScale = tierFx,
                HitShakeIntensity = item.Tier == ItemTier.Tier3 ? 0.06f : 0f,
                PrimaryColor = new Color(0.92f, 0.16f, 0.20f, 1f),
                SecondaryColor = new Color(0.92f, 0.95f, 1f, 1f)
            };
        }

        return new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.StoneChip,
            ShootSound = WeaponShootSoundType.ThrowHeavy,
            HitSound = WeaponHitSoundType.StoneCrack,
            SpriteAngleOffset = 0f,
            SpinSpeed = 480f,
            TargetWorldSize = tierSize,
            ArcHeight = 0.45f,
            SpeedMultiplier = 1.0f,
            TrailWidth = 0.12f,
            TrailTime = 0.14f,
            HasAuraGlow = item.Tier == ItemTier.Tier3,
            EffectScale = tierFx,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.75f, 0.75f, 0.78f, 1f),
            SecondaryColor = new Color(0.45f, 0.45f, 0.50f, 1f)
        };
    }

    private static string NormalizeKey(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return string.Empty;
        return "Item_" + raw.Replace(" ", string.Empty).Trim();
    }

    private static Dictionary<string, ProjectileVisualProfile> BuildCatalog()
    {
        var map = new Dictionary<string, ProjectileVisualProfile>(StringComparer.OrdinalIgnoreCase);

        // =========================================================================
        // TIER 1 — BAHAN DASAR (6 Item: langsung jadi peluru fisik sesuai itemnya!)
        // =========================================================================

        map["Item_Batu"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.StoneChip,
            ShootSound = WeaponShootSoundType.ThrowHeavy,
            HitSound = WeaponHitSoundType.StoneCrack,
            SpriteAngleOffset = 0f,
            SpinSpeed = 440f,
            TargetWorldSize = 0.58f,
            ArcHeight = 0.55f,
            SpeedMultiplier = 0.95f,
            TrailWidth = 0.11f,
            TrailTime = 0.13f,
            HasAuraGlow = false,
            EffectScale = 0.85f,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.68f, 0.70f, 0.74f, 1f),
            SecondaryColor = new Color(0.42f, 0.44f, 0.48f, 1f)
        };

        map["Item_Ranting"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.WoodSplinter,
            ShootSound = WeaponShootSoundType.ThrowLight,
            HitSound = WeaponHitSoundType.WoodSmash,
            SpriteAngleOffset = 0f,
            SpinSpeed = 620f,
            TargetWorldSize = 0.62f,
            ArcHeight = 0.40f,
            SpeedMultiplier = 1.05f,
            TrailWidth = 0.09f,
            TrailTime = 0.12f,
            HasAuraGlow = false,
            EffectScale = 0.85f,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.66f, 0.44f, 0.24f, 1f),
            SecondaryColor = new Color(0.45f, 0.62f, 0.28f, 1f)
        };

        map["Item_Besi"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.MetalSpark,
            ShootSound = WeaponShootSoundType.ThrowHeavy,
            HitSound = WeaponHitSoundType.MetalClang,
            SpriteAngleOffset = 0f,
            SpinSpeed = 380f,
            TargetWorldSize = 0.60f,
            ArcHeight = 0.45f,
            SpeedMultiplier = 0.98f,
            TrailWidth = 0.12f,
            TrailTime = 0.14f,
            HasAuraGlow = false,
            EffectScale = 0.90f,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.84f, 0.88f, 0.95f, 1f),
            SecondaryColor = new Color(1f, 0.82f, 0.36f, 1f)
        };

        map["Item_Kertas"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.PaperTalisman,
            ShootSound = WeaponShootSoundType.ThrowLight,
            HitSound = WeaponHitSoundType.Arcane,
            SpriteAngleOffset = 0f,
            SpinSpeed = 720f,
            TargetWorldSize = 0.56f,
            ArcHeight = 0.25f,
            SpeedMultiplier = 1.15f,
            TrailWidth = 0.10f,
            TrailTime = 0.14f,
            HasAuraGlow = false,
            EffectScale = 0.85f,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.95f, 0.89f, 0.72f, 1f),
            SecondaryColor = new Color(0.75f, 0.65f, 0.48f, 1f)
        };

        map["Item_Kristal"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.AimedDirect,
            ImpactType = ProjectileImpactType.CrystalShatter,
            ShootSound = WeaponShootSoundType.Crystal,
            HitSound = WeaponHitSoundType.CrystalShatter,
            SpriteAngleOffset = -90f, // Puncak kristal menunjuk ke atas
            SpinSpeed = 0f,
            TargetWorldSize = 0.64f,
            ArcHeight = 0f,
            SpeedMultiplier = 1.22f,
            TrailWidth = 0.15f,
            TrailTime = 0.18f,
            HasAuraGlow = true,
            EffectScale = 1.05f,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.76f, 0.32f, 1f, 1f),   // Ungu amethyst sesuai Icon_Kristal
            SecondaryColor = new Color(0.92f, 0.76f, 1f, 1f)
        };

        map["Item_Tulang"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.BoneShard,
            ShootSound = WeaponShootSoundType.ThrowLight,
            HitSound = WeaponHitSoundType.BoneCrack,
            SpriteAngleOffset = 0f,
            SpinSpeed = 760f,
            TargetWorldSize = 0.64f,
            ArcHeight = 0.42f,
            SpeedMultiplier = 1.06f,
            TrailWidth = 0.10f,
            TrailTime = 0.13f,
            HasAuraGlow = false,
            EffectScale = 0.90f,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.94f, 0.90f, 0.78f, 1f),
            SecondaryColor = new Color(0.70f, 0.65f, 0.55f, 1f)
        };

        // =========================================================================
        // TIER 2 — SENJATA KOMBINASI (15 Item)
        // =========================================================================

        map["Item_BalokKayu"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.WoodSplinter,
            ShootSound = WeaponShootSoundType.ThrowHeavy,
            HitSound = WeaponHitSoundType.WoodSmash,
            SpriteAngleOffset = 0f,
            SpinSpeed = 340f,
            TargetWorldSize = 0.78f,
            ArcHeight = 0.55f,
            SpeedMultiplier = 0.92f,
            TrailWidth = 0.15f,
            TrailTime = 0.15f,
            HasAuraGlow = false,
            EffectScale = 1.15f,
            HitShakeIntensity = 0.03f,
            PrimaryColor = new Color(0.60f, 0.38f, 0.20f, 1f),
            SecondaryColor = new Color(0.84f, 0.64f, 0.38f, 1f)
        };

        map["Item_BatuRune"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.RuneEnergy,
            ShootSound = WeaponShootSoundType.Crystal,
            HitSound = WeaponHitSoundType.StoneCrack,
            SpriteAngleOffset = 0f,
            SpinSpeed = 360f,
            TargetWorldSize = 0.74f,
            ArcHeight = 0.32f,
            SpeedMultiplier = 1.04f,
            TrailWidth = 0.16f,
            TrailTime = 0.18f,
            HasAuraGlow = true,
            EffectScale = 1.08f,
            HitShakeIntensity = 0.03f,
            PrimaryColor = new Color(0.32f, 0.86f, 1f, 1f),
            SecondaryColor = new Color(1f, 0.84f, 0.30f, 1f)
        };

        map["Item_BelatiBesi"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.AimedDirect,
            ImpactType = ProjectileImpactType.BloodSlash,
            ShootSound = WeaponShootSoundType.Blade,
            HitSound = WeaponHitSoundType.BloodSlash,
            SpriteAngleOffset = -90f, // Icon_BelatiBesi mengarah lurus ke atas (+90 deg)
            SpinSpeed = 0f,
            TargetWorldSize = 0.76f,
            ArcHeight = 0f,
            SpeedMultiplier = 1.42f,
            TrailWidth = 0.14f,
            TrailTime = 0.14f,
            HasAuraGlow = false,
            EffectScale = 1.05f,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.92f, 0.14f, 0.18f, 1f),
            SecondaryColor = new Color(0.92f, 0.96f, 1f, 1f)
        };

        map["Item_BolaKristal"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.CrystalShatter,
            ShootSound = WeaponShootSoundType.Crystal,
            HitSound = WeaponHitSoundType.CrystalShatter,
            SpriteAngleOffset = 0f,
            SpinSpeed = 260f,
            TargetWorldSize = 0.78f,
            ArcHeight = 0.12f,
            SpeedMultiplier = 1.18f,
            TrailWidth = 0.20f,
            TrailTime = 0.22f,
            HasAuraGlow = true,
            EffectScale = 1.25f,
            HitShakeIntensity = 0.04f,
            PrimaryColor = new Color(0.78f, 0.26f, 1f, 1f),   // Bola kristal amethyst menyala
            SecondaryColor = new Color(1f, 0.65f, 1f, 1f)
        };

        map["Item_BusurTulang"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.AimedDirect,
            ImpactType = ProjectileImpactType.BloodPierce,
            ShootSound = WeaponShootSoundType.Bow,
            HitSound = WeaponHitSoundType.BoneCrack,
            SpriteAngleOffset = -45f,
            SpinSpeed = 0f,
            TargetWorldSize = 0.78f,
            ArcHeight = 0.15f,
            SpeedMultiplier = 1.38f,
            TrailWidth = 0.13f,
            TrailTime = 0.16f,
            HasAuraGlow = false,
            EffectScale = 1.05f,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.95f, 0.90f, 0.76f, 1f),
            SecondaryColor = new Color(0.84f, 0.14f, 0.20f, 1f)
        };

        map["Item_CakramRune"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.RuneEnergy,
            ShootSound = WeaponShootSoundType.Crystal,
            HitSound = WeaponHitSoundType.Arcane,
            SpriteAngleOffset = 0f,
            SpinSpeed = 1080f, // Berputar kencang layaknya chakram!
            TargetWorldSize = 0.76f,
            ArcHeight = 0f,
            SpeedMultiplier = 1.30f,
            TrailWidth = 0.18f,
            TrailTime = 0.19f,
            HasAuraGlow = true,
            EffectScale = 1.15f,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.24f, 0.92f, 1f, 1f),
            SecondaryColor = new Color(0.82f, 0.98f, 1f, 1f)
        };

        map["Item_GulunganMantra"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.PaperTalisman,
            ShootSound = WeaponShootSoundType.Arcane,
            HitSound = WeaponHitSoundType.Arcane,
            SpriteAngleOffset = 0f,
            SpinSpeed = 420f,
            TargetWorldSize = 0.74f,
            ArcHeight = 0.18f,
            SpeedMultiplier = 1.18f,
            TrailWidth = 0.17f,
            TrailTime = 0.19f,
            HasAuraGlow = true,
            EffectScale = 1.12f,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.76f, 0.34f, 1f, 1f),
            SecondaryColor = new Color(0.98f, 0.88f, 0.56f, 1f)
        };

        map["Item_KapakBatu"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.BloodSlash,
            ShootSound = WeaponShootSoundType.Blade,
            HitSound = WeaponHitSoundType.BloodSlash,
            SpriteAngleOffset = 0f,
            SpinSpeed = 640f,
            TargetWorldSize = 0.80f,
            ArcHeight = 0.42f,
            SpeedMultiplier = 1.05f,
            TrailWidth = 0.16f,
            TrailTime = 0.15f,
            HasAuraGlow = false,
            EffectScale = 1.12f,
            HitShakeIntensity = 0.03f,
            PrimaryColor = new Color(0.86f, 0.14f, 0.18f, 1f),
            SecondaryColor = new Color(0.68f, 0.70f, 0.74f, 1f)
        };

        map["Item_Ketapel"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.StoneChip,
            ShootSound = WeaponShootSoundType.Bow,
            HitSound = WeaponHitSoundType.StoneCrack,
            SpriteAngleOffset = 0f,
            SpinSpeed = 560f,
            TargetWorldSize = 0.70f,
            ArcHeight = 0.48f,
            SpeedMultiplier = 1.24f,
            TrailWidth = 0.11f,
            TrailTime = 0.13f,
            HasAuraGlow = false,
            EffectScale = 0.95f,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.76f, 0.72f, 0.66f, 1f),
            SecondaryColor = new Color(0.58f, 0.40f, 0.22f, 1f)
        };

        map["Item_PaluGodam"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.MetalSpark,
            ShootSound = WeaponShootSoundType.ThrowHeavy,
            HitSound = WeaponHitSoundType.MetalClang,
            SpriteAngleOffset = 0f,
            SpinSpeed = 520f,
            TargetWorldSize = 0.84f,
            ArcHeight = 0.58f,
            SpeedMultiplier = 0.92f,
            TrailWidth = 0.18f,
            TrailTime = 0.17f,
            HasAuraGlow = false,
            EffectScale = 1.25f,
            HitShakeIntensity = 0.05f,
            PrimaryColor = new Color(1f, 0.78f, 0.28f, 1f),
            SecondaryColor = new Color(0.78f, 0.84f, 0.92f, 1f)
        };

        map["Item_PedangKristal"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.AimedDirect,
            ImpactType = ProjectileImpactType.CrystalBloodSlash, // KOMBO: Tebasan Darah + Pecahan Kristal Ungu!
            ShootSound = WeaponShootSoundType.Crystal,
            HitSound = WeaponHitSoundType.CrystalBlood,
            SpriteAngleOffset = -45f, // Icon_PedangKristal menunjuk diagonal kanan atas (+45 deg)
            SpinSpeed = 0f,
            TargetWorldSize = 0.88f,
            ArcHeight = 0f,
            SpeedMultiplier = 1.36f,
            TrailWidth = 0.19f,
            TrailTime = 0.19f,
            HasAuraGlow = true,
            EffectScale = 1.22f,
            HitShakeIntensity = 0.04f,
            PrimaryColor = new Color(0.78f, 0.28f, 1f, 1f),
            SecondaryColor = new Color(0.92f, 0.12f, 0.20f, 1f)
        };

        map["Item_PerisaiTulang"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.BoneShard,
            ShootSound = WeaponShootSoundType.ThrowHeavy,
            HitSound = WeaponHitSoundType.BoneCrack,
            SpriteAngleOffset = 0f,
            SpinSpeed = 520f,
            TargetWorldSize = 0.78f,
            ArcHeight = 0.35f,
            SpeedMultiplier = 1.02f,
            TrailWidth = 0.15f,
            TrailTime = 0.15f,
            HasAuraGlow = false,
            EffectScale = 1.15f,
            HitShakeIntensity = 0.04f,
            PrimaryColor = new Color(0.94f, 0.90f, 0.78f, 1f),
            SecondaryColor = new Color(0.55f, 0.50f, 0.44f, 1f)
        };

        map["Item_TombakBesi"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.AimedDirect,
            ImpactType = ProjectileImpactType.BloodPierce,
            ShootSound = WeaponShootSoundType.Blade,
            HitSound = WeaponHitSoundType.BloodSlash,
            SpriteAngleOffset = -45f, // Icon_TombakBesi menunjuk diagonal kanan atas (+45 deg)
            SpinSpeed = 0f,
            TargetWorldSize = 0.84f,
            ArcHeight = 0f,
            SpeedMultiplier = 1.38f,
            TrailWidth = 0.15f,
            TrailTime = 0.16f,
            HasAuraGlow = false,
            EffectScale = 1.12f,
            HitShakeIntensity = 0.03f,
            PrimaryColor = new Color(0.90f, 0.14f, 0.18f, 1f),
            SecondaryColor = new Color(0.84f, 0.90f, 0.96f, 1f)
        };

        map["Item_TongkatJimat"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.AimedDirect,
            ImpactType = ProjectileImpactType.RuneEnergy,
            ShootSound = WeaponShootSoundType.Arcane,
            HitSound = WeaponHitSoundType.Arcane,
            SpriteAngleOffset = -45f,
            SpinSpeed = 0f,
            TargetWorldSize = 0.80f,
            ArcHeight = 0.10f,
            SpeedMultiplier = 1.22f,
            TrailWidth = 0.18f,
            TrailTime = 0.20f,
            HasAuraGlow = true,
            EffectScale = 1.18f,
            HitShakeIntensity = 0f,
            PrimaryColor = new Color(0.28f, 0.84f, 1f, 1f),
            SecondaryColor = new Color(0.98f, 0.85f, 0.32f, 1f)
        };

        map["Item_TongkatTengkorak"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.AimedDirect,
            ImpactType = ProjectileImpactType.NecroCurse,
            ShootSound = WeaponShootSoundType.Arcane,
            HitSound = WeaponHitSoundType.BoneCrack,
            SpriteAngleOffset = -45f,
            SpinSpeed = 0f,
            TargetWorldSize = 0.82f,
            ArcHeight = 0.14f,
            SpeedMultiplier = 1.18f,
            TrailWidth = 0.19f,
            TrailTime = 0.22f,
            HasAuraGlow = true,
            EffectScale = 1.22f,
            HitShakeIntensity = 0.03f,
            PrimaryColor = new Color(0.32f, 0.96f, 0.52f, 1f),
            SecondaryColor = new Color(0.68f, 0.24f, 0.96f, 1f)
        };

        // =========================================================================
        // TIER 3 — MASTERWORK (9 Item: Efek Visual & Audio Megah & Brutal!)
        // =========================================================================

        map["Item_Ballista"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.AimedDirect,
            ImpactType = ProjectileImpactType.BloodPierce,
            ShootSound = WeaponShootSoundType.Bow,
            HitSound = WeaponHitSoundType.BloodSlash,
            SpriteAngleOffset = -90f, // Icon_Ballista mengarah lurus ke atas
            SpinSpeed = 0f,
            TargetWorldSize = 0.98f,
            ArcHeight = 0f,
            SpeedMultiplier = 1.55f,
            TrailWidth = 0.22f,
            TrailTime = 0.20f,
            HasAuraGlow = true,
            EffectScale = 1.42f,
            HitShakeIntensity = 0.06f,
            PrimaryColor = new Color(0.96f, 0.20f, 0.22f, 1f),
            SecondaryColor = new Color(1f, 0.78f, 0.28f, 1f)
        };

        map["Item_BentengObsidian"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.ObsidianShatter, // Pecahan obsidian hitam + ledakan rune merah!
            ShootSound = WeaponShootSoundType.ThrowHeavy,
            HitSound = WeaponHitSoundType.CrystalShatter,
            SpriteAngleOffset = 0f,
            SpinSpeed = 360f,
            TargetWorldSize = 1.02f,
            ArcHeight = 0.45f,
            SpeedMultiplier = 1.02f,
            TrailWidth = 0.24f,
            TrailTime = 0.22f,
            HasAuraGlow = true,
            EffectScale = 1.48f,
            HitShakeIntensity = 0.08f,
            PrimaryColor = new Color(0.95f, 0.18f, 0.16f, 1f),
            SecondaryColor = new Color(0.22f, 0.18f, 0.28f, 1f)
        };

        map["Item_BusurElven"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.AimedDirect,
            ImpactType = ProjectileImpactType.BloodPierce,
            ShootSound = WeaponShootSoundType.Bow,
            HitSound = WeaponHitSoundType.BloodSlash,
            SpriteAngleOffset = -90f, // Icon_BusurElven anak panah mengarah ke atas
            SpinSpeed = 0f,
            TargetWorldSize = 0.96f,
            ArcHeight = 0f,
            SpeedMultiplier = 1.60f,
            TrailWidth = 0.20f,
            TrailTime = 0.20f,
            HasAuraGlow = true,
            EffectScale = 1.38f,
            HitShakeIntensity = 0.05f,
            PrimaryColor = new Color(0.32f, 0.98f, 0.68f, 1f),
            SecondaryColor = new Color(0.95f, 0.14f, 0.22f, 1f)
        };

        map["Item_ColossusCleaver"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.BloodSlash, // Semburan darah berat + sayatan silang merah!
            ShootSound = WeaponShootSoundType.Blade,
            HitSound = WeaponHitSoundType.BloodSlash,
            SpriteAngleOffset = 0f,
            SpinSpeed = 580f,
            TargetWorldSize = 1.08f,
            ArcHeight = 0.38f,
            SpeedMultiplier = 1.08f,
            TrailWidth = 0.26f,
            TrailTime = 0.20f,
            HasAuraGlow = true,
            EffectScale = 1.58f,
            HitShakeIntensity = 0.09f,
            PrimaryColor = new Color(0.96f, 0.12f, 0.16f, 1f),
            SecondaryColor = new Color(1f, 0.68f, 0.26f, 1f)
        };

        map["Item_GrimoireArkana"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.AimedDirect,
            ImpactType = ProjectileImpactType.ArcaneNova, // Ledakan bintang arkana ungu-emas!
            ShootSound = WeaponShootSoundType.Arcane,
            HitSound = WeaponHitSoundType.Arcane,
            SpriteAngleOffset = 0f,
            SpinSpeed = 0f,
            TargetWorldSize = 0.96f,
            ArcHeight = 0.15f,
            SpeedMultiplier = 1.28f,
            TrailWidth = 0.24f,
            TrailTime = 0.24f,
            HasAuraGlow = true,
            EffectScale = 1.50f,
            HitShakeIntensity = 0.06f,
            PrimaryColor = new Color(0.76f, 0.28f, 1f, 1f),
            SecondaryColor = new Color(1f, 0.84f, 0.28f, 1f)
        };

        map["Item_PedangMelayang"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.AimedDirect,
            ImpactType = ProjectileImpactType.BloodSlash, // Sayatan ganda pedang + semburan darah merah!
            ShootSound = WeaponShootSoundType.Blade,
            HitSound = WeaponHitSoundType.BloodSlash,
            SpriteAngleOffset = -45f, // Icon_PedangMelayang diagonal kanan atas (+45 deg)
            SpinSpeed = 0f,
            TargetWorldSize = 1.00f,
            ArcHeight = 0f,
            SpeedMultiplier = 1.58f,
            TrailWidth = 0.22f,
            TrailTime = 0.20f,
            HasAuraGlow = true,
            EffectScale = 1.48f,
            HitShakeIntensity = 0.06f,
            PrimaryColor = new Color(0.32f, 0.96f, 0.90f, 1f),
            SecondaryColor = new Color(0.95f, 0.12f, 0.18f, 1f)
        };

        map["Item_PerisaiBesi"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.MetalSpark,
            ShootSound = WeaponShootSoundType.ThrowHeavy,
            HitSound = WeaponHitSoundType.MetalClang,
            SpriteAngleOffset = 0f,
            SpinSpeed = 540f,
            TargetWorldSize = 0.98f,
            ArcHeight = 0.36f,
            SpeedMultiplier = 1.08f,
            TrailWidth = 0.22f,
            TrailTime = 0.19f,
            HasAuraGlow = true,
            EffectScale = 1.42f,
            HitShakeIntensity = 0.07f,
            PrimaryColor = new Color(0.88f, 0.93f, 1f, 1f),
            SecondaryColor = new Color(1f, 0.82f, 0.32f, 1f)
        };

        map["Item_SabitKematian"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.Spinning,
            ImpactType = ProjectileImpactType.ReaperSoulBlood, // Tebasan sabit merah-ungu + semburan darah gelap + jiwa!
            ShootSound = WeaponShootSoundType.Blade,
            HitSound = WeaponHitSoundType.BloodSlash,
            SpriteAngleOffset = 0f,
            SpinSpeed = 840f, // Putaran sabit maut cepat!
            TargetWorldSize = 1.12f,
            ArcHeight = 0.18f,
            SpeedMultiplier = 1.32f,
            TrailWidth = 0.28f,
            TrailTime = 0.22f,
            HasAuraGlow = true,
            EffectScale = 1.65f,
            HitShakeIntensity = 0.09f,
            PrimaryColor = new Color(0.92f, 0.12f, 0.45f, 1f),
            SecondaryColor = new Color(0.66f, 0.12f, 0.92f, 1f)
        };

        map["Item_TombakAether"] = new ProjectileVisualProfile
        {
            FlightStyle = ProjectileFlightStyle.AimedDirect,
            ImpactType = ProjectileImpactType.CrystalBloodSlash, // Pecahan kristal aether cyan-ungu + tusukan darah!
            ShootSound = WeaponShootSoundType.Crystal,
            HitSound = WeaponHitSoundType.CrystalBlood,
            SpriteAngleOffset = -45f, // Icon_TombakAether diagonal kanan atas (+45 deg)
            SpinSpeed = 0f,
            TargetWorldSize = 1.10f,
            ArcHeight = 0f,
            SpeedMultiplier = 1.66f,
            TrailWidth = 0.24f,
            TrailTime = 0.22f,
            HasAuraGlow = true,
            EffectScale = 1.56f,
            HitShakeIntensity = 0.07f,
            PrimaryColor = new Color(0.28f, 0.92f, 1f, 1f),
            SecondaryColor = new Color(0.78f, 0.30f, 1f, 1f)
        };

        return map;
    }
}
