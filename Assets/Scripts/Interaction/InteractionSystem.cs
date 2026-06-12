using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// InteractionSystem - Raycasts from camera to detect and interact with objects.
/// Shows a UI prompt when hovering over interactables.
///
/// HIERARCHY (attach to Player or Camera):
///   Player
///   └── CameraRoot
///       └── MainCamera [InteractionSystem here]
///
/// UI HIERARCHY (in Canvas):
///   InteractPrompt [CanvasGroup]
///   └── PromptBG [Image]
///       └── KeyText [TextMeshPro — e.g. "[E]"]
///       └── LabelText [TextMeshPro — e.g. "Open Door"]
///   Crosshair [Image]
/// </summary>
public class InteractionSystem : MonoBehaviour
{
    [Header("Raycast Settings")]
    public float RayDistance    = 2.8f;
    public float RayRadius      = 0.12f;
    public LayerMask InteractLayer;

    [Header("UI References")]
    public CanvasGroup      PromptGroup;
    public TextMeshProUGUI  PromptKeyText;
    public TextMeshProUGUI  PromptLabelText;
    public Image            CrosshairImage;

    [Header("Prompt Animation")]
    public float PromptFadeSpeed = 8f;
    private float _promptTargetAlpha = 0f;

    [Header("Crosshair Colors")]
    public Color CrosshairNormal    = new Color(1,1,1,0.8f);
    public Color CrosshairHover     = new Color(1,1,0.3f,1f);

    private Camera              _cam;
    private InteractableObject  _currentTarget;
    private InteractableObject  _lastTarget;

    void Awake()
    {
        _cam = GetComponent<Camera>();
        if (_cam == null) _cam = Camera.main;
        if (PromptGroup) PromptGroup.alpha = 0f;
    }

    void Update()
    {
        if (GameManager.Instance?.CurrentState == GameManager.GameState.Paused) return;

        DoRaycast();
        HandleInput();
        AnimatePrompt();
    }

    // ── Raycast ───────────────────────────────────────────────────────────────
    private void DoRaycast()
    {
        Ray ray = new Ray(_cam.transform.position, _cam.transform.forward);
        bool hit = Physics.SphereCast(ray, RayRadius, out RaycastHit hitInfo,
                                      RayDistance, InteractLayer,
                                      QueryTriggerInteraction.Collide);

        InteractableObject target = null;
        if (hit) target = hitInfo.collider.GetComponentInParent<InteractableObject>();

        // Changed target
        if (target != _currentTarget)
        {
            _lastTarget?.OnHoverExit();
            _currentTarget = target;
            _currentTarget?.OnHoverEnter();
        }

        _lastTarget = target;

        if (_currentTarget != null && _currentTarget.IsInteractable)
        {
            // Update prompt text
            if (PromptKeyText)   PromptKeyText.text   = InputManager.Instance != null
                ? $"[{InputManager.Instance.GetBindingName(InputManager.GameAction.Interact)}]"
                : "[E]";
            if (PromptLabelText) PromptLabelText.text  = _currentTarget.InteractLabel;

            _promptTargetAlpha = 1f;
            if (CrosshairImage) CrosshairImage.color = CrosshairHover;
        }
        else
        {
            _promptTargetAlpha = 0f;
            if (CrosshairImage) CrosshairImage.color = CrosshairNormal;
        }
    }

    // ── Input ─────────────────────────────────────────────────────────────────
    private void HandleInput()
    {
        if (_currentTarget == null || !_currentTarget.IsInteractable) return;

        bool interact = InputManager.Instance != null
            ? InputManager.Instance.GetKeyDown(InputManager.GameAction.Interact)
            : Input.GetKeyDown(KeyCode.E);

        if (interact)
            _currentTarget.Interact(gameObject);
    }

    // ── Fade prompt ───────────────────────────────────────────────────────────
    private void AnimatePrompt()
    {
        if (PromptGroup == null) return;
        PromptGroup.alpha = Mathf.Lerp(PromptGroup.alpha, _promptTargetAlpha,
                                        PromptFadeSpeed * Time.deltaTime);
    }
}
