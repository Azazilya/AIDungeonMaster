using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class CastleHealth : MonoBehaviour
{
    public static CastleHealth Instance { get; private set; }

    [Header("Pengaturan HP Benteng / Target")]
    [Tooltip("Total HP maksimum benteng.")]
    [SerializeField] private float maxHealth = 100f;

    [Header("UI Reference")]
    [Tooltip("Komponen TextMeshProUGUI untuk menampilkan HP (misal teks 'HP' di Canvas).")]
    [SerializeField] private TextMeshProUGUI hpText;

    [Tooltip("Format teks HP. {0} = Current HP, {1} = Max HP")]
    [SerializeField] private string hpFormat = "{0}/{1}";

    [Header("Events")]
    public UnityEvent<float, float> OnHealthChanged; // (currentHealth, maxHealth)
    public UnityEvent OnCastleDestroyed;

    private float currentHealth;
    private bool isDestroyed = false;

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
    }

    private void Start()
    {
        currentHealth = maxHealth;

        // Auto-assign UI text "HP" jika belum di-drag di Inspector
        if (hpText == null)
        {
            GameObject hpObj = GameObject.Find("HP");
            if (hpObj != null)
            {
                hpText = hpObj.GetComponent<TextMeshProUGUI>();
            }
        }

        UpdateHPUI();
    }

    /// <summary>
    /// Mengurangi HP benteng saat musuh melakukan serangan.
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (isDestroyed) return;

        currentHealth = Mathf.Max(0f, currentHealth - damage);
        Debug.Log($"[CastleHealth] Benteng terkena hit! Damage: {damage} | Sisa HP: {currentHealth}/{maxHealth}");

        UpdateHPUI();
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0f)
        {
            CastleDestroyed();
        }
    }

    /// <summary>
    /// Memulihkan HP benteng.
    /// </summary>
    public void Heal(float amount)
    {
        if (isDestroyed) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        UpdateHPUI();
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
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
        Debug.LogError("[CastleHealth] BENTENG HANCUR! GAME OVER!");
        OnCastleDestroyed?.Invoke();
    }

    /// <summary>
    /// Reset HP kembali penuh (misal untuk restart).
    /// </summary>
    public void ResetHealth()
    {
        isDestroyed = false;
        currentHealth = maxHealth;
        UpdateHPUI();
    }
}

