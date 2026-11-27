using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mengatur fungsionalitas AUTOWaveButton:
/// - Terkunci sampai Wave 20 selesai (tampil redup dengan badge 'W20'), terbuka permanen setelah Wave 20.
/// - Setelah terbuka: klik 1 -> Auto Wave ON (putih terang), klik 2 -> OFF (manual).
/// </summary>
public class AutoWaveToggleUI : MonoBehaviour
{
    public static AutoWaveToggleUI Instance { get; private set; }
    public static bool IsAutoWave { get; private set; } = false;

    private const string PrefKeyAutoUnlocked = "AIDM_Unlock_AutoWave_v1";

    [Header("Referensi UI")]
    [SerializeField] private Button autoWaveButton;
    [SerializeField] private Image buttonImage;

    [Header("Pengaturan Unlock")]
    [SerializeField] private int requiredWaveCleared = 20;

    [Header("Warna Status Tombol")]
    [SerializeField] private Color normalColor = new Color(1f, 0.941f, 0.904f, 1f);
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private Color lockedColor = new Color(0.32f, 0.30f, 0.32f, 0.85f);

    private Color originalImageColor;
    private GameObject lockBadgeObj;

    public static bool IsUnlocked => PlayerPrefs.GetInt(PrefKeyAutoUnlocked, 0) == 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInit()
    {
        var allObjs = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (var obj in allObjs)
        {
            if (obj.name == "AUTOWaveButton" && obj.hideFlags == HideFlags.None)
            {
                if (obj.GetComponent<AutoWaveToggleUI>() == null)
                {
                    obj.AddComponent<AutoWaveToggleUI>();
                }
                break;
            }
        }
    }

    private void Awake()
    {
        Instance = this;
        if (autoWaveButton == null) autoWaveButton = GetComponent<Button>();
        if (buttonImage == null) buttonImage = GetComponent<Image>();

        originalImageColor = buttonImage != null ? buttonImage.color : normalColor;
        EnsureLockBadge();
    }

    private void Start()
    {
        if (autoWaveButton != null)
        {
            autoWaveButton.onClick.RemoveAllListeners();
            autoWaveButton.onClick.AddListener(ToggleAutoWave);
        }

        if (!IsUnlocked)
        {
            IsAutoWave = false;
        }

        UpdateVisuals();
    }

    public static bool UnlockFeature()
    {
        bool wasLocked = !IsUnlocked;
        PlayerPrefs.SetInt(PrefKeyAutoUnlocked, 1);
        PlayerPrefs.Save();
        if (Instance != null)
        {
            Instance.UpdateVisuals();
        }
        return wasLocked;
    }

    public static void ResetUnlock()
    {
        PlayerPrefs.DeleteKey(PrefKeyAutoUnlocked);
        PlayerPrefs.Save();
        ResetAutoWave();
        if (Instance != null)
        {
            Instance.UpdateVisuals();
        }
    }

    public void ToggleAutoWave()
    {
        if (!IsUnlocked)
        {
            AudioManager.Instance?.PlayLockedSFX();
            TutorialManager.ShowToast($"🔒 Fitur Auto Wave terbuka setelah menaklukkan Wave {requiredWaveCleared}!");
            return;
        }

        IsAutoWave = !IsAutoWave;
        AudioManager.Instance?.PlayToggleSFX(IsAutoWave);
        UpdateVisuals();
        Debug.Log($"[AutoWaveToggleUI] Auto Wave mode: {(IsAutoWave ? "ON (Aktif - Otomatis Next Wave)" : "OFF (Manual)")}");

        if (IsAutoWave && WaveSpawner.Instance != null && WaveSpawner.Instance.CurrentState == WaveState.WaitingForNextWave)
        {
            WaveSpawner.Instance.OnNextWaveButtonClicked();
        }
    }

    public static void ResetAutoWave()
    {
        IsAutoWave = false;
        if (Instance != null)
        {
            Instance.UpdateVisuals();
        }
    }

    private void EnsureLockBadge()
    {
        Transform existing = transform.Find("LockBadge");
        if (existing != null)
        {
            lockBadgeObj = existing.gameObject;
            return;
        }

        lockBadgeObj = new GameObject("LockBadge", typeof(RectTransform), typeof(Image));
        lockBadgeObj.transform.SetParent(transform, false);
        RectTransform rt = lockBadgeObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 4f);
        rt.sizeDelta = new Vector2(68f, 24f);

        Image bg = lockBadgeObj.GetComponent<Image>();
        bg.color = new Color(0.08f, 0.06f, 0.08f, 0.92f);
        bg.raycastTarget = false;

        GameObject txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(lockBadgeObj.transform, false);
        RectTransform trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = $"W{requiredWaveCleared}";
        tmp.fontSize = 15f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(0.99f, 0.78f, 0.32f, 1f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }

    public void UpdateVisuals()
    {
        bool unlocked = IsUnlocked;

        if (lockBadgeObj != null)
        {
            lockBadgeObj.SetActive(!unlocked);
        }

        Color targetCol = !unlocked ? lockedColor : (IsAutoWave ? activeColor : originalImageColor);

        if (buttonImage != null)
        {
            buttonImage.color = targetCol;
        }

        if (autoWaveButton != null)
        {
            ColorBlock cb = autoWaveButton.colors;
            cb.normalColor = targetCol;
            autoWaveButton.colors = cb;
        }
    }
}
