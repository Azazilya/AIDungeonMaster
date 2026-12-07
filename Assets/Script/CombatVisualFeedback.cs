using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pusat feedback visual & game feel Dark-Gothic untuk scene Mekanik:
/// 1. Floating Damage Numbers & Crit Pop-up (warna emas untuk hit besar / Crit, hijau untuk Heal).
/// 2. Top-Screen Boss HP Bar besar (delayed golden drain bar) saat MiniBoss / Boss / WorldBoss aktif.
/// 3. Micro Camera Shake saat MiniBoss/Boss memukul Gerbang & saat Crit besar.
/// 4. Gate Hit Red Vignette Flash & Low-HP (< 30%) pulsing warning vignette.
/// 5. VFX Merge Spark (ledakan partikel emas & ungu + shockwave ring) saat Merge berhasil di Crafting.
/// </summary>
public class CombatVisualFeedback : MonoBehaviour
{
    public static CombatVisualFeedback Instance { get; private set; }

    private Canvas rootCanvas;
    private RectTransform rootCanvasRt;
    private RectTransform floatingNumbersLayer;
    private RectTransform mergeVfxLayer;

    // Boss HP Bar UI (Top-Center di bawah Wave Info)
    private GameObject bossBarRoot;
    private CanvasGroup bossBarGroup;
    private TextMeshProUGUI bossTitleText;
    private TextMeshProUGUI bossHpValueText;
    private Image bossFillImage;
    private Image bossTrailImage;
    private float bossTrailRatio = 1f;

    // Vignette Merah (Gate Hit Flash + Low HP < 30% Pulse)
    private Image vignetteImage;
    private GameObject lowHpHintObj;
    private float hitFlashAlpha = 0f;

    // Camera Shake state
    private Camera mainCamera;
    private Vector3 cameraBasePos;
    private bool cameraBaseCaptured = false;
    private float shakeTimer = 0f;
    private float shakeDuration = 0.2f;
    private float shakeIntensity = 0f;

    // Shared procedural textures
    private static Sprite softGlowSprite;
    private static Sprite ringSprite;
    private static Sprite vignetteSprite;

    // Active boss registry
    private static readonly List<EnemyController> ActiveBosses = new List<EnemyController>();

    private static readonly Color ColNormalDmg = new Color(1f, 0.96f, 0.88f, 1f);
    private static readonly Color ColBigCritGold = new Color(1f, 0.82f, 0.18f, 1f);
    private static readonly Color ColHealGreen = new Color(0.35f, 0.96f, 0.55f, 1f);
    private static readonly Color ColArcanePurple = new Color(0.75f, 0.36f, 1f, 1f);
    private static readonly Color ColArcaneCyan = new Color(0.35f, 0.86f, 1f, 1f);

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
        ActiveBosses.Clear();
        if (FindFirstObjectByType<WaveSpawner>() == null) return;
        if (FindFirstObjectByType<CombatVisualFeedback>(FindObjectsInactive.Include) != null) return;

        GameObject uiMgr = GameObject.Find("#UIManager");
        if (uiMgr != null) uiMgr.AddComponent<CombatVisualFeedback>();
        else new GameObject("#CombatVisualFeedback").AddComponent<CombatVisualFeedback>();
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
        EnsureBuilt();
        CaptureBaseCameraPosition();
    }

    private void OnDestroy()
    {
        RestoreCameraPosition();
        if (Instance == this) Instance = null;
    }

    public static void RegisterBoss(EnemyController boss)
    {
        if (boss != null && !ActiveBosses.Contains(boss))
        {
            ActiveBosses.Add(boss);
        }
    }

    public static void UnregisterBoss(EnemyController boss)
    {
        if (boss != null)
        {
            ActiveBosses.Remove(boss);
        }
    }

    /// <summary>
    /// Memunculkan angka damage melayang di atas musuh. Hit besar (>= 25) atau Crit tampil emas besar!
    /// </summary>
    public static void SpawnDamageNumber(Vector3 worldPos, float damage, bool isCrit = false)
    {
        if (Instance == null) return;
        Instance.SpawnFloatingTextInternal(worldPos, damage, isCrit, isHeal: false);
    }

    /// <summary>
    /// Memunculkan angka pemulihan hijau (+HP) di layar saat menggunakan Health Potion.
    /// </summary>
    public static void SpawnHealNumber(float healAmount)
    {
        if (Instance == null || healAmount <= 0f) return;
        Vector3 gatePos = new Vector3(-5.2f, -1.2f, 0f);
        GameObject playerObj = GameObject.Find("Player");
        if (playerObj != null) gatePos = playerObj.transform.position + Vector3.up * 0.8f;
        Instance.SpawnFloatingTextInternal(gatePos, healAmount, isCrit: true, isHeal: true);
    }

    /// <summary>
    /// Memicu getaran kamera halus (micro camera shake).
    /// </summary>
    public static void TriggerCameraShake(float intensity, float duration)
    {
        if (Instance == null) return;
        Instance.CaptureBaseCameraPosition();
        if (intensity >= Instance.shakeIntensity || Instance.shakeTimer <= 0f)
        {
            Instance.shakeIntensity = Mathf.Clamp(intensity, 0.02f, 0.55f);
            Instance.shakeDuration = Mathf.Max(0.06f, duration);
            Instance.shakeTimer = Instance.shakeDuration;
        }
    }

    /// <summary>
    /// Memicu kilatan vignette merah di pinggir layar saat Gerbang terkena serangan.
    /// </summary>
    public static void TriggerGateHitFlash(float strength = 0.42f)
    {
        if (Instance == null) return;
        Instance.hitFlashAlpha = Mathf.Max(Instance.hitFlashAlpha, Mathf.Clamp(strength, 0.2f, 0.72f));
    }

    /// <summary>
    /// Memunculkan kilatan partikel emas/ungu + shockwave ring tepat di atas slot hasil Merge di Crafting!
    /// </summary>
    public static void SpawnMergeSparkUI(RectTransform slotRect, ItemTier resultTier)
    {
        if (Instance == null || slotRect == null) return;
        Instance.EnsureBuilt();
        if (Instance.mergeVfxLayer == null || Instance.rootCanvasRt == null) return;

        Instance.mergeVfxLayer.SetAsLastSibling();
        Instance.StartCoroutine(Instance.MergeSparkRoutine(slotRect, resultTier));
    }

    private void Update()
    {
        UpdateCameraShake();
        UpdateVignette();
        UpdateBossHealthBar();
    }

    private void CaptureBaseCameraPosition()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera != null && !cameraBaseCaptured)
        {
            cameraBasePos = mainCamera.transform.position;
            cameraBaseCaptured = true;
        }
    }

    private void RestoreCameraPosition()
    {
        if (mainCamera != null && cameraBaseCaptured)
        {
            mainCamera.transform.position = cameraBasePos;
        }
    }

    private void UpdateCameraShake()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera != null && !cameraBaseCaptured)
            {
                cameraBasePos = mainCamera.transform.position;
                cameraBaseCaptured = true;
            }
            return;
        }

        if (shakeTimer > 0f && Time.timeScale > 0.001f)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(shakeTimer / Mathf.Max(0.01f, shakeDuration));
            float damped = shakeIntensity * progress * progress;
            float ox = (Random.value * 2f - 1f) * damped;
            float oy = (Random.value * 2f - 1f) * damped;
            mainCamera.transform.position = new Vector3(cameraBasePos.x + ox, cameraBasePos.y + oy, cameraBasePos.z);

            if (shakeTimer <= 0f)
            {
                mainCamera.transform.position = cameraBasePos;
                shakeIntensity = 0f;
            }
        }
    }

    private void UpdateVignette()
    {
        if (vignetteImage == null) return;

        if (hitFlashAlpha > 0f)
        {
            hitFlashAlpha = Mathf.MoveTowards(hitFlashAlpha, 0f, Time.unscaledDeltaTime * 1.45f);
        }

        float lowHpPulse = 0f;
        bool isLowHp = false;

        if (CastleHealth.Instance != null && !CastleHealth.Instance.IsDestroyed && CastleHealth.Instance.MaxHealth > 0f)
        {
            float hpRatio = CastleHealth.Instance.CurrentHealth / CastleHealth.Instance.MaxHealth;
            if (hpRatio > 0f && hpRatio < 0.30f)
            {
                isLowHp = true;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f);
                lowHpPulse = Mathf.Lerp(0.18f, 0.50f, pulse);
            }
        }

        float finalAlpha = Mathf.Max(hitFlashAlpha, lowHpPulse);
        vignetteImage.color = new Color(0.85f, 0.05f, 0.08f, finalAlpha);
        vignetteImage.enabled = finalAlpha > 0.01f;

        if (lowHpHintObj != null)
        {
            bool showHint = isLowHp && Time.timeScale > 0.001f;
            if (lowHpHintObj.activeSelf != showHint) lowHpHintObj.SetActive(showHint);
        }
    }

    private void UpdateBossHealthBar()
    {
        if (bossBarRoot == null) return;

        // Bersihkan referensi boss yang sudah hancur/mati
        for (int i = ActiveBosses.Count - 1; i >= 0; i--)
        {
            if (ActiveBosses[i] == null || ActiveBosses[i].CurrentState == EnemyState.Dead || ActiveBosses[i].CurrentHealth <= 0f)
            {
                ActiveBosses.RemoveAt(i);
            }
        }

        if (ActiveBosses.Count == 0)
        {
            if (bossBarRoot.activeSelf)
            {
                bossBarGroup.alpha = Mathf.MoveTowards(bossBarGroup.alpha, 0f, Time.unscaledDeltaTime * 3.5f);
                if (bossBarGroup.alpha <= 0.01f)
                {
                    bossBarRoot.SetActive(false);
                    bossTrailRatio = 1f;
                }
            }
            return;
        }

        if (!bossBarRoot.activeSelf)
        {
            bossBarRoot.SetActive(true);
            bossBarGroup.alpha = 0f;
            bossTrailRatio = 1f;
        }

        bossBarGroup.alpha = Mathf.MoveTowards(bossBarGroup.alpha, 1f, Time.unscaledDeltaTime * 4f);

        float sumCur = 0f;
        float sumMax = 0f;
        EnemyController primaryBoss = ActiveBosses[0];

        foreach (var b in ActiveBosses)
        {
            sumCur += Mathf.Max(0f, b.CurrentHealth);
            sumMax += Mathf.Max(1f, b.MaxHealth);
            if (b.MaxHealth > primaryBoss.MaxHealth) primaryBoss = b;
        }

        float ratio = sumMax > 0f ? Mathf.Clamp01(sumCur / sumMax) : 0f;
        bossFillImage.fillAmount = ratio;

        if (bossTrailRatio > ratio)
        {
            bossTrailRatio = Mathf.MoveTowards(bossTrailRatio, ratio, Time.deltaTime * 0.65f);
        }
        else
        {
            bossTrailRatio = ratio;
        }
        bossTrailImage.fillAmount = bossTrailRatio;

        string bossName = primaryBoss.name.Contains("WORLDBOSS") ? "WORLD BOSS: CELESTIAL SERAPH"
            : primaryBoss.name.Contains("MINIBOSS") ? "MINI BOSS: PALADIN SENTINEL"
            : "BOSS: CRUSADE OVERLORD";

        bossTitleText.text = ActiveBosses.Count > 1
            ? $"☠ {bossName}  (+{ActiveBosses.Count - 1} BOSS AKTIF)"
            : $"☠ {bossName}";

        bossHpValueText.text = $"{Mathf.CeilToInt(sumCur):N0} / {Mathf.CeilToInt(sumMax):N0}";
    }

    private void SpawnFloatingTextInternal(Vector3 worldPos, float amount, bool isCrit, bool isHeal)
    {
        EnsureBuilt();
        if (floatingNumbersLayer == null || rootCanvasRt == null) return;
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return;

        bool isBigHit = !isHeal && (isCrit || amount >= 25f);
        Vector3 jitter = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.45f, 0.85f), 0f);
        Vector2 screenPos = mainCamera.WorldToScreenPoint(worldPos + jitter);

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rootCanvasRt, screenPos, rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCamera, out Vector2 localPos))
        {
            return;
        }

        GameObject go = new GameObject("DmgPop", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(floatingNumbersLayer, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = localPos;
        rt.sizeDelta = new Vector2(220f, 52f);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        tmp.fontStyle = FontStyles.Bold;

        int rounded = Mathf.Max(1, Mathf.RoundToInt(amount));
        if (isHeal)
        {
            tmp.text = $"+{rounded} HP";
            tmp.color = ColHealGreen;
            tmp.fontSize = 30f;
        }
        else if (isCrit)
        {
            tmp.text = $"CRIT -{rounded}!";
            tmp.color = ColBigCritGold;
            tmp.fontSize = 34f;
        }
        else if (isBigHit)
        {
            tmp.text = $"-{rounded}!";
            tmp.color = ColBigCritGold;
            tmp.fontSize = 30f;
        }
        else
        {
            tmp.text = $"-{rounded}";
            tmp.color = ColNormalDmg;
            tmp.fontSize = 23f;
        }

        // Outline gelap tajam agar terbaca jelas di atas musuh & latar gelap
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = new Color32(14, 10, 14, 240);

        StartCoroutine(AnimateFloatingNumber(rt, tmp, isBigHit || isHeal));
    }

    private IEnumerator AnimateFloatingNumber(RectTransform rt, TextMeshProUGUI tmp, bool punchy)
    {
        float duration = punchy ? 0.90f : 0.72f;
        float elapsed = 0f;
        Vector2 startPos = rt.anchoredPosition;
        float driftX = Random.Range(-22f, 22f);
        float riseY = punchy ? 92f : 68f;
        Color baseCol = tmp.color;

        while (elapsed < duration && rt != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Ease-out naik ke atas
            float easeOut = 1f - (1f - t) * (1f - t);
            rt.anchoredPosition = startPos + new Vector2(driftX * t, riseY * easeOut);

            // Punch scale di 20% awal
            float scale;
            if (t < 0.18f)
            {
                scale = Mathf.Lerp(0.55f, punchy ? 1.38f : 1.14f, t / 0.18f);
            }
            else
            {
                scale = Mathf.Lerp(punchy ? 1.38f : 1.14f, 0.92f, (t - 0.18f) / 0.82f);
            }
            rt.localScale = Vector3.one * scale;

            // Fade out di 35% akhir
            float alpha = t > 0.65f ? 1f - ((t - 0.65f) / 0.35f) : 1f;
            tmp.color = new Color(baseCol.r, baseCol.g, baseCol.b, Mathf.Clamp01(alpha));

            yield return null;
        }

        if (rt != null) Destroy(rt.gameObject);
    }

    private IEnumerator MergeSparkRoutine(RectTransform targetSlotRt, ItemTier resultTier)
    {
        Vector3[] corners = new Vector3[4];
        targetSlotRt.GetWorldCorners(corners);
        Vector3 worldCenter = (corners[0] + corners[2]) * 0.5f;
        Vector2 centerLocal = rootCanvasRt.InverseTransformPoint(worldCenter);

        bool isTier3 = resultTier == ItemTier.Tier3;
        int sparkCount = isTier3 ? 28 : 18;

        // 1. Shockwave Ring meluas
        StartCoroutine(AnimateShockwaveRing(centerLocal, isTier3 ? ColBigCritGold : ColArcanePurple, isTier3 ? 240f : 175f, 0.45f));
        if (isTier3)
        {
            StartCoroutine(AnimateShockwaveRing(centerLocal, ColArcanePurple, 290f, 0.58f));
        }

        // 2. Ledakan Partikel Emas & Ungu
        Sprite glow = GetSoftGlowSprite();
        for (int i = 0; i < sparkCount; i++)
        {
            float angle = (i / (float)sparkCount) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
            float dist = Random.Range(isTier3 ? 75f : 55f, isTier3 ? 175f : 130f);
            float size = Random.Range(isTier3 ? 16f : 12f, isTier3 ? 30f : 24f);
            float dur = Random.Range(0.38f, 0.62f);

            Color c;
            int pick = i % 3;
            if (isTier3)
                c = pick == 0 ? ColBigCritGold : (pick == 1 ? ColArcanePurple : Color.white);
            else
                c = pick == 0 ? ColArcanePurple : (pick == 1 ? ColBigCritGold : ColArcaneCyan);

            GameObject pGo = new GameObject("Spark", typeof(RectTransform), typeof(Image));
            pGo.transform.SetParent(mergeVfxLayer, false);
            RectTransform pRt = pGo.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0.5f);
            pRt.anchorMax = new Vector2(0.5f, 0.5f);
            pRt.anchoredPosition = centerLocal;
            pRt.sizeDelta = new Vector2(size, size);

            Image pImg = pGo.GetComponent<Image>();
            pImg.sprite = glow;
            pImg.color = c;
            pImg.raycastTarget = false;

            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            StartCoroutine(AnimateSparkParticle(pRt, pImg, centerLocal, dir * dist, dur));
        }

        // 3. Label Pop "✦ MERGE! ✦" atau "★ MASTERWORK! ★"
        GameObject lblGo = new GameObject("MergeLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        lblGo.transform.SetParent(mergeVfxLayer, false);
        RectTransform lRt = lblGo.GetComponent<RectTransform>();
        lRt.anchorMin = new Vector2(0.5f, 0.5f);
        lRt.anchorMax = new Vector2(0.5f, 0.5f);
        lRt.anchoredPosition = centerLocal + new Vector2(0f, 34f);
        lRt.sizeDelta = new Vector2(320f, 54f);

        TextMeshProUGUI tmp = lblGo.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = isTier3 ? "★ MASTERWORK! ★" : "✦ MERGE! ✦";
        tmp.fontSize = isTier3 ? 30f : 25f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = isTier3 ? ColBigCritGold : ColArcanePurple;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = new Color32(12, 8, 16, 255);

        StartCoroutine(AnimateFloatingNumber(lRt, tmp, punchy: true));
        yield break;
    }

    private IEnumerator AnimateShockwaveRing(Vector2 center, Color color, float maxSize, float duration)
    {
        GameObject rGo = new GameObject("MergeRing", typeof(RectTransform), typeof(Image));
        rGo.transform.SetParent(mergeVfxLayer, false);
        RectTransform rt = rGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = center;
        rt.sizeDelta = new Vector2(32f, 32f);

        Image img = rGo.GetComponent<Image>();
        img.sprite = GetRingSprite();
        img.color = color;
        img.raycastTarget = false;

        float t = 0f;
        while (t < duration && rt != null)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duration);
            float ease = 1f - (1f - p) * (1f - p);
            float sz = Mathf.Lerp(32f, maxSize, ease);
            rt.sizeDelta = new Vector2(sz, sz);
            img.color = new Color(color.r, color.g, color.b, (1f - p) * 0.92f);
            yield return null;
        }
        if (rGo != null) Destroy(rGo);
    }

    private IEnumerator AnimateSparkParticle(RectTransform rt, Image img, Vector2 start, Vector2 delta, float duration)
    {
        float t = 0f;
        Color baseCol = img.color;
        while (t < duration && rt != null)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duration);
            float ease = 1f - (1f - p) * (1f - p);
            rt.anchoredPosition = start + delta * ease + new Vector2(0f, -18f * p * p);
            rt.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.1f, p);
            img.color = new Color(baseCol.r, baseCol.g, baseCol.b, 1f - p);
            yield return null;
        }
        if (rt != null) Destroy(rt.gameObject);
    }

    private void EnsureBuilt()
    {
        if (rootCanvas == null)
        {
            rootCanvas = FindFirstObjectByType<Canvas>();
        }
        if (rootCanvas == null) return;
        rootCanvasRt = rootCanvas.transform as RectTransform;

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        // 1. Floating Damage Layer (non-blocking)
        if (floatingNumbersLayer == null)
        {
            GameObject flGo = new GameObject("FloatingDamageLayer", typeof(RectTransform));
            flGo.transform.SetParent(rootCanvas.transform, false);
            floatingNumbersLayer = flGo.GetComponent<RectTransform>();
            Stretch(floatingNumbersLayer);
        }

        // 2. Low-HP & Gate Hit Red Vignette (full screen, non-blocking)
        if (vignetteImage == null)
        {
            GameObject vigGo = new GameObject("GateVignetteOverlay", typeof(RectTransform), typeof(Image));
            vigGo.transform.SetParent(rootCanvas.transform, false);
            Stretch(vigGo.GetComponent<RectTransform>());
            vignetteImage = vigGo.GetComponent<Image>();
            vignetteImage.sprite = GetVignetteSprite();
            vignetteImage.color = new Color(0.85f, 0.05f, 0.08f, 0f);
            vignetteImage.raycastTarget = false;
            vignetteImage.enabled = false;

            // Pengingat halus HP Kritis (< 30%) di bawah tengah layar
            lowHpHintObj = new GameObject("LowHpWarningBanner", typeof(RectTransform), typeof(Image));
            lowHpHintObj.transform.SetParent(vigGo.transform, false);
            RectTransform lRt = lowHpHintObj.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.5f, 0f);
            lRt.anchorMax = new Vector2(0.5f, 0f);
            lRt.pivot = new Vector2(0.5f, 0f);
            lRt.anchoredPosition = new Vector2(0f, 24f);
            lRt.sizeDelta = new Vector2(560f, 38f);
            Image lBg = lowHpHintObj.GetComponent<Image>();
            lBg.color = new Color(0.26f, 0.03f, 0.05f, 0.88f);
            lBg.raycastTarget = false;

            GameObject lTxtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            lTxtGo.transform.SetParent(lowHpHintObj.transform, false);
            Stretch(lTxtGo.GetComponent<RectTransform>());
            TextMeshProUGUI lTmp = lTxtGo.GetComponent<TextMeshProUGUI>();
            if (font != null) lTmp.font = font;
            lTmp.text = "♥ HP KRITIS (<30%) — Klik 2× Health Potion di Inventory!";
            lTmp.fontSize = 17f;
            lTmp.fontStyle = FontStyles.Bold;
            lTmp.color = new Color(1f, 0.82f, 0.82f, 1f);
            lTmp.alignment = TextAlignmentOptions.Center;
            lTmp.raycastTarget = false;

            lowHpHintObj.SetActive(false);
        }

        // 3. Top-Screen Boss HP Bar (tampil hanya saat MiniBoss/Boss/WorldBoss aktif!)
        if (bossBarRoot == null)
        {
            bossBarRoot = new GameObject("TopBossHealthBar", typeof(RectTransform), typeof(CanvasGroup));
            bossBarRoot.transform.SetParent(rootCanvas.transform, false);
            RectTransform bRt = bossBarRoot.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 1f);
            bRt.anchorMax = new Vector2(0.5f, 1f);
            bRt.pivot = new Vector2(0.5f, 1f);
            bRt.anchoredPosition = new Vector2(0f, -72f);
            bRt.sizeDelta = new Vector2(720f, 60f);

            bossBarGroup = bossBarRoot.GetComponent<CanvasGroup>();
            bossBarGroup.blocksRaycasts = false;
            bossBarGroup.interactable = false;

            // Boss Title di atas bar
            GameObject titleGo = new GameObject("BossTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(bossBarRoot.transform, false);
            RectTransform tRt = titleGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.52f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            bossTitleText = titleGo.GetComponent<TextMeshProUGUI>();
            if (font != null) bossTitleText.font = font;
            bossTitleText.text = "☠ BOSS";
            bossTitleText.fontSize = 18.5f;
            bossTitleText.fontStyle = FontStyles.Bold;
            bossTitleText.color = ColBigCritGold;
            bossTitleText.alignment = TextAlignmentOptions.Center;
            bossTitleText.raycastTarget = false;
            bossTitleText.outlineWidth = 0.22f;
            bossTitleText.outlineColor = new Color32(12, 8, 12, 255);

            // Outer gold-iron border
            GameObject frameGo = new GameObject("BarFrame", typeof(RectTransform), typeof(Image));
            frameGo.transform.SetParent(bossBarRoot.transform, false);
            RectTransform fRt = frameGo.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0.50f);
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            Image fImg = frameGo.GetComponent<Image>();
            fImg.color = new Color(0.68f, 0.48f, 0.16f, 0.98f);
            fImg.raycastTarget = false;

            // Inner dark trough
            GameObject bgGo = new GameObject("BarBg", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(frameGo.transform, false);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = new Vector2(3f, 3f);
            bgRt.offsetMax = new Vector2(-3f, -3f);
            Image bgImg = bgGo.GetComponent<Image>();
            bgImg.color = new Color(0.11f, 0.04f, 0.05f, 0.96f);
            bgImg.raycastTarget = false;

            // Delayed gold drain trail
            GameObject trailGo = new GameObject("TrailFill", typeof(RectTransform), typeof(Image));
            trailGo.transform.SetParent(bgGo.transform, false);
            Stretch(trailGo.GetComponent<RectTransform>());
            bossTrailImage = trailGo.GetComponent<Image>();
            bossTrailImage.sprite = GetSolidWhiteSprite();
            bossTrailImage.type = Image.Type.Filled;
            bossTrailImage.fillMethod = Image.FillMethod.Horizontal;
            bossTrailImage.fillOrigin = 0;
            bossTrailImage.color = new Color(1f, 0.85f, 0.42f, 0.92f);
            bossTrailImage.raycastTarget = false;

            // Main crimson health fill
            GameObject fillGo = new GameObject("MainFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(bgGo.transform, false);
            Stretch(fillGo.GetComponent<RectTransform>());
            bossFillImage = fillGo.GetComponent<Image>();
            bossFillImage.sprite = GetSolidWhiteSprite();
            bossFillImage.type = Image.Type.Filled;
            bossFillImage.fillMethod = Image.FillMethod.Horizontal;
            bossFillImage.fillOrigin = 0;
            bossFillImage.color = new Color(0.84f, 0.13f, 0.16f, 1f);
            bossFillImage.raycastTarget = false;

            // HP Text overlay di tengah bar
            GameObject valGo = new GameObject("HpText", typeof(RectTransform), typeof(TextMeshProUGUI));
            valGo.transform.SetParent(bgGo.transform, false);
            Stretch(valGo.GetComponent<RectTransform>());
            bossHpValueText = valGo.GetComponent<TextMeshProUGUI>();
            if (font != null) bossHpValueText.font = font;
            bossHpValueText.fontSize = 15.5f;
            bossHpValueText.fontStyle = FontStyles.Bold;
            bossHpValueText.color = Color.white;
            bossHpValueText.alignment = TextAlignmentOptions.Center;
            bossHpValueText.raycastTarget = false;

            bossBarRoot.SetActive(false);
        }

        // 4. Merge VFX Layer (paling depan agar tampil di atas PanelInventory!)
        if (mergeVfxLayer == null)
        {
            GameObject mvGo = new GameObject("MergeVfxLayer", typeof(RectTransform));
            mvGo.transform.SetParent(rootCanvas.transform, false);
            mergeVfxLayer = mvGo.GetComponent<RectTransform>();
            Stretch(mergeVfxLayer);
        }
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static Sprite solidWhiteSprite;
    private static Sprite GetSolidWhiteSprite()
    {
        if (solidWhiteSprite != null) return solidWhiteSprite;
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] c = new Color[16];
        for (int i = 0; i < 16; i++) c[i] = Color.white;
        tex.SetPixels(c);
        tex.Apply();
        solidWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return solidWhiteSprite;
    }

    private static Sprite GetSoftGlowSprite()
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
                // Bintang 4-sisi lembut + inti bulat bercahaya
                float core = Mathf.Clamp01(1f - d);
                float star = Mathf.Clamp01(1f - Mathf.Min(Mathf.Abs(dx) * 3.5f + Mathf.Abs(dy) * 0.9f, Mathf.Abs(dy) * 3.5f + Mathf.Abs(dx) * 0.9f));
                float a = Mathf.Clamp01(core * core * 0.85f + star * 0.65f);
                cols[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        softGlowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return softGlowSprite;
    }

    private static Sprite GetRingSprite()
    {
        if (ringSprite != null) return ringSprite;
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
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) * 9.5f);
                cols[y * sz + x] = new Color(1f, 1f, 1f, ring * ring);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        ringSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return ringSprite;
    }

    private static Sprite GetVignetteSprite()
    {
        if (vignetteSprite != null) return vignetteSprite;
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
                // Jarak oval dari tengah; bagian tengah (<0.52) 100% bening, pinggiran memerah
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float edge = Mathf.Clamp01((d - 0.55f) / 0.65f);
                cols[y * sz + x] = new Color(1f, 1f, 1f, edge * edge);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        vignetteSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return vignetteSprite;
    }
}
