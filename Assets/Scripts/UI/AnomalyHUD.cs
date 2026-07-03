using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// AnomalyHUD - UI indicator saat anomali mendekat / mengejar.
///
/// HIERARCHY (Canvas):
///   AnomalyHUD
///   └── DangerVignette [Image fullscreen, warna merah, alpha 0 normalnya]
///   └── DangerText [TextMeshPro: "BAHAYA!"]
///   └── ProximityIndicator [Image: arah datangnya anomali]
/// </summary>
public class AnomalyHUD : MonoBehaviour
{
    [Header("UI References")]
    public Image           DangerVignette;
    public TextMeshProUGUI DangerText;
    public CanvasGroup     DangerGroup;

    [Header("Proximity")]
    [Tooltip("Makin dekat anomali makin kuat vignette merah.")]
    public float MaxDangerDistance  = 15f;
    public float PulseSpeed         = 2f;

    [Header("Colors")]
    public Color VignetteColor      = new Color(1f, 0f, 0f, 0f);
    public float MaxVignetteAlpha   = 0.5f;

    [Header("Audio")]
    public AudioClip HeartbeatSFX;
    public float     HeartbeatMinInterval = 0.3f;
    public float     HeartbeatMaxInterval = 1.5f;

    private float _heartbeatTimer = 0f;
    private float _heartbeatInterval;

    void Awake()
    {
        SetVignetteAlpha(0f);
        if (DangerText)  DangerText.alpha = 0f;
        if (DangerGroup) DangerGroup.alpha = 0f;
    }

    void OnEnable()
    {
        AnomalyAI.OnAnomalySpotted += OnSpotted;
        AnomalyAI.OnAnomalyLost    += OnLost;
    }

    void OnDisable()
    {
        AnomalyAI.OnAnomalySpotted -= OnSpotted;
        AnomalyAI.OnAnomalyLost    -= OnLost;
    }

    void Update()
    {
        if (AnomalyAI.Instance == null) return;

        float dist = Vector3.Distance(
            AnomalyAI.Instance.transform.position,
            FirstPersonController.Instance != null
                ? FirstPersonController.Instance.transform.position
                : Vector3.zero);

        // Intensity: 0 saat jauh, 1 saat sangat dekat
        float intensity = Mathf.Clamp01(1f - dist / MaxDangerDistance);

        // Pulse saat chase
        float pulse = AnomalyAI.Instance.IsChasing
            ? 0.5f + 0.5f * Mathf.Sin(Time.time * PulseSpeed * Mathf.PI)
            : intensity;

        SetVignetteAlpha(pulse * MaxVignetteAlpha);

        // Danger text
        if (DangerText)
            DangerText.alpha = AnomalyAI.Instance.IsChasing ? pulse : 0f;

        // Heartbeat SFX
        if (AnomalyAI.Instance.IsChasing && HeartbeatSFX != null)
        {
            _heartbeatTimer -= Time.deltaTime;
            if (_heartbeatTimer <= 0f)
            {
                _heartbeatInterval = Mathf.Lerp(
                    HeartbeatMaxInterval, HeartbeatMinInterval, intensity);
                _heartbeatTimer = _heartbeatInterval;
                AudioManager.Instance?.PlaySFX(HeartbeatSFX, intensity * 0.8f);
            }
        }
    }

    private void SetVignetteAlpha(float a)
    {
        if (DangerVignette == null) return;
        var c = VignetteColor;
        c.a = a;
        DangerVignette.color = c;
    }

    private void OnSpotted()
    {
        if (DangerText) StartCoroutine(FlashText("BAHAYA!", 0.5f));
    }

    private void OnLost()
    {
        if (DangerText) StartCoroutine(FlashText("Aman...", 0.3f));
    }

    private IEnumerator FlashText(string msg, float duration)
    {
        if (DangerText == null) yield break;
        DangerText.text  = msg;
        DangerText.alpha = 1f;
        yield return new WaitForSeconds(duration);
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            DangerText.alpha = Mathf.Lerp(1f, 0f, t / 0.5f);
            yield return null;
        }
    }
}