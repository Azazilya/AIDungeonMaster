using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Sistem Tutorial Progresif & Feature Unlock Pop-up Dark-Gothic untuk scene Mekanik:
/// 1. Pertama kali masuk scene Mekanik -> Pop-up + highlight menunjuk tombol Next Wave.
/// 2. Setelah mengambil item pertama -> Menjelaskan Inventory/Crafting, Stats, & Ensiklopedia (yang terkunci per grade).
/// 3. Setelah mengambil Health Potion pertama -> Menjelaskan double-click Potion di Inventory & panel konfirmasi.
/// 4. Setelah Wave 5 selesai -> Membuka fitur 2x Speed + pop-up menunjuk SpeedButton.
/// 5. Setelah Wave 20 selesai -> Membuka fitur Auto Wave + pop-up menunjuk AUTOWaveButton.
/// Juga menyediakan Global Toast Banner untuk notifikasi singkat non-blocking.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    private const string PrefTutNextWave = "AIDM_Tut_NextWave_v1";
    private const string PrefTutFirstLoot = "AIDM_Tut_FirstLoot_v1";
    private const string PrefTutFirstPotion = "AIDM_Tut_FirstPotion_v1";
    private const string PrefTutSpeed5 = "AIDM_Tut_SpeedW5_v1";
    private const string PrefTutAuto20 = "AIDM_Tut_AutoW20_v1";

    [Header("Pengaturan Testing")]
    [Tooltip("Centang jika ingin mengulang seluruh tutorial dari awal setiap kali klik Play.")]
    [SerializeField] private bool resetTutorialOnStartForTesting = false;

    [Header("Referensi Target Tombol HUD (Otomatis dicari jika kosong)")]
    [SerializeField] private RectTransform nextWaveButtonRt;
    [SerializeField] private RectTransform speedButtonRt;
    [SerializeField] private RectTransform autoWaveButtonRt;
    [SerializeField] private RectTransform inventoryButtonRt;
    [SerializeField] private RectTransform statsButtonRt;
    [SerializeField] private RectTransform encyclopediaButtonRt;

    private struct TutorialStepData
    {
        public string title;
        public string body;
        public string buttonLabel;
        public RectTransform targetButton;
        public bool dismissWhenTargetClicked;
    }

    private readonly Queue<TutorialStepData> pendingSteps = new Queue<TutorialStepData>();
    private bool isShowingPopup = false;
    private RectTransform currentTargetRt;
    private Button currentDismissTargetBtn;

    // Popup UI elements
    private Canvas rootCanvas;
    private GameObject popupRoot;
    private RectTransform highlightRingRt;
    private Image highlightRingImg;
    private RectTransform pointerArrowRt;
    private TextMeshProUGUI pointerArrowText;
    private RectTransform dialogCardRt;
    private TextMeshProUGUI dialogTitleText;
    private TextMeshProUGUI dialogBodyText;
    private Button dialogOkButton;
    private TextMeshProUGUI dialogOkLabel;

    // Global Toast Banner elements
    private GameObject toastRoot;
    private CanvasGroup toastCanvasGroup;
    private TextMeshProUGUI toastText;
    private Coroutine toastRoutine;

    private float animClock = 0f;

    private static readonly Color ColGold = new Color(0.99f, 0.82f, 0.34f, 1f);
    private static readonly Color ColParchment = new Color(0.95f, 0.90f, 0.82f, 1f);
    private static readonly Color ColBorder = new Color(0.55f, 0.41f, 0.22f, 1f);
    private static readonly Color ColCardBg = new Color(0.09f, 0.075f, 0.08f, 0.96f);
    private static readonly Color ColHeaderBg = new Color(0.18f, 0.13f, 0.10f, 1f);
    private static readonly Color ColBtnOk = new Color(0.58f, 0.40f, 0.14f, 1f);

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
        if (FindFirstObjectByType<WaveSpawner>() == null) return; // Hanya aktif di scene gameplay Mekanik
        if (FindFirstObjectByType<TutorialManager>(FindObjectsInactive.Include) != null) return;

        GameObject uiMgr = GameObject.Find("#UIManager");
        if (uiMgr != null)
        {
            uiMgr.AddComponent<TutorialManager>();
        }
        else
        {
            GameObject go = new GameObject("#TutorialManager");
            go.AddComponent<TutorialManager>();
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        if (resetTutorialOnStartForTesting)
        {
            ResetAllTutorialAndUnlocks();
        }
    }

    private void Start()
    {
        FindHudButtonTargets();
        BuildOverlayUI();
        SubscribeGameEvents();

        // Step 1: Pertama kali masuk ke scene Mekanik -> Pop-up menunjuk tombol Next Wave
        if (PlayerPrefs.GetInt(PrefTutNextWave, 0) == 0)
        {
            StartCoroutine(ShowWelcomeNextWaveDelayed());
        }
    }

    private void OnDestroy()
    {
        UnsubscribeGameEvents();
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (isShowingPopup && highlightRingRt != null && currentTargetRt != null)
        {
            animClock += Time.unscaledDeltaTime;
            float pulse = 1f + Mathf.Sin(animClock * 5f) * 0.07f;
            highlightRingRt.localScale = Vector3.one * pulse;

            if (pointerArrowRt != null)
            {
                float bounce = Mathf.Sin(animClock * 6f) * 8f;
                Vector2 baseOffset = GetArrowBaseOffset();
                pointerArrowRt.anchoredPosition = baseOffset + new Vector2(0f, bounce);
            }
        }
    }

    private IEnumerator ShowWelcomeNextWaveDelayed()
    {
        yield return new WaitForSecondsRealtime(0.45f);
        if (PlayerPrefs.GetInt(PrefTutNextWave, 0) != 0) yield break;

        PlayerPrefs.SetInt(PrefTutNextWave, 1);
        PlayerPrefs.Save();

        EnqueueStep(new TutorialStepData
        {
            title = "TUTORIAL: MULAI PERTEMPURAN",
            body = "Selamat datang, <b>Dungeon Master!</b>\n\nTekan tombol <color=#FBBF24><b>Next Wave</b></color> di pojok kanan atas untuk memulai <b>Wave 1</b>.\nKalahkan musuh yang menyerbu gerbang untuk mendapatkan material crafting & Health Potion!",
            buttonLabel = "MENGERTI",
            targetButton = nextWaveButtonRt,
            dismissWhenTargetClicked = true
        });
    }

    private void SubscribeGameEvents()
    {
        if (WaveSpawner.Instance != null)
        {
            WaveSpawner.Instance.OnWaveCleared.RemoveListener(HandleWaveCleared);
            WaveSpawner.Instance.OnWaveCleared.AddListener(HandleWaveCleared);
        }

        if (InventoryGridManager.Instance != null)
        {
            InventoryGridManager.Instance.OnItemCollected -= HandleItemCollected;
            InventoryGridManager.Instance.OnItemCollected += HandleItemCollected;
        }
    }

    private void UnsubscribeGameEvents()
    {
        if (WaveSpawner.Instance != null)
        {
            WaveSpawner.Instance.OnWaveCleared.RemoveListener(HandleWaveCleared);
        }

        if (InventoryGridManager.Instance != null)
        {
            InventoryGridManager.Instance.OnItemCollected -= HandleItemCollected;
        }

        DetachTargetDismissListener();
    }

    private void HandleItemCollected(ItemData item)
    {
        if (item == null) return;

        // Tutorial khusus pertama kali mengambil Health Potion
        if (item.IsConsumable)
        {
            if (PlayerPrefs.GetInt(PrefTutFirstPotion, 0) == 0)
            {
                PlayerPrefs.SetInt(PrefTutFirstPotion, 1);
                PlayerPrefs.Save();

                EnqueueStep(new TutorialStepData
                {
                    title = "TUTORIAL: HEALTH POTION",
                    body = $"Kamu mendapatkan <color=#FF6B74><b>{item.ItemName}</b></color> (+{Mathf.RoundToInt(item.HealAmount)} HP)!\n\nBuka <b>Inventory</b> lalu <b>klik 2× (double-click)</b> pada botol Potion untuk melihat konfirmasi fungsi dan memulihkan HP Benteng.\n<color=#B8AC9B><i>Drop: Small (+10 HP, 10%) • Minor (+50 HP, 5%) • Heavy (+100 HP, 1%)</i></color>",
                    buttonLabel = "MENGERTI",
                    targetButton = inventoryButtonRt,
                    dismissWhenTargetClicked = false
                });
            }
            return;
        }

        // Tutorial setelah player pertama kali mengambil material loot -> Jelaskan Inventory, Stats, & Ensiklopedia!
        if (PlayerPrefs.GetInt(PrefTutFirstLoot, 0) == 0)
        {
            PlayerPrefs.SetInt(PrefTutFirstLoot, 1);
            PlayerPrefs.Save();

            EnqueueStep(new TutorialStepData
            {
                title = "TUTORIAL: INVENTORY & CRAFTING",
                body = $"Kamu baru saja mengambil <color=#FBBF24><b>{item.ItemName}</b></color>!\n\nBuka tombol <b>Inventory</b> (pojok kiri bawah), lalu seret item ke <b>Grid Crafting (kanan)</b> untuk memasangnya. Tumpuk 2 item yang cocok di Crafting untuk <b>Merge</b> menjadi senjata Tier 2 & Tier 3!",
                buttonLabel = "LANJUT  ►",
                targetButton = inventoryButtonRt,
                dismissWhenTargetClicked = false
            });

            EnqueueStep(new TutorialStepData
            {
                title = "TUTORIAL: PANEL STATS",
                body = "Setiap senjata & bahan yang terpasang di <b>Grid Crafting</b> langsung menambah <b>HP, Defense, Damage, dan Attack Speed</b> karaktermu.\n\nTekan tombol <b>Stats</b> (pojok kiri bawah) kapan saja untuk memantau total kekuatanmu secara live!",
                buttonLabel = "LANJUT  ►",
                targetButton = statsButtonRt,
                dismissWhenTargetClicked = false
            });

            EnqueueStep(new TutorialStepData
            {
                title = "TUTORIAL: KITAB ENSIKLOPEDIA",
                body = "Tekan tombol <b>Kitab Grimoire (Ensiklopedia)</b> untuk melihat koleksi Tier 1, Tier 2, dan Tier 3.\n\nSeluruh grade, resep, dan statistik awalnya <b>terkunci</b> — ambil material baru dan racik kombinasi sendiri di Crafting agar otomatis terbuka & tersimpan permanen!",
                buttonLabel = "SIAP BERTARUNG!",
                targetButton = encyclopediaButtonRt,
                dismissWhenTargetClicked = false
            });
        }
    }

    private void HandleWaveCleared(int completedWave)
    {
        // Wave 5 Clear -> Unlock 2x Speed + Tutorial Pop-up!
        if (completedWave >= 5)
        {
            bool newlyUnlocked = SpeedToggleUI.UnlockFeature();
            if (newlyUnlocked || PlayerPrefs.GetInt(PrefTutSpeed5, 0) == 0)
            {
                PlayerPrefs.SetInt(PrefTutSpeed5, 1);
                PlayerPrefs.Save();

                EnqueueStep(new TutorialStepData
                {
                    title = "FITUR TERBUKA: 2× SPEED!",
                    body = "Selamat! Kamu telah menyelesaikan <b>Wave 5</b>!\n\nTombol <color=#FBBF24><b>2× Speed</b></color> di pojok kanan atas kini terbuka.\nKlik sekali untuk mempercepat pertempuran <b>2× secara konstan</b> (ikon berubah putih), dan klik lagi untuk kembali normal.",
                    buttonLabel = "MANTAP!",
                    targetButton = speedButtonRt,
                    dismissWhenTargetClicked = true
                });
            }
        }

        // Wave 20 Clear -> Unlock Auto Wave + Tutorial Pop-up!
        if (completedWave >= 20)
        {
            bool newlyUnlocked = AutoWaveToggleUI.UnlockFeature();
            if (newlyUnlocked || PlayerPrefs.GetInt(PrefTutAuto20, 0) == 0)
            {
                PlayerPrefs.SetInt(PrefTutAuto20, 1);
                PlayerPrefs.Save();

                EnqueueStep(new TutorialStepData
                {
                    title = "FITUR TERBUKA: AUTO WAVE!",
                    body = "Luar biasa! Kamu berhasil menaklukkan <b>Boss Wave 20</b>!\n\nTombol <color=#7DD3FC><b>Auto Wave</b></color> kini resmi terbuka.\nAktifkan agar gelombang musuh berikutnya berjalan <b>otomatis</b> tanpa harus menekan Next Wave secara manual!",
                    buttonLabel = "LUAR BIASA!",
                    targetButton = autoWaveButtonRt,
                    dismissWhenTargetClicked = true
                });
            }
        }
    }

    private void EnqueueStep(TutorialStepData step)
    {
        pendingSteps.Enqueue(step);
        if (!isShowingPopup)
        {
            ShowNextQueuedStep();
        }
    }

    private void ShowNextQueuedStep()
    {
        DetachTargetDismissListener();

        if (pendingSteps.Count == 0)
        {
            isShowingPopup = false;
            currentTargetRt = null;
            if (popupRoot != null) popupRoot.SetActive(false);
            return;
        }

        if (popupRoot == null) BuildOverlayUI();
        if (popupRoot == null) return;

        TutorialStepData step = pendingSteps.Dequeue();
        isShowingPopup = true;
        animClock = 0f;
        currentTargetRt = step.targetButton;

        dialogTitleText.text = step.title;
        dialogBodyText.text = step.body;
        dialogOkLabel.text = string.IsNullOrEmpty(step.buttonLabel) ? "MENGERTI" : step.buttonLabel;

        PositionHighlightAndDialog(currentTargetRt);

        if (step.dismissWhenTargetClicked && currentTargetRt != null)
        {
            currentDismissTargetBtn = currentTargetRt.GetComponent<Button>();
            if (currentDismissTargetBtn != null)
            {
                currentDismissTargetBtn.onClick.AddListener(OnTutorialAdvanceClicked);
            }
        }

        popupRoot.SetActive(true);
        popupRoot.transform.SetAsLastSibling();
    }

    private void OnTutorialAdvanceClicked()
    {
        AudioManager.Instance?.PlayButtonClickSFX();
        ShowNextQueuedStep();
    }

    private void DetachTargetDismissListener()
    {
        if (currentDismissTargetBtn != null)
        {
            currentDismissTargetBtn.onClick.RemoveListener(OnTutorialAdvanceClicked);
            currentDismissTargetBtn = null;
        }
    }

    private void PositionHighlightAndDialog(RectTransform target)
    {
        if (rootCanvas == null || highlightRingRt == null || dialogCardRt == null) return;

        if (target == null)
        {
            highlightRingRt.gameObject.SetActive(false);
            dialogCardRt.anchoredPosition = Vector2.zero;
            return;
        }

        highlightRingRt.gameObject.SetActive(true);

        // Konversi posisi dunia tombol target ke koordinat lokal Canvas secara presisi
        RectTransform canvasRt = rootCanvas.transform as RectTransform;
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector3 worldCenter = (corners[0] + corners[2]) * 0.5f;
        Vector2 localCenter = canvasRt.InverseTransformPoint(worldCenter);

        Vector2 targetSize = target.rect.size;
        highlightRingRt.anchoredPosition = localCenter;
        highlightRingRt.sizeDelta = new Vector2(Mathf.Max(90f, targetSize.x + 22f), Mathf.Max(90f, targetSize.y + 22f));

        bool isTopHalf = localCenter.y > 0f;
        pointerArrowText.text = isTopHalf ? "▲" : "▼";
        pointerArrowRt.anchoredPosition = GetArrowBaseOffset();

        // Posisikan kartu dialog di area lapang tengah-bawah/tengah-atas agar TIDAK menutupi tombol target!
        float cardX = Mathf.Clamp(localCenter.x * 0.35f, -340f, 340f);
        float cardY = isTopHalf ? -90f : 110f;
        dialogCardRt.anchoredPosition = new Vector2(cardX, cardY);
    }

    private Vector2 GetArrowBaseOffset()
    {
        if (highlightRingRt == null) return Vector2.zero;
        bool isTopHalf = highlightRingRt.anchoredPosition.y > 0f;
        float halfH = highlightRingRt.sizeDelta.y * 0.5f + 26f;
        return new Vector2(0f, isTopHalf ? -halfH : halfH);
    }

    /// <summary>
    /// Menampilkan banner notifikasi ringan di bagian atas layar selama beberapa detik (tidak memblokir klik).
    /// </summary>
    public static void ShowToast(string message, float duration = 2.8f)
    {
        if (string.IsNullOrEmpty(message)) return;
        if (Instance == null)
        {
            Debug.Log($"[Toast] {message}");
            return;
        }

        Instance.ShowToastInternal(message, duration);
    }

    private void ShowToastInternal(string message, float duration)
    {
        if (toastRoot == null) BuildOverlayUI();
        if (toastRoot == null) return;

        toastText.text = message;
        toastRoot.SetActive(true);
        toastRoot.transform.SetAsLastSibling();

        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastFadeRoutine(duration));
    }

    private IEnumerator ToastFadeRoutine(float holdDuration)
    {
        toastCanvasGroup.alpha = 0f;
        float t = 0f;
        while (t < 0.2f)
        {
            t += Time.unscaledDeltaTime;
            toastCanvasGroup.alpha = Mathf.Clamp01(t / 0.2f);
            yield return null;
        }
        toastCanvasGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(holdDuration);

        t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            toastCanvasGroup.alpha = 1f - Mathf.Clamp01(t / 0.35f);
            yield return null;
        }

        toastCanvasGroup.alpha = 0f;
        toastRoot.SetActive(false);
        toastRoutine = null;
    }

    private void FindHudButtonTargets()
    {
        rootCanvas = FindFirstObjectByType<Canvas>();
        if (nextWaveButtonRt == null) nextWaveButtonRt = FindRectByName("NextWaveButton");
        if (speedButtonRt == null) speedButtonRt = FindRectByName("SpeedButton");
        if (autoWaveButtonRt == null) autoWaveButtonRt = FindRectByName("AUTOWaveButton");
        if (inventoryButtonRt == null) inventoryButtonRt = FindRectByName("Inventory");
        if (statsButtonRt == null) statsButtonRt = FindRectByName("Stats");
        if (encyclopediaButtonRt == null) encyclopediaButtonRt = FindRectByName("Ensiklopedia");
    }

    private RectTransform FindRectByName(string objName)
    {
        var all = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (var go in all)
        {
            if (go != null && go.name == objName && go.hideFlags == HideFlags.None)
            {
                return go.GetComponent<RectTransform>();
            }
        }
        return null;
    }

    private void BuildOverlayUI()
    {
        if (rootCanvas == null) rootCanvas = FindFirstObjectByType<Canvas>();
        if (rootCanvas == null) return;

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        // 1. Tutorial Popup Overlay (non-blocking pada highlight agar tombol target tetap bisa langsung diklik!)
        if (popupRoot == null)
        {
            popupRoot = new GameObject("TutorialOverlay", typeof(RectTransform));
            popupRoot.transform.SetParent(rootCanvas.transform, false);
            RectTransform pRt = popupRoot.GetComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero;
            pRt.anchorMax = Vector2.one;
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;

            // Golden Highlight Ring di sekeliling tombol target (raycastTarget = false agar klik tembus ke tombol!)
            GameObject ringGo = new GameObject("HighlightRing", typeof(RectTransform), typeof(Image));
            ringGo.transform.SetParent(popupRoot.transform, false);
            highlightRingRt = ringGo.GetComponent<RectTransform>();
            highlightRingRt.anchorMin = new Vector2(0.5f, 0.5f);
            highlightRingRt.anchorMax = new Vector2(0.5f, 0.5f);
            highlightRingImg = ringGo.GetComponent<Image>();
            highlightRingImg.color = new Color(1f, 0.82f, 0.25f, 0.32f);
            highlightRingImg.raycastTarget = false;

            // Border 4 sisi emas tegas di sekitar highlight ring
            CreateRingEdge(ringGo.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -5f), Vector2.zero);
            CreateRingEdge(ringGo.transform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 5f));
            CreateRingEdge(ringGo.transform, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(5f, 0f));
            CreateRingEdge(ringGo.transform, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-5f, 0f), Vector2.zero);

            // Panah penunjuk memantul
            GameObject arrowGo = new GameObject("PointerArrow", typeof(RectTransform), typeof(TextMeshProUGUI));
            arrowGo.transform.SetParent(ringGo.transform, false);
            pointerArrowRt = arrowGo.GetComponent<RectTransform>();
            pointerArrowRt.anchorMin = new Vector2(0.5f, 0.5f);
            pointerArrowRt.anchorMax = new Vector2(0.5f, 0.5f);
            pointerArrowRt.sizeDelta = new Vector2(60f, 50f);
            pointerArrowText = arrowGo.GetComponent<TextMeshProUGUI>();
            if (font != null) pointerArrowText.font = font;
            pointerArrowText.text = "▲";
            pointerArrowText.fontSize = 40f;
            pointerArrowText.fontStyle = FontStyles.Bold;
            pointerArrowText.color = ColGold;
            pointerArrowText.alignment = TextAlignmentOptions.Center;
            pointerArrowText.raycastTarget = false;

            // Dialog Card Dark-Gothic
            GameObject cardBorder = new GameObject("TutorialCardBorder", typeof(RectTransform), typeof(Image));
            cardBorder.transform.SetParent(popupRoot.transform, false);
            dialogCardRt = cardBorder.GetComponent<RectTransform>();
            dialogCardRt.anchorMin = new Vector2(0.5f, 0.5f);
            dialogCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            dialogCardRt.sizeDelta = new Vector2(720f, 295f);
            Image cbImg = cardBorder.GetComponent<Image>();
            cbImg.color = ColBorder;
            cbImg.raycastTarget = true;

            GameObject cardInner = new GameObject("TutorialCardInner", typeof(RectTransform), typeof(Image));
            cardInner.transform.SetParent(cardBorder.transform, false);
            RectTransform ciRt = cardInner.GetComponent<RectTransform>();
            ciRt.anchorMin = Vector2.zero;
            ciRt.anchorMax = Vector2.one;
            ciRt.offsetMin = new Vector2(4f, 4f);
            ciRt.offsetMax = new Vector2(-4f, -4f);
            cardInner.GetComponent<Image>().color = ColCardBg;

            // Header bar
            GameObject hdrGo = new GameObject("Header", typeof(RectTransform), typeof(Image));
            hdrGo.transform.SetParent(cardInner.transform, false);
            RectTransform hRt = hdrGo.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 52f);
            hdrGo.GetComponent<Image>().color = ColHeaderBg;

            dialogTitleText = CreateTMP("Title", hdrGo.transform, font, "TUTORIAL", 22f, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
            Stretch(dialogTitleText.rectTransform, 14f, 14f, 0f, 0f);

            // Body text
            dialogBodyText = CreateTMP("Body", cardInner.transform, font, "", 18f, FontStyles.Normal, ColParchment, TextAlignmentOptions.MidlineLeft);
            dialogBodyText.textWrappingMode = TextWrappingModes.Normal;
            dialogBodyText.lineSpacing = 5f;
            RectTransform bRt = dialogBodyText.rectTransform;
            bRt.anchorMin = new Vector2(0f, 0f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.offsetMin = new Vector2(28f, 74f);
            bRt.offsetMax = new Vector2(-28f, -60f);

            // Confirm / Next button
            GameObject okGo = new GameObject("OkButton", typeof(RectTransform), typeof(Image), typeof(Button));
            okGo.transform.SetParent(cardInner.transform, false);
            RectTransform okRt = okGo.GetComponent<RectTransform>();
            okRt.anchorMin = new Vector2(0.5f, 0f);
            okRt.anchorMax = new Vector2(0.5f, 0f);
            okRt.pivot = new Vector2(0.5f, 0f);
            okRt.anchoredPosition = new Vector2(0f, 16f);
            okRt.sizeDelta = new Vector2(240f, 46f);

            Image okImg = okGo.GetComponent<Image>();
            okImg.color = ColBtnOk;

            dialogOkButton = okGo.GetComponent<Button>();
            dialogOkButton.targetGraphic = okImg;
            dialogOkButton.onClick.AddListener(OnTutorialAdvanceClicked);

            dialogOkLabel = CreateTMP("Label", okGo.transform, font, "MENGERTI", 18f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            Stretch(dialogOkLabel.rectTransform, 6f, 6f, 0f, 0f);

            popupRoot.SetActive(false);
        }

        // 2. Global Toast Banner (atas-tengah, non-blocking)
        if (toastRoot == null)
        {
            toastRoot = new GameObject("GlobalToastBanner", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            toastRoot.transform.SetParent(rootCanvas.transform, false);
            RectTransform tRt = toastRoot.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -112f);
            tRt.sizeDelta = new Vector2(680f, 52f);

            Image tBg = toastRoot.GetComponent<Image>();
            tBg.color = new Color(0.08f, 0.065f, 0.08f, 0.94f);
            tBg.raycastTarget = false;

            toastCanvasGroup = toastRoot.GetComponent<CanvasGroup>();
            toastCanvasGroup.blocksRaycasts = false;
            toastCanvasGroup.interactable = false;

            // Garis aksen emas tipis di bawah toast
            CreateRingEdge(toastRoot.transform, "GoldBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 3f));

            toastText = CreateTMP("ToastText", toastRoot.transform, font, "", 19f, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
            Stretch(toastText.rectTransform, 16f, 16f, 4f, 6f);

            toastRoot.SetActive(false);
        }
    }

    private void CreateRingEdge(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject edge = new GameObject(name, typeof(RectTransform), typeof(Image));
        edge.transform.SetParent(parent, false);
        RectTransform rt = edge.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        Image img = edge.GetComponent<Image>();
        img.color = ColGold;
        img.raycastTarget = false;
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

    #region Context Menu Testing Helpers

    [ContextMenu("Reset All Tutorial, Unlocks & Codex Progress")]
    public void ResetAllTutorialAndUnlocks()
    {
        PlayerPrefs.DeleteKey(PrefTutNextWave);
        PlayerPrefs.DeleteKey(PrefTutFirstLoot);
        PlayerPrefs.DeleteKey(PrefTutFirstPotion);
        PlayerPrefs.DeleteKey(PrefTutSpeed5);
        PlayerPrefs.DeleteKey(PrefTutAuto20);
        PlayerPrefs.Save();

        SpeedToggleUI.ResetUnlock();
        AutoWaveToggleUI.ResetUnlock();
        CodexProgressManager.ResetAll();
        WaveHighscoreManager.ResetHighscore();

        Debug.Log("[TutorialManager] Seluruh progres Tutorial, Unlock 2x Speed, Unlock Auto Wave, & Ensiklopedia di-reset!");
    }

    [ContextMenu("Test Unlock Speed 2x (Wave 5)")]
    public void DebugTestWave5Unlock()
    {
        HandleWaveCleared(5);
    }

    [ContextMenu("Test Unlock Auto Wave (Wave 20)")]
    public void DebugTestWave20Unlock()
    {
        HandleWaveCleared(20);
    }

    #endregion
}
