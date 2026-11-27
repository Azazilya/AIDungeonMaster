using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class CastleHealth : MonoBehaviour
{
    public static CastleHealth Instance { get; private set; }

    [Header("ScriptableObject Tracking Stats")]
    [Tooltip("Asset PlayerStatsData untuk sinkronisasi Max HP, Current HP, dan Defense.")]
    [SerializeField] private PlayerStatsSO statsData;

    [Header("Pengaturan HP Benteng / Target")]
    [Tooltip("Total HP maksimum benteng.")]
    [SerializeField] private float maxHealth = 100f;

    [Header("UI Reference")]
    [Tooltip("Komponen TextMeshProUGUI untuk menampilkan HP (misal teks 'HP' di Canvas).")]
    [SerializeField] private TextMeshProUGUI hpText;

    [Tooltip("Format teks HP. {0} = Current HP, {1} = Max HP")]
    [SerializeField] private string hpFormat = "{0}/{1}";

    [Header("Game Over -> Kembali ke MainMenu")]
    [Tooltip("Nama scene MainMenu tujuan saat HP benteng mencapai 0.")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [Tooltip("Jeda singkat sebelum kembali ke MainMenu (detik realtime).")]
    [SerializeField] private float gameOverReturnDelay = 1.2f;

    [Header("Events")]
    public UnityEvent<float, float> OnHealthChanged; // (currentHealth, maxHealth)
    public UnityEvent OnCastleDestroyed;

    private float currentHealth;
    private bool isDestroyed = false;
    private bool isInitialized = false;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsDestroyed => isDestroyed;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (statsData == null && PlayerStatsManager.Instance != null)
        {
            statsData = PlayerStatsManager.Instance.StatsData;
        }

        maxHealth = statsData != null ? statsData.TotalMaxHealth : maxHealth;
        currentHealth = maxHealth;
        isInitialized = true;
    }

    private void Start()
    {
        if (statsData == null && PlayerStatsManager.Instance != null)
        {
            statsData = PlayerStatsManager.Instance.StatsData;
        }

        if (!isInitialized)
        {
            currentHealth = maxHealth;
            isInitialized = true;
        }

        // Auto-assign UI text "HP" di root Canvas jika belum di-drag di Inspector
        if (hpText == null)
        {
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas != null)
            {
                Transform hpObj = canvas.transform.Find("HP");
                if (hpObj != null) hpText = hpObj.GetComponent<TextMeshProUGUI>();
            }
        }

        SyncStatsAndUI();
    }

    /// <summary>
    /// Mengurangi HP benteng saat musuh melakukan serangan dengan reduksi Defense dari PlayerStatsSO.
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (isDestroyed) return;

        float defense = statsData != null
            ? statsData.TotalDefense
            : (PlayerStatsManager.Instance != null ? PlayerStatsManager.Instance.TotalDefense : 1f);

        float damageReduction = Mathf.Max(0f, (defense - 1f) * 0.5f);
        float effectiveDamage = Mathf.Max(1f, damage - damageReduction);

        currentHealth = Mathf.Max(0f, currentHealth - effectiveDamage);
        Debug.Log($"[CastleHealth] Benteng terkena hit! Raw Dmg: {damage} | Reduksi Def ({defense}): {damageReduction:F1} | Dmg Diterima: {effectiveDamage:F1} | Sisa HP: {currentHealth}/{maxHealth}");

        AudioManager.Instance?.PlayGateHitSFX();
        SyncStatsAndUI();
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0f)
        {
            CastleDestroyed();
        }
    }

    /// <summary>
    /// Memperbarui kapasitas HP maksimum berdasarkan bonus stats equipment di Crafting.
    /// </summary>
    public void SetMaxHealth(float newMaxHealth)
    {
        if (newMaxHealth <= 0f) return;

        if (!isInitialized)
        {
            maxHealth = newMaxHealth;
            currentHealth = newMaxHealth;
            isInitialized = true;
        }
        else
        {
            float healthDiff = newMaxHealth - maxHealth;
            maxHealth = newMaxHealth;

            if (healthDiff > 0f)
            {
                currentHealth = Mathf.Min(maxHealth, currentHealth + healthDiff);
            }
            else
            {
                currentHealth = Mathf.Min(maxHealth, currentHealth);
            }
        }

        SyncStatsAndUI();
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    /// <summary>
    /// Memulihkan HP benteng.
    /// </summary>
    public void Heal(float amount)
    {
        if (isDestroyed) return;

        float before = currentHealth;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        float healed = Mathf.Max(0f, currentHealth - before);
        if (healed > 0.1f)
        {
            CombatVisualFeedback.SpawnHealNumber(healed);
        }
        SyncStatsAndUI();
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void SyncStatsAndUI()
    {
        UpdateHPUI();

        if (statsData == null && PlayerStatsManager.Instance != null)
        {
            statsData = PlayerStatsManager.Instance.StatsData;
        }

        if (statsData != null)
        {
            statsData.SyncHealth(currentHealth, maxHealth);
        }
    }

    private void UpdateHPUI()
    {
        if (hpText != null)
        {
            hpText.text = string.Format(hpFormat, Mathf.CeilToInt(currentHealth), Mathf.CeilToInt(maxHealth));
        }
    }

    private void CastleDestroyed()
    {
        if (isDestroyed) return;

        isDestroyed = true;
        AudioManager.Instance?.PlayDefeatSFX();
        Debug.LogError("[CastleHealth] BENTENG HANCUR! HP = 0 -> Menampilkan Panel Defeated!");

        if (hpText != null)
        {
            hpText.text = "0 / " + Mathf.CeilToInt(maxHealth);
        }

        // Normalkan kecepatan & mode auto sebelum menampilkan panel kekalahan
        SpeedToggleUI.ResetSpeed();
        AutoWaveToggleUI.ResetAutoWave();

        int reachedWave = WaveSpawner.Instance != null ? WaveSpawner.Instance.CurrentWave : 0;
        bool isNewRecord = WaveHighscoreManager.TryRecordWave(reachedWave);
        if (WaveSpawner.Instance != null && WaveSpawner.Instance.BrokeHighscoreThisRun)
        {
            isNewRecord = true;
        }

        OnCastleDestroyed?.Invoke();

        // Tampilkan Panel DEFEATED dengan info Highscore & tombol konfirmasi ke MainMenu
        bool shown = DefeatedPanelUI.ShowDefeated(reachedWave, isNewRecord, mainMenuSceneName);
        if (!shown)
        {
            StartCoroutine(ReturnToMainMenuRoutine());
        }
    }

    private IEnumerator ReturnToMainMenuRoutine()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, gameOverReturnDelay));
        Time.timeScale = 1.0f;
        Time.fixedDeltaTime = 0.02f;

        if (!string.IsNullOrEmpty(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    /// <summary>
    /// Reset HP kembali penuh (misal untuk restart).
    /// </summary>
    public void ResetHealth()
    {
        isDestroyed = false;
        currentHealth = maxHealth;
        SyncStatsAndUI();
    }
}
