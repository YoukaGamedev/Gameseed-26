using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// InteractionPromptUI - UI crosshair + prompt teks saat player
/// mengarahkan pandangan ke objek interactable.
///
/// HIERARCHY:
///   InteractionPromptRoot [CanvasGroup]
///   └── CrosshairDot [Image] (selalu tampil)
///   └── PromptPanel [GameObject] (hanya tampil saat ada target)
///       └── KeyIcon [Image] (ikon tombol E)
///       └── PromptText [TextMeshPro] ("Baca surat")
///   └── InteractIndicator [Image] (ring/outline animasi)
/// </summary>
public class InteractionCrosshairUI : MonoBehaviour
{
    [Header("UI References")]
    public CanvasGroup PromptGroup;
    public TextMeshProUGUI PromptText;
    public GameObject  PromptPanel;
    public Image       CrosshairDot;
    public Image       InteractRing;   // Animasi ring saat ada target

    [Header("Animation")]
    public float FadeSpeed    = 8f;
    public float RingPulseSpeed = 2f;
    public float RingMinAlpha  = 0.3f;
    public float RingMaxAlpha  = 0.9f;

    [Header("Crosshair Colors")]
    public Color ColorNormal   = new Color(1f, 1f, 1f, 0.8f);
    public Color ColorTarget   = new Color(1f, 0.9f, 0.2f, 1f);

    private bool   _isShowing  = false;
    private float  _targetAlpha = 0f;
    private Coroutine _fadeRoutine;

    void Awake()
    {
        if (PromptGroup != null) PromptGroup.alpha = 0f;
        if (PromptPanel != null) PromptPanel.SetActive(false);
        if (InteractRing != null) InteractRing.gameObject.SetActive(false);
    }

    void Update()
    {
        // Smooth fade
        if (PromptGroup != null)
            PromptGroup.alpha = Mathf.MoveTowards(PromptGroup.alpha, _targetAlpha,
                                                  FadeSpeed * Time.deltaTime);

        // Ring pulse animation
        if (InteractRing != null && InteractRing.gameObject.activeSelf)
        {
            float a = Mathf.Lerp(RingMinAlpha, RingMaxAlpha,
                      (Mathf.Sin(Time.time * RingPulseSpeed * Mathf.PI * 2f) + 1f) * 0.5f);
            var c = InteractRing.color;
            InteractRing.color = new Color(c.r, c.g, c.b, a);
        }
    }

    public void Show(string promptText)
    {
        _isShowing    = true;
        _targetAlpha  = 1f;

        if (PromptText  != null) PromptText.text = promptText;
        if (PromptPanel != null) PromptPanel.SetActive(true);
        if (CrosshairDot != null) CrosshairDot.color = ColorTarget;
        if (InteractRing != null) InteractRing.gameObject.SetActive(true);
    }

    public void Hide()
    {
        _isShowing   = false;
        _targetAlpha = 0f;

        if (PromptPanel  != null) PromptPanel.SetActive(false);
        if (CrosshairDot != null) CrosshairDot.color = ColorNormal;
        if (InteractRing != null) InteractRing.gameObject.SetActive(false);
    }
}