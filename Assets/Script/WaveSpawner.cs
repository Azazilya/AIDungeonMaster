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

    [Header("Proyeksi Wave 1 - 20 (ScriptableObject)")]
    [Tooltip("Asset WaveProgression_1to20 untuk kurva balancing Wave 1 sampai 20.")]
    [SerializeField] private WaveProgressionSO waveProgression;

    [Header("Referensi Spawning")]
    [Tooltip("Prefab musuh default yang akan di-spawn jika list variasi kosong.")]
    [SerializeField] private GameObject enemyPrefab;

    [Header("Variasi Musuh Regular (Mage, Rogue, Melee)")]
    [Tooltip("Daftar variasi prefab musuh yang di-spawn saat wave biasa (misal: Enemy Mage, Enemy Rogue, Enemy Melee).")]
    [SerializeField] private List<GameObject> regularEnemyPrefabs = new List<GameObject>();

    [Tooltip("Daftar konfigurasi ScriptableObject untuk tipe musuh (EnemyData).")]
    [SerializeField] private List<EnemyData> regularEnemyData = new List<EnemyData>();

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

    [Header("Scaling Stat Musuh Per Wave")]
    [Tooltip("Penambahan persentase HP musuh tiap wave (misal 0.12 = +12% per wave).")]
    [SerializeField] private float hpScalePerWave = 0.12f;
    [Tooltip("Penambahan persentase Damage musuh tiap wave (misal 0.05 = +5% per wave).")]
    [SerializeField] private float dmgScalePerWave = 0.05f;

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
    public bool BrokeHighscoreThisRun { get; private set; } = false;
    public bool IsEndlessMode { get; private set; } = false;
    private bool victoryShownThisRun = false;

    public void EnterEndlessMode()
    {
        IsEndlessMode = true;
        if (AutoWaveToggleUI.IsAutoWave && currentState == WaveState.WaitingForNextWave)
        {
            StartCoroutine(AutoNextWaveRoutine());
        }
    }

    /// <summary>
    /// Menentukan tingkatan wave:
    /// - Kelipatan 50: World Boss
    /// - Kelipatan 20 (Wave 20, 40, ...): Boss Wave
    /// - Kelipatan 5 (Wave 5, 10, 15, 25, ...): Mini Boss
    /// - Lainnya: Regular Wave
    /// </summary>
    public static WaveTier GetWaveTier(int waveNumber)
    {
        if (waveNumber <= 0) return WaveTier.Regular;
        if (waveNumber % 50 == 0) return WaveTier.WorldBoss;
        if (waveNumber % 20 == 0) return WaveTier.Boss;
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

        EnemyController.ResetDropPityCounter();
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
        // 1. Blokir jika Panel UI Inventory sedang terbuka
        if (InventoryGridManager.Instance != null && InventoryGridManager.Instance.IsInventoryOpen)
        {
            Debug.LogWarning("[WaveSpawner] Tombol NextWave tidak bisa ditekan saat UI Inventory sedang terbuka!");
            return;
        }

        if (currentState != WaveState.Idle && currentState != WaveState.WaitingForNextWave)
        {
            Debug.LogWarning("[WaveSpawner] Tombol NextWave ditekan tapi wave sedang berjalan!");
            return;
        }

        AudioManager.Instance?.PlayButtonClickSFX();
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

        float effectiveCountdown = AutoWaveToggleUI.IsAutoWave
            ? Mathf.Min(countdownDuration, 1.5f)
            : Mathf.Min(countdownDuration, 3.0f);
        countdownTimer = effectiveCountdown;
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
        if (waveProgression != null)
        {
            WaveDefinition def = waveProgression.GetWaveDefinition(waveNumber);
            if (def != null)
            {
                return Mathf.Max(1, def.totalEnemies);
            }
        }

        // === REBALANCE ENDLESS MODE (WAVE 21+ / 25+) ===
        // Mencegah lonjakan tidak wajar (sebelumnya 13 -> 44 musuh di Wave 21+!).
        // Kurva halus & adil untuk mobile/PC: Regular 18..30, MiniBoss 14..22 (W25 = 15 musuh), Boss 14..20!
        if (waveNumber > 20)
        {
            int extra = waveNumber - 20;
            WaveTier tier = GetWaveTier(waveNumber);
            switch (tier)
            {
                case WaveTier.WorldBoss:
                    return Mathf.Clamp(15 + (extra / 8), 15, 20);
                case WaveTier.Boss:
                    return Mathf.Clamp(14 + (extra / 6), 14, 20);
                case WaveTier.MiniBoss:
                    return Mathf.Clamp(14 + (extra / 4), 14, 22);
                default:
                    return Mathf.Clamp(18 + (extra / 2), 18, 30);
            }
        }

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

    private float GetSpawnIntervalForWave(int waveNumber)
    {
        if (waveProgression != null)
        {
            WaveDefinition def = waveProgression.GetWaveDefinition(waveNumber);
            if (def != null && def.spawnInterval > 0.1f)
            {
                return def.spawnInterval;
            }
        }

        // Endless Wave 21+: interval spawn terjaga nyaman antara 0.74s hingga batas aman 0.56s
        if (waveNumber > 20)
        {
            int extra = waveNumber - 20;
            return Mathf.Max(0.56f, 0.74f - extra * 0.012f);
        }

        return Mathf.Max(0.56f, spawnInterval - (waveNumber - 1) * 0.035f);
    }

    private EnemyData FindEnemyDataByArchetype(EnemyArchetype archetype)
    {
        if (regularEnemyData != null)
        {
            foreach (var data in regularEnemyData)
            {
                if (data != null && data.Archetype == archetype)
                {
                    return data;
                }
            }
            if (regularEnemyData.Count > 0)
            {
                return regularEnemyData[UnityEngine.Random.Range(0, regularEnemyData.Count)];
            }
        }
        return null;
    }

    public void StartNextWave()
    {
        currentWave++;
        totalEnemiesThisWave = CalculateEnemyCountForWave(currentWave);
        spawnedSoFar = 0;
        enemiesRemaining = totalEnemiesThisWave;
        currentState = WaveState.Spawning;

        if (WaveHighscoreManager.TryRecordWave(currentWave))
        {
            BrokeHighscoreThisRun = true;
        }

        WaveTier tier = GetWaveTier(currentWave);
        Debug.Log($"[WaveSpawner] === WAVE {currentWave} [{tier.ToString().ToUpper()}] DIMULAI! Total Musuh: {totalEnemiesThisWave} ===");

        AudioManager.Instance?.PlayWaveStartHornSFX();
        OnWaveStarted?.Invoke(currentWave, totalEnemiesThisWave);
        OnEnemyCountChanged?.Invoke(enemiesRemaining, totalEnemiesThisWave);

        activeRoutine = StartCoroutine(SpawnWaveRoutine());
    }

    /// <summary>
    /// Menyusun urutan spawn musuh dinamis sehingga MiniBoss & Boss tidak lagi hanya muncul di musuh terakhir:
    /// - Wave 5: 1x MiniBoss di tengah wave.
    /// - Wave 10, 15, 25, 30, ... (MiniBoss lanjutan): 2x MiniBoss (satu di awal/tengah-awal, satu di tengah-akhir!).
    /// - Wave 20 (Boss): 1x MiniBoss pengawal di awal + 1x Boss Utama di tengah (Wave 40+: 2x Boss!).
    /// - Wave 50+ (WorldBoss): 1x Boss di awal + 1x WorldBoss di tengah!
    /// - Wave Regular lanjutan genap (Wave 12, 14, 16, 18, ...): 1x MiniBoss kejutan di awal atau tengah wave!
    /// </summary>
    private List<WaveTier> BuildWaveSpawnPlan(int wave, WaveTier waveTier, int totalCount)
    {
        int count = Mathf.Max(1, totalCount);
        var plan = new List<WaveTier>(count);
        for (int i = 0; i < count; i++)
        {
            plan.Add(WaveTier.Regular);
        }

        if (waveTier == WaveTier.MiniBoss)
        {
            if (wave >= 10 && count >= 4)
            {
                // 2x MiniBoss: satu di awal (0..25%), satu di tengah-akhir (55%..78%)
                int firstIdx = UnityEngine.Random.Range(0, Mathf.Max(1, Mathf.RoundToInt(count * 0.25f) + 1));
                int secondMin = Mathf.Clamp(Mathf.RoundToInt(count * 0.55f), firstIdx + 1, count - 1);
                int secondMax = Mathf.Clamp(Mathf.RoundToInt(count * 0.78f), secondMin, count - 1);
                int secondIdx = UnityEngine.Random.Range(secondMin, secondMax + 1);
                plan[firstIdx] = WaveTier.MiniBoss;
                plan[secondIdx] = WaveTier.MiniBoss;
            }
            else
            {
                // Wave 5: 1x MiniBoss muncul di tengah wave (35%..60%), bukan musuh terakhir!
                int midMin = Mathf.Clamp(Mathf.RoundToInt(count * 0.35f), 0, count - 1);
                int midMax = Mathf.Clamp(Mathf.RoundToInt(count * 0.60f), midMin, count - 1);
                int midIdx = UnityEngine.Random.Range(midMin, midMax + 1);
                plan[midIdx] = WaveTier.MiniBoss;
            }
        }
        else if (waveTier == WaveTier.Boss)
        {
            if (count >= 4)
            {
                // Awal/tengah-awal: MiniBoss (atau Boss #1 di Wave 40+), Tengah: Boss Utama!
                int earlyIdx = UnityEngine.Random.Range(0, Mathf.Max(1, Mathf.RoundToInt(count * 0.22f) + 1));
                int midMin = Mathf.Clamp(Mathf.RoundToInt(count * 0.48f), earlyIdx + 1, count - 1);
                int midMax = Mathf.Clamp(Mathf.RoundToInt(count * 0.68f), midMin, count - 1);
                int midIdx = UnityEngine.Random.Range(midMin, midMax + 1);
                plan[earlyIdx] = (wave >= 40) ? WaveTier.Boss : WaveTier.MiniBoss;
                plan[midIdx] = WaveTier.Boss;
            }
            else
            {
                plan[0] = WaveTier.Boss;
            }
        }
        else if (waveTier == WaveTier.WorldBoss)
        {
            if (count >= 4)
            {
                int earlyIdx = UnityEngine.Random.Range(0, Mathf.Max(1, Mathf.RoundToInt(count * 0.20f) + 1));
                int midIdx = Mathf.Clamp(Mathf.RoundToInt(count * 0.52f), earlyIdx + 1, count - 1);
                plan[earlyIdx] = WaveTier.Boss;
                plan[midIdx] = WaveTier.WorldBoss;
            }
            else
            {
                plan[0] = WaveTier.WorldBoss;
            }
        }
        else if (wave >= 12 && count >= 5)
        {
            // Wave 12-18 genap: 1 MiniBoss kejutan; Endless Wave 21+: tiap kelipatan 3 wave agar tempo tetap nikmat!
            bool shouldAddSurprise = (wave <= 20) ? (wave % 2 == 0) : ((wave - 20) % 3 == 0);
            if (shouldAddSurprise)
            {
                int surpriseMax = Mathf.Clamp(Mathf.RoundToInt(count * 0.55f), 1, count - 2);
                int surpriseIdx = UnityEngine.Random.Range(0, surpriseMax + 1);
                plan[surpriseIdx] = WaveTier.MiniBoss;
            }
        }

        return plan;
    }

    private IEnumerator SpawnWaveRoutine()
    {
        WaveDefinition def = waveProgression != null ? waveProgression.GetWaveDefinition(currentWave) : null;
        WaveTier tier = def != null ? def.waveTier : GetWaveTier(currentWave);
        float interval = GetSpawnIntervalForWave(currentWave);

        List<WaveTier> spawnPlan = BuildWaveSpawnPlan(currentWave, tier, totalEnemiesThisWave);

        for (int i = 0; i < spawnPlan.Count; i++)
        {
            WaveTier unitTier = spawnPlan[i];

            if (unitTier != WaveTier.Regular)
            {
                string alert = unitTier == WaveTier.WorldBoss ? "☠ WORLD BOSS TURUN KE MEDAN PERANG!"
                    : unitTier == WaveTier.Boss ? "☠ BOSS BESAR MENYERBU GERBANG!"
                    : "⚠ MINI BOSS MUNCUL DI TENGAH PASUKAN!";
                TutorialManager.ShowToast(alert, 2.4f);
                AudioManager.Instance?.PlayBossHornSFX();
                AudioManager.Instance?.PlayBossBGM();
            }

            SpawnSingleEnemy(unitTier, def);
            spawnedSoFar++;

            if (i < spawnPlan.Count - 1)
            {
                float wait = unitTier != WaveTier.Regular ? Mathf.Min(interval * 1.35f, 1.8f) : interval;
                yield return new WaitForSeconds(wait);
            }
        }

        currentState = WaveState.InProgress;
        activeRoutine = null;
    }

    private void SpawnSingleEnemy(WaveTier tier = WaveTier.Regular, WaveDefinition waveDef = null)
    {
        GameObject prefabToSpawn = enemyPrefab;
        EnemyData selectedEnemyData = null;

        // Ambil multiplier dari WaveProgressionSO (Wave 1-20), atau fallback scaling eksponensial di atas Wave 20
        float waveHpMult;
        float waveDmgMult;
        float waveSpeedMult = 1f;

        if (waveDef != null)
        {
            waveHpMult = waveDef.hpMultiplier;
            waveDmgMult = waveDef.damageMultiplier;
            waveSpeedMult = waveDef.speedMultiplier;
        }
        else
        {
            // === REBALANCE ENDLESS SCALING (WAVE 21+) ===
            // Kurva progresif halus (polinomial ringan, bukan eksponensial brutal 1.16^n) agar
            // pemain dengan kombinasi Tier 2/3 + Gargoyle Breath bisa menikmati Endless hingga Wave 30-50+!
            if (currentWave > 20)
            {
                int extra = currentWave - 20;
                waveHpMult = 26f + extra * 2.2f + extra * extra * 0.08f;
                waveDmgMult = 3.2f + extra * 0.14f;
                waveSpeedMult = Mathf.Min(1.28f, 1.20f + extra * 0.008f);
            }
            else
            {
                waveHpMult = 1f + Mathf.Max(0, currentWave - 1) * hpScalePerWave;
                waveDmgMult = 1f + Mathf.Max(0, currentWave - 1) * dmgScalePerWave;
            }
        }

        float hpMult = waveHpMult;
        float speedMult = waveSpeedMult;
        float dmgMult = waveDmgMult;
        float scaleMult = 1f;
        Color? tintColor = null;

        // Jika wave regular, pilih arketipe musuh sesuai bobot proyeksi wave (Melee, Rogue, Mage)
        if (tier == WaveTier.Regular)
        {
            if (waveDef != null && waveProgression != null && regularEnemyData != null && regularEnemyData.Count > 0)
            {
                EnemyArchetype rolled = waveProgression.RollArchetype(waveDef);
                selectedEnemyData = FindEnemyDataByArchetype(rolled);
                if (selectedEnemyData != null && selectedEnemyData.Prefab != null)
                {
                    prefabToSpawn = selectedEnemyData.Prefab;
                }
            }
            else if (regularEnemyData != null && regularEnemyData.Count > 0)
            {
                int randomIndex = UnityEngine.Random.Range(0, regularEnemyData.Count);
                selectedEnemyData = regularEnemyData[randomIndex];
                if (selectedEnemyData != null && selectedEnemyData.Prefab != null)
                {
                    prefabToSpawn = selectedEnemyData.Prefab;
                }
            }
            else if (regularEnemyPrefabs != null && regularEnemyPrefabs.Count > 0)
            {
                int randomIndex = UnityEngine.Random.Range(0, regularEnemyPrefabs.Count);
                if (regularEnemyPrefabs[randomIndex] != null)
                {
                    prefabToSpawn = regularEnemyPrefabs[randomIndex];
                }
            }
        }

        bool isBoss = tier != WaveTier.Regular;
        // Gunakan bossHealthOverride dari Wave 1-20, atau formula Boss Endless terkalibrasi untuk Wave 21+!
        bool useOverride = isBoss && waveDef != null && waveDef.bossHealthOverride > 0f && tier == waveDef.waveTier;
        float bossHpOverride = useOverride ? waveDef.bossHealthOverride : 0f;

        if (isBoss && bossHpOverride <= 0f && currentWave > 20)
        {
            int extra = currentWave - 20;
            bossHpOverride = tier switch
            {
                WaveTier.WorldBoss => Mathf.Round(2400f + extra * 180f + extra * extra * 5.0f),
                WaveTier.Boss => Mathf.Round(1200f + extra * 120f + extra * extra * 3.5f),
                _ => Mathf.Round(550f + extra * 65f + extra * extra * 2.2f)
            };
        }

        switch (tier)
        {
            case WaveTier.MiniBoss:
                if (miniBossPrefab != null)
                {
                    prefabToSpawn = miniBossPrefab;
                    hpMult = bossHpOverride > 0f ? 1f : Mathf.Max(1f, waveHpMult * 0.65f);
                    dmgMult = waveDmgMult;
                    speedMult = 1f;
                    scaleMult = 1f;
                }
                else
                {
                    prefabToSpawn = enemyPrefab;
                    hpMult = miniBossHpMult * waveHpMult;
                    speedMult = miniBossSpeedMult;
                    dmgMult = miniBossDmgMult * waveDmgMult;
                    scaleMult = miniBossScaleMult;
                    tintColor = miniBossColor;
                }
                break;

            case WaveTier.Boss:
                if (bossPrefab != null)
                {
                    prefabToSpawn = bossPrefab;
                    hpMult = bossHpOverride > 0f ? 1f : Mathf.Max(1f, waveHpMult * 0.35f);
                    dmgMult = waveDmgMult;
                    speedMult = 1f;
                    scaleMult = 1f;
                }
                else
                {
                    prefabToSpawn = enemyPrefab;
                    hpMult = bossHpMult * waveHpMult;
                    speedMult = bossSpeedMult;
                    dmgMult = bossDmgMult * waveDmgMult;
                    scaleMult = bossScaleMult;
                    tintColor = bossColor;
                }
                break;

            case WaveTier.WorldBoss:
                if (worldBossPrefab != null)
                {
                    prefabToSpawn = worldBossPrefab;
                    hpMult = bossHpOverride > 0f ? 1f : Mathf.Max(1f, waveHpMult * 0.25f);
                    dmgMult = waveDmgMult;
                    speedMult = 1f;
                    scaleMult = 1f;
                }
                else
                {
                    prefabToSpawn = enemyPrefab;
                    hpMult = worldBossHpMult * waveHpMult;
                    speedMult = worldBossSpeedMult;
                    dmgMult = worldBossDmgMult * waveDmgMult;
                    scaleMult = worldBossScaleMult;
                    tintColor = worldBossColor;
                }
                break;
        }

        if (prefabToSpawn == null)
        {
            Debug.LogError("[WaveSpawner] Prefab Enemy belum di-assign di Inspector!");
            return;
        }

        Vector3 spawnPosition = spawnPoint != null ? spawnPoint.position : new Vector3(9.5f, -2.4f, 0f);
        spawnPosition.z = 0f;

        if (randomizeYPosition)
        {
            float randomY = UnityEngine.Random.Range(-spawnYRange, spawnYRange);
            spawnPosition.y = Mathf.Clamp(spawnPosition.y + randomY, -3.9f, -0.8f);
        }

        GameObject enemyObj = Instantiate(prefabToSpawn, spawnPosition, Quaternion.identity);
        string typeSuffix = isBoss
            ? $"_{tier.ToString().ToUpper()}"
            : (selectedEnemyData != null ? $"_{selectedEnemyData.Archetype}" : "");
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

        // Terapkan data dari ScriptableObject EnemyData jika ada
        if (selectedEnemyData != null)
        {
            enemy.ApplyEnemyData(selectedEnemyData);
        }

        // Inisialisasi stat & visual
        enemy.Initialize(targetPoint, hpMult, speedMult, dmgMult, scaleMult, tintColor);

        if (isBoss)
        {
            enemy.SetBossUnit(true, bossHpOverride);
        }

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

        AudioManager.Instance?.ReturnToWaveBGM();
        if (currentWave != 20 || victoryShownThisRun)
        {
            AudioManager.Instance?.PlayWaveClearSFX();
        }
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

        // VICTORY MODAL WAVE 20 + ENDLESS ASCENSION:
        // Tampilkan panel Victory saat Boss Wave 20 dikalahkan (1x per run)
        if (currentWave == 20 && !victoryShownThisRun)
        {
            victoryShownThisRun = true;
            AutoWaveToggleUI.UnlockFeature();
            AudioManager.Instance?.PlayVictorySFX();
            VictoryPanelUI.ShowVictory(currentWave, BrokeHighscoreThisRun);
            return;
        }

        // AUTO WAVE: Jika mode Auto Wave aktif, langsung picu wave berikutnya
        if (AutoWaveToggleUI.IsAutoWave)
        {
            StartCoroutine(AutoNextWaveRoutine());
        }
    }

    private IEnumerator AutoNextWaveRoutine()
    {
        yield return new WaitForSeconds(1.0f);

        // Tunggu jika inventory / panel Victory / Pause sedang terbuka
        while ((InventoryGridManager.Instance != null && InventoryGridManager.Instance.IsInventoryOpen) || VictoryPanelUI.IsShowing || PauseMenuUI.IsPaused)
        {
            yield return new WaitForSecondsRealtime(0.5f);
        }

        if (AutoWaveToggleUI.IsAutoWave && currentState == WaveState.WaitingForNextWave)
        {
            Debug.Log("[WaveSpawner] Mode Auto Wave aktif -> Otomatis memulai countdown / next wave!");
            OnNextWaveButtonClicked();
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
