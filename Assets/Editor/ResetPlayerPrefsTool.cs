#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu utility 1-klik di bar atas Unity Editor untuk menghapus seluruh PlayerPrefs
/// (Tutorial, Ensiklopedia Discovery, Unlock 2x Speed, dan Unlock Auto Wave).
/// </summary>
public static class ResetPlayerPrefsTool
{
    [MenuItem("Master's Stash/Reset Semua PlayerPrefs (Tutorial + Ensiklopedia + Unlocks)")]
    public static void ResetAllGameProgress()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        CodexProgressManager.ResetAll();
        SpeedToggleUI.ResetUnlock();
        AutoWaveToggleUI.ResetUnlock();
        WaveHighscoreManager.ResetHighscore();

        Debug.Log("[Master's Stash] SELURUH PlayerPrefs berhasil dihapus! Tutorial, Ensiklopedia (terkunci), 2x Speed (W5), dan Auto Wave (W20) kembali dari awal.");
        EditorUtility.DisplayDialog(
            "Reset PlayerPrefs Berhasil",
            "Seluruh data PlayerPrefs telah dihapus.\n\nSaat klik Play:\n• Tutorial mulai dari awal (Next Wave)\n• Semua halaman Ensiklopedia & Stats terkunci\n• 2x Speed terkunci sampai Wave 5\n• Auto Wave terkunci sampai Wave 20",
            "Siap!");
    }
}
#endif
