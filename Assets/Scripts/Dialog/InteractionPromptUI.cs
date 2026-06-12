using UnityEngine;
using TMPro;

/// <summary>
/// InteractionPromptUI - Singleton prompt kecil untuk DialogZone RequireButtonPress.
/// Attach ke Canvas. Berbeda dari InteractionSystem (yang pakai raycast).
/// </summary>
public class InteractionPromptUI : MonoBehaviour
{
    public static InteractionPromptUI Instance { get; private set; }

    public CanvasGroup         PromptGroup;
    public TextMeshProUGUI     PromptText;
    public float               FadeSpeed = 8f;

    private float _targetAlpha = 0f;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (PromptGroup) PromptGroup.alpha = 0f;
    }

    void Update()
    {
        if (PromptGroup)
            PromptGroup.alpha = Mathf.Lerp(PromptGroup.alpha, _targetAlpha,
                                            FadeSpeed * Time.deltaTime);
    }

    public void ShowPrompt(string label)
    {
        string key = InputManager.Instance != null
            ? InputManager.Instance.GetBindingName(InputManager.GameAction.Interact)
            : "E";
        if (PromptText) PromptText.text = $"[{key}] {label}";
        _targetAlpha = 1f;
    }

    public void HidePrompt() => _targetAlpha = 0f;
}
