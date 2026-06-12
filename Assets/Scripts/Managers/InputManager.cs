using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// InputManager - Central rebindable input system.
/// Stores key bindings in PlayerPrefs. All game systems read input from here.
///
/// USAGE:
///   InputManager.Instance.GetKeyDown(GameAction.Jump)
///   InputManager.Instance.GetKey(GameAction.Sprint)
/// </summary>
public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }

    public enum GameAction
    {
        MoveForward,
        MoveBackward,
        MoveLeft,
        MoveRight,
        Jump,
        Sprint,
        Crouch,
        Interact,
        Pause,
        ToggleFlashlight,
    }

    private static readonly Dictionary<GameAction, KeyCode> _defaults = new Dictionary<GameAction, KeyCode>
    {
        { GameAction.MoveForward,      KeyCode.W          },
        { GameAction.MoveBackward,     KeyCode.S          },
        { GameAction.MoveLeft,         KeyCode.A          },
        { GameAction.MoveRight,        KeyCode.D          },
        { GameAction.Jump,             KeyCode.Space      },
        { GameAction.Sprint,           KeyCode.LeftShift  },
        { GameAction.Crouch,           KeyCode.LeftControl},
        { GameAction.Interact,         KeyCode.E          },
        { GameAction.Pause,            KeyCode.Escape     },
        { GameAction.ToggleFlashlight, KeyCode.F          },
    };

    private Dictionary<GameAction, KeyCode> _bindings = new Dictionary<GameAction, KeyCode>();
    public static event System.Action OnBindingsChanged;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadBindings();
    }

    public void LoadBindings()
    {
        _bindings.Clear();
        foreach (var pair in _defaults)
        {
            string pref = $"Key_{pair.Key}";
            int saved   = PlayerPrefs.GetInt(pref, (int)pair.Value);
            _bindings[pair.Key] = (KeyCode)saved;
        }
    }

    public void SaveBindings()
    {
        foreach (var pair in _bindings)
            PlayerPrefs.SetInt($"Key_{pair.Key}", (int)pair.Value);
        PlayerPrefs.Save();
        OnBindingsChanged?.Invoke();
    }

    public void ResetBindings()
    {
        foreach (var pair in _defaults)
            _bindings[pair.Key] = pair.Value;
        SaveBindings();
    }

    public void SetBinding(GameAction action, KeyCode key)
    {
        var current = new Dictionary<GameAction, KeyCode>(_bindings);
        foreach (var pair in current)
        {
            if (pair.Value == key && pair.Key != action)
                _bindings[pair.Key] = _bindings[action];
        }
        _bindings[action] = key;
    }

    public KeyCode GetBinding(GameAction action)
    {
        return _bindings.TryGetValue(action, out var key) ? key : _defaults[action];
    }

    public string GetBindingName(GameAction action) => GetBinding(action).ToString();

    public bool GetKeyDown(GameAction action) => Input.GetKeyDown(GetBinding(action));
    public bool GetKey(GameAction action)     => Input.GetKey(GetBinding(action));
    public bool GetKeyUp(GameAction action)   => Input.GetKeyUp(GetBinding(action));

    public float GetMoveX()
    {
        float v = 0f;
        if (GetKey(GameAction.MoveRight))    v += 1f;
        if (GetKey(GameAction.MoveLeft))     v -= 1f;
        return v;
    }

    public float GetMoveY()
    {
        float v = 0f;
        if (GetKey(GameAction.MoveForward))  v += 1f;
        if (GetKey(GameAction.MoveBackward)) v -= 1f;
        return v;
    }

    public static string GetActionLabel(GameAction action)
    {
        switch (action)
        {
            case GameAction.MoveForward:      return "Move Forward";
            case GameAction.MoveBackward:     return "Move Backward";
            case GameAction.MoveLeft:         return "Move Left";
            case GameAction.MoveRight:        return "Move Right";
            case GameAction.Jump:             return "Jump";
            case GameAction.Sprint:           return "Sprint";
            case GameAction.Crouch:           return "Crouch";
            case GameAction.Interact:         return "Interact";
            case GameAction.Pause:            return "Pause";
            case GameAction.ToggleFlashlight: return "Flashlight";
            default:                          return action.ToString();
        }
    }

    public static Dictionary<GameAction, KeyCode> GetDefaults() => _defaults;
}
