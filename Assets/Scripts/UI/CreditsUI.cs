using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// CreditsUI - Auto-scrolling credits screen.
/// Can be used as overlay panel OR a standalone scene.
///
/// HIERARCHY:
///   CreditsPanel (UIAnimator)
///   └─ Background (Image)
///   └─ ScrollRect (optional, for manual scroll)
///      └─ Viewport
///         └─ ContentRoot (RectTransform - this is what we scroll)
///            └─ ... TextMeshPro entries generated from CreditsData
///   └─ BtnBack (Button)
///   └─ FadeOverlay (Image)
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
    [Tooltip("Pixels per second scroll speed.")]
    public float ScrollSpeed = 60f;
    [Tooltip("Wait before scroll starts.")]
    public float StartDelay  = 1.5f;
    [Tooltip("Extra space after last entry.")]
    public float BottomPadding = 300f;
    public bool  AllowManualScroll = true;

    [Header("Text Prefabs / Templates")]
    public TextMeshProUGUI SectionTitlePrefab;
    public TextMeshProUGUI NamePrefab;

    [Header("UI References")]
    public RectTransform ContentRoot;
    public Button        BtnBack;
    public Image         FadeTop;
    public Image         FadeBottom;

    [Header("Audio")]
    public AudioClip CreditsMusic;
    public AudioClip ClickSFX;

    private UIAnimator    _animator;
    private System.Action _onCloseCallback;
    private Coroutine     _scrollCoroutine;
    private bool          _isScrolling = false;

    void Awake()
    {
        _animator = GetComponent<UIAnimator>();
    }

    void Start()
    {
        BtnBack?.onClick.AddListener(OnBackClicked);
    }

    public void Open(System.Action onClose = null)
    {
        _onCloseCallback = onClose;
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
        if (_scrollCoroutine != null) StopCoroutine(_scrollCoroutine);
        _animator.Hide(() => _onCloseCallback?.Invoke());
    }

    // ── Build Credits Content Dynamically ────────────────────────────────────
    private void BuildCreditsContent()
    {
        if (ContentRoot == null) return;

        // Clear existing
        foreach (Transform child in ContentRoot)
            Destroy(child.gameObject);

        foreach (var section in Sections)
        {
            // Section title
            if (SectionTitlePrefab != null)
            {
                var title = Instantiate(SectionTitlePrefab, ContentRoot);
                title.text = section.SectionTitle.ToUpper();
                AddSpacing(ContentRoot, 20f);
            }

            // Names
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

        // Bottom padding
        AddSpacing(ContentRoot, BottomPadding);

        // Force layout rebuild
        LayoutRebuilder.ForceRebuildLayoutImmediate(ContentRoot);

        // Start position: below viewport
        float height = ContentRoot.rect.height;
        ContentRoot.anchoredPosition = new Vector2(0, -height * 0.5f - 50f);
    }

    private void AddSpacing(Transform parent, float height)
    {
        var go = new GameObject("Spacer");
        go.transform.SetParent(parent);
        var le = go.AddComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
    }

    // ── Auto Scroll ───────────────────────────────────────────────────────────
    private IEnumerator AutoScroll()
    {
        _isScrolling = false;
        yield return new WaitForSeconds(StartDelay);
        _isScrolling = true;

        float contentHeight = ContentRoot.rect.height;
        float viewportHeight = ContentRoot.parent.GetComponent<RectTransform>().rect.height;
        float totalDistance = contentHeight + viewportHeight;
        float startY = ContentRoot.anchoredPosition.y;
        float targetY = startY + totalDistance;

        float elapsed = 0f;
        float duration = totalDistance / ScrollSpeed;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            if (!AllowManualScroll || !IsScrolling())
            {
                ContentRoot.anchoredPosition = new Vector2(
                    0,
                    Mathf.Lerp(startY, targetY, elapsed / duration)
                );
            }
            yield return null;
        }

        // Credits finished – return to caller
        yield return new WaitForSeconds(1f);
        OnBackClicked();
    }

    private bool IsScrolling()
    {
        // Could check if mouse wheel is being used
        return Mathf.Abs(Input.mouseScrollDelta.y) > 0.1f;
    }

    void Update()
    {
        if (!_isScrolling || !AllowManualScroll) return;
        float scroll = Input.mouseScrollDelta.y;
        if (scroll != 0)
        {
            ContentRoot.anchoredPosition += Vector2.up * scroll * 30f;
        }
    }

    private void OnBackClicked()
    {
        AudioManager.Instance?.PlayUI(ClickSFX);
        Close();
    }
}
