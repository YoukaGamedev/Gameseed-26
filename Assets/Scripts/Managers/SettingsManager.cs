using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// SettingsManager - Persists and applies all player settings.
/// Attach to the same persistent GameObject as GameManager.
/// Requires an AudioMixer asset assigned to AudioMixer field.
/// </summary>
public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance { get; private set; }

    [Header("Audio Mixer")]
    [Tooltip("Assign your project's Master AudioMixer here.")]
    public AudioMixer AudioMixer;

    // ── AudioMixer exposed parameter names (must match your AudioMixer) ───────
    private const string MIXER_MASTER  = "MasterVolume";
    private const string MIXER_MUSIC   = "MusicVolume";
    private const string MIXER_SFX     = "SFXVolume";
    private const string MIXER_AMBIENT = "AmbientVolume";
    private const string MIXER_UI      = "UIVolume";

    // ── PlayerPrefs Keys ──────────────────────────────────────────────────────
    // Audio
    private const string PREF_MASTER_VOL   = "Vol_Master";
    private const string PREF_MUSIC_VOL    = "Vol_Music";
    private const string PREF_SFX_VOL      = "Vol_SFX";
    private const string PREF_AMBIENT_VOL  = "Vol_Ambient";
    private const string PREF_UI_VOL       = "Vol_UI";
    private const string PREF_MUTE_MASTER  = "Mute_Master";

    // Graphics
    private const string PREF_QUALITY      = "Gfx_Quality";
    private const string PREF_FULLSCREEN   = "Gfx_Fullscreen";
    private const string PREF_RESOLUTION   = "Gfx_Resolution";
    private const string PREF_VSYNC        = "Gfx_VSync";
    private const string PREF_SHADOWS      = "Gfx_Shadows";
    private const string PREF_ANTIALIASING = "Gfx_AA";

    // Gameplay
    private const string PREF_SENSITIVITY  = "GP_MouseSens";
    private const string PREF_INVERT_Y     = "GP_InvertY";
    private const string PREF_LANGUAGE     = "GP_Language";
    private const string PREF_SUBTITLES    = "GP_Subtitles";

    // Controls
    private const string PREF_CONTROLLER   = "Ctrl_UseController";

    // ── Cached Settings ───────────────────────────────────────────────────────
    public float MasterVolume  { get; private set; }
    public float MusicVolume   { get; private set; }
    public float SFXVolume     { get; private set; }
    public float AmbientVolume { get; private set; }
    public float UIVolume      { get; private set; }
    public bool  MuteMaster    { get; private set; }

    public int   QualityLevel  { get; private set; }
    public bool  IsFullscreen  { get; private set; }
    public int   ResolutionIndex { get; private set; }
    public bool  VSyncEnabled  { get; private set; }
    public int   ShadowQuality { get; private set; }
    public int   AntiAliasing  { get; private set; }

    public float MouseSensitivity { get; private set; }
    public bool  InvertY          { get; private set; }
    public int   LanguageIndex    { get; private set; }
    public bool  SubtitlesEnabled { get; private set; }
    public bool  UseController    { get; private set; }

    // ── Events ────────────────────────────────────────────────────────────────
    public static event System.Action OnSettingsChanged;

    // ── Init ──────────────────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadAllSettings();
    }

    // ── Load / Save ───────────────────────────────────────────────────────────
    public void LoadAllSettings()
    {
        MasterVolume     = PlayerPrefs.GetFloat(PREF_MASTER_VOL,   1f);
        MusicVolume      = PlayerPrefs.GetFloat(PREF_MUSIC_VOL,    0.8f);
        SFXVolume        = PlayerPrefs.GetFloat(PREF_SFX_VOL,      1f);
        AmbientVolume    = PlayerPrefs.GetFloat(PREF_AMBIENT_VOL,  0.6f);
        UIVolume         = PlayerPrefs.GetFloat(PREF_UI_VOL,       1f);
        MuteMaster       = PlayerPrefs.GetInt(PREF_MUTE_MASTER, 0) == 1;

        QualityLevel     = PlayerPrefs.GetInt(PREF_QUALITY,      QualitySettings.GetQualityLevel());
        IsFullscreen     = PlayerPrefs.GetInt(PREF_FULLSCREEN,   Screen.fullScreen ? 1 : 0) == 1;
        ResolutionIndex  = PlayerPrefs.GetInt(PREF_RESOLUTION,   GetDefaultResolutionIndex());
        VSyncEnabled     = PlayerPrefs.GetInt(PREF_VSYNC,        1) == 1;
        ShadowQuality    = PlayerPrefs.GetInt(PREF_SHADOWS,      2);
        AntiAliasing     = PlayerPrefs.GetInt(PREF_ANTIALIASING, 2);

        MouseSensitivity = PlayerPrefs.GetFloat(PREF_SENSITIVITY, 1f);
        InvertY          = PlayerPrefs.GetInt(PREF_INVERT_Y, 0) == 1;
        LanguageIndex    = PlayerPrefs.GetInt(PREF_LANGUAGE,  0);
        SubtitlesEnabled = PlayerPrefs.GetInt(PREF_SUBTITLES, 1) == 1;
        UseController    = PlayerPrefs.GetInt(PREF_CONTROLLER, 0) == 1;

        ApplyAllSettings();
    }

    public void SaveAllSettings()
    {
        PlayerPrefs.SetFloat(PREF_MASTER_VOL,   MasterVolume);
        PlayerPrefs.SetFloat(PREF_MUSIC_VOL,    MusicVolume);
        PlayerPrefs.SetFloat(PREF_SFX_VOL,      SFXVolume);
        PlayerPrefs.SetFloat(PREF_AMBIENT_VOL,  AmbientVolume);
        PlayerPrefs.SetFloat(PREF_UI_VOL,       UIVolume);
        PlayerPrefs.SetInt(PREF_MUTE_MASTER,    MuteMaster ? 1 : 0);

        PlayerPrefs.SetInt(PREF_QUALITY,      QualityLevel);
        PlayerPrefs.SetInt(PREF_FULLSCREEN,   IsFullscreen ? 1 : 0);
        PlayerPrefs.SetInt(PREF_RESOLUTION,   ResolutionIndex);
        PlayerPrefs.SetInt(PREF_VSYNC,        VSyncEnabled ? 1 : 0);
        PlayerPrefs.SetInt(PREF_SHADOWS,      ShadowQuality);
        PlayerPrefs.SetInt(PREF_ANTIALIASING, AntiAliasing);

        PlayerPrefs.SetFloat(PREF_SENSITIVITY, MouseSensitivity);
        PlayerPrefs.SetInt(PREF_INVERT_Y,      InvertY ? 1 : 0);
        PlayerPrefs.SetInt(PREF_LANGUAGE,      LanguageIndex);
        PlayerPrefs.SetInt(PREF_SUBTITLES,     SubtitlesEnabled ? 1 : 0);
        PlayerPrefs.SetInt(PREF_CONTROLLER,    UseController ? 1 : 0);

        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    // ── Apply ─────────────────────────────────────────────────────────────────
    private void ApplyAllSettings()
    {
        ApplyAudio();
        ApplyGraphics();
    }

    public void ApplyAudio()
    {
        if (AudioMixer == null) return;
        float masterDb = MuteMaster ? -80f : LinearToDecibel(MasterVolume);
        AudioMixer.SetFloat(MIXER_MASTER,  masterDb);
        AudioMixer.SetFloat(MIXER_MUSIC,   LinearToDecibel(MusicVolume));
        AudioMixer.SetFloat(MIXER_SFX,     LinearToDecibel(SFXVolume));
        AudioMixer.SetFloat(MIXER_AMBIENT, LinearToDecibel(AmbientVolume));
        AudioMixer.SetFloat(MIXER_UI,      LinearToDecibel(UIVolume));
    }

    public void ApplyGraphics()
    {
        QualitySettings.SetQualityLevel(QualityLevel, true);
        Screen.fullScreen = IsFullscreen;
        QualitySettings.vSyncCount = VSyncEnabled ? 1 : 0;

        var resolutions = Screen.resolutions;
        if (ResolutionIndex >= 0 && ResolutionIndex < resolutions.Length)
            Screen.SetResolution(resolutions[ResolutionIndex].width,
                                 resolutions[ResolutionIndex].height,
                                 IsFullscreen);
    }

    // ── Individual Setters ────────────────────────────────────────────────────
    public void SetMasterVolume(float v)   { MasterVolume  = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetMusicVolume(float v)    { MusicVolume   = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetSFXVolume(float v)      { SFXVolume     = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetAmbientVolume(float v)  { AmbientVolume = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetUIVolume(float v)       { UIVolume      = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetMuteMaster(bool m)      { MuteMaster    = m;               ApplyAudio(); }

    public void SetQuality(int q)          { QualityLevel   = q; ApplyGraphics(); }
    public void SetFullscreen(bool f)      { IsFullscreen   = f; ApplyGraphics(); }
    public void SetResolution(int i)       { ResolutionIndex = i; ApplyGraphics(); }
    public void SetVSync(bool v)           { VSyncEnabled   = v; ApplyGraphics(); }
    public void SetShadowQuality(int s)    { ShadowQuality  = s; }
    public void SetAntiAliasing(int aa)    { AntiAliasing   = aa; }

    public void SetMouseSensitivity(float s) { MouseSensitivity = s; }
    public void SetInvertY(bool b)           { InvertY = b; }
    public void SetLanguage(int i)           { LanguageIndex = i; }
    public void SetSubtitles(bool b)         { SubtitlesEnabled = b; }
    public void SetUseController(bool b)     { UseController = b; }

    public void ResetToDefaults()
    {
        PlayerPrefs.DeleteAll();
        LoadAllSettings();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static float LinearToDecibel(float linear)
    {
        return linear > 0.0001f ? 20f * Mathf.Log10(linear) : -80f;
    }

    private int GetDefaultResolutionIndex()
    {
        var resolutions = Screen.resolutions;
        for (int i = resolutions.Length - 1; i >= 0; i--)
        {
            if (resolutions[i].width  == Screen.currentResolution.width &&
                resolutions[i].height == Screen.currentResolution.height)
                return i;
        }
        return resolutions.Length - 1;
    }
}
