using TMPro;
using UnityEngine;

public class WaveUI : MonoBehaviour
{
    [Header("UI Text References")]
    [Tooltip("Text untuk menampilkan status wave dan musuh tersisa.")]
    [SerializeField] private TextMeshProUGUI waveStatusText;

    [Tooltip("Text opsional untuk countdown break phase.")]
    [SerializeField] private TextMeshProUGUI countdownText;

    private void Start()
    {
        if (waveStatusText == null)
        {
            waveStatusText = GetComponent<TextMeshProUGUI>();
        }

        if (WaveSpawner.Instance != null)
        {
            WaveSpawner.Instance.OnWaveStarted.AddListener(HandleWaveStarted);
            WaveSpawner.Instance.OnEnemyCountChanged.AddListener(HandleEnemyCountChanged);
            WaveSpawner.Instance.OnWaveCleared.AddListener(HandleWaveCleared);
            WaveSpawner.Instance.OnCountdownTick.AddListener(HandleCountdownTick);
        }
    }

    private void Update()
    {
        if (WaveSpawner.Instance == null || waveStatusText == null) return;

        int wave = WaveSpawner.Instance.CurrentWave;
        int bestWave = Mathf.Max(wave, WaveHighscoreManager.GetHighscoreWave());
        string bestSuffix = bestWave > 0 ? $"  <color=#FBBF24>[Best: W{bestWave}]</color>" : "";
        string endlessTag = WaveSpawner.Instance.IsEndlessMode ? " <color=#C084FC>[ENDLESS]</color>" : "";
        WaveTier tier = WaveSpawner.GetWaveTier(wave);
        string tierBadge = tier != WaveTier.Regular ? $" [{tier.ToString().ToUpper()}]" : "";

        if (WaveSpawner.Instance.CurrentState == WaveState.Idle && wave == 0)
        {
            waveStatusText.text = $"Wave 0 | Ready — Click Next Wave{bestSuffix}";
        }
        else if (WaveSpawner.Instance.CurrentState == WaveState.WaitingForNextWave)
        {
            waveStatusText.text = $"Wave {wave}{endlessTag} Cleared! Click Next Wave when ready.{bestSuffix}";
        }
        else
        {
            waveStatusText.text = $"Wave {wave}{endlessTag}{tierBadge} | Enemies: {WaveSpawner.Instance.EnemiesRemaining}/{WaveSpawner.Instance.TotalEnemiesThisWave}{bestSuffix}";
        }
    }

    private void HandleWaveStarted(int waveNumber, int totalEnemies)
    {
        if (waveStatusText != null)
        {
            WaveTier tier = WaveSpawner.GetWaveTier(waveNumber);
            string tierBadge = tier != WaveTier.Regular ? $" [{tier.ToString().ToUpper()}]" : "";
            waveStatusText.text = $"Wave {waveNumber}{tierBadge} | Enemies: {totalEnemies}/{totalEnemies}";
        }
    }

    private void HandleEnemyCountChanged(int remaining, int total)
    {
        if (waveStatusText != null)
        {
            int wave = WaveSpawner.Instance != null ? WaveSpawner.Instance.CurrentWave : 1;
            WaveTier tier = WaveSpawner.GetWaveTier(wave);
            string tierBadge = tier != WaveTier.Regular ? $" [{tier.ToString().ToUpper()}]" : "";
            waveStatusText.text = $"Wave {wave}{tierBadge} | Enemies: {remaining}/{total}";
        }
    }

    private void HandleWaveCleared(int waveNumber)
    {
        if (waveStatusText != null)
        {
            waveStatusText.text = $"Wave {waveNumber} Cleared!";
        }
    }

    private void HandleCountdownTick(float secondsRemaining)
    {
        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(secondsRemaining > 0f);
            countdownText.text = $"Next Wave: {secondsRemaining:F1}s";
        }
    }
}
