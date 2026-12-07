using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Mengelola alur MainMenu:
/// - Start Button -> memunculkan Loading'Panel dengan Slider progress 0% -> 100%, lalu masuk ke scene Mekanik.
/// - Exit Button -> keluar dari aplikasi (dan menghentikan Play Mode di Unity Editor).
/// - Selection Indicator -> indikator panah arcane menyala & bergerak halus mengikuti tombol yang sedang disorot/dipilih.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    public static MainMenuController Instance { get; private set; }

    [Header("Target Scene")]
    [SerializeField] private string gameplaySceneName = "Mekanik";

    [Header("Tombol Main Menu")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button exitButton;

    [Header("Indikator Pilihan (Hover / Selected)")]
    [SerializeField] private RectTransform selectionIndicator;
    [SerializeField] private float indicatorOffsetX = -215f;
    [SerializeField] private float indicatorSmoothSpeed = 16f;
    [SerializeField] private float indicatorBobAmplitude = 7f;
    [SerializeField] private float indicatorBobFrequency = 5.5f;

    [Header("Loading Screen (Slider)")]
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private Slider loadingSlider;
    [SerializeField] private TextMeshProUGUI loadingText;
    [SerializeField] private float minimumLoadingDuration = 1.6f;

    private RectTransform currentSelectedTarget;
    private float targetIndicatorY;
    private float indicatorBaseX;
    private bool isLoading = false;

    private void Awake()
    {
        Instance = this;
        // Pastikan kecepatan game & mode auto bersih setiap kembali ke MainMenu
        Time.timeScale = 1.0f;
        Time.fixedDeltaTime = 0.02f;
        SpeedToggleUI.ResetSpeed();
        AutoWaveToggleUI.ResetAutoWave();
    }

    private void Start()
    {
        AutoFindReferences();

        if (loadingPanel != null)
        {
            loadingPanel.SetActive(false);
        }

        if (loadingSlider != null)
        {
            loadingSlider.minValue = 0f;
            loadingSlider.maxValue = 1f;
            loadingSlider.value = 0f;
            loadingSlider.interactable = false;
        }

        if (startButton != null)
        {
            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(OnStartButtonClicked);
            AttachHoverHook(startButton);
        }

        if (exitButton != null)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Browser WebGL tidak mengizinkan Application.Quit() menutup tab, sembunyikan tombol Exit agar rapi
            exitButton.gameObject.SetActive(false);
#else
            exitButton.onClick.RemoveAllListeners();
            exitButton.onClick.AddListener(OnExitButtonClicked);
            AttachHoverHook(exitButton);
#endif
        }

        // Default fokus awal pada tombol Start agar indikator langsung terlihat jelas
        if (startButton != null)
        {
            SetHighlightedButton(startButton.GetComponent<RectTransform>(), immediate: true);
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(startButton.gameObject);
            }
        }

        EnsureHighscoreBadge();
    }

    private void EnsureHighscoreBadge()
    {
        int bestWave = WaveHighscoreManager.GetHighscoreWave();
        Transform existing = transform.Find("HighscoreBadge");
        GameObject badgeGo = existing != null ? existing.gameObject : null;

        if (badgeGo == null)
        {
            badgeGo = new GameObject("HighscoreBadge", typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(transform, false);

            RectTransform rt = badgeGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 38f);
            rt.sizeDelta = new Vector2(420f, 52f);

            Image bg = badgeGo.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.06f, 0.09f, 0.88f);
            bg.raycastTarget = false;

            GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(badgeGo.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 4f);
            trt.offsetMax = new Vector2(-12f, -4f);

            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.fontSize = 22f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = new Color(0.99f, 0.82f, 0.34f, 1f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }

        TextMeshProUGUI label = badgeGo.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            label.text = bestWave > 0
                ? $"★ HIGHSCORE WAVE : {bestWave} ★"
                : "HIGHSCORE WAVE : —";
        }
    }

    private void Update()
    {
        if (isLoading || selectionIndicator == null || currentSelectedTarget == null) return;

        // Gerakkan indikator secara halus ke samping tombol terpilih dengan efek floating bobbing
        float bob = Mathf.Sin(Time.unscaledTime * indicatorBobFrequency) * indicatorBobAmplitude;
        Vector2 curPos = selectionIndicator.anchoredPosition;
        float nextY = Mathf.Lerp(curPos.y, targetIndicatorY, Time.unscaledDeltaTime * indicatorSmoothSpeed);
        selectionIndicator.anchoredPosition = new Vector2(indicatorBaseX + bob, nextY);
    }

    private void AutoFindReferences()
    {
        if (startButton == null)
        {
            Transform t = transform.Find("Start");
            if (t != null) startButton = t.GetComponent<Button>();
        }

        if (exitButton == null)
        {
            Transform t = transform.Find("Exit Button");
            if (t != null) exitButton = t.GetComponent<Button>();
        }

        if (loadingPanel == null)
        {
            Transform t = transform.Find("Loading'Panel");
            if (t != null) loadingPanel = t.gameObject;
        }

        if (loadingPanel != null)
        {
            if (loadingSlider == null) loadingSlider = loadingPanel.GetComponentInChildren<Slider>(true);
            if (loadingText == null) loadingText = loadingPanel.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (selectionIndicator == null)
        {
            Transform t = transform.Find("SelectionIndicator");
            if (t != null) selectionIndicator = t.GetComponent<RectTransform>();
        }
    }

    private void AttachHoverHook(Button btn)
    {
        if (btn == null) return;
        MenuButtonSelector selector = btn.GetComponent<MenuButtonSelector>();
        if (selector == null)
        {
            selector = btn.gameObject.AddComponent<MenuButtonSelector>();
        }
        selector.Initialize(this);
    }

    /// <summary>
    /// Memindahkan indikator visual ke tombol yang sedang diarahkan mouse atau dipilih keyboard.
    /// </summary>
    public void SetHighlightedButton(RectTransform buttonRect, bool immediate = false)
    {
        if (buttonRect == null || isLoading) return;

        currentSelectedTarget = buttonRect;
        targetIndicatorY = buttonRect.anchoredPosition.y;
        indicatorBaseX = buttonRect.anchoredPosition.x + indicatorOffsetX;

        if (selectionIndicator != null)
        {
            selectionIndicator.gameObject.SetActive(true);
            if (immediate)
            {
                selectionIndicator.anchoredPosition = new Vector2(indicatorBaseX, targetIndicatorY);
            }
        }
    }

    public void OnStartButtonClicked()
    {
        if (isLoading) return;
        isLoading = true;
        AudioManager.Instance?.PlayButtonClickSFX();

        if (startButton != null) startButton.interactable = false;
        if (exitButton != null) exitButton.interactable = false;
        if (selectionIndicator != null) selectionIndicator.gameObject.SetActive(false);

        StartCoroutine(LoadGameplaySceneRoutine());
    }

    private IEnumerator LoadGameplaySceneRoutine()
    {
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(true);
            loadingPanel.transform.SetAsLastSibling();
        }

        if (loadingSlider != null) loadingSlider.value = 0f;
        if (loadingText != null) loadingText.text = "Loading Dungeon... 0%";

        AsyncOperation asyncOp = SceneManager.LoadSceneAsync(gameplaySceneName);
        if (asyncOp == null)
        {
            Debug.LogError($"[MainMenuController] Scene '{gameplaySceneName}' tidak ditemukan di Build Settings!");
            isLoading = false;
            if (loadingPanel != null) loadingPanel.SetActive(false);
            if (startButton != null) startButton.interactable = true;
            if (exitButton != null) exitButton.interactable = true;
            yield break;
        }

        asyncOp.allowSceneActivation = false;

        float elapsed = 0f;
        float displayedProgress = 0f;

        while (displayedProgress < 1f)
        {
            elapsed += Time.unscaledDeltaTime;
            float realProgress = Mathf.Clamp01(asyncOp.progress / 0.9f);
            float timeProgress = Mathf.Clamp01(elapsed / Mathf.Max(0.4f, minimumLoadingDuration));

            // Progres visual halus hingga 100% mengikuti real load & minimum duration
            float targetProgress = Mathf.Min(realProgress, timeProgress);
            displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, Time.unscaledDeltaTime * 1.4f);

            if (realProgress >= 1f && timeProgress >= 1f)
            {
                displayedProgress = 1f;
            }

            if (loadingSlider != null)
            {
                loadingSlider.value = displayedProgress;
            }

            if (loadingText != null)
            {
                int pct = Mathf.RoundToInt(displayedProgress * 100f);
                loadingText.text = pct >= 100 ? "Entering Dungeon... 100%" : $"Loading Dungeon... {pct}%";
            }

            yield return null;
        }

        // Jeda singkat saat 100% agar slider penuh terbaca jelas sebelum masuk ke Mekanik
        yield return new WaitForSecondsRealtime(0.15f);
        asyncOp.allowSceneActivation = true;
    }

    public void OnExitButtonClicked()
    {
        if (isLoading) return;
        AudioManager.Instance?.PlayButtonClickSFX();
        Debug.Log("[MainMenuController] Exit Button diklik — menutup game.");
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
