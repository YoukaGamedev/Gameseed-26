using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// SettingsUI - Fixed version:
/// - Hapus BtnClose
/// - Language hanya Indonesia & English, langsung apply teks UI
/// - Resolution, Shadows, AA, FPS apply saat dropdown berubah (real-time)
/// - Toggle Use Controller hanya label info (no real controller support)
/// - Subtitle toggle langsung apply ke DialogManager
/// </summary>
[RequireComponent(typeof(UIAnimator))]
public class SettingsUI : MonoBehaviour
{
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

    [Header("Footer — hapus BtnClose dari scene")]
    public Button BtnApply;
    public Button BtnReset;
    public Button BtnBack;
    // BtnClose DIHAPUS

    // ── Gameplay ──────────────────────────────────────────────────────────────
    [Header("Gameplay Tab")]
    public Slider          SliderMouseSensitivity;
    public TextMeshProUGUI LabelSensValue;
    public Toggle          ToggleInvertY;
    public TMP_Dropdown    DropdownLanguage;
    public Toggle          ToggleSubtitles;
    [Tooltip("Hanya informasi — menampilkan hint controller. Tidak mengubah input system.")]
    public Toggle          ToggleUseController;

    // ── Controls ──────────────────────────────────────────────────────────────
    [Header("Controls Tab")]
    public ControlsTabBuilder ControlsBuilder;

    // ── Graphics ──────────────────────────────────────────────────────────────
    [Header("Graphics Tab")]
    [Tooltip("Dropdown diisi otomatis dari Project Settings → Quality names")]
    public TMP_Dropdown DropdownQuality;
    public TMP_Dropdown DropdownResolution;
    public Toggle       ToggleFullscreen;
    public Toggle       ToggleVSync;
    public TMP_Dropdown DropdownFPS;
    // DropdownShadows & DropdownAntiAliasing DIHAPUS — dikontrol URP Asset per Quality Level
    // Hapus kedua GameObject ini dari scene Settings panel

    // ── Audio ─────────────────────────────────────────────────────────────────
    [Header("Audio Tab")]
    public Slider          SliderMaster;
    public Slider          SliderMusic;
    public Slider          SliderSFX;
    public Slider          SliderAmbient;
    public Slider          SliderUI;
    public Toggle          ToggleMuteMaster;
    public TextMeshProUGUI LabelMasterValue;
    public TextMeshProUGUI LabelMusicValue;
    public TextMeshProUGUI LabelSFXValue;
    public TextMeshProUGUI LabelAmbientValue;
    public TextMeshProUGUI LabelUIValue;

    [Header("Audio SFX")]
    public AudioClip ClickSFX;
    public AudioClip TabSFX;
    public AudioClip ButtonHoverSFX;  // hover sound untuk semua button di settings

    // ── Language strings (hanya ID & EN) ─────────────────────────────────────
    private static readonly string[] LANG_OPTIONS = { "Indonesia", "English" };

    // Language index: 0 = Indonesia, 1 = English
    private static readonly Dictionary<string, string[]> _uiStrings =
        new Dictionary<string, string[]>
    {
        // key → [Indonesia, English]
        { "tab_gameplay",  new[]{ "Gameplay",    "Gameplay"    } },
        { "tab_controls",  new[]{ "Kontrol",      "Controls"    } },
        { "tab_graphics",  new[]{ "Grafis",       "Graphics"    } },
        { "tab_audio",     new[]{ "Audio",        "Audio"       } },
        { "lbl_sens",      new[]{ "Sensitivitas Mouse", "Mouse Sensitivity" } },
        { "lbl_inverty",   new[]{ "Balik Sumbu Y", "Invert Y"   } },
        { "lbl_language",  new[]{ "Bahasa",       "Language"    } },
        { "lbl_subtitles", new[]{ "Subtitle",     "Subtitles"   } },
        { "lbl_controller",new[]{ "Pakai Controller (info)", "Use Controller (info)" } },
        { "lbl_quality",   new[]{ "Kualitas",     "Quality"     } },
        { "lbl_resolution",new[]{ "Resolusi",     "Resolution"  } },
        { "lbl_fullscreen",new[]{ "Layar Penuh",  "Fullscreen"  } },
        { "lbl_vsync",     new[]{ "VSync",        "VSync"       } },
        { "lbl_shadows",   new[]{ "Bayangan",     "Shadows"     } },
        { "lbl_aa",        new[]{ "Anti-Aliasing","Anti-Aliasing"} },
        { "lbl_fps",       new[]{ "Batas FPS",    "FPS Limit"   } },
        { "btn_apply",     new[]{ "Terapkan",     "Apply"       } },
        { "btn_reset",     new[]{ "Reset",        "Reset"       } },
        { "btn_back",      new[]{ "Kembali",      "Back"        } },
    };

    // Optional: assign label TextMeshPro di Inspector supaya bahasa auto-update
    [Header("Language Labels (optional, auto-update when language changes)")]
    public TextMeshProUGUI LblTabGameplay;
    public TextMeshProUGUI LblTabControls;
    public TextMeshProUGUI LblTabGraphics;
    public TextMeshProUGUI LblTabAudio;
    public TextMeshProUGUI LblApply;
    public TextMeshProUGUI LblReset;
    public TextMeshProUGUI LblBack;

    private UIAnimator    _animator;
    private System.Action _onCloseCallback;
    private bool          _initialized;
    private bool          _listenersWired;

    private readonly Color _activeColor   = Color.white;
    private readonly Color _inactiveColor = new Color(0.6f, 0.6f, 0.6f);

    // ── Init ──────────────────────────────────────────────────────────────────
    void Awake() => EnsureInit();
    void Start()  => EnsureInit();

    private void EnsureInit()
    {
        if (_initialized) return;
        _initialized = true;
        _animator = GetComponent<UIAnimator>();
        if (_animator == null) _animator = gameObject.AddComponent<UIAnimator>();
        EnsureListeners();
    }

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

        WireAudio();
        WireGameplay();
        WireGraphics();
        PopulateDropdowns();
        AddHoverSoundToAllButtons();
    }

    // ── Public API ────────────────────────────────────────────────────────────
    public void Open(System.Action onClose = null)
    {
        EnsureInit();
        _onCloseCallback = onClose;
        gameObject.SetActive(true);
        LoadFromSettings();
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

    // ── Tab Switch ────────────────────────────────────────────────────────────
    private void SwitchTab(int idx)
    {
        AudioManager.Instance?.PlayUI(TabSFX);
        var tabs = new[] { GameplayTab, ControlsTab, GraphicsTab, AudioTab };
        var btns = new[] { BtnTabGameplay, BtnTabControls, BtnTabGraphics, BtnTabAudio };

        for (int i = 0; i < tabs.Length; i++)
        {
            if (tabs[i] != null) tabs[i].SetActive(i == idx);
            if (btns[i] != null)
            {
                var img = btns[i].GetComponent<Image>();
                if (img) img.color = (i == idx) ? _activeColor : _inactiveColor;
            }
        }

        if (idx == 1 && ControlsBuilder != null)
            ControlsBuilder.BuildRows();
    }

    // ── Load Settings → UI ────────────────────────────────────────────────────
    private void LoadFromSettings()
    {
        var s = SettingsManager.Instance;
        if (s == null) return;

        SetSlider(SliderMaster,  s.MasterVolume,   LabelMasterValue);
        SetSlider(SliderMusic,   s.MusicVolume,    LabelMusicValue);
        SetSlider(SliderSFX,     s.SFXVolume,      LabelSFXValue);
        SetSlider(SliderAmbient, s.AmbientVolume,  LabelAmbientValue);
        SetSlider(SliderUI,      s.UIVolume,       LabelUIValue);
        ToggleMuteMaster?.SetIsOnWithoutNotify(s.MuteMaster);

        if (SliderMouseSensitivity)
        {
            SliderMouseSensitivity.SetValueWithoutNotify(s.MouseSensitivity);
            if (LabelSensValue) LabelSensValue.text = $"{s.MouseSensitivity:F1}x";
        }
        ToggleInvertY?.SetIsOnWithoutNotify(s.InvertY);
        ToggleSubtitles?.SetIsOnWithoutNotify(s.SubtitlesEnabled);
        ToggleUseController?.SetIsOnWithoutNotify(s.UseController);

        // Language: clamp ke 0-1 saja (ID/EN)
        int langIdx = Mathf.Clamp(s.LanguageIndex, 0, LANG_OPTIONS.Length - 1);
        DropdownLanguage?.SetValueWithoutNotify(langIdx);

        ToggleFullscreen?.SetIsOnWithoutNotify(s.IsFullscreen);
        ToggleVSync?.SetIsOnWithoutNotify(s.VSyncEnabled);
        DropdownQuality?.SetValueWithoutNotify(s.QualityLevel);
        PopulateResolutionDropdown(s.ResolutionIndex);

        // FPS dropdown index
        int[] limits = { 0, 30, 60, 90, 120, 144, 165, 240 };
        for (int i = 0; i < limits.Length; i++)
        {
            if (limits[i] == s.FPSLimit)
            { DropdownFPS?.SetValueWithoutNotify(i); break; }
        }

        ApplyLanguageToUI(langIdx);
    }

    // ── Populate Dropdowns ────────────────────────────────────────────────────
    private void PopulateDropdowns()
    {
        // Quality dropdown — nama dari Project Settings → Quality (otomatis sync)
        if (DropdownQuality != null)
        {
            DropdownQuality.ClearOptions();
            var qualityNames = new List<string>(QualitySettings.names);
            // Kalau kosong, fallback
            if (qualityNames.Count == 0)
                qualityNames = new List<string> { "Low", "Medium", "High", "Ultra" };
            DropdownQuality.AddOptions(qualityNames);
        }

        if (DropdownFPS != null)
        {
            DropdownFPS.ClearOptions();
            DropdownFPS.AddOptions(new List<string>
                { "Unlimited", "30", "60", "90", "120", "144", "165", "240" });
        }

        // Language: HANYA Indonesia & English
        if (DropdownLanguage != null)
        {
            DropdownLanguage.ClearOptions();
            DropdownLanguage.AddOptions(new List<string>(LANG_OPTIONS));
        }
    }

    private void PopulateResolutionDropdown(int currentIdx)
    {
        if (DropdownResolution == null) return;
        var res  = Screen.resolutions;
        var opts = new List<string>();
        foreach (var r in res)
            opts.Add($"{r.width} x {r.height} @ {(int)r.refreshRateRatio.value}Hz");
        DropdownResolution.ClearOptions();
        DropdownResolution.AddOptions(opts);
        DropdownResolution.SetValueWithoutNotify(Mathf.Clamp(currentIdx, 0, opts.Count - 1));
    }

    // ── Wire Listeners ────────────────────────────────────────────────────────
    private void WireAudio()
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

    private void WireGameplay()
    {
        SliderMouseSensitivity?.onValueChanged.AddListener(v => {
            SettingsManager.Instance?.SetMouseSensitivity(v);
            if (LabelSensValue) LabelSensValue.text = $"{v:F1}x";
        });
        ToggleInvertY?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetInvertY(v));

        // Subtitle — langsung apply ke DialogManager juga
        ToggleSubtitles?.onValueChanged.AddListener(v => {
            SettingsManager.Instance?.SetSubtitles(v);
            // Kalau sedang tidak dialog, sembunyikan subtitle panel seketika
            if (!v && DialogManager.Instance != null &&
                !DialogManager.Instance.IsDialogActive)
            {
                if (DialogManager.Instance.SubtitlePanel != null)
                    DialogManager.Instance.SubtitlePanel.alpha = 0f;
            }
        });

        // Language — apply langsung
        DropdownLanguage?.onValueChanged.AddListener(v => {
            int idx = Mathf.Clamp(v, 0, LANG_OPTIONS.Length - 1);
            SettingsManager.Instance?.SetLanguage(idx);
            ApplyLanguageToUI(idx);
        });

        // Controller toggle — hanya simpan preferensi, tidak mengubah input system
        ToggleUseController?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetUseController(v));
    }

    private void WireGraphics()
    {
        DropdownQuality?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetQuality(v));

        // Resolution — apply langsung saat pilih
        DropdownResolution?.onValueChanged.AddListener(v => {
            SettingsManager.Instance?.SetResolution(v);
            SettingsManager.Instance?.ApplyGraphics();   // ← langsung apply
        });

        ToggleFullscreen?.onValueChanged.AddListener(v => {
            SettingsManager.Instance?.SetFullscreen(v);
            SettingsManager.Instance?.ApplyGraphics();
        });

        ToggleVSync?.onValueChanged.AddListener(v => {
            SettingsManager.Instance?.SetVSync(v);
            SettingsManager.Instance?.ApplyGraphics();
        });

        // Shadows & AA dikontrol URP Asset — tidak ada dropdown terpisah

        // FPS — apply langsung
        DropdownFPS?.onValueChanged.AddListener(v => {
            int[] limits = { 0, 30, 60, 90, 120, 144, 165, 240 };
            int fps = v < limits.Length ? limits[v] : 0;
            SettingsManager.Instance?.SetFPSLimit(fps);  // SetFPSLimit sudah apply langsung
        });
    }

    // ── Language Apply ────────────────────────────────────────────────────────
    private void ApplyLanguageToUI(int langIdx)
    {
        langIdx = Mathf.Clamp(langIdx, 0, 1);

        // Update tab button labels kalau field di-assign
        SetLabelText(LblTabGameplay, "tab_gameplay", langIdx);
        SetLabelText(LblTabControls, "tab_controls", langIdx);
        SetLabelText(LblTabGraphics, "tab_graphics", langIdx);
        SetLabelText(LblTabAudio,    "tab_audio",    langIdx);
        SetLabelText(LblApply,       "btn_apply",    langIdx);
        SetLabelText(LblReset,       "btn_reset",    langIdx);
        SetLabelText(LblBack,        "btn_back",     langIdx);
    }

    private void SetLabelText(TextMeshProUGUI lbl, string key, int langIdx)
    {
        if (lbl == null) return;
        if (_uiStrings.TryGetValue(key, out var arr) && langIdx < arr.Length)
            lbl.text = arr[langIdx];
    }

    // ── Footer ────────────────────────────────────────────────────────────────
    private void OnApply()
    {
        AudioManager.Instance?.PlayUI(ClickSFX);
        SettingsManager.Instance?.SaveAllSettings();
        SettingsManager.Instance?.ApplyAllSettings();
    }

    private void OnReset()
    {
        AudioManager.Instance?.PlayUI(ClickSFX);
        SettingsManager.Instance?.ResetToDefaults();
        LoadFromSettings();
        ControlsBuilder?.RefreshAll();
    }

    private void OnBack()
    {
        AudioManager.Instance?.PlayUI(ClickSFX);
        SettingsManager.Instance?.SaveAllSettings();
        Close();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private void SetSlider(Slider s, float val, TextMeshProUGUI lbl)
    {
        if (s == null) return;
        s.SetValueWithoutNotify(val);
        UpdateLabel(lbl, val);
    }

    private void UpdateLabel(TextMeshProUGUI lbl, float v)
    {
        if (lbl) lbl.text = Mathf.RoundToInt(v * 100f) + "%";
    }

    // ── Hover Sound Helper ────────────────────────────────────────────────────
    /// <summary>
    /// Tambahkan hover sound ke button apapun di Settings panel.
    /// Dipanggil sekali di EnsureListeners.
    /// </summary>
    private void AddHoverSound(Button btn)
    {
        if (btn == null || ButtonHoverSFX == null) return;

        var trigger = btn.gameObject.GetComponent<EventTrigger>();
        if (trigger == null) trigger = btn.gameObject.AddComponent<EventTrigger>();

        // Cegah duplicate
        trigger.triggers.RemoveAll(e => e.eventID == EventTriggerType.PointerEnter);

        var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entry.callback.AddListener(_ =>
        {
            if (btn.interactable)
                AudioManager.Instance?.PlayUI(ButtonHoverSFX);
        });
        trigger.triggers.Add(entry);
    }

    private void AddHoverSoundToAllButtons()
    {
        // Tab buttons
        AddHoverSound(BtnTabGameplay);
        AddHoverSound(BtnTabControls);
        AddHoverSound(BtnTabGraphics);
        AddHoverSound(BtnTabAudio);
        // Footer
        AddHoverSound(BtnApply);
        AddHoverSound(BtnReset);
        AddHoverSound(BtnBack);
    }
}