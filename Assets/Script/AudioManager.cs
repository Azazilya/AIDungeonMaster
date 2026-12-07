using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Penanda opsional untuk tombol UI yang sudah memiliki suara kustom sendiri
/// (misal: tombol Page Turn, Toggle 2x Speed, Auto Wave, Open/Close Panel) agar tidak bunyi ganda.
/// </summary>
public class UIButtonAudioHook : MonoBehaviour, IPointerEnterHandler
{
    public bool suppressDefaultClick = false;
    public bool playHoverSound = true;

    private Button cachedButton;
    private bool clickWired = false;

    private void Awake()
    {
        cachedButton = GetComponent<Button>();
        EnsureClickWired();
    }

    public void EnsureClickWired()
    {
        if (clickWired) return;
        if (cachedButton == null) cachedButton = GetComponent<Button>();
        if (cachedButton == null) return;

        cachedButton.onClick.AddListener(HandleClicked);
        clickWired = true;
    }

    private void HandleClicked()
    {
        if (suppressDefaultClick) return;
        AudioManager.Instance?.PlayButtonClickSFX();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!playHoverSound) return;
        if (cachedButton != null && !cachedButton.interactable) return;
        AudioManager.Instance?.PlayButtonHoverSFX();
    }
}

/// <summary>
/// Sistem Audio Terpadu Dark-Gothic untuk AIDungeonMaster:
/// 1. Stereo Musical BGM (MainMenu, Gameplay Wave, Boss Battle) dengan crossfade mulus & cathedral reverb.
/// 2. 8-Channel Spatial SFX Pool dengan stereo panning (suara kiri/kanan sesuai posisi dunia!) & anti-spam rate limiter.
/// 3. SFX Spesial per Senjata & Material (darah, pecahan kristal, batu, kayu, baja, tulang, arkana),
///    Klik Musuh sesuai kelas (Melee/Rogue/Mage/Boss), seluruh tombol UI (otomatis terikat!), & atmosfer Low-HP Heartbeat.
/// 4. Custom Asset Ready: cukup drag file .mp3/.wav ke slot Inspector kapan saja; jika kosong otomatis pakai DungeonAudioSynth.
/// 5. Tombol Mute & Mini Mixer Dark-Gothic langsung tersedia di HUD & Main Menu!
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Volume Global (Tersimpan Permanen di PlayerPrefs)")]
    [Range(0f, 1f)] [SerializeField] private float masterVolume = 0.85f;
    [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.58f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.88f;
    [SerializeField] private bool isMuted = false;

    [Header("BGM Clips Custom (Kosong = Otomatis Komposisi Dark-Gothic Prosedural)")]
    [SerializeField] private AudioClip bgmMainMenuClip;
    [SerializeField] private AudioClip bgmGameplayClip;
    [SerializeField] private AudioClip bgmBossClip;

    [Header("SFX Clips Custom (Kosong = Otomatis Foley Prosedural)")]
    [SerializeField] private AudioClip sfxShootClip;
    [SerializeField] private AudioClip sfxHitClip;
    [SerializeField] private AudioClip sfxCritClip;
    [SerializeField] private AudioClip sfxGateHitClip;
    [SerializeField] private AudioClip sfxMergeClip;
    [SerializeField] private AudioClip sfxLootClip;
    [SerializeField] private AudioClip sfxPotionClip;
    [SerializeField] private AudioClip sfxBossHornClip;
    [SerializeField] private AudioClip sfxButtonClickClip;
    [SerializeField] private AudioClip sfxDefeatClip;
    [SerializeField] private AudioClip sfxVictoryClip;

    private const int SfxPoolSize = 8;
    private AudioSource bgmSourceA;
    private AudioSource bgmSourceB;
    private AudioSource uiSfxSource;
    private readonly AudioSource[] sfxPool = new AudioSource[SfxPoolSize];
    private int sfxPoolCursor = 0;

    private static readonly Dictionary<string, AudioClip> SynthCache = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, float> lastPlayTimes = new Dictionary<string, float>();

    private AudioSource activeBgmSource;
    private AudioSource inactiveBgmSource;
    private Coroutine crossfadeCoroutine;
    private string currentBgmTrack = "";
    private bool isBossMusicActive = false;

    // Low-HP Heartbeat timer
    private float nextHeartbeatTime = 0f;
#if UNITY_WEBGL && !UNITY_EDITOR
    private bool webGlAudioUnlocked = false;
#endif

    // Floating Audio Widget UI (terbangun per scene)
    private GameObject audioHudRoot;
    private GameObject mixerPopupRoot;
    private TextMeshProUGUI muteIconText;
    private Slider masterSlider;
    private Slider bgmSlider;
    private Slider sfxSlider;

    private const string PREF_MASTER_VOL = "DM_Audio_MasterVol";
    private const string PREF_BGM_VOL = "DM_Audio_BgmVol";
    private const string PREF_SFX_VOL = "DM_Audio_SfxVol";
    private const string PREF_MUTED = "DM_Audio_Muted";

    public float MasterVolume => masterVolume;
    public float BGMVolume => bgmVolume;
    public float SFXVolume => sfxVolume;
    public bool IsMuted => isMuted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInit()
    {
        EnsureInstance();
    }

    public static AudioManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        AudioManager existing = FindFirstObjectByType<AudioManager>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Instance = existing;
            DontDestroyOnLoad(existing.gameObject);
            return Instance;
        }

        GameObject audioGo = new GameObject("[AudioManager]");
        DontDestroyOnLoad(audioGo);
        Instance = audioGo.AddComponent<AudioManager>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadVolumePreferences();
        SetupAudioSources();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    private void Start()
    {
        HandleSceneReady(SceneManager.GetActiveScene().name);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isBossMusicActive = false;
        HandleSceneReady(scene.name);
    }

    private void HandleSceneReady(string sceneName)
    {
        if (sceneName.Equals("MainMenu", StringComparison.OrdinalIgnoreCase))
        {
            PlayMainMenuBGM();
        }
        else if (sceneName.Equals("Mekanik", StringComparison.OrdinalIgnoreCase))
        {
            PlayGameplayBGM();
        }

        StartCoroutine(BindSceneButtonsAndHudDelayed());
    }

    private IEnumerator BindSceneButtonsAndHudDelayed()
    {
        // Tunggu 2 frame agar seluruh UI dinamis (Encyclopedia, Tutorial, dll) selesai dibuat
        yield return null;
        yield return null;
        BindAllSceneButtons();
        BuildSceneAudioHudWidget();
    }

    /// <summary>
    /// Secara otomatis menautkan efek suara hover & klik gothic ke seluruh tombol UI di scene aktif
    /// tanpa mengganggu listener Inspector maupun tombol yang sudah punya SFX kustom!
    /// </summary>
    public void BindAllSceneButtons()
    {
        Button[] allButtons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Button btn in allButtons)
        {
            if (btn == null || btn.gameObject.hideFlags != HideFlags.None) continue;

            UIButtonAudioHook hook = btn.GetComponent<UIButtonAudioHook>();
            if (hook == null)
            {
                hook = btn.gameObject.AddComponent<UIButtonAudioHook>();
            }

            // Tombol yang sudah memanggil SFX khusus sendiri jangan bunyi klik ganda (hover tetap aktif!)
            string n = btn.gameObject.name;
            if (n == "SpeedButton" || n == "AUTOWaveButton" || n == "Start" || n == "Exit Button"
                || n == "AutoSortButton" || n == "NextWaveButton" || n == "Ensiklopedia"
                || n == "Stats" || n == "Inventory" || n == "X" || n == "CloseButton" || n == "Close"
                || n == "PrevButton" || n == "NextButton" || n == "PrevPageBtn" || n == "NextPageBtn"
                || n == "ConfirmButton" || n == "CancelButton" || n == "OkButton"
                || n == "RetryButton" || n == "MainMenuButton" || n == "EndlessButton" || n == "ClaimMenuButton"
                || n == "PauseButton" || n == "GargoyleBreathButton"
                || n == "PauseResumeBtn" || n == "PauseRestartBtn" || n == "PauseMenuBtn"
                || n.StartsWith("Tab_T"))
            {
                hook.suppressDefaultClick = true;
            }
            hook.EnsureClickWired();
        }
    }

    /// <summary>
    /// Menandai tombol agar menggunakan suara kustom sendiri (tidak memutar klik default ganda).
    /// </summary>
    public static void MarkCustomAudioButton(Button btn, bool enableHover = true)
    {
        if (btn == null) return;
        UIButtonAudioHook hook = btn.GetComponent<UIButtonAudioHook>();
        if (hook == null) hook = btn.gameObject.AddComponent<UIButtonAudioHook>();
        hook.suppressDefaultClick = true;
        hook.playHoverSound = enableHover;
    }

    private void Update()
    {
        UpdateWebGLAutoplayUnlock();
        UpdateLowHpHeartbeat();
    }

    private void UpdateWebGLAutoplayUnlock()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (webGlAudioUnlocked) return;

        bool userInteracted = false;
#if ENABLE_INPUT_SYSTEM
        if ((UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
            || (UnityEngine.InputSystem.Touchscreen.current != null && UnityEngine.InputSystem.Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            || (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.anyKey.wasPressedThisFrame))
        {
            userInteracted = true;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(0) || Input.touchCount > 0 || Input.anyKeyDown)
        {
            userInteracted = true;
        }
#endif
        if (userInteracted)
        {
            webGlAudioUnlocked = true;
            if (activeBgmSource != null && activeBgmSource.clip != null && !activeBgmSource.isPlaying)
            {
                activeBgmSource.Play();
            }
        }
#endif
    }

    private void UpdateLowHpHeartbeat()
    {
        if (CastleHealth.Instance == null || CastleHealth.Instance.IsDestroyed || Time.timeScale <= 0.001f)
        {
            return;
        }

        float maxHp = CastleHealth.Instance.MaxHealth;
        if (maxHp <= 0f) return;

        float ratio = CastleHealth.Instance.CurrentHealth / maxHp;
        if (ratio > 0f && ratio < 0.30f && Time.unscaledTime >= nextHeartbeatTime)
        {
            nextHeartbeatTime = Time.unscaledTime + Mathf.Lerp(0.82f, 1.35f, ratio / 0.30f);
            AudioClip clip = GetOrCreateSynth("SFX_LowHpHeartbeat", DungeonAudioSynth.CreateLowHpHeartbeatSFX);
            PlayPooledSFX(clip, 0.03f, 0.42f, 0f, "heartbeat", 0.6f);
        }
    }

    private void SetupAudioSources()
    {
        if (bgmSourceA == null)
        {
            bgmSourceA = gameObject.AddComponent<AudioSource>();
            bgmSourceA.loop = true;
            bgmSourceA.playOnAwake = false;
        }
        if (bgmSourceB == null)
        {
            bgmSourceB = gameObject.AddComponent<AudioSource>();
            bgmSourceB.loop = true;
            bgmSourceB.playOnAwake = false;
        }
        if (uiSfxSource == null)
        {
            uiSfxSource = gameObject.AddComponent<AudioSource>();
            uiSfxSource.loop = false;
            uiSfxSource.playOnAwake = false;
        }

        for (int i = 0; i < SfxPoolSize; i++)
        {
            if (sfxPool[i] == null)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.loop = false;
                src.playOnAwake = false;
                sfxPool[i] = src;
            }
        }

        activeBgmSource = bgmSourceA;
        inactiveBgmSource = bgmSourceB;
        ApplyVolumeSettings();
    }

    #region Volume Management & Mute

    private void LoadVolumePreferences()
    {
        masterVolume = PlayerPrefs.GetFloat(PREF_MASTER_VOL, 0.85f);
        bgmVolume = PlayerPrefs.GetFloat(PREF_BGM_VOL, 0.58f);
        sfxVolume = PlayerPrefs.GetFloat(PREF_SFX_VOL, 0.88f);
        isMuted = PlayerPrefs.GetInt(PREF_MUTED, 0) == 1;
    }

    public void SetMasterVolume(float vol)
    {
        masterVolume = Mathf.Clamp01(vol);
        if (masterVolume > 0.01f && isMuted) isMuted = false;
        PlayerPrefs.SetFloat(PREF_MASTER_VOL, masterVolume);
        PlayerPrefs.SetInt(PREF_MUTED, isMuted ? 1 : 0);
        ApplyVolumeSettings();
        RefreshMixerUI();
    }

    public void SetBGMVolume(float vol)
    {
        bgmVolume = Mathf.Clamp01(vol);
        PlayerPrefs.SetFloat(PREF_BGM_VOL, bgmVolume);
        ApplyVolumeSettings();
    }

    public void SetSFXVolume(float vol)
    {
        sfxVolume = Mathf.Clamp01(vol);
        PlayerPrefs.SetFloat(PREF_SFX_VOL, sfxVolume);
        ApplyVolumeSettings();
    }

    public void ToggleMute()
    {
        isMuted = !isMuted;
        PlayerPrefs.SetInt(PREF_MUTED, isMuted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyVolumeSettings();
        RefreshMixerUI();
        if (!isMuted) PlayButtonClickSFX();
    }

    private float EffectiveMaster => isMuted ? 0f : masterVolume;

    private void ApplyVolumeSettings()
    {
        float targetBgmVol = EffectiveMaster * bgmVolume;

        if (activeBgmSource != null && crossfadeCoroutine == null)
        {
            activeBgmSource.volume = targetBgmVol;
        }
        if (inactiveBgmSource != null && crossfadeCoroutine == null)
        {
            inactiveBgmSource.volume = 0f;
        }
        if (uiSfxSource != null)
        {
            uiSfxSource.volume = EffectiveMaster * sfxVolume;
        }
    }

    #endregion

    #region BGM Controls & Smooth Crossfade

    public void PlayMainMenuBGM()
    {
        AudioClip clip = bgmMainMenuClip != null
            ? bgmMainMenuClip
            : GetOrCreateSynth("BGM_MainMenu", DungeonAudioSynth.CreateMainMenuBGM);
        PlayBGMTrack("MainMenu", clip, 1.3f);
    }

    public void PlayGameplayBGM()
    {
        isBossMusicActive = false;
        AudioClip clip = bgmGameplayClip != null
            ? bgmGameplayClip
            : GetOrCreateSynth("BGM_Gameplay", DungeonAudioSynth.CreateGameplayBGM);
        PlayBGMTrack("Gameplay", clip, 1.4f);
    }

    public void PlayBossBGM()
    {
        if (isBossMusicActive && currentBgmTrack == "Boss") return;
        isBossMusicActive = true;
        AudioClip clip = bgmBossClip != null
            ? bgmBossClip
            : GetOrCreateSynth("BGM_Boss", DungeonAudioSynth.CreateBossBGM);
        PlayBGMTrack("Boss", clip, 0.85f);
    }

    public void ReturnToWaveBGM()
    {
        if (!isBossMusicActive) return;
        PlayGameplayBGM();
    }

    public void StopBGM(float fadeOutDuration = 0.8f)
    {
        if (crossfadeCoroutine != null) StopCoroutine(crossfadeCoroutine);
        crossfadeCoroutine = StartCoroutine(FadeOutCurrentBGM(fadeOutDuration));
        currentBgmTrack = "";
    }

    private void PlayBGMTrack(string trackId, AudioClip clip, float fadeDuration)
    {
        if (clip == null) return;
        if (currentBgmTrack == trackId && activeBgmSource != null && activeBgmSource.isPlaying) return;

        currentBgmTrack = trackId;

        if (crossfadeCoroutine != null) StopCoroutine(crossfadeCoroutine);
        crossfadeCoroutine = StartCoroutine(CrossfadeToNewClip(clip, fadeDuration));
    }

    private IEnumerator CrossfadeToNewClip(AudioClip newClip, float duration)
    {
        AudioSource fadeIn = inactiveBgmSource;
        AudioSource fadeOut = activeBgmSource;

        fadeIn.clip = newClip;
        fadeIn.volume = 0f;
        fadeIn.Play();

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float maxVol = EffectiveMaster * bgmVolume;

            if (fadeIn != null) fadeIn.volume = Mathf.Lerp(0f, maxVol, t);
            if (fadeOut != null) fadeOut.volume = Mathf.Lerp(maxVol, 0f, t);

            yield return null;
        }

        if (fadeIn != null) fadeIn.volume = EffectiveMaster * bgmVolume;
        if (fadeOut != null)
        {
            fadeOut.volume = 0f;
            fadeOut.Stop();
        }

        activeBgmSource = fadeIn;
        inactiveBgmSource = fadeOut;
        crossfadeCoroutine = null;
    }

    private IEnumerator FadeOutCurrentBGM(float duration)
    {
        float startVol = activeBgmSource != null ? activeBgmSource.volume : 0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (activeBgmSource != null) activeBgmSource.volume = Mathf.Lerp(startVol, 0f, t);
            yield return null;
        }

        if (activeBgmSource != null)
        {
            activeBgmSource.Stop();
            activeBgmSource.volume = 0f;
        }
        crossfadeCoroutine = null;
    }

    #endregion

    #region Combat, Weapon & Enemy SFX

    public void PlayWeaponShootSFX(WeaponShootSoundType type, float worldX = -4f)
    {
        AudioClip clip = sfxShootClip != null
            ? sfxShootClip
            : GetOrCreateSynth($"SFX_Shoot_{type}", () => DungeonAudioSynth.CreateShootSFX(type));
        PlayPooledSFX(clip, 0.09f, 0.52f, WorldXToPan(worldX), "shoot", 0.055f);
    }

    public void PlayShootSFX(float pitchVariance = 0.08f)
    {
        PlayWeaponShootSFX(WeaponShootSoundType.Arcane);
    }

    public void PlayWeaponHitSFX(WeaponHitSoundType type, bool isCrit, float worldX = 0f)
    {
        float pan = WorldXToPan(worldX);
        AudioClip matClip = sfxHitClip != null
            ? sfxHitClip
            : GetOrCreateSynth($"SFX_Hit_{type}", () => DungeonAudioSynth.CreateHitSFX(type));

        PlayPooledSFX(matClip, 0.10f, isCrit ? 0.78f : 0.64f, pan, "hit", 0.045f);

        if (isCrit)
        {
            AudioClip critClip = sfxCritClip != null
                ? sfxCritClip
                : GetOrCreateSynth("SFX_CritOverlay", DungeonAudioSynth.CreateCritOverlaySFX);
            PlayPooledSFX(critClip, 0.05f, 0.74f, pan, "crit", 0.07f);
        }
    }

    public void PlayHitSFX(float pitchVariance = 0.10f)
    {
        PlayWeaponHitSFX(WeaponHitSoundType.Arcane, false);
    }

    public void PlayCritSFX()
    {
        PlayWeaponHitSFX(WeaponHitSoundType.BloodSlash, true);
    }

    public void PlayEnemyClickSFX(EnemyArchetype archetype, bool isBoss, float worldX = 0f)
    {
        string key = isBoss ? "SFX_EnemyClick_Boss" : $"SFX_EnemyClick_{archetype}";
        AudioClip clip = GetOrCreateSynth(key, () => DungeonAudioSynth.CreateEnemyClickSFX(archetype, isBoss));
        PlayPooledSFX(clip, 0.06f, isBoss ? 0.85f : 0.72f, WorldXToPan(worldX), "enemy_click", 0.08f);
    }

    public void PlayEnemyDeathSFX(bool isBoss, float worldX = 0f)
    {
        string key = isBoss ? "SFX_BossDeath" : "SFX_EnemyDeath";
        AudioClip clip = GetOrCreateSynth(key, () => DungeonAudioSynth.CreateEnemyDeathSFX(isBoss));
        PlayPooledSFX(clip, isBoss ? 0.02f : 0.12f, isBoss ? 0.92f : 0.48f, WorldXToPan(worldX), isBoss ? "boss_death" : "enemy_death", isBoss ? 0.15f : 0.06f);
    }

    public void PlayGateHitSFX()
    {
        AudioClip clip = sfxGateHitClip != null
            ? sfxGateHitClip
            : GetOrCreateSynth("SFX_GateHit", DungeonAudioSynth.CreateGateHitSFX);
        PlayPooledSFX(clip, 0.07f, 0.84f, -0.45f, "gate_hit", 0.10f);
    }

    #endregion

    #region Wave, Loot, Potion, & UI SFX

    public void PlayWaveStartHornSFX()
    {
        AudioClip clip = GetOrCreateSynth("SFX_WaveStartHorn", DungeonAudioSynth.CreateWaveStartHornSFX);
        PlayPooledSFX(clip, 0.02f, 0.72f, 0f, "wave_horn", 0.30f);
    }

    public void PlayWaveClearSFX()
    {
        AudioClip clip = GetOrCreateSynth("SFX_WaveClear", DungeonAudioSynth.CreateWaveClearChimeSFX);
        PlayPooledSFX(clip, 0.01f, 0.76f, 0f, "wave_clear", 0.30f);
    }

    public void PlayBossHornSFX()
    {
        AudioClip clip = sfxBossHornClip != null
            ? sfxBossHornClip
            : GetOrCreateSynth("SFX_BossHorn", DungeonAudioSynth.CreateBossHornSFX);
        PlayPooledSFX(clip, 0.02f, 0.92f, 0.25f, "boss_horn", 0.50f);
    }

    public void PlayLootDropSFX(float worldX = 0f)
    {
        AudioClip clip = GetOrCreateSynth("SFX_LootDrop", DungeonAudioSynth.CreateLootDropSFX);
        PlayPooledSFX(clip, 0.12f, 0.38f, WorldXToPan(worldX), "loot_drop", 0.08f);
    }

    public void PlayLootSFX()
    {
        AudioClip clip = sfxLootClip != null
            ? sfxLootClip
            : GetOrCreateSynth("SFX_LootCollect", DungeonAudioSynth.CreateLootCollectSFX);
        PlayUISFX(clip, 0.08f, 0.78f);
    }

    public void PlayPotionSFX()
    {
        AudioClip clip = sfxPotionClip != null
            ? sfxPotionClip
            : GetOrCreateSynth("SFX_Potion", DungeonAudioSynth.CreatePotionSFX);
        PlayUISFX(clip, 0.03f, 0.88f);
    }

    public void PlayMergeSFX(bool isMasterworkTier3 = false)
    {
        AudioClip clip = sfxMergeClip != null
            ? sfxMergeClip
            : GetOrCreateSynth(isMasterworkTier3 ? "SFX_Merge_T3" : "SFX_Merge_T2", () => DungeonAudioSynth.CreateMergeSFX(isMasterworkTier3));
        PlayUISFX(clip, 0.02f, isMasterworkTier3 ? 0.96f : 0.86f);
    }

    public void PlayCodexUnlockSFX()
    {
        AudioClip clip = GetOrCreateSynth("SFX_CodexUnlock", DungeonAudioSynth.CreateCodexUnlockSFX);
        PlayUISFX(clip, 0.02f, 0.74f);
    }

    public void PlayButtonHoverSFX()
    {
        if (!CheckCooldown("ui_hover", 0.055f)) return;
        AudioClip clip = GetOrCreateSynth("SFX_UI_Hover", DungeonAudioSynth.CreateUIHoverSFX);
        PlayUISFX(clip, 0.05f, 0.34f);
    }

    public void PlayButtonClickSFX()
    {
        if (!CheckCooldown("ui_click", 0.045f)) return;
        AudioClip clip = sfxButtonClickClip != null
            ? sfxButtonClickClip
            : GetOrCreateSynth("SFX_UI_Click", DungeonAudioSynth.CreateUIButtonClickSFX);
        PlayUISFX(clip, 0.04f, 0.72f);
    }

    public void PlayLockedSFX()
    {
        if (!CheckCooldown("ui_locked", 0.12f)) return;
        AudioClip clip = GetOrCreateSynth("SFX_UI_Locked", DungeonAudioSynth.CreateUILockedSFX);
        PlayUISFX(clip, 0.04f, 0.70f);
    }

    public void PlayPanelOpenSFX(bool isOpen)
    {
        AudioClip clip = GetOrCreateSynth(isOpen ? "SFX_UI_PanelOpen" : "SFX_UI_PanelClose", () => DungeonAudioSynth.CreateUIPanelOpenSFX(isOpen));
        PlayUISFX(clip, 0.04f, 0.68f);
    }

    public void PlayPageTurnSFX()
    {
        AudioClip clip = GetOrCreateSynth("SFX_UI_PageTurn", DungeonAudioSynth.CreateUIPageTurnSFX);
        PlayUISFX(clip, 0.06f, 0.74f);
    }

    public void PlayItemPickupSFX()
    {
        AudioClip clip = GetOrCreateSynth("SFX_UI_ItemPickup", () => DungeonAudioSynth.CreateUIItemDragSFX(isPlace: false, isEquipSlot: false));
        PlayUISFX(clip, 0.06f, 0.58f);
    }

    public void PlayItemPlaceSFX(bool isCraftingSlot)
    {
        string key = isCraftingSlot ? "SFX_UI_ItemEquip" : "SFX_UI_ItemPlace";
        AudioClip clip = GetOrCreateSynth(key, () => DungeonAudioSynth.CreateUIItemDragSFX(isPlace: true, isEquipSlot: isCraftingSlot));
        PlayUISFX(clip, 0.05f, isCraftingSlot ? 0.76f : 0.64f);
    }

    public void PlayAutoSortSFX()
    {
        AudioClip clip = GetOrCreateSynth("SFX_UI_AutoSort", DungeonAudioSynth.CreateUIAutoSortSFX);
        PlayUISFX(clip, 0.03f, 0.72f);
    }

    public void PlayRecycleSFX()
    {
        AudioClip clip = GetOrCreateSynth("SFX_UI_Recycle", DungeonAudioSynth.CreateUIRecycleSFX);
        PlayUISFX(clip, 0.05f, 0.78f);
    }

    public void PlayToggleSFX(bool turnedOn)
    {
        AudioClip clip = GetOrCreateSynth(turnedOn ? "SFX_UI_ToggleOn" : "SFX_UI_ToggleOff", () => DungeonAudioSynth.CreateUIToggleSFX(turnedOn));
        PlayUISFX(clip, 0.03f, 0.74f);
    }

    public void PlayDefeatSFX()
    {
        AudioClip clip = sfxDefeatClip != null
            ? sfxDefeatClip
            : GetOrCreateSynth("SFX_Defeat", DungeonAudioSynth.CreateDefeatSFX);
        StopBGM(1.2f);
        PlayUISFX(clip, 0f, 0.92f);
    }

    public void PlayVictorySFX()
    {
        AudioClip clip = sfxVictoryClip != null
            ? sfxVictoryClip
            : GetOrCreateSynth("SFX_Victory", DungeonAudioSynth.CreateVictorySFX);
        PlayUISFX(clip, 0f, 0.95f);
    }

    public void PlayGargoyleBreathSFX()
    {
        AudioClip clip = GetOrCreateSynth("SFX_GargoyleBreath", DungeonAudioSynth.CreateGargoyleBreathSFX);
        PlayPooledSFX(clip, 0.03f, 0.98f, -0.25f, "gargoyle_breath", 0.35f);
    }

    #endregion

    #region Internal Pool & Spatial Panning

    private static AudioClip GetOrCreateSynth(string key, Func<AudioClip> factory)
    {
        if (SynthCache.TryGetValue(key, out AudioClip cached) && cached != null)
        {
            return cached;
        }
        AudioClip created = factory();
        SynthCache[key] = created;
        return created;
    }

    private bool CheckCooldown(string key, float minGap)
    {
        float now = Time.unscaledTime;
        if (lastPlayTimes.TryGetValue(key, out float prev) && (now - prev) < minGap)
        {
            return false;
        }
        lastPlayTimes[key] = now;
        return true;
    }

    private static float WorldXToPan(float worldX)
    {
        // Peta posisi X arena (~ -7 s/d +8) menjadi stereo pan lembut (-0.58 s/d +0.58)
        return Mathf.Clamp(worldX / 11f, -0.58f, 0.58f);
    }

    private void PlayPooledSFX(AudioClip clip, float pitchVariance, float volumeScale, float panStereo, string rateKey, float minGap)
    {
        if (clip == null || isMuted || EffectiveMaster <= 0.001f) return;
        if (!string.IsNullOrEmpty(rateKey) && !CheckCooldown(rateKey, minGap)) return;

        AudioSource src = sfxPool[sfxPoolCursor];
        sfxPoolCursor = (sfxPoolCursor + 1) % SfxPoolSize;
        if (src == null) return;

        src.panStereo = panStereo;
        src.pitch = 1f + UnityEngine.Random.Range(-pitchVariance, pitchVariance);
        src.volume = EffectiveMaster * sfxVolume * volumeScale;
        src.PlayOneShot(clip, 1f);
    }

    private void PlayUISFX(AudioClip clip, float pitchVariance, float volumeScale)
    {
        if (clip == null || uiSfxSource == null || isMuted || EffectiveMaster <= 0.001f) return;
        uiSfxSource.panStereo = 0f;
        uiSfxSource.pitch = 1f + UnityEngine.Random.Range(-pitchVariance, pitchVariance);
        uiSfxSource.PlayOneShot(clip, EffectiveMaster * sfxVolume * volumeScale);
    }

    #endregion

    #region Dark-Gothic Floating Audio Mixer HUD Widget

    private void BuildSceneAudioHudWidget()
    {
        if (audioHudRoot != null)
        {
            Destroy(audioHudRoot);
            audioHudRoot = null;
            mixerPopupRoot = null;
        }

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        bool isMainMenu = SceneManager.GetActiveScene().name.Equals("MainMenu", StringComparison.OrdinalIgnoreCase);

        audioHudRoot = new GameObject("AudioControlHUD", typeof(RectTransform));
        audioHudRoot.transform.SetParent(canvas.transform, false);
        RectTransform rootRt = audioHudRoot.GetComponent<RectTransform>();
        // Pojok kanan bawah di Mekanik (bebas overlap HUD atas & tombol kiri bawah), pojok kanan atas di MainMenu!
        rootRt.anchorMin = isMainMenu ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
        rootRt.anchorMax = isMainMenu ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
        rootRt.pivot = isMainMenu ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
        rootRt.anchoredPosition = isMainMenu ? new Vector2(-24f, -24f) : new Vector2(-20f, 20f);
        rootRt.sizeDelta = new Vector2(118f, 44f);

        // Tombol Speaker / Audio Mixer toggle
        GameObject btnGo = new GameObject("AudioToggleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(audioHudRoot.transform, false);
        RectTransform bRt = btnGo.GetComponent<RectTransform>();
        bRt.anchorMin = Vector2.zero;
        bRt.anchorMax = Vector2.one;
        bRt.offsetMin = Vector2.zero;
        bRt.offsetMax = Vector2.zero;

        Image bImg = btnGo.GetComponent<Image>();
        bImg.color = new Color(0.11f, 0.09f, 0.11f, 0.90f);

        Outline bOut = btnGo.AddComponent<Outline>();
        bOut.effectColor = new Color(0.62f, 0.45f, 0.22f, 0.92f);
        bOut.effectDistance = new Vector2(2f, -2f);

        Button btn = btnGo.GetComponent<Button>();
        btn.targetGraphic = bImg;
        MarkCustomAudioButton(btn, true);
        btn.onClick.AddListener(ToggleMixerPopup);

        GameObject txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(btnGo.transform, false);
        RectTransform tRt = txtGo.GetComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.offsetMin = Vector2.zero;
        tRt.offsetMax = Vector2.zero;
        muteIconText = txtGo.GetComponent<TextMeshProUGUI>();
        if (font != null) muteIconText.font = font;
        muteIconText.fontSize = 15.5f;
        muteIconText.fontStyle = FontStyles.Bold;
        muteIconText.alignment = TextAlignmentOptions.Center;
        muteIconText.raycastTarget = false;

        // Popup Panel Mini Mixer (Master / BGM / SFX + Tombol Mute)
        mixerPopupRoot = new GameObject("AudioMixerPopup", typeof(RectTransform), typeof(Image));
        mixerPopupRoot.transform.SetParent(audioHudRoot.transform, false);
        RectTransform pRt = mixerPopupRoot.GetComponent<RectTransform>();
        pRt.anchorMin = isMainMenu ? new Vector2(1f, 0f) : new Vector2(1f, 1f);
        pRt.anchorMax = isMainMenu ? new Vector2(1f, 0f) : new Vector2(1f, 1f);
        pRt.pivot = isMainMenu ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
        pRt.anchoredPosition = isMainMenu ? new Vector2(0f, -8f) : new Vector2(0f, 8f);
        pRt.sizeDelta = new Vector2(265f, 204f);

        Image pImg = mixerPopupRoot.GetComponent<Image>();
        pImg.color = new Color(0.09f, 0.075f, 0.095f, 0.96f);
        Outline pOut = mixerPopupRoot.AddComponent<Outline>();
        pOut.effectColor = new Color(0.66f, 0.48f, 0.22f, 0.95f);
        pOut.effectDistance = new Vector2(2f, -2f);

        CreateHudText("Title", mixerPopupRoot.transform, font, "AUDIO & VIBES", 15f, FontStyles.Bold, new Color(0.99f, 0.82f, 0.34f, 1f), new Vector2(0f, -10f), new Vector2(245f, 24f));

        masterSlider = CreateVolumeRow(mixerPopupRoot.transform, font, "Master", -42f, masterVolume, SetMasterVolume);
        bgmSlider = CreateVolumeRow(mixerPopupRoot.transform, font, "BGM", -82f, bgmVolume, SetBGMVolume);
        sfxSlider = CreateVolumeRow(mixerPopupRoot.transform, font, "SFX", -122f, sfxVolume, SetSFXVolume);

        // Tombol Mute Cepat di bagian bawah popup
        GameObject mGo = new GameObject("MuteQuickBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        mGo.transform.SetParent(mixerPopupRoot.transform, false);
        RectTransform mRt = mGo.GetComponent<RectTransform>();
        mRt.anchorMin = new Vector2(0.5f, 0f);
        mRt.anchorMax = new Vector2(0.5f, 0f);
        mRt.pivot = new Vector2(0.5f, 0f);
        mRt.anchoredPosition = new Vector2(0f, 12f);
        mRt.sizeDelta = new Vector2(225f, 32f);
        Image mImg = mGo.GetComponent<Image>();
        mImg.color = new Color(0.32f, 0.16f, 0.18f, 1f);
        Button mBtn = mGo.GetComponent<Button>();
        mBtn.targetGraphic = mImg;
        MarkCustomAudioButton(mBtn, true);
        mBtn.onClick.AddListener(ToggleMute);

        GameObject mTxtGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
        mTxtGo.transform.SetParent(mGo.transform, false);
        RectTransform mtRt = mTxtGo.GetComponent<RectTransform>();
        mtRt.anchorMin = Vector2.zero;
        mtRt.anchorMax = Vector2.one;
        mtRt.offsetMin = Vector2.zero;
        mtRt.offsetMax = Vector2.zero;
        TextMeshProUGUI mTmp = mTxtGo.GetComponent<TextMeshProUGUI>();
        if (font != null) mTmp.font = font;
        mTmp.text = "BISUKAN / NYALAKAN AUDIO";
        mTmp.fontSize = 13f;
        mTmp.fontStyle = FontStyles.Bold;
        mTmp.color = Color.white;
        mTmp.alignment = TextAlignmentOptions.Center;
        mTmp.raycastTarget = false;

        mixerPopupRoot.SetActive(false);
        RefreshMixerUI();
    }

    private void ToggleMixerPopup()
    {
        if (mixerPopupRoot == null) return;
        bool next = !mixerPopupRoot.activeSelf;
        mixerPopupRoot.SetActive(next);
        if (audioHudRoot != null) audioHudRoot.transform.SetAsLastSibling();
        PlayPanelOpenSFX(next);
    }

    private void RefreshMixerUI()
    {
        if (muteIconText != null)
        {
            muteIconText.text = isMuted ? "AUDIO: OFF" : "♪ AUDIO";
            muteIconText.color = isMuted ? new Color(0.85f, 0.40f, 0.42f, 1f) : new Color(0.99f, 0.84f, 0.36f, 1f);
        }
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(masterVolume);
        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(bgmVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(sfxVolume);
    }

    private static void CreateHudText(string name, Transform parent, TMP_FontAsset font, string text, float size, FontStyles style, Color col, Vector2 pos, Vector2 sz)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sz;
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = col;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }

    private static Slider CreateVolumeRow(Transform parent, TMP_FontAsset font, string label, float yOffset, float initVal, UnityEngine.Events.UnityAction<float> onChanged)
    {
        GameObject row = new GameObject($"Row_{label}", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        RectTransform rRt = row.GetComponent<RectTransform>();
        rRt.anchorMin = new Vector2(0.5f, 1f);
        rRt.anchorMax = new Vector2(0.5f, 1f);
        rRt.pivot = new Vector2(0.5f, 1f);
        rRt.anchoredPosition = new Vector2(0f, yOffset);
        rRt.sizeDelta = new Vector2(236f, 28f);

        GameObject lblGo = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
        lblGo.transform.SetParent(row.transform, false);
        RectTransform lRt = lblGo.GetComponent<RectTransform>();
        lRt.anchorMin = new Vector2(0f, 0f);
        lRt.anchorMax = new Vector2(0.32f, 1f);
        lRt.offsetMin = Vector2.zero;
        lRt.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = lblGo.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = label;
        tmp.fontSize = 14f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(0.92f, 0.87f, 0.80f, 1f);
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.raycastTarget = false;

        GameObject slGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        slGo.transform.SetParent(row.transform, false);
        RectTransform sRt = slGo.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0.34f, 0.15f);
        sRt.anchorMax = new Vector2(1f, 0.85f);
        sRt.offsetMin = Vector2.zero;
        sRt.offsetMax = Vector2.zero;

        GameObject bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(slGo.transform, false);
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.25f);
        bgRt.anchorMax = new Vector2(1f, 0.75f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bgGo.GetComponent<Image>().color = new Color(0.20f, 0.17f, 0.22f, 1f);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(slGo.transform, false);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.25f);
        faRt.anchorMax = new Vector2(1f, 0.75f);
        faRt.offsetMin = Vector2.zero;
        faRt.offsetMax = Vector2.zero;

        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(fillArea.transform, false);
        RectTransform fRt = fillGo.GetComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.offsetMin = Vector2.zero;
        fRt.offsetMax = Vector2.zero;
        fillGo.GetComponent<Image>().color = new Color(0.86f, 0.64f, 0.22f, 1f);

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(slGo.transform, false);
        RectTransform haRt = handleArea.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(6f, 0f);
        haRt.offsetMax = new Vector2(-6f, 0f);

        GameObject handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleGo.transform.SetParent(handleArea.transform, false);
        RectTransform hRt = handleGo.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(14f, 18f);
        Image hImg = handleGo.GetComponent<Image>();
        hImg.color = new Color(0.99f, 0.92f, 0.74f, 1f);

        Slider sl = slGo.GetComponent<Slider>();
        sl.fillRect = fRt;
        sl.handleRect = hRt;
        sl.targetGraphic = hImg;
        sl.direction = Slider.Direction.LeftToRight;
        sl.minValue = 0f;
        sl.maxValue = 1f;
        sl.value = initVal;
        sl.onValueChanged.AddListener(onChanged);
        return sl;
    }

    #endregion
}
