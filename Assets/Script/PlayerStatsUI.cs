using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menampilkan informasi stats player secara live dari PlayerStatsSO ke PanelStats UI:
/// - HP (Current / Max + bonus)
/// - Defense (+ bonus)
/// - Damage (+ bonus)
/// - Attack Speed (/s)
/// Bebas rekursi dan langsung tersinkronisasi begitu item di-assign ke Crafting.
/// </summary>
public class PlayerStatsUI : MonoBehaviour
{
    public static PlayerStatsUI Instance { get; private set; }

    [Header("ScriptableObject Data Stats")]
    [SerializeField] private PlayerStatsSO statsData;

    [Header("Referensi UI Text")]
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private TextMeshProUGUI defenseText;
    [SerializeField] private TextMeshProUGUI damageText;
    [SerializeField] private TextMeshProUGUI attackSpeedText;

    [Header("Referensi Tombol")]
    [SerializeField] private Button closeButton;
    [SerializeField] private Button openStatsButton;

    private bool isSubscribed = false;

    private void Awake()
    {
        Instance = this;
        FindComponentReferences();
    }

    private void Start()
    {
        FindComponentReferences();
        WireButtons();
        SubscribeEvents();
        RefreshUI();
    }

    private void OnEnable()
    {
        Instance = this;
        FindComponentReferences();
        WireButtons();
        SubscribeEvents();

        // Hitung ulang sekali saat panel dibuka (bukan di dalam RefreshUI!) lalu tampilkan
        if (PlayerStatsManager.Instance != null)
        {
            PlayerStatsManager.Instance.RecalculateStats();
        }
        RefreshUI();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        if (Instance == this) Instance = null;
    }

    private PlayerStatsSO ResolveStatsData()
    {
        if (statsData != null) return statsData;
        if (PlayerStatsManager.Instance != null)
        {
            statsData = PlayerStatsManager.Instance.StatsData;
        }
        return statsData;
    }

    private void SubscribeEvents()
    {
        if (isSubscribed) return;

        PlayerStatsSO data = ResolveStatsData();
        if (data != null)
        {
            data.OnStatsChanged += RefreshUI;
            data.OnHealthUpdated += HandleHealthUpdated;
            isSubscribed = true;
        }
    }

    private void UnsubscribeEvents()
    {
        if (!isSubscribed) return;

        if (statsData != null)
        {
            statsData.OnStatsChanged -= RefreshUI;
            statsData.OnHealthUpdated -= HandleHealthUpdated;
        }
        isSubscribed = false;
    }

    private void HandleHealthUpdated(float curHp, float maxHp)
    {
        RefreshUI();
    }

    private void WireButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseStats);
            closeButton.onClick.AddListener(CloseStats);
        }

        if (openStatsButton != null)
        {
            openStatsButton.onClick.RemoveListener(OpenStats);
            openStatsButton.onClick.AddListener(OpenStats);
        }
    }

    public void FindComponentReferences()
    {
        var texts = GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (var t in texts)
        {
            if (t == null) continue;
            string n = t.gameObject.name.ToLower();
            if (n.Contains("hp")) hpText = t;
            else if (n.Contains("defense") || n.Contains("def")) defenseText = t;
            else if (n.Contains("damage") || n.Contains("dmg")) damageText = t;
            else if (n.Contains("attack") || n.Contains("speed")) attackSpeedText = t;
        }

        if (closeButton == null)
        {
            Transform t = transform.Find("X");
            if (t != null) closeButton = t.GetComponent<Button>();
        }

        if (openStatsButton == null)
        {
            var allObjs = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var b in allObjs)
            {
                if (b.name == "Stats" && b.hideFlags == HideFlags.None)
                {
                    openStatsButton = b.GetComponent<Button>();
                    break;
                }
            }
        }
    }

    public void OpenStats()
    {
        if (!gameObject.activeSelf)
        {
            AudioManager.Instance?.PlayPanelOpenSFX(true);
        }
        gameObject.SetActive(true);
    }

    public void CloseStats()
    {
        if (gameObject.activeSelf)
        {
            AudioManager.Instance?.PlayPanelOpenSFX(false);
        }
        gameObject.SetActive(false);
    }

    public void ToggleStats()
    {
        bool next = !gameObject.activeSelf;
        AudioManager.Instance?.PlayPanelOpenSFX(next);
        gameObject.SetActive(next);
    }

    /// <summary>
    /// Memperbarui seluruh teks UI langsung dari PlayerStatsSO (read-only, tanpa rekursi).
    /// </summary>
    public void RefreshUI()
    {
        PlayerStatsSO data = ResolveStatsData();
        if (data == null) return;

        float curHp = CastleHealth.Instance != null ? CastleHealth.Instance.CurrentHealth : data.CurrentHealth;
        float maxHp = data.TotalMaxHealth;

        if (hpText != null)
        {
            string bonusStr = data.BonusMaxHealth > 0f ? $" <color=#7CFC00>(+{Mathf.RoundToInt(data.BonusMaxHealth)})</color>" : "";
            hpText.text = $"HP : {Mathf.CeilToInt(curHp)} / {Mathf.CeilToInt(maxHp)}{bonusStr}";
        }

        if (defenseText != null)
        {
            string bonusStr = data.BonusDefense > 0f ? $" <color=#7CFC00>(+{Mathf.RoundToInt(data.BonusDefense)})</color>" : "";
            defenseText.text = $"Defense : {Mathf.RoundToInt(data.TotalDefense)}{bonusStr}";
        }

        if (damageText != null)
        {
            string bonusStr = data.BonusDamage > 0f ? $" <color=#FFD700>(+{Mathf.RoundToInt(data.BonusDamage)})</color>" : "";
            damageText.text = $"Damage : {Mathf.RoundToInt(data.TotalDamage)}{bonusStr}";
        }

        if (attackSpeedText != null)
        {
            string itemCountStr = data.EquippedCraftingItems.Count > 0 ? $" <color=#87CEFA>({data.EquippedCraftingItems.Count} Item)</color>" : "";
            attackSpeedText.text = $"Attack Speed : {data.TotalAttackSpeed:F2}/s{itemCountStr}";
        }
    }
}
