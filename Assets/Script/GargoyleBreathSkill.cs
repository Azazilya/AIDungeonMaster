using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Active Skill Darurat Dungeon Master: "GARGOYLE BREATH" (Cooldown 35 Detik).
/// - Dapat diaktifkan lewat Tap di Android / Klik di PC pada tombol HUD pojok kiri bawah,
///   atau tekan Space / Q di PC.
/// - Saat dipicu: kedua patung Gargoyle di atas gerbang menyala ungu terang, lalu menyemburkan
///   badai api ungu abyssal ke depan gerbang yang:
///   1. Memberikan STUN (2.4 detik mob, 1.56 detik Boss) sehingga musuh terhenti & berhenti memukul gerbang.
///   2. Mendorong mundur (KNOCKBACK) menjauhi gerbang.
///   3. Memberikan Abyssal Flame Damage yang berskala dengan Total Damage Player!
/// </summary>
public class GargoyleBreathSkill : MonoBehaviour
{
    public static GargoyleBreathSkill Instance { get; private set; }

    [Header("Pengaturan Skill Gargoyle Breath")]
    [Tooltip("Durasi cooldown aktif skill (detik).")]
    [SerializeField] private float cooldownDuration = 35f;
    [Tooltip("Durasi stun pada musuh reguler (detik).")]
    [SerializeField] private float stunDuration = 2.4f;
    [Tooltip("Jarak dorong mundur musuh reguler ke kanan menjauhi gerbang.")]
    [SerializeField] private float knockbackDistance = 2.8f;
    [Tooltip("Batas sumbu X maksimum jangkauan semburan api dari gerbang ke arena.")]
    [SerializeField] private float breathMaxReachX = 5.8f;
    [Tooltip("Pengali damage api terhadap Total Damage Player.")]
    [SerializeField] private float damageMultiplier = 1.85f;
    [SerializeField] private float minimumFlameDamage = 24f;

    [Header("Sprite Tombol HUD (Opsional — Otomatis memuat UI/UI_GargoyleBreathBtn)")]
    [SerializeField] private Sprite customButtonSprite;

    private float remainingCooldown = 0f;
    private bool isCasting = false;

    // HUD Button UI elements
    private GameObject buttonRoot;
    private Button skillButton;
    private Image iconImage;
    private Outline readyGlowOutline;
    private Image cooldownOverlay;
    private TextMeshProUGUI cooldownTimerText;
    private TextMeshProUGUI statusBadgeText;

    // VFX Overlay singkat di pinggir layar (kilat ungu)
    private Image purpleFlashOverlay;
    private float purpleFlashAlpha = 0f;

    private static Sprite solidWhiteSprite;

    private static readonly Color ColArcanePurple = new Color(0.76f, 0.24f, 1f, 1f);
    private static readonly Color ColMagentaFire = new Color(0.96f, 0.22f, 0.80f, 1f);
    private static readonly Color ColReadyGold = new Color(1f, 0.85f, 0.34f, 1f);

    public bool IsReady => remainingCooldown <= 0f && !isCasting;
    public float RemainingCooldown => remainingCooldown;

    private static bool sceneHookRegistered = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        if (sceneHookRegistered) return;
        sceneHookRegistered = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureInMekanik();
    }

    private static void EnsureInMekanik()
    {
        if (FindFirstObjectByType<WaveSpawner>() == null) return;
        if (FindFirstObjectByType<GargoyleBreathSkill>(FindObjectsInactive.Include) != null) return;

        GameObject existingBtn = GameObject.Find("GargoyleBreathButton");
        if (existingBtn != null)
        {
            existingBtn.AddComponent<GargoyleBreathSkill>();
            return;
        }

        GameObject uiMgr = GameObject.Find("#UIManager");
        if (uiMgr != null) uiMgr.AddComponent<GargoyleBreathSkill>();
        else new GameObject("#GargoyleBreathSkill").AddComponent<GargoyleBreathSkill>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        remainingCooldown = 0f; // Siap digunakan sejak awal agar pemain bisa langsung mencoba saat darurat!
        BuildSkillButtonUI();
        UpdateCooldownVisuals();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        // Tick cooldown saat gameplay berjalan normal (mengikuti Time.deltaTime agar sinkron 1x/2x & berhenti saat Pause)
        if (remainingCooldown > 0f && Time.timeScale > 0.001f)
        {
            remainingCooldown = Mathf.Max(0f, remainingCooldown - Time.deltaTime);
            UpdateCooldownVisuals();
        }

        // Denyut lembut aura ungu-emas di pinggir luar tombol saat skill READY (tidak menutupi ikon Gargoyle!)
        if (readyGlowOutline != null && buttonRoot != null)
        {
            bool ready = IsReady;
            readyGlowOutline.enabled = ready;
            if (ready)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
                readyGlowOutline.effectColor = Color.Lerp(ColArcanePurple, ColReadyGold, pulse * 0.55f);
                float dist = Mathf.Lerp(3.5f, 6.0f, pulse);
                readyGlowOutline.effectDistance = new Vector2(dist, -dist);
                buttonRoot.transform.localScale = Vector3.one * Mathf.Lerp(1.0f, 1.04f, pulse);
            }
            else
            {
                buttonRoot.transform.localScale = Vector3.one;
            }
        }

        // Fade out kilatan ungu layar
        if (purpleFlashOverlay != null && purpleFlashAlpha > 0f)
        {
            purpleFlashAlpha = Mathf.MoveTowards(purpleFlashAlpha, 0f, Time.unscaledDeltaTime * 1.4f);
            purpleFlashOverlay.color = new Color(0.68f, 0.16f, 0.96f, purpleFlashAlpha);
            purpleFlashOverlay.enabled = purpleFlashAlpha > 0.01f;
        }

        // Hotkey PC (Space atau Q) untuk kenyamanan pemain Desktop; di Android langsung Tap tombol HUD!
        CheckKeyboardShortcut();
    }

    private void CheckKeyboardShortcut()
    {
        if (PauseMenuUI.IsPaused || VictoryPanelUI.IsShowing) return;
        if (CastleHealth.Instance != null && CastleHealth.Instance.IsDestroyed) return;
        if (InventoryGridManager.Instance != null && InventoryGridManager.Instance.IsInventoryOpen) return;
        if (EncyclopediaUI.Instance != null && EncyclopediaUI.Instance.IsOpen) return;

        bool pressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.qKey.wasPressedThisFrame))
        {
            pressed = true;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Q))
        {
            pressed = true;
        }
#endif
        if (pressed)
        {
            TryActivateSkill();
        }
    }

    public void TryActivateSkill()
    {
        if (PauseMenuUI.IsPaused || VictoryPanelUI.IsShowing) return;
        if (CastleHealth.Instance != null && CastleHealth.Instance.IsDestroyed) return;

        if (!IsReady)
        {
            AudioManager.Instance?.PlayLockedSFX();
            TutorialManager.ShowToast($"⏳ Gargoyle Breath mengisi energi... ({Mathf.CeilToInt(remainingCooldown)}s lagi)", 1.6f);
            return;
        }

        remainingCooldown = cooldownDuration;
        isCasting = true;
        UpdateCooldownVisuals();

        StartCoroutine(ExecuteGargoyleBreathRoutine());
    }

    private IEnumerator ExecuteGargoyleBreathRoutine()
    {
        // 1. Tentukan posisi kedua patung Gargoyle di atas gerbang (relatif terhadap posisi Player di benteng)
        Vector3 baseGatePos = new Vector3(-7.77f, 1.12f, 0f);
        GameObject playerObj = GameObject.Find("Player");
        if (playerObj != null)
        {
            baseGatePos = playerObj.transform.position;
        }

        Vector3 gargoyleTopMouth = new Vector3(baseGatePos.x + 1.48f, baseGatePos.y - 0.55f, -1.25f);
        Vector3 gargoyleLowMouth = new Vector3(baseGatePos.x + 2.15f, baseGatePos.y - 1.38f, -1.25f);

        // 2. Suara raungan batu Gargoyle & semburan api ungu + Camera Shake + Kilat Ungu
        AudioManager.Instance?.PlayGargoyleBreathSFX();
        CombatVisualFeedback.TriggerCameraShake(0.24f, 0.48f);
        purpleFlashAlpha = 0.28f;

        // 3. Patung Gargoyle menyala terang & mengeluarkan cincin energi ungu
        StartCoroutine(SpawnGargoyleEyeGlow(gargoyleTopMouth, 1.30f));
        StartCoroutine(SpawnGargoyleEyeGlow(gargoyleLowMouth, 1.30f));

        // 4. Semburan gelombang lidah api ungu besar selama ~1.10 detik menyapu arena depan gerbang!
        StartCoroutine(SpawnFlameStreamRoutine(gargoyleTopMouth, gargoyleLowMouth, 1.10f));

        // Jeda 0.14s agar api terlihat menyentuh barisan depan musuh sebelum hit diterapkan
        yield return new WaitForSeconds(0.14f);

        // Hitung damage berskala terhadap Total Damage Player saat ini
        float totalPlayerDmg = 5f;
        if (PlayerStatsManager.Instance != null)
        {
            totalPlayerDmg = Mathf.Max(totalPlayerDmg, PlayerStatsManager.Instance.TotalDamage);
        }
        float flameDamage = Mathf.Round(Mathf.Max(minimumFlameDamage, totalPlayerDmg * damageMultiplier));

        // Terapkan Stun + Knockback + Flame Damage ke seluruh musuh hidup dalam jangkauan semburan!
        int affectedCount = 0;
        var snapshot = new List<EnemyController>(EnemyController.AllEnemies);
        for (int i = 0; i < snapshot.Count; i++)
        {
            EnemyController enemy = snapshot[i];
            if (enemy == null || enemy.CurrentState == EnemyState.Dead || enemy.CurrentHealth <= 0f) continue;

            if (enemy.transform.position.x <= breathMaxReachX)
            {
                enemy.ApplyStunAndKnockback(stunDuration, knockbackDistance, flameDamage);
                affectedCount++;
            }
        }

        if (affectedCount > 0)
        {
            TutorialManager.ShowToast($"🔥 GARGOYLE BREATH! {affectedCount} musuh terpental & STUN ({stunDuration:0.#}s)!", 2.4f);
        }
        else
        {
            TutorialManager.ShowToast("🔥 GARGOYLE BREATH menyapu gerbang!", 1.8f);
        }

        yield return new WaitForSeconds(0.96f);
        isCasting = false;
        UpdateCooldownVisuals();
    }

    private IEnumerator SpawnGargoyleEyeGlow(Vector3 mouthPos, float duration)
    {
        GameObject glowGo = new GameObject("GargoyleEyeFlare");
        glowGo.transform.position = mouthPos;
        SpriteRenderer sr = glowGo.AddComponent<SpriteRenderer>();
        sr.sprite = ProjectileImpactVFX.GetSoftGlowSprite();
        sr.color = ColMagentaFire;
        sr.sortingOrder = 28;

        // Cincin sihir pembuka di mulut patung
        ProjectileImpactVFX.SpawnEnemyClickRipple(mouthPos, ColArcanePurple);

        float t = 0f;
        while (t < duration && glowGo != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            float intensity = p < 0.15f ? (p / 0.15f) : (1f - (p - 0.15f) / 0.85f);
            float pulse = 1.15f + 0.35f * Mathf.Sin(t * 28f);
            glowGo.transform.localScale = Vector3.one * (1.35f * pulse * Mathf.Max(0.25f, intensity));
            sr.color = Color.Lerp(ColArcanePurple, Color.white, 0.35f * intensity) * new Color(1f, 1f, 1f, intensity * 0.92f);
            yield return null;
        }
        if (glowGo != null) Destroy(glowGo);
    }

    private IEnumerator SpawnFlameStreamRoutine(Vector3 mouthA, Vector3 mouthB, float streamDuration)
    {
        float elapsed = 0f;
        float spawnInterval = 0.018f;
        float acc = 0f;
        Sprite glow = ProjectileImpactVFX.GetSoftGlowSprite();

        while (elapsed < streamDuration)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            acc += dt;

            while (acc >= spawnInterval)
            {
                acc -= spawnInterval;
                bool useTop = Random.value > 0.45f;
                Vector3 origin = useTop ? mouthA : mouthB;
                origin += new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(-0.16f, 0.16f), 0f);

                // Arah semburan menyapu ke kanan-bawah menuju seluruh lane jalan musuh (x: -4 s/d +5.5, y: -4.0 s/d -0.6)
                Vector3 targetLane = new Vector3(
                    Random.Range(-2.5f, breathMaxReachX + 0.6f),
                    Random.Range(-3.9f, -0.7f),
                    -1.2f);
                Vector2 dir = ((Vector2)(targetLane - origin)).normalized;
                float spd = Random.Range(10.5f, 18.5f);

                Color c;
                float roll = Random.value;
                if (roll < 0.22f) c = new Color(1f, 0.86f, 1f, 0.95f);        // Inti api putih-ungu menyala
                else if (roll < 0.62f) c = ColMagentaFire;                     // Lidah api magenta
                else c = ColArcanePurple;                                      // Aura ungu gelap

                float startSz = Random.Range(0.42f, 0.82f);
                float endSz = startSz * Random.Range(1.75f, 2.55f);
                float life = Random.Range(0.36f, 0.62f);

                StartCoroutine(AnimateFlameTongue(origin, glow, c, dir * spd, startSz, endSz, life));
            }
            yield return null;
        }
    }

    private IEnumerator AnimateFlameTongue(Vector3 startPos, Sprite sprite, Color col, Vector2 vel, float startSz, float endSz, float dur)
    {
        GameObject go = new GameObject("GargoyleFlameP");
        go.transform.position = startPos;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = col;
        sr.sortingOrder = Random.value > 0.5f ? 28 : 27;

        float elapsed = 0f;
        float wobblePhase = Random.Range(0f, Mathf.PI * 2f);
        while (elapsed < dur && go != null)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / dur);

            vel *= Mathf.Clamp01(1f - 1.25f * dt);
            float wobbleY = Mathf.Sin(elapsed * 16f + wobblePhase) * 1.4f;
            go.transform.position += new Vector3(vel.x * dt, (vel.y + wobbleY) * dt, 0f);
            go.transform.localScale = Vector3.one * Mathf.Lerp(startSz, endSz, t);

            Color cur = Color.Lerp(col, new Color(0.28f, 0.05f, 0.45f, 1f), t * 0.8f);
            cur.a = (1f - t * t) * col.a;
            sr.color = cur;
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private void BuildSkillButtonUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        // 1. Kilatan ungu layar singkat saat skill dipicu (non-blocking)
        GameObject flashGo = new GameObject("GargoylePurpleFlash", typeof(RectTransform), typeof(Image));
        flashGo.transform.SetParent(canvas.transform, false);
        RectTransform fRt = flashGo.GetComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.offsetMin = Vector2.zero;
        fRt.offsetMax = Vector2.zero;
        purpleFlashOverlay = flashGo.GetComponent<Image>();
        purpleFlashOverlay.color = new Color(0.68f, 0.16f, 0.96f, 0f);
        purpleFlashOverlay.raycastTarget = false;
        purpleFlashOverlay.enabled = false;

        // 2. Gunakan tombol HUD GargoyleBreathButton yang sudah ada di Canvas (terlihat langsung di Scene Editor!),
        //    atau buat secara dinamis jika belum ada di hierarki Canvas.
        Transform existingBtnTransform = canvas.transform.Find("GargoyleBreathButton");
        if (existingBtnTransform != null)
        {
            buttonRoot = existingBtnTransform.gameObject;
        }
        else if (gameObject.name == "GargoyleBreathButton" && GetComponent<Button>() != null)
        {
            buttonRoot = gameObject;
        }
        else
        {
            buttonRoot = new GameObject("GargoyleBreathButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonRoot.transform.SetParent(canvas.transform, false);
            RectTransform rt = buttonRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(505f, 85f);
            rt.sizeDelta = new Vector2(125f, 125f);
        }

        // Ikon utama tombol (mempertahankan sprite scene jika sudah terpasang, atau memuat dari Resources/UI/UI_GargoyleBreathBtn)
        iconImage = buttonRoot.GetComponent<Image>();
        if (iconImage == null) iconImage = buttonRoot.AddComponent<Image>();
        Sprite loadedSprite = customButtonSprite != null ? customButtonSprite
            : (iconImage.sprite != null ? iconImage.sprite : Resources.Load<Sprite>("UI/UI_GargoyleBreathBtn"));
        if (loadedSprite != null)
        {
            iconImage.sprite = loadedSprite;
            iconImage.color = Color.white;
            iconImage.preserveAspect = true;
        }
        else
        {
            iconImage.color = new Color(0.24f, 0.10f, 0.34f, 1f);
        }

        // Glow Outline di sekeliling luar frame (tidak pernah menutupi gambar Gargoyle!)
        readyGlowOutline = buttonRoot.GetComponent<Outline>();
        if (readyGlowOutline == null) readyGlowOutline = buttonRoot.AddComponent<Outline>();
        readyGlowOutline.effectColor = ColArcanePurple;
        readyGlowOutline.effectDistance = new Vector2(4.5f, -4.5f);

        skillButton = buttonRoot.GetComponent<Button>();
        if (skillButton == null) skillButton = buttonRoot.AddComponent<Button>();
        skillButton.targetGraphic = iconImage;
        AudioManager.MarkCustomAudioButton(skillButton, true);
        skillButton.onClick.RemoveListener(TryActivateSkill);
        skillButton.onClick.AddListener(TryActivateSkill);

        // Overlay gelap Radial 360 untuk visual cooldown 35 detik!
        GameObject cdGo = new GameObject("CooldownOverlay", typeof(RectTransform), typeof(Image));
        cdGo.transform.SetParent(buttonRoot.transform, false);
        RectTransform cdRt = cdGo.GetComponent<RectTransform>();
        cdRt.anchorMin = Vector2.zero;
        cdRt.anchorMax = Vector2.one;
        cdRt.offsetMin = new Vector2(5f, 5f);
        cdRt.offsetMax = new Vector2(-5f, -5f);
        cooldownOverlay = cdGo.GetComponent<Image>();
        cooldownOverlay.sprite = GetSolidWhiteSprite();
        cooldownOverlay.type = Image.Type.Filled;
        cooldownOverlay.fillMethod = Image.FillMethod.Radial360;
        cooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
        cooldownOverlay.fillClockwise = false;
        cooldownOverlay.color = new Color(0.04f, 0.02f, 0.08f, 0.78f);
        cooldownOverlay.raycastTarget = false;

        // Angka Cooldown besar di tengah tombol (misal "35s")
        GameObject numGo = new GameObject("CooldownText", typeof(RectTransform), typeof(TextMeshProUGUI));
        numGo.transform.SetParent(buttonRoot.transform, false);
        RectTransform nRt = numGo.GetComponent<RectTransform>();
        nRt.anchorMin = Vector2.zero;
        nRt.anchorMax = Vector2.one;
        nRt.offsetMin = Vector2.zero;
        nRt.offsetMax = Vector2.zero;
        cooldownTimerText = numGo.GetComponent<TextMeshProUGUI>();
        if (font != null) cooldownTimerText.font = font;
        cooldownTimerText.fontSize = 32f;
        cooldownTimerText.fontStyle = FontStyles.Bold;
        cooldownTimerText.color = Color.white;
        cooldownTimerText.alignment = TextAlignmentOptions.Center;
        cooldownTimerText.outlineWidth = 0.25f;
        cooldownTimerText.outlineColor = new Color32(10, 4, 18, 255);
        cooldownTimerText.raycastTarget = false;

        // Badge bawah tipis ("BREATH" / "SIAP")
        GameObject badgeGo = new GameObject("SkillBadge", typeof(RectTransform), typeof(Image));
        badgeGo.transform.SetParent(buttonRoot.transform, false);
        RectTransform bRt = badgeGo.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0.5f, 0f);
        bRt.anchorMax = new Vector2(0.5f, 0f);
        bRt.pivot = new Vector2(0.5f, 0f);
        bRt.anchoredPosition = new Vector2(0f, -6f);
        bRt.sizeDelta = new Vector2(114f, 24f);
        Image bBg = badgeGo.GetComponent<Image>();
        bBg.color = new Color(0.10f, 0.05f, 0.16f, 0.94f);
        bBg.raycastTarget = false;

        GameObject bTxtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        bTxtGo.transform.SetParent(badgeGo.transform, false);
        RectTransform btRt = bTxtGo.GetComponent<RectTransform>();
        btRt.anchorMin = Vector2.zero;
        btRt.anchorMax = Vector2.one;
        btRt.offsetMin = Vector2.zero;
        btRt.offsetMax = Vector2.zero;
        statusBadgeText = bTxtGo.GetComponent<TextMeshProUGUI>();
        if (font != null) statusBadgeText.font = font;
        statusBadgeText.fontSize = 13.5f;
        statusBadgeText.fontStyle = FontStyles.Bold;
        statusBadgeText.alignment = TextAlignmentOptions.Center;
        statusBadgeText.raycastTarget = false;
    }

    private void UpdateCooldownVisuals()
    {
        if (cooldownOverlay == null || cooldownTimerText == null || statusBadgeText == null) return;

        bool ready = IsReady;
        if (ready)
        {
            cooldownOverlay.enabled = false;
            cooldownTimerText.enabled = false;
            statusBadgeText.text = "BREATH • SIAP";
            statusBadgeText.color = ColReadyGold;
            if (iconImage != null) iconImage.color = Color.white;
        }
        else
        {
            cooldownOverlay.enabled = true;
            cooldownOverlay.fillAmount = Mathf.Clamp01(remainingCooldown / Mathf.Max(1f, cooldownDuration));
            cooldownTimerText.enabled = true;
            cooldownTimerText.text = $"{Mathf.CeilToInt(remainingCooldown)}s";
            statusBadgeText.text = "GARGOYLE";
            statusBadgeText.color = new Color(0.74f, 0.64f, 0.86f, 1f);
            if (iconImage != null) iconImage.color = new Color(0.68f, 0.62f, 0.74f, 1f);
        }
    }

    private static Sprite GetSolidWhiteSprite()
    {
        if (solidWhiteSprite != null) return solidWhiteSprite;
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] cols = new Color[16];
        for (int i = 0; i < 16; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        solidWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return solidWhiteSprite;
    }
}
