using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public enum WaveScalingMode
{
    Addition,   // Contoh: Wave 1 = 5, Wave 2 = 10, Wave 3 = 15 (bertambah flat per wave)
    Multiplier  // Contoh: Wave 1 = 5, Wave 2 = 5 * 1.1 = 6, dst (perkalian persentase)
}

public enum WaveState
{
    Idle,               // Menunggu pemain menekan tombol Next Wave
    CountingDown,       // Panel countdown muncul (10 detik) sebelum enemy spawn
    Spawning,           // Sedang mengeluarkan musuh satu per satu
    InProgress,         // Semua musuh wave ini sudah keluar, menunggu pemain mengalahkannya
    WaitingForNextWave  // Wave bersih, tombol Next Wave muncul kembali
}

public enum WaveTier
{
    Regular,
    MiniBoss,   // Setiap kelipatan 5
    Boss,       // Setiap kelipatan 25
    WorldBoss   // Setiap kelipatan 50
}

public class WaveSpawner : MonoBehaviour
{
    public static WaveSpawner Instance { get; private set; }

    [Header("Referensi Spawning")]
    [Tooltip("Prefab musuh default yang akan di-spawn.")]
    [SerializeField] private GameObject enemyPrefab;

    [Tooltip("Titik spawn gate (misal: EnemySpawn).")]
    [SerializeField] private Transform spawnPoint;

    [Tooltip("Target yang dituju musuh (misal: Target pada GateDungeon).")]
    [SerializeField] private Transform targetPoint;

    [Header("Prefab Khusus Boss (Opsional)")]
    [Tooltip("Prefab khusus untuk Mini Boss (Wave kelipatan 5). Jika kosong, otomatis memakai Enemy default dengan scaling stat & visual.")]
    [SerializeField] private GameObject miniBossPrefab;

    [Tooltip("Prefab khusus untuk Boss (Wave kelipatan 25). Jika kosong, otomatis memakai Enemy default dengan scaling stat & visual.")]
    [SerializeField] private GameObject bossPrefab;

    [Tooltip("Prefab khusus untuk World Boss (Wave kelipatan 50). Jika kosong, otomatis memakai Enemy default dengan scaling stat & visual.")]
    [SerializeField] private GameObject worldBossPrefab;

    [Header("Pengaturan Stat Mini Boss (Kelipatan 5)")]
    [SerializeField] private float miniBossHpMult = 5f;        // 50 HP (10 player hit)
    [SerializeField] private float miniBossDmgMult = 2f;       // 10 dmg ke benteng
    [SerializeField] private float miniBossScaleMult = 1.6f;   // 1.6x ukuran lebih besar
    [SerializeField] private float miniBossSpeedMult = 0.85f;  // Sedikit lebih lambat
    [SerializeField] private Color miniBossColor = new Color(1f, 0.55f, 0f); // Oranye

    [Header("Pengaturan Stat Boss (Kelipatan 25)")]
    [SerializeField] private float bossHpMult = 20f;           // 200 HP (40 player hit)
    [SerializeField] private float bossDmgMult = 3f;           // 15 dmg ke benteng
    [SerializeField] private float bossScaleMult = 2.2f;       // 2.2x ukuran lebih besar
    [SerializeField] private float bossSpeedMult = 0.7f;
    [SerializeField] private Color bossColor = new Color(0.85f, 0.1f, 0.85f); // Ungu Magenta

    [Header("Pengaturan Stat World Boss (Kelipatan 50)")]
    [SerializeField] private float worldBossHpMult = 50f;      // 500 HP (100 player hit)
    [SerializeField] private float worldBossDmgMult = 5f;      // 25 dmg ke benteng
    [SerializeField] private float worldBossScaleMult = 3.0f;  // 3.0x raksasa
    [SerializeField] private float worldBossSpeedMult = 0.55f;
    [SerializeField] private Color worldBossColor = new Color(0.9f, 0.05f, 0.05f); // Merah Darah

    [Header("UI Kontrol Wave Manual")]
    [Tooltip("Tombol Next Wave di Canvas (NextWaveButton).")]
    [SerializeField] private Button nextWaveButton;

    [Tooltip("Panel info countdown yang muncul selama 10 detik (NextWavepanel).")]
    [SerializeField] private GameObject nextWavePanel;

    [Tooltip("Teks TextMeshProUGUI di dalam NextWavepanel untuk countdown.")]
    [SerializeField] private TextMeshProUGUI countdownText;

    [Tooltip("Durasi countdown saat tombol ditekan sebelum enemy mulai spawn (detik).")]
    [SerializeField] private float countdownDuration = 10f;

    [Header("Variasi Posisi Spawn (Sumbu Y)")]
    [Tooltip("Jika aktif, musuh akan muncul secara acak di sepanjang ketinggian gate.")]
    [SerializeField] private bool randomizeYPosition = true;
    [Tooltip("Rentang acak atas-bawah dari titik spawn (misal: ± 3.5 pada sumbu Y).")]
    [SerializeField] private float spawnYRange = 3.5f;

    [Header("Pengaturan Wave & Scaling")]
    [Tooltip("Mode penambahan jumlah musuh tiap wave.")]
    [SerializeField] private WaveScalingMode scalingMode = WaveScalingMode.Addition;

    [Tooltip("Jumlah musuh di wave pertama.")]
    [SerializeField] private int initialEnemyCount = 5;

    [Tooltip("Penambahan flat per wave jika menggunakan mode Addition (misal: +5 maka 5 -> 10 -> 15).")]
    [SerializeField] private int additionPerWave = 5;

    [Tooltip("Faktor pengali jika menggunakan mode Multiplier (misal: 1.1 atau 1.25).")]
    [SerializeField] private float multiplierPerWave = 1.1f;

    [Header("Waktu & Interval")]
    [Tooltip("Jeda waktu antar musuh saat di-spawn dalam 1 wave (detik).")]
    [SerializeField] private float spawnInterval = 0.8f;

    [Header("Status Runtime (Read Only)")]
    [SerializeField] private int currentWave = 0;
    [SerializeField] private int totalEnemiesThisWave = 0;
    [SerializeField] private int spawnedSoFar = 0;
    [SerializeField] private int enemiesRemaining = 0;
    [SerializeField] private float countdownTimer = 0f;
    [SerializeField] private WaveState currentState = WaveState.Idle;

    [Header("Unity Events (Untuk UI / Audio Hook)")]
    public UnityEvent<int, int> OnWaveStarted;          // (waveNumber, totalEnemies)
    public UnityEvent<int, int> OnEnemyCountChanged;     // (enemiesRemaining, totalEnemies)
    public UnityEvent<int> OnWaveCleared;               // (completedWaveNumber)
    public UnityEvent<float> OnCountdownTick;           // (secondsRemaining)

    private readonly List<EnemyController> activeEnemies = new List<EnemyController>();
    private Coroutine activeRoutine;

    // Public Properties
    public int CurrentWave => currentWave;
    public int TotalEnemiesThisWave => totalEnemiesThisWave;
    public int EnemiesRemaining => enemiesRemaining;
    public float CountdownTimer => countdownTimer;
    public WaveState CurrentState => currentState;

    /// <summary>
    /// Menentukan tingkatan wave (Regular, Mini Boss setiap kelipatan 5, Boss setiap 25, World Boss setiap 50).
    /// </summary>
    public static WaveTier GetWaveTier(int waveNumber)
    {
        if (waveNumber <= 0) return WaveTier.Regular;
        if (waveNumber % 50 == 0) return WaveTier.WorldBoss;
        if (waveNumber % 25 == 0) return WaveTier.Boss;
        if (waveNumber % 5 == 0) return WaveTier.MiniBoss;
        return WaveTier.Regular;
    }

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
        if (spawnPoint == null)
        {
            GameObject sp = GameObject.Find("EnemySpawn");
            if (sp != null) spawnPoint = sp.transform;
        }

        if (targetPoint == null)
        {
            GameObject tp = GameObject.Find("Target");
            if (tp != null) targetPoint = tp.transform;
        }

        FindUIReferences();

        if (nextWaveButton != null)
        {
            nextWaveButton.onClick.RemoveListener(OnNextWaveButtonClicked);
            nextWaveButton.onClick.AddListener(OnNextWaveButtonClicked);
            nextWaveButton.gameObject.SetActive(true);
        }

        if (nextWavePanel != null)
        {
            nextWavePanel.SetActive(false);
        }

        currentState = WaveState.Idle;
    }

    private void FindUIReferences()
    {
        if (nextWaveButton == null)
        {
            GameObject btnObj = GameObject.Find("NextWaveButton");
            if (btnObj != null) nextWaveButton = btnObj.GetComponent<Button>();
        }

        if (nextWavePanel == null)
        {
            var allPanels = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var obj in allPanels)
            {
                if (obj.name == "NextWavepanel" && obj.hideFlags == HideFlags.None)
                {
                    nextWavePanel = obj;
                    break;
                }
            }
        }

        if (nextWavePanel != null && countdownText == null)
        {
            countdownText = nextWavePanel.GetComponentInChildren<TextMeshProUGUI>(true);
        }
    }

    public void OnNextWaveButtonClicked()
    {
        if (currentState != WaveState.Idle && currentState != WaveState.WaitingForNextWave)
        {
            Debug.LogWarning("[WaveSpawner] Tombol NextWave ditekan tapi wave sedang berjalan!");
            return;
        }

        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
        }

        activeRoutine = StartCoroutine(CountdownThenSpawnWaveRoutine());
    }

    private IEnumerator CountdownThenSpawnWaveRoutine()
    {
        currentState = WaveState.CountingDown;

        if (nextWaveButton != null)
        {
            nextWaveButton.gameObject.SetActive(false);
        }

        if (nextWavePanel != null)
        {
            nextWavePanel.SetActive(true);
        }

        countdownTimer = countdownDuration;
        int nextWaveNumber = currentWave + 1;
        WaveTier tier = GetWaveTier(nextWaveNumber);

        string tierBadge = tier switch
        {
            WaveTier.WorldBoss => "\n[!!! WORLD BOSS !!!]",
            WaveTier.Boss => "\n[!! BOSS WAVE !!]",
            WaveTier.MiniBoss => "\n[! MINI BOSS !]",
            _ => ""
        };

        while (countdownTimer > 0f)
        {
            if (countdownText != null)
            {
                countdownText.text = $"Wave {nextWaveNumber}{tierBadge}\n{Mathf.CeilToInt(countdownTimer)}s";
            }

            OnCountdownTick?.Invoke(countdownTimer);
            yield return null;
            countdownTimer -= Time.deltaTime;
        }

        countdownTimer = 0f;
        OnCountdownTick?.Invoke(0f);

        if (nextWavePanel != null)
        {
            nextWavePanel.SetActive(false);
        }

        StartNextWave();
    }

    public int CalculateEnemyCountForWave(int waveNumber)
    {
        if (waveNumber <= 1) return initialEnemyCount;

        int count = initialEnemyCount;

        switch (scalingMode)
        {
            case WaveScalingMode.Addition:
                count = initialEnemyCount + (waveNumber - 1) * additionPerWave;
                break;

            case WaveScalingMode.Multiplier:
                count = Mathf.RoundToInt(initialEnemyCount * Mathf.Pow(multiplierPerWave, waveNumber - 1));
                break;
        }

        return Mathf.Max(1, count);
    }

    public void StartNextWave()
    {
        currentWave++;
        totalEnemiesThisWave = CalculateEnemyCountForWave(currentWave);
        spawnedSoFar = 0;
        enemiesRemaining = totalEnemiesThisWave;
        currentState = WaveState.Spawning;

        WaveTier tier = GetWaveTier(currentWave);
        Debug.Log($"[WaveSpawner] === WAVE {currentWave} [{tier.ToString().ToUpper()}] DIMULAI! Total Musuh: {totalEnemiesThisWave} ===");

        OnWaveStarted?.Invoke(currentWave, totalEnemiesThisWave);
        OnEnemyCountChanged?.Invoke(enemiesRemaining, totalEnemiesThisWave);

        activeRoutine = StartCoroutine(SpawnWaveRoutine());
    }

    private IEnumerator SpawnWaveRoutine()
    {
        WaveTier tier = GetWaveTier(currentWave);

        if (tier == WaveTier.Regular)
        {
            // Wave biasa: spawn seluruh musuh normal
            while (spawnedSoFar < totalEnemiesThisWave)
            {
                SpawnSingleEnemy(WaveTier.Regular);
                spawnedSoFar++;
                yield return new WaitForSeconds(spawnInterval);
            }
        }
        else
        {
            // Wave Boss (Mini Boss / Boss / World Boss):
            // Spawn minion terlebih dahulu, kemudian ditutup dengan kemunculan sang BOSS!
            int minionCount = Mathf.Max(1, totalEnemiesThisWave - 1);
            while (spawnedSoFar < minionCount)
            {
                SpawnSingleEnemy(WaveTier.Regular);
                spawnedSoFar++;
                yield return new WaitForSeconds(spawnInterval);
            }

            // Jeda dramatis sebelum Boss muncul
            yield return new WaitForSeconds(spawnInterval * 1.5f);

            // Spawn BOSS / MINI BOSS / WORLD BOSS
            SpawnSingleEnemy(tier);
            spawnedSoFar++;
        }

        currentState = WaveState.InProgress;
        activeRoutine = null;
    }

    private void SpawnSingleEnemy(WaveTier tier = WaveTier.Regular)
    {
        GameObject prefabToSpawn = enemyPrefab;
        float hpMult = 1f;
        float speedMult = 1f;
        float dmgMult = 1f;
        float scaleMult = 1f;
        Color? tintColor = null;

        switch (tier)
        {
            case WaveTier.MiniBoss:
                prefabToSpawn = miniBossPrefab != null ? miniBossPrefab : enemyPrefab;
                hpMult = miniBossHpMult;
                speedMult = miniBossSpeedMult;
                dmgMult = miniBossDmgMult;
                scaleMult = miniBossScaleMult;
                tintColor = miniBossColor;
                break;

            case WaveTier.Boss:
                prefabToSpawn = bossPrefab != null ? bossPrefab : enemyPrefab;
                hpMult = bossHpMult;
                speedMult = bossSpeedMult;
                dmgMult = bossDmgMult;
                scaleMult = bossScaleMult;
                tintColor = bossColor;
                break;

            case WaveTier.WorldBoss:
                prefabToSpawn = worldBossPrefab != null ? worldBossPrefab : enemyPrefab;
                hpMult = worldBossHpMult;
                speedMult = worldBossSpeedMult;
                dmgMult = worldBossDmgMult;
                scaleMult = worldBossScaleMult;
                tintColor = worldBossColor;
                break;
        }

        if (prefabToSpawn == null)
        {
            Debug.LogError("[WaveSpawner] Prefab Enemy belum di-assign di Inspector!");
            return;
        }

        Vector3 spawnPosition = spawnPoint != null ? spawnPoint.position : Vector3.zero;

        if (randomizeYPosition)
        {
            float randomY = UnityEngine.Random.Range(-spawnYRange, spawnYRange);
            spawnPosition.y += randomY;
        }

        GameObject enemyObj = Instantiate(prefabToSpawn, spawnPosition, Quaternion.identity);
        string typeSuffix = tier != WaveTier.Regular ? $"_{tier.ToString().ToUpper()}" : "";
        enemyObj.name = $"Enemy_W{currentWave}_{spawnedSoFar + 1}{typeSuffix}";

        try
        {
            enemyObj.tag = "Enemy";
        }
        catch (System.Exception) { }

        EnemyController enemy = enemyObj.GetComponent<EnemyController>();
        if (enemy == null)
        {
            enemy = enemyObj.AddComponent<EnemyController>();
        }

        if (enemyObj.GetComponent<Collider2D>() == null)
        {
            BoxCollider2D boxCol = enemyObj.AddComponent<BoxCollider2D>();
            boxCol.isTrigger = false;
        }

        // Inisialisasi stat & visual (ukuran & warna khas boss jika memakai prefab default)
        enemy.Initialize(targetPoint, hpMult, speedMult, dmgMult, scaleMult, tintColor);

        enemy.OnDeath += HandleEnemyDeath;
        activeEnemies.Add(enemy);
    }

    private void HandleEnemyDeath(EnemyController enemy)
    {
        if (enemy != null)
        {
            enemy.OnDeath -= HandleEnemyDeath;
            activeEnemies.Remove(enemy);
        }

        enemiesRemaining = Mathf.Max(0, enemiesRemaining - 1);
        OnEnemyCountChanged?.Invoke(enemiesRemaining, totalEnemiesThisWave);

        Debug.Log($"[WaveSpawner] Musuh terbunuh. Sisa di Wave {currentWave}: {enemiesRemaining}");

        if (spawnedSoFar >= totalEnemiesThisWave && enemiesRemaining <= 0)
        {
            HandleWaveCleared();
        }
    }

    private void HandleWaveCleared()
    {
        currentState = WaveState.WaitingForNextWave;
        Debug.Log($"[WaveSpawner] === WAVE {currentWave} CLEAR! ===");

        OnWaveCleared?.Invoke(currentWave);

        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        if (nextWaveButton != null)
        {
            nextWaveButton.gameObject.SetActive(true);
        }
    }

    #region Context Menu / Testing Helpers

    [ContextMenu("Kill All Active Enemies")]
    public void KillAllActiveEnemies()
    {
        var enemiesToKill = new List<EnemyController>(activeEnemies);
        foreach (var enemy in enemiesToKill)
        {
            if (enemy != null)
            {
                enemy.Die();
            }
        }
    }

    [ContextMenu("Force Trigger Next Wave Button")]
    public void ForceTriggerNextWaveButton()
    {
        OnNextWaveButtonClicked();
    }

    #endregion

    private void OnDrawGizmosSelected()
    {
        Vector3 center = spawnPoint != null ? spawnPoint.position : transform.position;
        Gizmos.color = Color.red;

        if (randomizeYPosition)
        {
            Gizmos.DrawLine(center + Vector3.up * spawnYRange, center + Vector3.down * spawnYRange);
            Gizmos.DrawWireSphere(center + Vector3.up * spawnYRange, 0.2f);
            Gizmos.DrawWireSphere(center + Vector3.down * spawnYRange, 0.2f);
        }
        else
        {
            Gizmos.DrawWireSphere(center, 0.3f);
        }
    }
}
