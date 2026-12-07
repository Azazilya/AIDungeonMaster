using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Tombol Pause resmi di HUD atas + Panel Pause Dark-Gothic (Desktop & Android):
/// - Tap di Android / Klik di PC pada tombol Pause (pojok kanan atas di sebelah kiri tombol Auto Wave),
///   atau tekan ESC (PC) / tombol Back Android!
/// - Membekukan waktu permainan dengan bersih (sinkron penuh dengan SpeedToggleUI 1x/2x).
/// - Menyediakan Resume, Restart dari Wave 1, Slider Volume cepat (Master/BGM/SFX), dan Kembali ke Main Menu.
/// </summary>
public class PauseMenuUI : MonoBehaviour
{
    public static PauseMenuUI Instance { get; private set; }
    public static bool IsPaused { get; private set; } = false;

    [Header("Konfigurasi Scene")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Sprite Tombol Pause (Opsional — Otomatis memuat UI/UI_PauseBtn)")]
    [SerializeField] private Sprite customPauseSprite;

    private GameObject pauseHudButtonObj;
    private GameObject pauseModalRoot;
    private TextMeshProUGUI waveInfoText;
    private Slider masterSlider;
    private Slider bgmSlider;
    private Slider sfxSlider;

    private static readonly Color ColBackdrop = new Color(0.02f, 0.015f, 0.035f, 0.84f);
    private static readonly Color ColGoldBorder = new Color(0.76f, 0.56f, 0.22f, 1f);
    private static readonly Color ColPanelBg = new Color(0.09f, 0.075f, 0.105f, 0.98f);
    private static readonly Color ColHeaderBg = new Color(0.18f, 0.13f, 0.22f, 1f);
    private static readonly Color ColCardBg = new Color(0.14f, 0.115f, 0.16f, 0.96f);
    private static readonly Color ColGold = new Color(0.99f, 0.83f, 0.34f, 1f);
    private static readonly Color ColParchment = new Color(0.95f, 0.90f, 0.82f, 1f);
    private static readonly Color ColBtnResume = new Color(0.20f, 0.54f, 0.30f, 1f);
    private static readonly Color ColBtnRestart = new Color(0.58f, 0.40f, 0.14f, 1f);
    private static readonly Color ColBtnMenu = new Color(0.52f, 0.15f, 0.18f, 1f);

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
        IsPaused = false;
        EnsureInMekanik();
    }

    private static void EnsureInMekanik()
    {
        if (FindFirstObjectByType<WaveSpawner>() == null) return;
        if (FindFirstObjectByType<PauseMenuUI>(FindObjectsInactive.Include) != null) return;

        GameObject existingBtn = GameObject.Find("PauseButton");
        if (existingBtn != null)
        {
            existingBtn.AddComponent<PauseMenuUI>();
            return;
        }

        GameObject uiMgr = GameObject.Find("#UIManager");
        if (uiMgr != null) uiMgr.AddComponent<PauseMenuUI>();
        else new GameObject("#PauseMenuUI").AddComponent<PauseMenuUI>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        IsPaused = false;
    }

    private void Start()
    {
        BuildUI();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            IsPaused = false;
            Instance = null;
        }
    }

    private void Update()
    {
        // Tangkap tombol Escape (PC) atau Android Back button
        bool escPressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            escPressed = true;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            escPressed = true;
        }
#endif
        if (escPressed)
        {
            TogglePause();
        }
    }

    public void TogglePause()
    {
        // Jangan buka Pause saat layar Defeated atau Victory sedang aktif
        if (CastleHealth.Instance != null && CastleHealth.Instance.IsDestroyed) return;
        if (VictoryPanelUI.IsShowing) return;

        if (IsPaused) ResumeGame();
        else PauseGame();
    }

    public void PauseGame()
    {
        if (IsPaused) return;
        if (CastleHealth.Instance != null && CastleHealth.Instance.IsDestroyed) return;
        if (VictoryPanelUI.IsShowing) return;

        IsPaused = true;
        Time.timeScale = 0f;

        if (pauseModalRoot != null)
        {
            RefreshInfoAndSliders();
            pauseModalRoot.SetActive(true);
            pauseModalRoot.transform.SetAsLastSibling();
        }

        AudioManager.Instance?.PlayPanelOpenSFX(true);
    }

    public void ResumeGame()
    {
        if (!IsPaused) return;

        IsPaused = false;
        float targetScale = (SpeedToggleUI.IsUnlocked && SpeedToggleUI.Is2xSpeed) ? 2.0f : 1.0f;
        Time.timeScale = targetScale;
        Time.fixedDeltaTime = 0.02f * targetScale;

        if (pauseModalRoot != null)
        {
            pauseModalRoot.SetActive(false);
        }

        AudioManager.Instance?.PlayPanelOpenSFX(false);
    }

    private void OnRestartClicked()
    {
        AudioManager.Instance?.PlayButtonClickSFX();
        IsPaused = false;
        Time.timeScale = 1.0f;
        Time.fixedDeltaTime = 0.02f;
        SpeedToggleUI.ResetSpeed();
        AutoWaveToggleUI.ResetAutoWave();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnMainMenuClicked()
    {
        AudioManager.Instance?.PlayButtonClickSFX();
        IsPaused = false;
        Time.timeScale = 1.0f;
        Time.fixedDeltaTime = 0.02f;
        SpeedToggleUI.ResetSpeed();
        AutoWaveToggleUI.ResetAutoWave();
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void RefreshInfoAndSliders()
    {
        int curWave = WaveSpawner.Instance != null ? WaveSpawner.Instance.CurrentWave : 0;
        int bestWave = WaveHighscoreManager.GetHighscoreWave();
        if (waveInfoText != null)
        {
            waveInfoText.text = $"Wave Saat Ini: <b>Wave {curWave}</b>   •   Highscore: <color=#FBBF24><b>Wave {bestWave}</b></color>";
        }

        if (AudioManager.Instance != null)
        {
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(AudioManager.Instance.MasterVolume);
            if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(AudioManager.Instance.BGMVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SFXVolume);
        }
    }

    private void BuildUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        // 1. Gunakan tombol PauseButton yang sudah ada di Canvas (terlihat langsung di Scene Editor!),
        //    atau buat secara dinamis jika belum ada di hierarki Canvas.
        Transform existingPause = canvas.transform.Find("PauseButton");
        if (existingPause != null)
        {
            pauseHudButtonObj = existingPause.gameObject;
        }
        else if (gameObject.name == "PauseButton" && GetComponent<Button>() != null)
        {
            pauseHudButtonObj = gameObject;
        }
        else
        {
            pauseHudButtonObj = new GameObject("PauseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            pauseHudButtonObj.transform.SetParent(canvas.transform, false);
            RectTransform pRt = pauseHudButtonObj.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(1f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(0.5f, 0.5f);
            pRt.anchoredPosition = new Vector2(-498f, -80f);
            pRt.sizeDelta = new Vector2(110f, 110f);
        }

        Image pImg = pauseHudButtonObj.GetComponent<Image>();
        if (pImg == null) pImg = pauseHudButtonObj.AddComponent<Image>();
        Sprite pauseSprite = customPauseSprite != null ? customPauseSprite
            : (pImg.sprite != null ? pImg.sprite : Resources.Load<Sprite>("UI/UI_PauseBtn"));
        if (pauseSprite != null)
        {
            pImg.sprite = pauseSprite;
            pImg.color = Color.white;
            pImg.preserveAspect = true;
        }
        else
        {
            pImg.color = new Color(0.16f, 0.13f, 0.18f, 0.96f);
            TextMeshProUGUI fbTxt = CreateTMP("FallbackIcon", pauseHudButtonObj.transform, font, "II", 36f, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
            Stretch(fbTxt.rectTransform, 0f, 0f, 0f, 0f);
        }

        Button hudBtn = pauseHudButtonObj.GetComponent<Button>();
        if (hudBtn == null) hudBtn = pauseHudButtonObj.AddComponent<Button>();
        hudBtn.targetGraphic = pImg;
        AudioManager.MarkCustomAudioButton(hudBtn, true);
        hudBtn.onClick.RemoveListener(TogglePause);
        hudBtn.onClick.AddListener(TogglePause);

        // 2. Panel Modal Pause Dark-Gothic (fullscreen backdrop + center card)
        pauseModalRoot = new GameObject("PauseMenuModal", typeof(RectTransform), typeof(Image));
        pauseModalRoot.transform.SetParent(canvas.transform, false);
        Stretch(pauseModalRoot.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        Image backdrop = pauseModalRoot.GetComponent<Image>();
        backdrop.color = ColBackdrop;
        backdrop.raycastTarget = true;

        GameObject borderGo = new GameObject("PauseFrame", typeof(RectTransform), typeof(Image));
        borderGo.transform.SetParent(pauseModalRoot.transform, false);
        RectTransform bRt = borderGo.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0.5f, 0.5f);
        bRt.anchorMax = new Vector2(0.5f, 0.5f);
        bRt.anchoredPosition = Vector2.zero;
        bRt.sizeDelta = new Vector2(620f, 540f);
        borderGo.GetComponent<Image>().color = ColGoldBorder;

        GameObject innerGo = new GameObject("PauseInner", typeof(RectTransform), typeof(Image));
        innerGo.transform.SetParent(borderGo.transform, false);
        Stretch(innerGo.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);
        innerGo.GetComponent<Image>().color = ColPanelBg;

        // Header
        GameObject hdrGo = new GameObject("Header", typeof(RectTransform), typeof(Image));
        hdrGo.transform.SetParent(innerGo.transform, false);
        RectTransform hRt = hdrGo.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.anchoredPosition = Vector2.zero;
        hRt.sizeDelta = new Vector2(0f, 94f);
        hdrGo.GetComponent<Image>().color = ColHeaderBg;

        TextMeshProUGUI titleTmp = CreateTMP("Title", hdrGo.transform, font, "GAME PAUSED", 40f, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
        RectTransform tRt = titleTmp.rectTransform;
        tRt.anchorMin = new Vector2(0f, 0.34f);
        tRt.anchorMax = new Vector2(1f, 1f);
        tRt.offsetMin = Vector2.zero;
        tRt.offsetMax = new Vector2(0f, -6f);

        waveInfoText = CreateTMP("WaveInfo", hdrGo.transform, font, "Wave Saat Ini: Wave 0", 16.5f, FontStyles.Normal, ColParchment, TextAlignmentOptions.Center);
        RectTransform wiRt = waveInfoText.rectTransform;
        wiRt.anchorMin = new Vector2(0f, 0f);
        wiRt.anchorMax = new Vector2(1f, 0.36f);
        wiRt.offsetMin = new Vector2(12f, 6f);
        wiRt.offsetMax = new Vector2(-12f, 0f);

        // Audio Settings Card di dalam Pause Menu
        GameObject audioCard = new GameObject("AudioCard", typeof(RectTransform), typeof(Image));
        audioCard.transform.SetParent(innerGo.transform, false);
        RectTransform acRt = audioCard.GetComponent<RectTransform>();
        acRt.anchorMin = new Vector2(0f, 1f);
        acRt.anchorMax = new Vector2(1f, 1f);
        acRt.pivot = new Vector2(0.5f, 1f);
        acRt.anchoredPosition = new Vector2(0f, -112f);
        acRt.sizeDelta = new Vector2(-64f, 152f);
        audioCard.GetComponent<Image>().color = ColCardBg;

        TextMeshProUGUI audioHdr = CreateTMP("AudioTitle", audioCard.transform, font, "PENGATURAN VOLUME", 15f, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
        RectTransform ahRt = audioHdr.rectTransform;
        ahRt.anchorMin = new Vector2(0f, 1f);
        ahRt.anchorMax = new Vector2(1f, 1f);
        ahRt.pivot = new Vector2(0.5f, 1f);
        ahRt.anchoredPosition = new Vector2(0f, -8f);
        ahRt.sizeDelta = new Vector2(0f, 24f);

        masterSlider = CreateSliderRow(audioCard.transform, font, "Master", -40f, val => AudioManager.Instance?.SetMasterVolume(val));
        bgmSlider = CreateSliderRow(audioCard.transform, font, "Musik (BGM)", -78f, val => AudioManager.Instance?.SetBGMVolume(val));
        sfxSlider = CreateSliderRow(audioCard.transform, font, "Efek (SFX)", -116f, val => AudioManager.Instance?.SetSFXVolume(val));

        // 3 Tombol Aksi (besar & nyaman untuk sentuhan jari Android!)
        Button resumeBtn = CreateActionButton("PauseResumeBtn", innerGo.transform, font, "▶  LANJUTKAN (RESUME)", new Vector2(0f, 186f), new Vector2(460f, 60f), ColBtnResume);
        resumeBtn.onClick.AddListener(ResumeGame);

        Button restartBtn = CreateActionButton("PauseRestartBtn", innerGo.transform, font, "↻  ULANGI DARI WAVE 1", new Vector2(0f, 114f), new Vector2(460f, 56f), ColBtnRestart);
        restartBtn.onClick.AddListener(OnRestartClicked);

        Button menuBtn = CreateActionButton("PauseMenuBtn", innerGo.transform, font, "⌂  KEMBALI KE MAIN MENU", new Vector2(0f, 44f), new Vector2(460f, 56f), ColBtnMenu);
        menuBtn.onClick.AddListener(OnMainMenuClicked);

        pauseModalRoot.SetActive(false);
    }

    private static Slider CreateSliderRow(Transform parent, TMP_FontAsset font, string label, float yOffset, UnityEngine.Events.UnityAction<float> onChanged)
    {
        GameObject row = new GameObject($"SliderRow_{label}", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        RectTransform rRt = row.GetComponent<RectTransform>();
        rRt.anchorMin = new Vector2(0f, 1f);
        rRt.anchorMax = new Vector2(1f, 1f);
        rRt.pivot = new Vector2(0.5f, 1f);
        rRt.anchoredPosition = new Vector2(0f, yOffset);
        rRt.sizeDelta = new Vector2(-36f, 28f);

        TextMeshProUGUI lbl = CreateTMP("Label", row.transform, font, label, 15.5f, FontStyles.Bold, ColParchment, TextAlignmentOptions.MidlineLeft);
        RectTransform lRt = lbl.rectTransform;
        lRt.anchorMin = new Vector2(0f, 0f);
        lRt.anchorMax = new Vector2(0.32f, 1f);
        lRt.offsetMin = Vector2.zero;
        lRt.offsetMax = Vector2.zero;

        GameObject slGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        slGo.transform.SetParent(row.transform, false);
        RectTransform sRt = slGo.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0.34f, 0.14f);
        sRt.anchorMax = new Vector2(1f, 0.86f);
        sRt.offsetMin = Vector2.zero;
        sRt.offsetMax = Vector2.zero;

        GameObject bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(slGo.transform, false);
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.25f);
        bgRt.anchorMax = new Vector2(1f, 0.75f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bgGo.GetComponent<Image>().color = new Color(0.22f, 0.18f, 0.26f, 1f);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(slGo.transform, false);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.25f);
        faRt.anchorMax = new Vector2(1f, 0.75f);
        faRt.offsetMin = Vector2.zero;
        faRt.offsetMax = Vector2.zero;

        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(fillArea.transform, false);
        Stretch(fillGo.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
        fillGo.GetComponent<Image>().color = ColGoldBorder;

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(slGo.transform, false);
        Stretch(handleArea.GetComponent<RectTransform>(), 8f, 8f, 0f, 0f);

        GameObject handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleGo.transform.SetParent(handleArea.transform, false);
        RectTransform hRt = handleGo.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(18f, 22f);
        Image hImg = handleGo.GetComponent<Image>();
        hImg.color = ColParchment;

        Slider sl = slGo.GetComponent<Slider>();
        sl.fillRect = fillGo.GetComponent<RectTransform>();
        sl.handleRect = hRt;
        sl.targetGraphic = hImg;
        sl.minValue = 0f;
        sl.maxValue = 1f;
        sl.onValueChanged.AddListener(onChanged);
        return sl;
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
        AudioManager.MarkCustomAudioButton(btn, true);

        TextMeshProUGUI txt = CreateTMP("Label", go.transform, font, label, 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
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
