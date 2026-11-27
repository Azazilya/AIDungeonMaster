using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Panel informasi kekalahan (DEFEATED) Dark-Gothic yang muncul saat HP Benteng mencapai 0.
/// Menampilkan Wave yang dicapai, Highscore Wave (beserta indikator Rekor Baru), progres Ensiklopedia,
/// serta tombol konfirmasi Kembali ke Main Menu dan Coba Lagi (Retry).
/// </summary>
public class DefeatedPanelUI : MonoBehaviour
{
    public static DefeatedPanelUI Instance { get; private set; }

    private string mainMenuSceneName = "MainMenu";
    private string gameplaySceneName = "Mekanik";

    private GameObject panelRoot;
    private CanvasGroup canvasGroup;
    private TextMeshProUGUI waveReachedText;
    private TextMeshProUGUI highscoreText;
    private TextMeshProUGUI newRecordBadgeText;
    private TextMeshProUGUI codexSummaryText;

    private static readonly Color ColBackdrop = new Color(0.03f, 0.01f, 0.015f, 0.86f);
    private static readonly Color ColBloodBorder = new Color(0.68f, 0.14f, 0.16f, 1f);
    private static readonly Color ColPanelBg = new Color(0.09f, 0.07f, 0.08f, 0.98f);
    private static readonly Color ColHeaderBg = new Color(0.28f, 0.06f, 0.08f, 1f);
    private static readonly Color ColStatCard = new Color(0.14f, 0.11f, 0.12f, 0.95f);
    private static readonly Color ColCrimson = new Color(0.98f, 0.30f, 0.32f, 1f);
    private static readonly Color ColGold = new Color(0.99f, 0.82f, 0.34f, 1f);
    private static readonly Color ColParchment = new Color(0.95f, 0.90f, 0.82f, 1f);
    private static readonly Color ColMuted = new Color(0.76f, 0.70f, 0.63f, 1f);
    private static readonly Color ColBtnMenu = new Color(0.54f, 0.14f, 0.16f, 1f);
    private static readonly Color ColBtnRetry = new Color(0.58f, 0.40f, 0.14f, 1f);

    public static bool ShowDefeated(int waveReached, bool isNewRecord, string menuScene = "MainMenu")
    {
        EnsureInstance();
        if (Instance == null) return false;

        Instance.mainMenuSceneName = string.IsNullOrEmpty(menuScene) ? "MainMenu" : menuScene;
        Instance.gameplaySceneName = SceneManager.GetActiveScene().name;
        Instance.OpenPanel(waveReached, isNewRecord);
        return true;
    }

    private static void EnsureInstance()
    {
        if (Instance != null) return;

        Instance = FindFirstObjectByType<DefeatedPanelUI>(FindObjectsInactive.Include);
        if (Instance != null) return;

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject go = new GameObject("DefeatedPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(DefeatedPanelUI));
        go.transform.SetParent(canvas.transform, false);
        Instance = go.GetComponent<DefeatedPanelUI>();
        Instance.BuildUI();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (panelRoot == null)
        {
            BuildUI();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void BuildUI()
    {
        panelRoot = gameObject;
        RectTransform rootRt = GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        Image dim = GetComponent<Image>();
        dim.color = ColBackdrop;
        dim.raycastTarget = true;

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        // Outer crimson-iron frame
        GameObject borderGo = new GameObject("DefeatedFrame", typeof(RectTransform), typeof(Image));
        borderGo.transform.SetParent(transform, false);
        RectTransform bRt = borderGo.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0.5f, 0.5f);
        bRt.anchorMax = new Vector2(0.5f, 0.5f);
        bRt.anchoredPosition = Vector2.zero;
        bRt.sizeDelta = new Vector2(740f, 520f);
        borderGo.GetComponent<Image>().color = ColBloodBorder;

        // Inner panel
        GameObject innerGo = new GameObject("DefeatedInner", typeof(RectTransform), typeof(Image));
        innerGo.transform.SetParent(borderGo.transform, false);
        Stretch(innerGo.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);
        innerGo.GetComponent<Image>().color = ColPanelBg;

        // Header banner
        GameObject hdrGo = new GameObject("Header", typeof(RectTransform), typeof(Image));
        hdrGo.transform.SetParent(innerGo.transform, false);
        RectTransform hRt = hdrGo.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.anchoredPosition = Vector2.zero;
        hRt.sizeDelta = new Vector2(0f, 108f);
        hdrGo.GetComponent<Image>().color = ColHeaderBg;

        TextMeshProUGUI titleTmp = CreateTMP("Title", hdrGo.transform, font, "DEFEATED", 48f, FontStyles.Bold, ColCrimson, TextAlignmentOptions.Center);
        RectTransform tRt = titleTmp.rectTransform;
        tRt.anchorMin = new Vector2(0f, 0.34f);
        tRt.anchorMax = new Vector2(1f, 1f);
        tRt.offsetMin = Vector2.zero;
        tRt.offsetMax = new Vector2(0f, -6f);

        TextMeshProUGUI subTmp = CreateTMP("Subtitle", hdrGo.transform, font, "Gerbang Dungeon Telah Runtuh — Pasukan Manusia Berhasil Menjarah!", 16.5f, FontStyles.Italic, ColParchment, TextAlignmentOptions.Center);
        RectTransform sRt = subTmp.rectTransform;
        sRt.anchorMin = new Vector2(0f, 0f);
        sRt.anchorMax = new Vector2(1f, 0.36f);
        sRt.offsetMin = new Vector2(16f, 6f);
        sRt.offsetMax = new Vector2(-16f, 0f);

        // New Record Badge (tampil menyala jika memecahkan rekor!)
        newRecordBadgeText = CreateTMP("NewRecordBadge", innerGo.transform, font, "★ REKOR HIGHSCORE WAVE BARU! ★", 20f, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
        RectTransform nrRt = newRecordBadgeText.rectTransform;
        nrRt.anchorMin = new Vector2(0f, 1f);
        nrRt.anchorMax = new Vector2(1f, 1f);
        nrRt.pivot = new Vector2(0.5f, 1f);
        nrRt.anchoredPosition = new Vector2(0f, -120f);
        nrRt.sizeDelta = new Vector2(0f, 32f);

        // Two-column stat tiles (Wave Dicapai vs Highscore Wave)
        GameObject statsRow = new GameObject("StatsRow", typeof(RectTransform));
        statsRow.transform.SetParent(innerGo.transform, false);
        RectTransform srRt = statsRow.GetComponent<RectTransform>();
        srRt.anchorMin = new Vector2(0f, 1f);
        srRt.anchorMax = new Vector2(1f, 1f);
        srRt.pivot = new Vector2(0.5f, 1f);
        srRt.anchoredPosition = new Vector2(0f, -162f);
        srRt.sizeDelta = new Vector2(-56f, 132f);

        waveReachedText = CreateSummaryCard(statsRow.transform, font, "WAVE DICAPAI", "Wave 0", new Vector2(0f, 0f), new Vector2(0.48f, 1f), ColParchment);
        highscoreText = CreateSummaryCard(statsRow.transform, font, "HIGHSCORE WAVE", "Wave 0", new Vector2(0.52f, 0f), new Vector2(1f, 1f), ColGold);

        // Info Ensiklopedia & catatan
        GameObject infoBox = new GameObject("InfoBox", typeof(RectTransform), typeof(Image));
        infoBox.transform.SetParent(innerGo.transform, false);
        RectTransform ibRt = infoBox.GetComponent<RectTransform>();
        ibRt.anchorMin = new Vector2(0f, 1f);
        ibRt.anchorMax = new Vector2(1f, 1f);
        ibRt.pivot = new Vector2(0.5f, 1f);
        ibRt.anchoredPosition = new Vector2(0f, -310f);
        ibRt.sizeDelta = new Vector2(-56f, 70f);
        infoBox.GetComponent<Image>().color = ColStatCard;

        codexSummaryText = CreateTMP("CodexSummary", infoBox.transform, font, "", 16.5f, FontStyles.Normal, ColMuted, TextAlignmentOptions.Center);
        codexSummaryText.textWrappingMode = TextWrappingModes.Normal;
        Stretch(codexSummaryText.rectTransform, 16f, 16f, 6f, 6f);

        // Action Buttons: [COBA LAGI]  [KEMBALI KE MAIN MENU]
        Button retryBtn = CreateActionButton("RetryButton", innerGo.transform, font, "COBA LAGI", new Vector2(-155f, 56f), new Vector2(280f, 58f), ColBtnRetry);
        retryBtn.onClick.AddListener(OnRetryClicked);

        Button menuBtn = CreateActionButton("MainMenuButton", innerGo.transform, font, "KEMBALI KE MAIN MENU", new Vector2(155f, 56f), new Vector2(280f, 58f), ColBtnMenu);
        menuBtn.onClick.AddListener(OnMainMenuClicked);

        panelRoot.SetActive(false);
    }

    private void OpenPanel(int waveReached, bool isNewRecord)
    {
        // Tutup panel modal lain agar panel Defeated tampil bersih tanpa tumpang tindih
        GameObject inv = GameObject.Find("PanelInventory");
        if (inv != null) inv.SetActive(false);
        if (PlayerStatsUI.Instance != null) PlayerStatsUI.Instance.CloseStats();
        if (EncyclopediaUI.Instance != null) EncyclopediaUI.Instance.CloseEncyclopedia();
        if (PotionUseConfirmUI.Instance != null) PotionUseConfirmUI.Instance.CloseDialog();

        int bestWave = Mathf.Max(waveReached, WaveHighscoreManager.GetHighscoreWave());

        waveReachedText.text = $"Wave {waveReached}";
        highscoreText.text = $"Wave {bestWave}";
        newRecordBadgeText.gameObject.SetActive(isNewRecord && waveReached > 0);

        codexSummaryText.text = "Progres <b>Ensiklopedia</b>, <b>Highscore Wave</b>, serta fitur yang sudah terbuka tetap <b>tersimpan permanen</b>.\nTekan tombol di bawah untuk melanjutkan.";

        panelRoot.SetActive(true);
        transform.SetAsLastSibling();

        // Pause dunia game agar musuh berhenti menyerang saat layar Defeated terbuka
        Time.timeScale = 0f;
        StartCoroutine(FadeInRoutine());
    }

    private IEnumerator FadeInRoutine()
    {
        canvasGroup.alpha = 0f;
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(t / 0.35f);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }

    private void OnMainMenuClicked()
    {
        AudioManager.Instance?.PlayButtonClickSFX();
        RestoreTimeScale();
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void OnRetryClicked()
    {
        AudioManager.Instance?.PlayButtonClickSFX();
        RestoreTimeScale();
        SceneManager.LoadScene(gameplaySceneName);
    }

    private void RestoreTimeScale()
    {
        Time.timeScale = 1.0f;
        Time.fixedDeltaTime = 0.02f;
        SpeedToggleUI.ResetSpeed();
        AutoWaveToggleUI.ResetAutoWave();
    }

    private TextMeshProUGUI CreateSummaryCard(Transform parent, TMP_FontAsset font, string label, string value, Vector2 anchorMin, Vector2 anchorMax, Color valueColor)
    {
        GameObject card = new GameObject($"Card_{label}", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(parent, false);
        RectTransform rt = card.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        card.GetComponent<Image>().color = ColStatCard;

        TextMeshProUGUI lbl = CreateTMP("Label", card.transform, font, label, 15.5f, FontStyles.Bold, ColMuted, TextAlignmentOptions.Center);
        RectTransform lRt = lbl.rectTransform;
        lRt.anchorMin = new Vector2(0f, 0.62f);
        lRt.anchorMax = new Vector2(1f, 1f);
        lRt.offsetMin = new Vector2(8f, 0f);
        lRt.offsetMax = new Vector2(-8f, -10f);

        TextMeshProUGUI val = CreateTMP("Value", card.transform, font, value, 38f, FontStyles.Bold, valueColor, TextAlignmentOptions.Center);
        RectTransform vRt = val.rectTransform;
        vRt.anchorMin = new Vector2(0f, 0f);
        vRt.anchorMax = new Vector2(1f, 0.65f);
        vRt.offsetMin = new Vector2(8f, 10f);
        vRt.offsetMax = new Vector2(-8f, 0f);

        return val;
    }

    private static Button CreateActionButton(string name, Transform parent, TMP_FontAsset font, string label, Vector2 anchoredPos, Vector2 size, Color bgColor)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        img.color = bgColor;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;

        TextMeshProUGUI txt = CreateTMP("Label", go.transform, font, label, 18.5f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        Stretch(txt.rectTransform, 8f, 8f, 0f, 0f);

        return btn;
    }

    private static TextMeshProUGUI CreateTMP(string name, Transform parent, TMP_FontAsset font, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void Stretch(RectTransform rt, float l, float r, float t, float b)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b);
        rt.offsetMax = new Vector2(-r, -t);
    }
}
