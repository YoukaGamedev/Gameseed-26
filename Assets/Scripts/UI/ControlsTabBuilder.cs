using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// ControlsTabBuilder - Spawn semua row KeyBindingUI secara otomatis
/// di dalam Controls Tab berdasarkan semua GameAction yang ada.
///
/// HIERARCHY:
///   ControlsTab [GameObject]
///   └── ScrollRect
///       └── Viewport
///           └── ContentRoot [VerticalLayoutGroup] ← assign ke BindingContainer
///   └── BtnResetControls [Button]
///
/// ATTACH: Pada ControlsTab GameObject
/// </summary>
public class ControlsTabBuilder : MonoBehaviour
{
    [Header("References")]
    public Transform         BindingContainer;
    public KeyBindingUI      RowPrefab;
    public Button            BtnResetControls;

    [Header("Optional Toggle")]
    public Toggle ToggleUseController;

    private List<KeyBindingUI> _rows = new List<KeyBindingUI>();
    private bool _built = false;

    void OnEnable()
    {
        // Rebuild every time tab is shown to refresh key names
        BuildRows();
    }

    public void BuildRows()
    {
        if (BindingContainer == null || RowPrefab == null) return;

        // Clear old rows
        foreach (Transform child in BindingContainer)
            Destroy(child.gameObject);
        _rows.Clear();

        // Spawn one row per action
        foreach (InputManager.GameAction action in
                 System.Enum.GetValues(typeof(InputManager.GameAction)))
        {
            var row = Instantiate(RowPrefab, BindingContainer);
            row.Setup(action);
            _rows.Add(row);
        }

        _built = true;

        BtnResetControls?.onClick.RemoveAllListeners();
        BtnResetControls?.onClick.AddListener(OnResetControls);

        ToggleUseController?.onValueChanged.AddListener(v =>
            SettingsManager.Instance?.SetUseController(v));

        if (SettingsManager.Instance != null && ToggleUseController != null)
            ToggleUseController.SetIsOnWithoutNotify(SettingsManager.Instance.UseController);
    }

    private void OnResetControls()
    {
        InputManager.Instance?.ResetBindings();
        foreach (var row in _rows)
            row.RefreshKeyDisplay();
    }

    public void RefreshAll()
    {
        foreach (var row in _rows)
            row.RefreshKeyDisplay();
    }
}
