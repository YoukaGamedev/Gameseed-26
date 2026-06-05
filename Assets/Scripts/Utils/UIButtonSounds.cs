using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// UIButtonSounds - Add to any Button to give it click and hover audio.
/// Reads from AudioManager.Instance automatically.
/// Supports per-button overrides or falls back to global clips.
/// </summary>
[RequireComponent(typeof(Button))]
public class UIButtonSounds : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    [Tooltip("Override click sound for this button. Leave null to use global.")]
    public AudioClip ClickOverride;
    [Tooltip("Override hover sound for this button. Leave null to use global.")]
    public AudioClip HoverOverride;

    [Header("Global Fallback Clips")]
    [Tooltip("Assign global click/hover clips here if not using AudioManager injection.")]
    public AudioClip GlobalClickClip;
    public AudioClip GlobalHoverClip;

    [Range(0.1f, 2f)] public float ClickVolume = 1f;
    [Range(0.1f, 2f)] public float HoverVolume = 0.7f;

    private Button _button;

    void Awake() => _button = GetComponent<Button>();

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_button == null || !_button.interactable) return;
        var clip = HoverOverride != null ? HoverOverride : GlobalHoverClip;
        if (clip) AudioManager.Instance?.PlayUI(clip, HoverVolume);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_button == null || !_button.interactable) return;
        var clip = ClickOverride != null ? ClickOverride : GlobalClickClip;
        if (clip) AudioManager.Instance?.PlayUI(clip, ClickVolume);
    }
}
