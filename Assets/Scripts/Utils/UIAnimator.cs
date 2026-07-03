using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UIAnimator - Helper component for smooth UI panel transitions.
/// Attach to any UI panel root. Uses a CanvasGroup for fade.
/// Provides Show/Hide with fade, scale, and slide animations.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class UIAnimator : MonoBehaviour
{
    public enum AnimationType { Fade, ScaleUp, SlideFromBottom, SlideFromTop, SlideFromLeft, SlideFromRight }

    [Header("Animation Settings")]
    public AnimationType ShowAnimation  = AnimationType.Fade;
    public AnimationType HideAnimation  = AnimationType.Fade;
    public float         Duration       = 0.3f;
    public AnimationCurve EaseCurve     = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Slide Settings")]
    [Tooltip("Distance in pixels for slide animations.")]
    public float SlideDistance = 80f;

    private CanvasGroup   _cg;
    private RectTransform _rt;
    private Vector2       _originalPosition;
    private Coroutine     _animCoroutine;
    private bool          _initialized;

    void Awake() => EnsureInit();

    /// <summary>
    /// Safe to call from any other script's Awake/Start regardless of
    /// Script Execution Order — initializes once and caches references.
    /// </summary>
    private void EnsureInit()
    {
        if (_initialized) return;
        _initialized = true;
        _cg = GetComponent<CanvasGroup>();
        if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
        _rt = GetComponent<RectTransform>();
        _originalPosition = _rt.anchoredPosition;
    }

    // ── Public API ────────────────────────────────────────────────────────────
    public void ShowImmediate()
    {
        EnsureInit();
        StopAnim();
        _cg.alpha            = 1f;
        _cg.interactable     = true;
        _cg.blocksRaycasts   = true;
        _rt.anchoredPosition = _originalPosition;
        _rt.localScale       = Vector3.one;
        gameObject.SetActive(true);
    }

    public void HideImmediate()
    {
        EnsureInit();
        StopAnim();
        _cg.alpha          = 0f;
        _cg.interactable   = false;
        _cg.blocksRaycasts = false;
        gameObject.SetActive(false);
    }

    public void Show(System.Action onComplete = null)
    {
        EnsureInit();

        // Aktifkan dulu sebelum StartCoroutine
        // Coroutine tidak bisa jalan di inactive GameObject
        gameObject.SetActive(true);

        _cg.interactable   = false;
        _cg.blocksRaycasts = false;
        StopAnim();

        _animCoroutine = StartCoroutine(AnimateIn(() =>
        {
            _cg.interactable   = true;
            _cg.blocksRaycasts = true;
            onComplete?.Invoke();
        }));
    }

    public void Hide(System.Action onComplete = null)
    {
        EnsureInit();
        _cg.interactable   = false;
        _cg.blocksRaycasts = false;
        StopAnim();

        // Kalau GameObject sudah inactive, tidak perlu animasi
        // Langsung panggil callback dan return
        if (!gameObject.activeSelf)
        {
            _cg.alpha = 0f;
            onComplete?.Invoke();
            return;
        }

        _animCoroutine = StartCoroutine(AnimateOut(() =>
        {
            gameObject.SetActive(false);
            onComplete?.Invoke();
        }));
    }

    public bool IsVisible => gameObject.activeSelf && _cg != null && _cg.alpha > 0.5f;

    // ── Animation Coroutines ──────────────────────────────────────────────────
    private IEnumerator AnimateIn(System.Action onDone)
    {
        float t = 0f;
        SetStartState(ShowAnimation, entering: true);

        while (t < Duration)
        {
            t += Time.unscaledDeltaTime;
            float n = EaseCurve.Evaluate(Mathf.Clamp01(t / Duration));
            ApplyState(ShowAnimation, n, entering: true);
            yield return null;
        }
        ApplyState(ShowAnimation, 1f, entering: true);
        onDone?.Invoke();
    }

    private IEnumerator AnimateOut(System.Action onDone)
    {
        float t = 0f;
        while (t < Duration)
        {
            t += Time.unscaledDeltaTime;
            float n = EaseCurve.Evaluate(Mathf.Clamp01(t / Duration));
            ApplyState(HideAnimation, n, entering: false);
            yield return null;
        }
        ApplyState(HideAnimation, 1f, entering: false);
        onDone?.Invoke();
    }

    private void SetStartState(AnimationType anim, bool entering)
    {
        _rt.anchoredPosition = _originalPosition;
        _rt.localScale       = Vector3.one;
        _cg.alpha            = entering ? 0f : 1f;

        if (!entering) return;
        switch (anim)
        {
            case AnimationType.ScaleUp:
                _rt.localScale = Vector3.one * 0.8f;
                break;
            case AnimationType.SlideFromBottom:
                _rt.anchoredPosition = _originalPosition + Vector2.down * SlideDistance;
                break;
            case AnimationType.SlideFromTop:
                _rt.anchoredPosition = _originalPosition + Vector2.up * SlideDistance;
                break;
            case AnimationType.SlideFromLeft:
                _rt.anchoredPosition = _originalPosition + Vector2.left * SlideDistance;
                break;
            case AnimationType.SlideFromRight:
                _rt.anchoredPosition = _originalPosition + Vector2.right * SlideDistance;
                break;
        }
    }

    private void ApplyState(AnimationType anim, float n, bool entering)
    {
        float alpha = entering ? n : 1f - n;
        _cg.alpha = alpha;

        switch (anim)
        {
            case AnimationType.Fade:
                break;
            case AnimationType.ScaleUp:
                float scale = entering ? Mathf.Lerp(0.8f, 1f, n) : Mathf.Lerp(1f, 0.8f, n);
                _rt.localScale = Vector3.one * scale;
                break;
            case AnimationType.SlideFromBottom:
                Vector2 startB = entering ? _originalPosition + Vector2.down * SlideDistance : _originalPosition;
                Vector2 endB   = entering ? _originalPosition : _originalPosition + Vector2.down * SlideDistance;
                _rt.anchoredPosition = Vector2.Lerp(startB, endB, n);
                break;
            case AnimationType.SlideFromTop:
                Vector2 startT = entering ? _originalPosition + Vector2.up * SlideDistance : _originalPosition;
                Vector2 endT   = entering ? _originalPosition : _originalPosition + Vector2.up * SlideDistance;
                _rt.anchoredPosition = Vector2.Lerp(startT, endT, n);
                break;
            case AnimationType.SlideFromLeft:
                Vector2 startL = entering ? _originalPosition + Vector2.left * SlideDistance : _originalPosition;
                Vector2 endL   = entering ? _originalPosition : _originalPosition + Vector2.left * SlideDistance;
                _rt.anchoredPosition = Vector2.Lerp(startL, endL, n);
                break;
            case AnimationType.SlideFromRight:
                Vector2 startR = entering ? _originalPosition + Vector2.right * SlideDistance : _originalPosition;
                Vector2 endR   = entering ? _originalPosition : _originalPosition + Vector2.right * SlideDistance;
                _rt.anchoredPosition = Vector2.Lerp(startR, endR, n);
                break;
        }
    }

    private void StopAnim()
    {
        if (_animCoroutine != null)
        {
            StopCoroutine(_animCoroutine);
            _animCoroutine = null;
        }
    }
}