using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// CreditsUI - Auto-scrolling credits screen.
/// Can be used as overlay panel OR a standalone scene.
/// </summary>
[RequireComponent(typeof(UIAnimator))]
public class CreditsUI : MonoBehaviour
{
    [System.Serializable]
    public class CreditsSection
    {
        public string SectionTitle;
        [TextArea] public string[] Names;
    }

    [Header("Credits Content")]
    public CreditsSection[] Sections;

    [Header("Scroll Settings")]
    public float ScrollSpeed    = 60f;
    public float StartDelay     = 1.5f;
    public float BottomPadding  = 300f;
    public bool  AllowManualScroll = true;

    [Header("Text Prefabs / Templates")]
    public TextMeshProUGUI SectionTitlePrefab;
    public TextMeshProUGUI NamePrefab;

    [Header("UI References")]
    public RectTransform ContentRoot;
    public Button        BtnBack;

    [Header("Audio")]
    public AudioClip CreditsMusic;
    public AudioClip ClickSFX;

    private UIAnimator    _animator;
    private System.Action _onCloseCallback;
    private Coroutine     _scrollCoroutine;
    private bool          _initialized;
    private bool          _listenersWired;

    // ── Init ──────────────────────────────────────────────────────────────────
    void Awake() => EnsureInit();
    void Start() => EnsureInit();

    private void EnsureInit()
    {
        if (_initialized) return;
        _initialized = true;

        _animator = GetComponent<UIAnimator>();
        if (_animator == null)
            _animator = gameObject.AddComponent<UIAnimator>();

        if (!_listenersWired)
        {
            _listenersWired = true;
            BtnBack?.onClick.AddListener(OnBackClicked);
        }
    }

    // ── Public API ────────────────────────────────────────────────────────────
    public void Open(System.Action onClose = null)
    {
        EnsureInit();
        _onCloseCallback = onClose;
        gameObject.SetActive(true);
        BuildCreditsContent();
        _animator.Show(() =>
        {
            if (CreditsMusic)
                AudioManager.Instance?.PlayMusic(CreditsMusic);
            _scrollCoroutine = StartCoroutine(AutoScroll());
        });
    }

    public void Close()
    {
        EnsureInit();
        if (_scrollCoroutine != null) { StopCoroutine(_scrollCoroutine); _scrollCoroutine = null; }
        _animator.Hide(() =>
        {
            gameObject.SetActive(false);
            _onCloseCallback?.Invoke();
        });
    }

    // ── Build Credits Content Dynamically ─────────────────────────────────────
    private void BuildCreditsContent()
    {
        if (ContentRoot == null) return;

        foreach (Transform child in ContentRoot)
            Destroy(child.gameObject);

        foreach (var section in Sections)
        {
            if (SectionTitlePrefab != null)
            {
                var title = Instantiate(SectionTitlePrefab, ContentRoot);
                title.text = section.SectionTitle.ToUpper();
                AddSpacing(ContentRoot, 20f);
            }

            foreach (var name in section.Names)
            {
                if (NamePrefab != null)
                {
                    var nameObj = Instantiate(NamePrefab, ContentRoot);
                    nameObj.text = name;
                }
            }
            AddSpacing(ContentRoot, 50f);
        }

        AddSpacing(ContentRoot, BottomPadding);
        LayoutRebuilder.ForceRebuildLayoutImmediate(ContentRoot);

        // Start below viewport
        float height = ContentRoot.rect.height;
        ContentRoot.anchoredPosition = new Vector2(0, -height * 0.5f - 50f);
    }

    private void AddSpacing(Transform parent, float height)
    {
        var go = new GameObject("Spacer");
        go.transform.SetParent(parent);
        var le = go.AddComponent<LayoutElement>();
        le.minHeight       = height;
        le.preferredHeight = height;
    }

    // ── Auto Scroll ───────────────────────────────────────────────────────────
    private IEnumerator AutoScroll()
    {
        yield return new WaitForSeconds(StartDelay);

        float contentHeight  = ContentRoot.rect.height;
        float viewportHeight = ContentRoot.parent.GetComponent<RectTransform>().rect.height;
        float totalDistance  = contentHeight + viewportHeight;
        float startY         = ContentRoot.anchoredPosition.y;
        float targetY        = startY + totalDistance;
        float elapsed        = 0f;
        float duration       = totalDistance / Mathf.Max(ScrollSpeed, 1f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float manualScroll = AllowManualScroll ? Input.mouseScrollDelta.y * 30f : 0f;
            ContentRoot.anchoredPosition = new Vector2(
                0,
                Mathf.Lerp(startY, targetY, elapsed / duration) + manualScroll
            );
            yield return null;
        }

        yield return new WaitForSeconds(1f);
        OnBackClicked();
    }

    private void OnBackClicked()
    {
        AudioManager.Instance?.PlayUI(ClickSFX);
        Close();
    }
}