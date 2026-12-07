using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Helper menu untuk persiapan dan 1-klik Build WebGL (kompatibel itch.io, GitHub Pages, Netlify, & browser lokal).
/// Akses dari menu atas Unity: Master's Stash -> WebGL Build Tools
/// </summary>
public static class WebGLBuildHelper
{
    [MenuItem("Master's Stash/WebGL/1. Terapkan Preset Optimal WebGL")]
    public static void ApplyRecommendedWebGLSettings()
    {
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.template = "APPLICATION:Default";
        PlayerSettings.runInBackground = true;

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog(
            "WebGL Preset Diterapkan!",
            "Pengaturan optimal WebGL berhasil disimpan:\n" +
            "• Resolusi Canvas Web: 1280×720 (16:9 Landscape)\n" +
            "• Compression: Gzip + Decompression Fallback ON (aman untuk itch.io / GitHub Pages / lokal)\n" +
            "• Data Caching: ON\n" +
            "• Template: Default (dengan tombol Fullscreen)",
            "OK");
    }

    [MenuItem("Master's Stash/WebGL/2. Build WebGL Sekarang (Builds/WebGL)")]
    public static void BuildWebGLNow()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            EditorUtility.DisplayDialog(
                "Modul WebGL Belum Terpasang!",
                "Modul 'WebGL Build Support' belum terinstal di Unity 6000.3.9f1.\n\n" +
                "Cara install cepat:\n" +
                "1. Buka Unity Hub -> tab Installs\n" +
                "2. Klik ikon Gear di Unity 6000.3.9f1 -> Add Modules\n" +
                "3. Centang 'WebGL Build Support' -> Install\n" +
                "4. Restart Unity Editor lalu klik menu ini lagi!",
                "Mengerti");
            return;
        }

        ApplyRecommendedWebGLSettings();

        string outputDir = Path.GetFullPath("Builds/WebGL");
        Directory.CreateDirectory(outputDir);

        string[] scenes =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/Mekanik.unity"
        };

        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        if (report.summary.result == BuildResult.Succeeded)
        {
            EditorUtility.RevealInFinder(Path.Combine(outputDir, "index.html"));
            EditorUtility.DisplayDialog(
                "Build WebGL Berhasil!",
                $"Output siap di:\n{outputDir}\n\n" +
                "• Untuk upload ke itch.io: ZIP isi folder Builds/WebGL.\n" +
                "• Untuk tes lokal: jalankan 'python -m http.server 8080' di dalam folder Builds/WebGL lalu buka http://localhost:8080",
                "Mantap!");
        }
        else
        {
            Debug.LogError($"[WebGLBuildHelper] Build WebGL gagal: {report.summary.result}");
        }
    }
}
