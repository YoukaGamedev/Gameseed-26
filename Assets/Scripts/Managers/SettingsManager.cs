using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// SettingsManager - URP-compatible version.
///
/// CARA KERJA GRAPHICS DI URP:
/// ─────────────────────────────────────────────────────────────────────────────
/// Di URP, shadow quality, anti-aliasing, SSAO, dsb. dikontrol lewat
/// URP Asset (UniversalRenderPipelineAsset) yang di-assign per Quality Level
/// di Project Settings → Quality.
///
/// SETUP YANG BENAR DI EDITOR:
///   Project Settings → Quality → tambah/edit level:
///     0 = Low     → assign URP Asset "URP-Low"    (shadow off, no SSAO)
///     1 = Medium  → assign URP Asset "URP-Medium" (shadow hard, no SSAO)
///     2 = High    → assign URP Asset "URP-High"   (shadow soft, SSAO)
///     3 = Ultra   → assign URP Asset "URP-Ultra"  (shadow soft + distance jauh, SSAO + Bloom full)
///
/// Script ini hanya perlu:
///   - SetQualityLevel(index) → QualitySettings.SetQualityLevel()
///   - Resolution, Fullscreen, VSync, FPS dikontrol script
///   - Shadow Distance bisa di-override runtime via UniversalRenderPipeline.asset
/// ─────────────────────────────────────────────────────────────────────────────
/// </summary>
public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance { get; private set; }

    [Header("Audio Mixer")]
    public AudioMixer AudioMixer;

    [Header("URP Assets per Quality Level")]
    [Tooltip("Drag URP Asset untuk setiap Quality Level sesuai urutan di Project Settings → Quality.\n" +
             "Contoh: [0]=URP-Low, [1]=URP-Medium, [2]=URP-High, [3]=URP-Ultra")]
    public UniversalRenderPipelineAsset[] URPAssets;

    // ── Mixer Parameters ──────────────────────────────────────────────────────
    private const string MIXER_MASTER  = "MasterVolume";
    private const string MIXER_MUSIC   = "MusicVolume";
    private const string MIXER_SFX     = "SFXVolume";
    private const string MIXER_AMBIENT = "AmbientVolume";
    private const string MIXER_UI      = "UIVolume";

    // ── PlayerPrefs Keys ──────────────────────────────────────────────────────
    private const string P_MASTER_VOL  = "Vol_Master";
    private const string P_MUSIC_VOL   = "Vol_Music";
    private const string P_SFX_VOL     = "Vol_SFX";
    private const string P_AMBIENT_VOL = "Vol_Ambient";
    private const string P_UI_VOL      = "Vol_UI";
    private const string P_MUTE_MASTER = "Mute_Master";
    private const string P_QUALITY     = "Gfx_Quality";
    private const string P_FULLSCREEN  = "Gfx_Fullscreen";
    private const string P_RESOLUTION  = "Gfx_Resolution";
    private const string P_VSYNC       = "Gfx_VSync";
    private const string P_FPS_LIMIT   = "Gfx_FPS";
    private const string P_SENSITIVITY = "GP_MouseSens";
    private const string P_INVERT_Y    = "GP_InvertY";
    private const string P_LANGUAGE    = "GP_Language";
    private const string P_SUBTITLES   = "GP_Subtitles";
    private const string P_CONTROLLER  = "Ctrl_UseController";

    // ── Properties ────────────────────────────────────────────────────────────
    public float MasterVolume   { get; private set; }
    public float MusicVolume    { get; private set; }
    public float SFXVolume      { get; private set; }
    public float AmbientVolume  { get; private set; }
    public float UIVolume       { get; private set; }
    public bool  MuteMaster     { get; private set; }

    public int   QualityLevel    { get; private set; }
    public bool  IsFullscreen    { get; private set; }
    public int   ResolutionIndex { get; private set; }
    public bool  VSyncEnabled    { get; private set; }
    public int   FPSLimit        { get; private set; }

    public float MouseSensitivity { get; private set; }
    public bool  InvertY          { get; private set; }
    public int   LanguageIndex    { get; private set; }
    public bool  SubtitlesEnabled { get; private set; }
    public bool  UseController    { get; private set; }

    // Hapus ShadowQuality & AntiAliasing — dikontrol URP Asset
    public int ShadowQuality  => QualityLevel;  // alias untuk kompatibilitas
    public int AntiAliasing   => QualityLevel;  // alias untuk kompatibilitas

    public static event System.Action OnSettingsChanged;

    // ── Init ──────────────────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadAllSettings();
    }

    // ── Load ──────────────────────────────────────────────────────────────────
    public void LoadAllSettings()
    {
        MasterVolume  = PlayerPrefs.GetFloat(P_MASTER_VOL,  1f);
        MusicVolume   = PlayerPrefs.GetFloat(P_MUSIC_VOL,   0.8f);
        SFXVolume     = PlayerPrefs.GetFloat(P_SFX_VOL,     1f);
        AmbientVolume = PlayerPrefs.GetFloat(P_AMBIENT_VOL, 0.6f);
        UIVolume      = PlayerPrefs.GetFloat(P_UI_VOL,      1f);
        MuteMaster    = PlayerPrefs.GetInt(P_MUTE_MASTER,   0) == 1;

        QualityLevel    = PlayerPrefs.GetInt(P_QUALITY,    QualitySettings.GetQualityLevel());
        IsFullscreen    = PlayerPrefs.GetInt(P_FULLSCREEN, Screen.fullScreen ? 1 : 0) == 1;
        ResolutionIndex = PlayerPrefs.GetInt(P_RESOLUTION, GetCurrentResIndex());
        VSyncEnabled    = PlayerPrefs.GetInt(P_VSYNC,      1) == 1;
        FPSLimit        = PlayerPrefs.GetInt(P_FPS_LIMIT,  0);

        MouseSensitivity = PlayerPrefs.GetFloat(P_SENSITIVITY, 1f);
        InvertY          = PlayerPrefs.GetInt(P_INVERT_Y,  0) == 1;
        LanguageIndex    = PlayerPrefs.GetInt(P_LANGUAGE,  0);
        SubtitlesEnabled = PlayerPrefs.GetInt(P_SUBTITLES, 1) == 1;
        UseController    = PlayerPrefs.GetInt(P_CONTROLLER, 0) == 1;

        ApplyAllSettings();
    }

    // ── Save ──────────────────────────────────────────────────────────────────
    public void SaveAllSettings()
    {
        PlayerPrefs.SetFloat(P_MASTER_VOL,  MasterVolume);
        PlayerPrefs.SetFloat(P_MUSIC_VOL,   MusicVolume);
        PlayerPrefs.SetFloat(P_SFX_VOL,     SFXVolume);
        PlayerPrefs.SetFloat(P_AMBIENT_VOL, AmbientVolume);
        PlayerPrefs.SetFloat(P_UI_VOL,      UIVolume);
        PlayerPrefs.SetInt(P_MUTE_MASTER,   MuteMaster ? 1 : 0);
        PlayerPrefs.SetInt(P_QUALITY,       QualityLevel);
        PlayerPrefs.SetInt(P_FULLSCREEN,    IsFullscreen ? 1 : 0);
        PlayerPrefs.SetInt(P_RESOLUTION,    ResolutionIndex);
        PlayerPrefs.SetInt(P_VSYNC,         VSyncEnabled ? 1 : 0);
        PlayerPrefs.SetInt(P_FPS_LIMIT,     FPSLimit);
        PlayerPrefs.SetFloat(P_SENSITIVITY, MouseSensitivity);
        PlayerPrefs.SetInt(P_INVERT_Y,      InvertY ? 1 : 0);
        PlayerPrefs.SetInt(P_LANGUAGE,      LanguageIndex);
        PlayerPrefs.SetInt(P_SUBTITLES,     SubtitlesEnabled ? 1 : 0);
        PlayerPrefs.SetInt(P_CONTROLLER,    UseController ? 1 : 0);
        InputManager.Instance?.SaveBindings();
        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    // ── Apply All ─────────────────────────────────────────────────────────────
    public void ApplyAllSettings()
    {
        ApplyAudio();
        ApplyGraphics();
        ApplyGameplay();
        OnSettingsChanged?.Invoke();
    }

    // ── Apply Audio ───────────────────────────────────────────────────────────
    public void ApplyAudio()
    {
        if (AudioMixer == null) return;
        AudioMixer.SetFloat(MIXER_MASTER,  MuteMaster ? -80f : ToDecibel(MasterVolume));
        AudioMixer.SetFloat(MIXER_MUSIC,   ToDecibel(MusicVolume));
        AudioMixer.SetFloat(MIXER_SFX,     ToDecibel(SFXVolume));
        AudioMixer.SetFloat(MIXER_AMBIENT, ToDecibel(AmbientVolume));
        AudioMixer.SetFloat(MIXER_UI,      ToDecibel(UIVolume));
    }

    // ── Apply Graphics (URP) ──────────────────────────────────────────────────
    public void ApplyGraphics()
    {
        // ── 1. Quality Level → otomatis ganti URP Asset ───────────────────────
        // QualitySettings.SetQualityLevel() secara otomatis mengganti
        // Scriptable Render Pipeline Asset ke yang di-assign di Quality level tsb.
        // Semua pengaturan URP (shadow, AA, SSAO, dll.) ikut berganti.
        QualitySettings.SetQualityLevel(QualityLevel, applyExpensiveChanges: true);

        // ── 2. Override URP Asset kalau disediakan di Inspector ───────────────
        // Kalau URPAssets array diisi, paksa ganti pipeline asset ke yang spesifik.
        // Ini override apa yang ada di Project Settings → Quality.
        if (URPAssets != null && QualityLevel < URPAssets.Length
            && URPAssets[QualityLevel] != null)
        {
            GraphicsSettings.defaultRenderPipeline   = URPAssets[QualityLevel];
            QualitySettings.renderPipeline           = URPAssets[QualityLevel];
        }

        // ── 3. Resolution ─────────────────────────────────────────────────────
        var resolutions = Screen.resolutions;
        if (resolutions != null && resolutions.Length > 0 &&
            ResolutionIndex >= 0 && ResolutionIndex < resolutions.Length)
        {
            var r = resolutions[ResolutionIndex];
            Screen.SetResolution(r.width, r.height,
                IsFullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed,
                r.refreshRateRatio);
        }
        else
        {
            Screen.fullScreenMode = IsFullscreen
                ? FullScreenMode.FullScreenWindow
                : FullScreenMode.Windowed;
        }

        // ── 4. VSync ──────────────────────────────────────────────────────────
        QualitySettings.vSyncCount = VSyncEnabled ? 1 : 0;

        // ── 5. FPS Limit ──────────────────────────────────────────────────────
        // Hanya efektif kalau VSync = off
        Application.targetFrameRate = FPSLimit <= 0 ? -1 : FPSLimit;
    }

    // ── Apply Gameplay ────────────────────────────────────────────────────────
    public void ApplyGameplay()
    {
        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.MouseSensitivity = MouseSensitivity;
            FirstPersonController.Instance.InvertY          = InvertY;
        }

        if (!SubtitlesEnabled && DialogManager.Instance?.SubtitlePanel != null)
            DialogManager.Instance.SubtitlePanel.alpha = 0f;
    }

    // ── Setters ───────────────────────────────────────────────────────────────
    public void SetMasterVolume(float v)     { MasterVolume  = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetMusicVolume(float v)      { MusicVolume   = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetSFXVolume(float v)        { SFXVolume     = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetAmbientVolume(float v)    { AmbientVolume = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetUIVolume(float v)         { UIVolume      = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetMuteMaster(bool m)        { MuteMaster    = m; ApplyAudio(); }

    /// <summary>
    /// Set quality level berdasarkan index di Project Settings → Quality.
    /// Otomatis ganti URP Asset yang terhubung.
    /// </summary>
    public void SetQuality(int q)
    {
        QualityLevel = Mathf.Clamp(q, 0, QualitySettings.names.Length - 1);
        ApplyGraphics();
    }

    public void SetFullscreen(bool f)        { IsFullscreen    = f; ApplyGraphics(); }
    public void SetResolution(int i)         { ResolutionIndex = i; ApplyGraphics(); }
    public void SetVSync(bool v)             { VSyncEnabled    = v; ApplyGraphics(); }
    public void SetFPSLimit(int fps)
    {
        FPSLimit = fps;
        Application.targetFrameRate = fps <= 0 ? -1 : fps;
    }

    // Kompatibilitas — tidak dipakai lagi (dikontrol URP Asset)
    public void SetShadowQuality(int s)  { /* dikontrol URP Asset */ }
    public void SetAntiAliasing(int aa)  { /* dikontrol URP Asset */ }

    public void SetMouseSensitivity(float s) { MouseSensitivity = s; ApplyGameplay(); }
    public void SetInvertY(bool b)           { InvertY = b; ApplyGameplay(); }
    public void SetLanguage(int i)           { LanguageIndex = i; }
    public void SetSubtitles(bool b)
    {
        SubtitlesEnabled = b;
        if (!b && DialogManager.Instance?.SubtitlePanel != null)
            DialogManager.Instance.SubtitlePanel.alpha = 0f;
    }
    public void SetUseController(bool b) { UseController = b; }

    public void ResetToDefaults()
    {
        PlayerPrefs.DeleteAll();
        InputManager.Instance?.ResetBindings();
        LoadAllSettings();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static float ToDecibel(float linear)
        => linear > 0.0001f ? 20f * Mathf.Log10(linear) : -80f;

    private int GetCurrentResIndex()
    {
        var res = Screen.resolutions;
        for (int i = res.Length - 1; i >= 0; i--)
            if (res[i].width  == Screen.currentResolution.width &&
                res[i].height == Screen.currentResolution.height)
                return i;
        return res.Length - 1;
    }

    // ── Info helpers untuk UI ─────────────────────────────────────────────────
    /// <summary>Nama quality level aktif, e.g. "High"</summary>
    public string GetCurrentQualityName()
    {
        var names = QualitySettings.names;
        if (QualityLevel >= 0 && QualityLevel < names.Length)
            return names[QualityLevel];
        return "Unknown";
    }

    /// <summary>Semua nama quality level dari Project Settings</summary>
    public string[] GetQualityNames() => QualitySettings.names;
}