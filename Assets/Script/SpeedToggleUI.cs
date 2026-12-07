using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mengatur fungsionalitas SpeedButton (2x Speed konstan):
/// - Terkunci di Wave 1-5 (tampil redup dengan badge 'W5'), terbuka permanen setelah Wave 5 selesai.
/// - Setelah terbuka: klik 1 -> 2x speed (putih terang, bertahan terus antar wave), klik 2 -> 1x normal.
/// </summary>
public class SpeedToggleUI : MonoBehaviour
{
    public static SpeedToggleUI Instance { get; private set; }
    public static bool Is2xSpeed { get; private set; } = false;

    private const string PrefKeySpeedUnlocked = "AIDM_Unlock_Speed2x_v1";

    [Header("Referensi UI")]
    [SerializeField] private Button speedButton;
    [SerializeField] private Image buttonImage;

    [Header("Pengaturan Unlock")]
    [SerializeField] private int requiredWaveCleared = 5;

    [Header("Warna Status Tombol")]
    [SerializeField] private Color normalColor = new Color(1f, 0.941f, 0.904f, 1f);
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private Color lockedColor = new Color(0.32f, 0.30f, 0.32f, 0.85f);

    private Color originalImageColor;
    private GameObject lockBadgeObj;

    public static bool IsUnlocked => PlayerPrefs.GetInt(PrefKeySpeedUnlocked, 0) == 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInit()
    {
        var allObjs = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (var obj in allObjs)
        {
            if (obj.name == "SpeedButton" && obj.hideFlags == HideFlags.None)
            {
                if (obj.GetComponent<SpeedToggleUI>() == null)
                {
                    obj.AddComponent<SpeedToggleUI>();
                }
                break;
            }
        }
    }

    private void Awake()
    {
        Instance = this;
        if (speedButton == null) speedButton = GetComponent<Button>();
        if (buttonImage == null) buttonImage = GetComponent<Image>();

        originalImageColor = buttonImage != null ? buttonImage.color : normalColor;
        EnsureLockBadge();
    }

    private void Start()
    {
        if (speedButton != null)
        {
            speedButton.onClick.RemoveAllListeners();
            speedButton.onClick.AddListener(ToggleSpeed);
        }

        if (!IsUnlocked)
        {
            Is2xSpeed = false;
        }

        ApplyCurrentSpeed();
        UpdateVisuals();
    }

    private void Update()
    {
        // Jangan timpa Time.timeScale saat game sedang di-pause (layar PAUSE, DEFEATED, atau VICTORY terbuka!)
        if (PauseMenuUI.IsPaused) return;
        if (CastleHealth.Instance != null && CastleHealth.Instance.IsDestroyed) return;
        if (VictoryPanelUI.IsShowing) return;
        if (Time.timeScale <= 0.001f) return;

        float targetScale = (IsUnlocked && Is2xSpeed) ? 2.0f : 1.0f;
        if (Mathf.Abs(Time.timeScale - targetScale) > 0.01f)
        {
            Time.timeScale = targetScale;
            Time.fixedDeltaTime = 0.02f * targetScale;
        }
    }

    public static bool UnlockFeature()
    {
        bool wasLocked = !IsUnlocked;
        PlayerPrefs.SetInt(PrefKeySpeedUnlocked, 1);
        PlayerPrefs.Save();
        if (Instance != null)
        {
            Instance.UpdateVisuals();
        }
        return wasLocked;
    }

    public static void ResetUnlock()
    {
        PlayerPrefs.DeleteKey(PrefKeySpeedUnlocked);
        PlayerPrefs.Save();
        ResetSpeed();
        if (Instance != null)
        {
            Instance.UpdateVisuals();
        }
    }

    public void ToggleSpeed()
    {
        if (!IsUnlocked)
        {
            AudioManager.Instance?.PlayLockedSFX();
            TutorialManager.ShowToast($"🔒 Fitur 2× Speed terbuka setelah menyelesaikan Wave {requiredWaveCleared}!");
            return;
        }

        Is2xSpeed = !Is2xSpeed;
        AudioManager.Instance?.PlayToggleSFX(Is2xSpeed);
        ApplyCurrentSpeed();
        UpdateVisuals();
        Debug.Log($"[SpeedToggleUI] Game Speed konstan diubah ke: {(Is2xSpeed ? "2x (Aktif - Warna Putih)" : "1x (Normal - Warna Asal)")}");
    }

    public void SetSpeed(bool speed2x)
    {
        if (!IsUnlocked && speed2x) return;
        Is2xSpeed = speed2x;
        ApplyCurrentSpeed();
        UpdateVisuals();
    }

    public static void ResetSpeed()
    {
        Is2xSpeed = false;
        Time.timeScale = 1.0f;
        Time.fixedDeltaTime = 0.02f;
        if (Instance != null)
        {
            Instance.UpdateVisuals();
        }
    }

    private void ApplyCurrentSpeed()
    {
        float targetScale = (IsUnlocked && Is2xSpeed) ? 2.0f : 1.0f;
        Time.timeScale = targetScale;
        Time.fixedDeltaTime = 0.02f * targetScale;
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

        Color targetCol = !unlocked ? lockedColor : (Is2xSpeed ? activeColor : originalImageColor);

        if (buttonImage != null)
        {
            buttonImage.color = targetCol;
        }

        if (speedButton != null)
        {
            ColorBlock cb = speedButton.colors;
            cb.normalColor = targetCol;
            speedButton.colors = cb;
        }
    }
}
