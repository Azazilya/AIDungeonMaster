using System;
using UnityEngine;

/// <summary>
/// Menyimpan dan mengelola rekor Wave tertinggi (Highscore Wave) secara permanen melalui PlayerPrefs.
/// </summary>
public static class WaveHighscoreManager
{
    private const string PrefKeyHighscoreWave = "AIDM_Highscore_Wave_v1";

    /// <summary>Dipicu ketika pemain memecahkan rekor Highscore Wave baru.</summary>
    public static event Action<int> OnNewHighscore;

    public static int GetHighscoreWave()
    {
        return PlayerPrefs.GetInt(PrefKeyHighscoreWave, 0);
    }

    /// <summary>
    /// Mencatat wave yang dicapai. Mengembalikan true jika memecahkan rekor tertinggi baru.
    /// </summary>
    public static bool TryRecordWave(int wave)
    {
        if (wave <= 0) return false;
        int currentBest = GetHighscoreWave();
        if (wave > currentBest)
        {
            PlayerPrefs.SetInt(PrefKeyHighscoreWave, wave);
            PlayerPrefs.Save();
            Debug.Log($"[WaveHighscoreManager] REKOR BARU! Highscore Wave: {wave}");
            OnNewHighscore?.Invoke(wave);
            return true;
        }
        return false;
    }

    public static void ResetHighscore()
    {
        PlayerPrefs.DeleteKey(PrefKeyHighscoreWave);
        PlayerPrefs.Save();
        Debug.Log("[WaveHighscoreManager] Highscore Wave di-reset ke 0.");
    }
}
