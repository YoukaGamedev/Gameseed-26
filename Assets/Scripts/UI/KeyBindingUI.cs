using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// KeyBindingUI - Satu row key binding di Controls tab.
/// Prefab ini di-spawn otomatis oleh ControlsTabBuilder untuk setiap GameAction.
///
/// PREFAB HIERARCHY:
///   KeyBindingRow [KeyBindingUI]
///   └── ActionLabel [TextMeshPro — nama aksi, e.g. "Jump"]
///   └── KeyButton [Button]
///       └── KeyText [TextMeshPro — nama key, e.g. "Space"]
/// </summary>
public class KeyBindingUI : MonoBehaviour
{
    [Header("References")]
    public TextMeshProUGUI ActionLabel;
    public Button          KeyButton;
    public TextMeshProUGUI KeyText;
    public Image           KeyButtonImage;

    [Header("Colors")]
    public Color NormalColor  = new Color(0.2f, 0.2f, 0.2f);
    public Color ListeningColor = new Color(0.4f, 0.3f, 0.0f);
    public Color ConflictColor  = new Color(0.5f, 0.1f, 0.1f);

    private InputManager.GameAction _action;
    private bool                    _isListening = false;

    public static KeyBindingUI CurrentlyListening { get; private set; }

    // ── Setup ──────────────────────────────────────────────────────────────────
    public void Setup(InputManager.GameAction action)
    {
        _action = action;
        if (ActionLabel) ActionLabel.text = InputManager.GetActionLabel(action);
        RefreshKeyDisplay();
        KeyButton?.onClick.AddListener(StartListening);
    }

    public void RefreshKeyDisplay()
    {
        if (InputManager.Instance == null) return;
        string keyName = InputManager.Instance.GetBindingName(_action);
        if (KeyText) KeyText.text = FormatKeyName(keyName);
        SetButtonColor(NormalColor);
    }

    // ── Listening for new key ─────────────────────────────────────────────────
    private void StartListening()
    {
        if (_isListening) return;

        // Cancel previous listener
        if (CurrentlyListening != null && CurrentlyListening != this)
            CurrentlyListening.StopListening();

        _isListening       = true;
        CurrentlyListening = this;
        if (KeyText) KeyText.text = "...";
        SetButtonColor(ListeningColor);
    }

    private void StopListening()
    {
        _isListening       = false;
        CurrentlyListening = null;
        RefreshKeyDisplay();
    }

    void Update()
    {
        if (!_isListening) return;

        // Cancel with Escape
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            StopListening();
            return;
        }

        // Detect any key press
        foreach (KeyCode kc in System.Enum.GetValues(typeof(KeyCode)))
        {
            if (kc == KeyCode.None || kc == KeyCode.Mouse0) continue;
            if (Input.GetKeyDown(kc))
            {
                ApplyNewKey(kc);
                return;
            }
        }
    }

    private void ApplyNewKey(KeyCode key)
    {
        InputManager.Instance?.SetBinding(_action, key);
        _isListening       = false;
        CurrentlyListening = null;
        RefreshKeyDisplay();
    }

    private void SetButtonColor(Color c)
    {
        if (KeyButtonImage) KeyButtonImage.color = c;
    }

    private string FormatKeyName(string raw)
    {
        // Make common key names more readable
        return raw switch
        {
            "LeftShift"   => "L.Shift",
            "RightShift"  => "R.Shift",
            "LeftControl" => "L.Ctrl",
            "RightControl"=> "R.Ctrl",
            "LeftAlt"     => "L.Alt",
            "RightAlt"    => "R.Alt",
            "Alpha0"      => "0",
            "Alpha1"      => "1",
            "Alpha2"      => "2",
            "Alpha3"      => "3",
            "Alpha4"      => "4",
            "Alpha5"      => "5",
            "Alpha6"      => "6",
            "Alpha7"      => "7",
            "Alpha8"      => "8",
            "Alpha9"      => "9",
            _             => raw
        };
    }
}
