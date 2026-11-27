using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Panel VICTORY Dark-Gothic (pasangan dari DefeatedPanelUI) yang muncul saat Boss Wave 20 dikalahkan!
/// Memberi dua pilihan:
/// 1. Klaim Kemenangan -> Kembali ke MainMenu dengan Highscore & seluruh progres tersimpan.
/// 2. Lanjut Endless Ascension (Wave 21+) -> Mengejar rekor Highscore Wave setinggi mungkin!
/// </summary>
public class VictoryPanelUI : MonoBehaviour
{
    public static VictoryPanelUI Instance { get; private set; }
    public static bool IsShowing => Instance != null && Instance.panelRoot != null && Instance.panelRoot.activeInHierarchy;

    private string mainMenuSceneName = "MainMenu";
    private GameObject panelRoot;
    private CanvasGroup canvasGroup;
    private TextMeshProUGUI waveClearedText;
    private TextMeshProUGUI highscoreText;
    private TextMeshProUGUI newRecordBadge;
    private TextMeshProUGUI rewardDescText;

    private static readonly Color ColBackdrop = new Color(0.02f, 0.015f, 0.04f, 0.86f);
    private static readonly Color ColGoldBorder = new Color(0.88f, 0.66f, 0.20f, 1f);
    private static readonly Color ColPanelBg = new Color(0.09f, 0.075f, 0.11f, 0.98f);
    private static readonly Color ColHeaderBg = new Color(0.26f, 0.14f, 0.34f, 1f);
    private static readonly Color ColStatCard = new Color(0.14f, 0.11f, 0.17f, 0.95f);
    private static readonly Color ColGold = new Color(1f, 0.84f, 0.32f, 1f);
    private static readonly Color ColParchment = new Color(0.96f, 0.92f, 0.84f, 1f);
    private static readonly Color ColMuted = new Color(0.78f, 0.74f, 0.84f, 1f);
    private static readonly Color ColBtnEndless = new Color(0.46f, 0.18f, 0.66f, 1f);
    private static readonly Color ColBtnMenu = new Color(0.56f, 0.40f, 0.14f, 1f);

    public static bool ShowVictory(int clearedWave, bool isNewRecord, string menuScene = "MainMenu")
    {
        EnsureInstance();
        if (Instance == null) return false;

        Instance.mainMenuSceneName = string.IsNullOrEmpty(menuScene) ? "MainMenu" : menuScene;
        Instance.OpenPanel(clearedWave, isNewRecord);
        return true;
    }

    private static void EnsureInstance()
    {
        if (Instance != null) return;

        Instance = FindFirstObjectByType<VictoryPanelUI>(FindObjectsInactive.Include);
        if (Instance != null) return;

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject go = new GameObject("VictoryPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(VictoryPanelUI));
        go.transform.SetParent(canvas.transform, false);
        Instance = go.GetComponent<VictoryPanelUI>();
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

        // Outer Imperial Gold frame
        GameObject borderGo = new GameObject("VictoryFrame", typeof(RectTransform), typeof(Image));
        borderGo.transform.SetParent(transform, false);
        RectTransform bRt = borderGo.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0.5f, 0.5f);
        bRt.anchorMax = new Vector2(0.5f, 0.5f);
        bRt.anchoredPosition = Vector2.zero;
        bRt.sizeDelta = new Vector2(780f, 540f);
        borderGo.GetComponent<Image>().color = ColGoldBorder;

        GameObject innerGo = new GameObject("VictoryInner", typeof(RectTransform), typeof(Image));
        innerGo.transform.SetParent(borderGo.transform, false);
        Stretch(innerGo.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);
        innerGo.GetComponent<Image>().color = ColPanelBg;

        // Royal Purple-Gold Header
        GameObject hdrGo = new GameObject("Header", typeof(RectTransform), typeof(Image));
        hdrGo.transform.SetParent(innerGo.transform, false);
        RectTransform hRt = hdrGo.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.anchoredPosition = Vector2.zero;
        hRt.sizeDelta = new Vector2(0f, 112f);
        hdrGo.GetComponent<Image>().color = ColHeaderBg;

        TextMeshProUGUI titleTmp = CreateTMP("Title", hdrGo.transform, font, "★ VICTORY! ★", 48f, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
        RectTransform tRt = titleTmp.rectTransform;
        tRt.anchorMin = new Vector2(0f, 0.34f);
        tRt.anchorMax = new Vector2(1f, 1f);
        tRt.offsetMin = Vector2.zero;
        tRt.offsetMax = new Vector2(0f, -6f);

        TextMeshProUGUI subTmp = CreateTMP("Subtitle", hdrGo.transform, font, "Boss Wave 20 Ditaklukkan! Gerbang Dungeon Tetap Berdiri Kokoh!", 17f, FontStyles.Italic, ColParchment, TextAlignmentOptions.Center);
        RectTransform sRt = subTmp.rectTransform;
        sRt.anchorMin = new Vector2(0f, 0f);
        sRt.anchorMax = new Vector2(1f, 0.36f);
        sRt.offsetMin = new Vector2(16f, 6f);
        sRt.offsetMax = new Vector2(-16f, 0f);

        // New Record Badge
        newRecordBadge = CreateTMP("NewRecordBadge", innerGo.transform, font, "★ REKOR HIGHSCORE WAVE BARU! ★", 20f, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
        RectTransform nrRt = newRecordBadge.rectTransform;
        nrRt.anchorMin = new Vector2(0f, 1f);
        nrRt.anchorMax = new Vector2(1f, 1f);
        nrRt.pivot = new Vector2(0.5f, 1f);
        nrRt.anchoredPosition = new Vector2(0f, -124f);
        nrRt.sizeDelta = new Vector2(0f, 30f);

        // Two Stat Cards
        GameObject statsRow = new GameObject("StatsRow", typeof(RectTransform));
        statsRow.transform.SetParent(innerGo.transform, false);
        RectTransform srRt = statsRow.GetComponent<RectTransform>();
        srRt.anchorMin = new Vector2(0f, 1f);
        srRt.anchorMax = new Vector2(1f, 1f);
        srRt.pivot = new Vector2(0.5f, 1f);
        srRt.anchoredPosition = new Vector2(0f, -162f);
        srRt.sizeDelta = new Vector2(-56f, 128f);

        waveClearedText = CreateSummaryCard(statsRow.transform, font, "TAHAP SELESAI", "Wave 20", new Vector2(0f, 0f), new Vector2(0.48f, 1f), ColParchment);
        highscoreText = CreateSummaryCard(statsRow.transform, font, "HIGHSCORE WAVE", "Wave 20", new Vector2(0.52f, 0f), new Vector2(1f, 1f), ColGold);

        // Endless Ascension Info Box
        GameObject infoBox = new GameObject("EndlessInfoBox", typeof(RectTransform), typeof(Image));
        infoBox.transform.SetParent(innerGo.transform, false);
        RectTransform ibRt = infoBox.GetComponent<RectTransform>();
        ibRt.anchorMin = new Vector2(0f, 1f);
        ibRt.anchorMax = new Vector2(1f, 1f);
        ibRt.pivot = new Vector2(0.5f, 1f);
        ibRt.anchoredPosition = new Vector2(0f, -306f);
        ibRt.sizeDelta = new Vector2(-56f, 92f);
        infoBox.GetComponent<Image>().color = ColStatCard;

        rewardDescText = CreateTMP("RewardDesc", infoBox.transform, font, "", 16.5f, FontStyles.Normal, ColParchment, TextAlignmentOptions.Center);
        rewardDescText.textWrappingMode = TextWrappingModes.Normal;
        rewardDescText.lineSpacing = 4f;
        Stretch(rewardDescText.rectTransform, 18f, 18f, 8f, 8f);

        // Action Buttons: [LANJUT ENDLESS (WAVE 21+)]   [KLAIM KEMENANGAN (MAIN MENU)]
        Button endlessBtn = CreateActionButton("EndlessButton", innerGo.transform, font, "ENDLESS MODE (WAVE 21+) ►", new Vector2(-168f, 56f), new Vector2(310f, 60f), ColBtnEndless);
        endlessBtn.onClick.AddListener(OnContinueEndlessClicked);

        Button menuBtn = CreateActionButton("ClaimMenuButton", innerGo.transform, font, "KLAIM & MAIN MENU", new Vector2(168f, 56f), new Vector2(310f, 60f), ColBtnMenu);
        menuBtn.onClick.AddListener(OnClaimVictoryMenuClicked);

        panelRoot.SetActive(false);
    }

    private void OpenPanel(int clearedWave, bool isNewRecord)
    {
        GameObject inv = GameObject.Find("PanelInventory");
        if (inv != null) inv.SetActive(false);
        if (PlayerStatsUI.Instance != null) PlayerStatsUI.Instance.CloseStats();
        if (EncyclopediaUI.Instance != null) EncyclopediaUI.Instance.CloseEncyclopedia();
        if (PotionUseConfirmUI.Instance != null) PotionUseConfirmUI.Instance.CloseDialog();

        int bestWave = Mathf.Max(clearedWave, WaveHighscoreManager.GetHighscoreWave());
        waveClearedText.text = $"Wave {clearedWave}";
        highscoreText.text = $"Wave {bestWave}";
        newRecordBadge.gameObject.SetActive(isNewRecord);

        rewardDescText.text = "<color=#7DD3FC><b>✦ FITUR AUTO WAVE RESMI TERBUKA!</b></color>\nKamu bisa mengklaim kemenangan kembali ke Main Menu, atau menantang <b>Endless Ascension (Wave 21+)</b> dengan musuh lebih brutal untuk memecahkan rekor Highscore!";

        panelRoot.SetActive(true);
        transform.SetAsLastSibling();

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

    private void OnContinueEndlessClicked()
    {
        AudioManager.Instance?.PlayButtonClickSFX();
        panelRoot.SetActive(false);
        float targetScale = (SpeedToggleUI.IsUnlocked && SpeedToggleUI.Is2xSpeed) ? 2.0f : 1.0f;
        Time.timeScale = targetScale;
        Time.fixedDeltaTime = 0.02f * targetScale;

        if (WaveSpawner.Instance != null)
        {
            WaveSpawner.Instance.EnterEndlessMode();
        }

        TutorialManager.ShowToast("★ ENDLESS ASCENSION (WAVE 21+) DIMULAI! KEJAR REKOR TERTINGGI! ★", 3.2f);
    }

    private void OnClaimVictoryMenuClicked()
    {
        AudioManager.Instance?.PlayButtonClickSFX();
        Time.timeScale = 1.0f;
        Time.fixedDeltaTime = 0.02f;
        SpeedToggleUI.ResetSpeed();
        AutoWaveToggleUI.ResetAutoWave();
        SceneManager.LoadScene(mainMenuSceneName);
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

        TextMeshProUGUI txt = CreateTMP("Label", go.transform, font, label, 17.5f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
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
