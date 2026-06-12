using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UEShadowQuality = UnityEngine.ShadowQuality;

/// <summary>
/// WorldEnvironment - Mengatur lingkungan dunia 3D secara HD:
/// - Day/Night cycle (opsional)
/// - Dynamic lighting
/// - URP Volume post-processing (Bloom, SSAO, Color Grading, DOF, Vignette)
/// - Weather / fog
/// - Ambient audio outdoor/indoor
///
/// REQUIREMENTS:
///   - Universal Render Pipeline (URP)
///   - Satu Directional Light (Sun) di scene
///   - Global Volume dengan URP profile
///
/// ATTACH KE: Empty GameObject "WorldEnvironment" di scene
/// </summary>
public class WorldEnvironment : MonoBehaviour
{
    // ── References ────────────────────────────────────────────────────────────
    [Header("Lighting")]
    public Light      SunLight;
    public Light[]    PointLights;
    public Material   SkyboxMaterial;

    [Header("URP Post Processing Volume")]
    public Volume     GlobalVolume;

    [Header("Day/Night Cycle")]
    public bool  EnableDayNight      = false;
    [Range(1f, 3600f)]
    public float DayDurationSeconds  = 300f;
    [Range(0f, 1f)]
    [Tooltip("0 = Midnight, 0.25 = Dawn, 0.5 = Noon, 0.75 = Dusk")]
    public float TimeOfDay           = 0.35f;

    [Header("Sun Colors")]
    public Gradient SunColor;
    public Gradient AmbientColor;
    public AnimationCurve SunIntensity = AnimationCurve.EaseInOut(0,0,1,1);

    [Header("Fog")]
    public bool  EnableFog           = true;
    public Color FogColor            = new Color(0.7f, 0.75f, 0.8f);
    public float FogDensity          = 0.015f;
    public FogMode FogMode           = FogMode.ExponentialSquared;

    [Header("Ambient Audio")]
    public AudioClip OutdoorAmbient;
    public AudioClip IndoorAmbient;
    public bool      StartOutdoor    = true;

    // ── URP Components (grabbed from Volume) ─────────────────────────────────
    private Bloom        _bloom;
    private ColorAdjustments _colorAdj;
    private Vignette     _vignette;
    private DepthOfField _dof;
    private MotionBlur   _motionBlur;

    // ── Init ──────────────────────────────────────────────────────────────────
    void Start()
    {
        SetupPostProcessing();
        SetupFog();
        ApplyTimeOfDay(TimeOfDay);

        if (StartOutdoor && OutdoorAmbient != null)
            AudioManager.Instance?.PlayAmbient(OutdoorAmbient);

        // Subscribe to settings changes
        SettingsManager.OnSettingsChanged += OnSettingsChanged;
        OnSettingsChanged();
    }

    void OnDestroy() => SettingsManager.OnSettingsChanged -= OnSettingsChanged;

    void Update()
    {
        if (EnableDayNight)
        {
            TimeOfDay += Time.deltaTime / DayDurationSeconds;
            if (TimeOfDay > 1f) TimeOfDay -= 1f;
            ApplyTimeOfDay(TimeOfDay);
        }
    }

    // ── Post Processing Setup ─────────────────────────────────────────────────
    private void SetupPostProcessing()
    {
        if (GlobalVolume == null) return;
        var profile = GlobalVolume.profile;
        if (profile == null) return;

        profile.TryGet(out _bloom);
        profile.TryGet(out _colorAdj);
        profile.TryGet(out _vignette);
        profile.TryGet(out _dof);
        profile.TryGet(out _motionBlur);

        // Default HD settings
        if (_bloom != null)
        {
            _bloom.active    = true;
            _bloom.threshold.value = 0.9f;
            _bloom.intensity.value = 0.4f;
            _bloom.scatter.value   = 0.7f;
        }

        if (_colorAdj != null)
        {
            _colorAdj.active            = true;
            _colorAdj.postExposure.value = 0.1f;
            _colorAdj.contrast.value     = 10f;
            _colorAdj.saturation.value   = 8f;
        }

        if (_vignette != null)
        {
            _vignette.active          = true;
            _vignette.intensity.value = 0.25f;
            _vignette.smoothness.value= 0.4f;
        }

        if (_dof != null)
        {
            _dof.active = false; // aktifkan manual kalau perlu cinematic
        }

        if (_motionBlur != null)
        {
            _motionBlur.active          = true;
            _motionBlur.intensity.value = 0.15f;
        }
    }

    // ── Fog Setup ─────────────────────────────────────────────────────────────
    private void SetupFog()
    {
        RenderSettings.fog         = EnableFog;
        RenderSettings.fogColor    = FogColor;
        RenderSettings.fogDensity  = FogDensity;
        RenderSettings.fogMode     = FogMode;
    }

    // ── Day/Night ─────────────────────────────────────────────────────────────
    private void ApplyTimeOfDay(float t)
    {
        if (SunLight != null)
        {
            // Rotate sun: 0=midnight, 0.25=sunrise, 0.5=noon, 0.75=sunset
            float angle = (t * 360f) - 90f;
            SunLight.transform.rotation = Quaternion.Euler(angle, -30f, 0f);

            if (SunColor != null)     SunLight.color     = SunColor.Evaluate(t);
            if (SunIntensity != null) SunLight.intensity = SunIntensity.Evaluate(t);
        }

        if (AmbientColor != null)
        {
            RenderSettings.ambientLight = AmbientColor.Evaluate(t);
        }

        // Nighttime: reduce fog, increase darkness
        bool isNight = t < 0.2f || t > 0.8f;
        if (EnableFog)
            RenderSettings.fogDensity = isNight ? FogDensity * 1.5f : FogDensity;
    }

    // ── Settings Integration ──────────────────────────────────────────────────
    private void OnSettingsChanged()
    {
        if (SettingsManager.Instance == null) return;
        var s = SettingsManager.Instance;

        // Shadow quality
        switch (s.ShadowQuality)
        {
            case 0: QualitySettings.shadows = UEShadowQuality.Disable; break;
            case 1: QualitySettings.shadows = UEShadowQuality.HardOnly;
                    QualitySettings.shadowDistance = 40f; break;
            case 2: QualitySettings.shadows = UEShadowQuality.All;
                    QualitySettings.shadowDistance = 80f; break;
            case 3: QualitySettings.shadows = UEShadowQuality.All;
                    QualitySettings.shadowDistance = 150f; break;
        }

        // Anti-aliasing via URP done through QualitySettings
        // Motion blur
        if (_motionBlur != null)
            _motionBlur.active = s.QualityLevel >= 2;

        // Bloom based on quality
        if (_bloom != null)
            _bloom.active = s.QualityLevel >= 1;
    }

    // ── Public API ────────────────────────────────────────────────────────────
    public void SetTimeOfDay(float t) => TimeOfDay = Mathf.Clamp01(t);

    public void EnableDepthOfField(bool enable, float focusDistance = 5f,
                                    float aperture = 5.6f)
    {
        if (_dof == null) return;
        _dof.active = enable;
        if (enable && _dof.mode.value == DepthOfFieldMode.Bokeh)
        {
            _dof.focusDistance.value = focusDistance;
        }
    }

    public void SwitchToIndoorAmbient()
    {
        if (IndoorAmbient != null)
            AudioManager.Instance?.PlayAmbient(IndoorAmbient);
    }

    public void SwitchToOutdoorAmbient()
    {
        if (OutdoorAmbient != null)
            AudioManager.Instance?.PlayAmbient(OutdoorAmbient);
    }
}