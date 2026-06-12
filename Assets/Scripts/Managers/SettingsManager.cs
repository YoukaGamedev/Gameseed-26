using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// SettingsManager - Simpan, load, dan APPLY semua settings ke sistem.
/// Semua perubahan langsung aktif saat di-set (real-time preview).
/// </summary>
public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance { get; private set; }

    [Header("Audio Mixer")]
    public AudioMixer AudioMixer;

    // Mixer parameter names (harus sama persis dengan nama di AudioMixer asset)
    private const string MIXER_MASTER  = "MasterVolume";
    private const string MIXER_MUSIC   = "MusicVolume";
    private const string MIXER_SFX     = "SFXVolume";
    private const string MIXER_AMBIENT = "AmbientVolume";
    private const string MIXER_UI      = "UIVolume";

    // ── PlayerPrefs Keys ──────────────────────────────────────────────────────
    private const string P_MASTER_VOL   = "Vol_Master";
    private const string P_MUSIC_VOL    = "Vol_Music";
    private const string P_SFX_VOL      = "Vol_SFX";
    private const string P_AMBIENT_VOL  = "Vol_Ambient";
    private const string P_UI_VOL       = "Vol_UI";
    private const string P_MUTE_MASTER  = "Mute_Master";
    private const string P_QUALITY      = "Gfx_Quality";
    private const string P_FULLSCREEN   = "Gfx_Fullscreen";
    private const string P_RESOLUTION   = "Gfx_Resolution";
    private const string P_VSYNC        = "Gfx_VSync";
    private const string P_SHADOWS      = "Gfx_Shadows";
    private const string P_AA           = "Gfx_AA";
    private const string P_SENSITIVITY  = "GP_MouseSens";
    private const string P_INVERT_Y     = "GP_InvertY";
    private const string P_LANGUAGE     = "GP_Language";
    private const string P_SUBTITLES    = "GP_Subtitles";
    private const string P_CONTROLLER   = "Ctrl_UseController";
    private const string P_FPS_LIMIT    = "Gfx_FPS";

    // ── Cached Properties ─────────────────────────────────────────────────────
    public float MasterVolume  { get; private set; }
    public float MusicVolume   { get; private set; }
    public float SFXVolume     { get; private set; }
    public float AmbientVolume { get; private set; }
    public float UIVolume      { get; private set; }
    public bool  MuteMaster    { get; private set; }

    public int   QualityLevel    { get; private set; }
    public bool  IsFullscreen    { get; private set; }
    public int   ResolutionIndex { get; private set; }
    public bool  VSyncEnabled    { get; private set; }
    public int   ShadowQuality   { get; private set; }
    public int   AntiAliasing    { get; private set; }
    public int   FPSLimit        { get; private set; }

    public float MouseSensitivity { get; private set; }
    public bool  InvertY          { get; private set; }
    public int   LanguageIndex    { get; private set; }
    public bool  SubtitlesEnabled { get; private set; }
    public bool  UseController    { get; private set; }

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
        ShadowQuality   = PlayerPrefs.GetInt(P_SHADOWS,    2);
        AntiAliasing    = PlayerPrefs.GetInt(P_AA,         1);
        FPSLimit        = PlayerPrefs.GetInt(P_FPS_LIMIT,  0); // 0 = unlimited

        MouseSensitivity = PlayerPrefs.GetFloat(P_SENSITIVITY, 1f);
        InvertY          = PlayerPrefs.GetInt(P_INVERT_Y,  0) == 1;
        LanguageIndex    = PlayerPrefs.GetInt(P_LANGUAGE,  0);
        SubtitlesEnabled = PlayerPrefs.GetInt(P_SUBTITLES, 1) == 1;
        UseController    = PlayerPrefs.GetInt(P_CONTROLLER,0) == 1;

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

        PlayerPrefs.SetInt(P_QUALITY,    QualityLevel);
        PlayerPrefs.SetInt(P_FULLSCREEN, IsFullscreen ? 1 : 0);
        PlayerPrefs.SetInt(P_RESOLUTION, ResolutionIndex);
        PlayerPrefs.SetInt(P_VSYNC,      VSyncEnabled ? 1 : 0);
        PlayerPrefs.SetInt(P_SHADOWS,    ShadowQuality);
        PlayerPrefs.SetInt(P_AA,         AntiAliasing);
        PlayerPrefs.SetInt(P_FPS_LIMIT,  FPSLimit);

        PlayerPrefs.SetFloat(P_SENSITIVITY, MouseSensitivity);
        PlayerPrefs.SetInt(P_INVERT_Y,      InvertY ? 1 : 0);
        PlayerPrefs.SetInt(P_LANGUAGE,      LanguageIndex);
        PlayerPrefs.SetInt(P_SUBTITLES,     SubtitlesEnabled ? 1 : 0);
        PlayerPrefs.SetInt(P_CONTROLLER,    UseController ? 1 : 0);

        // Save key bindings too
        InputManager.Instance?.SaveBindings();

        PlayerPrefs.Save();
        OnSettingsChanged?.Invoke();
    }

    // ── Apply ─────────────────────────────────────────────────────────────────
    public void ApplyAllSettings()
    {
        ApplyAudio();
        ApplyGraphics();
        ApplyGameplay();
        OnSettingsChanged?.Invoke();
    }

    public void ApplyAudio()
    {
        if (AudioMixer == null) return;
        AudioMixer.SetFloat(MIXER_MASTER,  MuteMaster ? -80f : ToDecibel(MasterVolume));
        AudioMixer.SetFloat(MIXER_MUSIC,   ToDecibel(MusicVolume));
        AudioMixer.SetFloat(MIXER_SFX,     ToDecibel(SFXVolume));
        AudioMixer.SetFloat(MIXER_AMBIENT, ToDecibel(AmbientVolume));
        AudioMixer.SetFloat(MIXER_UI,      ToDecibel(UIVolume));
    }

    public void ApplyGraphics()
    {
        QualitySettings.SetQualityLevel(QualityLevel, true);
        Screen.fullScreen        = IsFullscreen;
        QualitySettings.vSyncCount = VSyncEnabled ? 1 : 0;
        Application.targetFrameRate = FPSLimit <= 0 ? -1 : FPSLimit;

        // Apply resolution
        var res = Screen.resolutions;
        if (ResolutionIndex >= 0 && ResolutionIndex < res.Length)
            Screen.SetResolution(res[ResolutionIndex].width,
                                 res[ResolutionIndex].height, IsFullscreen);

        // Shadows
        switch (ShadowQuality)
        {
            case 0: QualitySettings.shadows = global::UnityEngine.ShadowQuality.Disable; break;
            case 1: QualitySettings.shadows = global::UnityEngine.ShadowQuality.HardOnly;
                    QualitySettings.shadowDistance = 40f; break;
            case 2: QualitySettings.shadows = global::UnityEngine.ShadowQuality.All;
                    QualitySettings.shadowDistance = 80f; break;
            case 3: QualitySettings.shadows = global::UnityEngine.ShadowQuality.All;
                    QualitySettings.shadowDistance = 150f; break;
        }
    }

    public void ApplyGameplay()
    {
        // Sync ke FirstPersonController kalau ada
        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.MouseSensitivity = MouseSensitivity;
            FirstPersonController.Instance.InvertY          = InvertY;
        }

        // Subtitles
        if (DialogManager.Instance != null)
        {
            var subPanel = DialogManager.Instance.SubtitlePanel;
            // SubtitlePanel visibility dikontrol DialogManager, tapi kita bisa
            // set alpha ke 0 kalau subtitle dimatikan
        }
    }

    // ── Setters (real-time apply) ─────────────────────────────────────────────
    public void SetMasterVolume(float v)   { MasterVolume  = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetMusicVolume(float v)    { MusicVolume   = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetSFXVolume(float v)      { SFXVolume     = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetAmbientVolume(float v)  { AmbientVolume = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetUIVolume(float v)       { UIVolume      = Mathf.Clamp01(v); ApplyAudio(); }
    public void SetMuteMaster(bool m)      { MuteMaster    = m;                ApplyAudio(); }

    public void SetQuality(int q)          { QualityLevel    = q; ApplyGraphics(); }
    public void SetFullscreen(bool f)      { IsFullscreen    = f; ApplyGraphics(); }
    public void SetResolution(int i)       { ResolutionIndex = i; ApplyGraphics(); }
    public void SetVSync(bool v)           { VSyncEnabled    = v; ApplyGraphics(); }
    public void SetShadowQuality(int s)    { ShadowQuality   = s; ApplyGraphics(); }
    public void SetAntiAliasing(int aa)    { AntiAliasing    = aa; }
    public void SetFPSLimit(int fps)       { FPSLimit = fps; Application.targetFrameRate = fps <= 0 ? -1 : fps; }

    public void SetMouseSensitivity(float s) { MouseSensitivity = s; ApplyGameplay(); }
    public void SetInvertY(bool b)           { InvertY = b;          ApplyGameplay(); }
    public void SetLanguage(int i)           { LanguageIndex = i; }
    public void SetSubtitles(bool b)         { SubtitlesEnabled = b; }
    public void SetUseController(bool b)     { UseController = b; }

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
}