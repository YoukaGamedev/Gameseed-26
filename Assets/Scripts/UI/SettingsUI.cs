using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// SettingsUI - Tabbed settings panel.
/// Tabs: Gameplay | Controls | Graphics | Audio
/// </summary>
[RequireComponent(typeof(UIAnimator))]
public class SettingsUI : MonoBehaviour
{
    // ── Tabs ──────────────────────────────────────────────────────────────────
    [Header("Tab Buttons")]
    public Button BtnTabGameplay;
    public Button BtnTabControls;
    public Button BtnTabGraphics;
    public Button BtnTabAudio;

    [Header("Tab Panels")]
    public GameObject GameplayTab;
    public GameObject ControlsTab;
    public GameObject GraphicsTab;
    public GameObject AudioTab;

    [Header("Footer")]
    public Button BtnApply;
    public Button BtnReset;
    public Button BtnBack;

    // ── Gameplay Tab ──────────────────────────────────────────────────────────
    [Header("Gameplay Tab Controls")]
    public Slider  SliderMouseSensitivity;
    public Toggle  ToggleInvertY;
    public TMP_Dropdown DropdownLanguage;
    public Toggle  ToggleSubtitles;

    // ── Controls Tab ─────────────────────────────────────────────────────────
    [Header("Controls Tab Controls")]
    public Toggle  ToggleUseController;

    // ── Graphics Tab ─────────────────────────────────────────────────────────
    [Header("Graphics Tab Controls")]
    public TMP_Dropdown DropdownQuality;
    public TMP_Dropdown DropdownResolution;
    public Toggle       ToggleFullscreen;
    public Toggle       ToggleVSync;
    public TMP_Dropdown DropdownShadows;
    public TMP_Dropdown DropdownAntiAliasing;

    // ── Audio Tab ─────────────────────────────────────────────────────────────
    [Header("Audio Tab Controls")]
    public Slider  SliderMaster;
    public Slider  SliderMusic;
    public Slider  SliderSFX;
    public Slider  SliderAmbient;
    public Slider  SliderUI;
    public Toggle  ToggleMuteMaster;
    public TextMeshProUGUI LabelMasterValue;
    public TextMeshProUGUI LabelMusicValue;
    public TextMeshProUGUI LabelSFXValue;
    public TextMeshProUGUI LabelAmbientValue;
    public TextMeshProUGUI LabelUIValue;

    [Header("Audio")]
    public AudioClip ClickSFX;
    public AudioClip TabSFX;

    private UIAnimator    _animator;
    private System.Action _onCloseCallback;
    private int           _activeTab = 0;
    private bool          _initialized;
    private bool          _listenersWired;

    private readonly Color _tabActiveColor   = new Color(1f, 1f, 1f, 1f);
    private readonly Color _tabInactiveColor = new Color(0.7f, 0.7f, 0.7f, 1f);

    // ── Init ──────────────────────────────────────────────────────────────────
    void Awake() => EnsureInit();

    /// <summary>
    /// Called before Open() — safe even if GameObject was inactive at Start.
    /// </summary>
    private void EnsureInit()
    {
        if (_initialized) return;
        _initialized = true;

        _animator = GetComponent<UIAnimator>();
        if (_animator == null)
            _animator = gameObject.AddComponent<UIAnimator>();

        EnsureListeners();
    }

    void Start() => EnsureInit();

    private void EnsureListeners()
    {
        if (_listenersWired) return;
        _listenersWired = true;

        BtnTabGameplay?.onClick.AddListener(() => SwitchTab(0));
        BtnTabControls?.onClick.AddListener(() => SwitchTab(1));
        BtnTabGraphics?.onClick.AddListener(() => SwitchTab(2));
        BtnTabAudio?.onClick.AddListener(   () => SwitchTab(3));
        BtnApply?.onClick.AddListener(OnApply);
        BtnReset?.onClick.AddListener(OnReset);
        BtnBack?.onClick.AddListener(OnBack);

        WireAudioSliders();
        WireGameplayControls();
        WireGraphicsControls();
    }

    // ── Public API ────────────────────────────────────────────────────────────
    public void Open(System.Action onClose = null)
    {
        EnsureInit();
        _onCloseCallback = onClose;
        gameObject.SetActive(true);      // activate first so coroutines can run
        LoadCurrentSettings();
        SwitchTab(0);
        _animator.Show();
    }

    public void Close()
    {
        EnsureInit();
        _animator.Hide(() =>
        {
            gameObject.SetActive(false);
            _onCloseCallback?.Invoke();
        });
    }

    // ── Tab Switching ─────────────────────────────────────────────────────────
    private void SwitchTab(int index)
    {
        _activeTab = index;
        AudioManager.Instance?.PlayUI(TabSFX);

        var tabs    = new[] { GameplayTab, ControlsTab, GraphicsTab, AudioTab };
        var buttons = new[] { BtnTabGameplay, BtnTabControls, BtnTabGraphics, BtnTabAudio };

        for (int i = 0; i < tabs.Length; i++)
        {
            if (tabs[i] != null) tabs[i].SetActive(i == index);
            if (buttons[i] != null)
            {
                var img = buttons[i].GetComponent<Image>();
                if (img) img.color = i == index ? _tabActiveColor : _tabInactiveColor;
            }
        }
    }

    // ── Load Settings Into UI ─────────────────────────────────────────────────
    private void LoadCurrentSettings()
    {
        var s = SettingsManager.Instance;
        if (s == null) return;

        // Audio
        if (SliderMaster)  { SliderMaster.SetValueWithoutNotify(s.MasterVolume);   UpdateLabel(LabelMasterValue,  s.MasterVolume);  }
        if (SliderMusic)   { SliderMusic.SetValueWithoutNotify(s.MusicVolume);     UpdateLabel(LabelMusicValue,   s.MusicVolume);   }
        if (SliderSFX)     { SliderSFX.SetValueWithoutNotify(s.SFXVolume);         UpdateLabel(LabelSFXValue,     s.SFXVolume);     }
        if (SliderAmbient) { SliderAmbient.SetValueWithoutNotify(s.AmbientVolume); UpdateLabel(LabelAmbientValue, s.AmbientVolume); }
        if (SliderUI)      { SliderUI.SetValueWithoutNotify(s.UIVolume);           UpdateLabel(LabelUIValue,      s.UIVolume);      }
        if (ToggleMuteMaster) ToggleMuteMaster.SetIsOnWithoutNotify(s.MuteMaster);

        // Gameplay
        if (SliderMouseSensitivity) SliderMouseSensitivity.SetValueWithoutNotify(s.MouseSensitivity);
        if (ToggleInvertY)          ToggleInvertY.SetIsOnWithoutNotify(s.InvertY);
        if (ToggleSubtitles)        ToggleSubtitles.SetIsOnWithoutNotify(s.SubtitlesEnabled);

        // Graphics
        if (ToggleFullscreen) ToggleFullscreen.SetIsOnWithoutNotify(s.IsFullscreen);
        if (ToggleVSync)      ToggleVSync.SetIsOnWithoutNotify(s.VSyncEnabled);
        if (DropdownQuality)  DropdownQuality.SetValueWithoutNotify(s.QualityLevel);

        PopulateResolutionDropdown();

        // Controls
        if (ToggleUseController) ToggleUseController.SetIsOnWithoutNotify(s.UseController);
    }

    private void PopulateResolutionDropdown()
    {
        if (DropdownResolution == null) return;
        var resolutions = Screen.resolutions;
        var options = new List<string>();
        foreach (var r in resolutions)
            options.Add($"{r.width} x {r.height} @ {(int)r.refreshRateRatio.value}Hz");
        DropdownResolution.ClearOptions();
        DropdownResolution.AddOptions(options);
        int idx = SettingsManager.Instance != null
            ? Mathf.Clamp(SettingsManager.Instance.ResolutionIndex, 0, options.Count - 1)
            : options.Count - 1;
        DropdownResolution.SetValueWithoutNotify(idx);
    }

    // ── Wire Controls ─────────────────────────────────────────────────────────
    private void WireAudioSliders()
    {
        SliderMaster?.onValueChanged.AddListener(v => {
            SettingsManager.Instance?.SetMasterVolume(v);
            UpdateLabel(LabelMasterValue, v);
        });
        SliderMusic?.onValueChanged.AddListener(v => {
            SettingsManager.Instance?.SetMusicVolume(v);
            UpdateLabel(LabelMusicValue, v);
        });
        SliderSFX?.onValueChanged.AddListener(v => {
            SettingsManager.Instance?.SetSFXVolume(v);
            UpdateLabel(LabelSFXValue, v);
        });
        SliderAmbient?.onValueChanged.AddListener(v => {
            SettingsManager.Instance?.SetAmbientVolume(v);
            UpdateLabel(LabelAmbientValue, v);
        });
        SliderUI?.onValueChanged.AddListener(v => {
            SettingsManager.Instance?.SetUIVolume(v);
            UpdateLabel(LabelUIValue, v);
        });
        ToggleMuteMaster?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetMuteMaster(v));
    }

    private void WireGameplayControls()
    {
        SliderMouseSensitivity?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetMouseSensitivity(v));
        ToggleInvertY?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetInvertY(v));
        ToggleSubtitles?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetSubtitles(v));
        DropdownLanguage?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetLanguage(v));
        ToggleUseController?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetUseController(v));
    }

    private void WireGraphicsControls()
    {
        DropdownQuality?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetQuality(v));
        DropdownResolution?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetResolution(v));
        ToggleFullscreen?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetFullscreen(v));
        ToggleVSync?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetVSync(v));
        DropdownShadows?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetShadowQuality(v));
        DropdownAntiAliasing?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetAntiAliasing(v));
    }

    // ── Footer Actions ────────────────────────────────────────────────────────
    private void OnApply()
    {
        AudioManager.Instance?.PlayUI(ClickSFX);
        SettingsManager.Instance?.SaveAllSettings();
    }

    private void OnReset()
    {
        AudioManager.Instance?.PlayUI(ClickSFX);
        SettingsManager.Instance?.ResetToDefaults();
        LoadCurrentSettings();
    }

    private void OnBack()
    {
        AudioManager.Instance?.PlayUI(ClickSFX);
        SettingsManager.Instance?.SaveAllSettings();
        Close();
    }

    private void UpdateLabel(TextMeshProUGUI label, float value)
    {
        if (label) label.text = Mathf.RoundToInt(value * 100f) + "%";
    }
}