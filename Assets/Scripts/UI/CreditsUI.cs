using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// CreditsUI - Fixed version:
/// - Tidak butuh prefab eksternal — teks dibuat langsung via code
/// - Isi data langsung di Inspector (Sections array)
/// - Auto-scroll smooth dengan manual scroll support
/// </summary>
[RequireComponent(typeof(UIAnimator))]
public class CreditsUI : MonoBehaviour
{
    [System.Serializable]
    public class CreditsSection
    {
        public string   SectionTitle;
        [TextArea(1, 5)]
        public string[] Names;
    }

    [Header("Credits Content")]
    public CreditsSection[] Sections;

    [Header("Scroll Settings")]
    [HideInInspector] public float ScrollSpeed = 50f; // tidak dipakai (manual scroll)
    [HideInInspector] public float StartDelay  = 1.0f; // tidak dipakai (manual scroll)
    public float BottomPadding     = 200f;
    public bool  AllowManualScroll = true;

    [Header("Text Style")]
    public Font  TextFont;           // optional — pakai default kalau null
    public int   TitleFontSize = 22;
    public int   NameFontSize  = 17;
    public Color TitleColor    = new Color(1f, 0.85f, 0.3f);   // gold
    public Color NameColor     = new Color(0.9f, 0.9f, 0.9f);  // off-white
    public Color BgColor       = new Color(0f, 0f, 0f, 0.85f);

    [Header("UI References")]
    public RectTransform ContentRoot;   // child dari ScrollRect/Viewport
    public Button        BtnBack;
    public Image         BackgroundImage;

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
    void Start()  => EnsureInit();

    private void EnsureInit()
    {
        if (_initialized) return;
        _initialized = true;
        _animator = GetComponent<UIAnimator>();
        if (_animator == null) _animator = gameObject.AddComponent<UIAnimator>();
        if (!_listenersWired)
        {
            _listenersWired = true;
            BtnBack?.onClick.AddListener(OnBackClicked);
        }
        if (BackgroundImage) BackgroundImage.color = BgColor;
    }

    // ── Public API ────────────────────────────────────────────────────────────
    public void Open(System.Action onClose = null)
    {
        EnsureInit();
        _onCloseCallback = onClose;
        gameObject.SetActive(true);
        StartCoroutine(BuildAndShow());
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

    // ── Build + Show (coroutine supaya layout selesai dulu) ───────────────────
    private IEnumerator BuildAndShow()
    {
        // Clear dulu, tunggu 1 frame agar Destroy selesai
        ClearContent();
        yield return null;

        // Build semua teks
        BuildContent();

        // Tunggu 2 frame agar LayoutGroup rebuild selesai
        yield return null;
        yield return null;
        LayoutRebuilder.ForceRebuildLayoutImmediate(ContentRoot);
        yield return null;

        // Set posisi awal: content mulai dari bawah viewport
        PositionContentAtBottom();

        // Show panel lalu mulai scroll
        _animator.Show(() =>
        {
            if (CreditsMusic)
                AudioManager.Instance?.PlayMusic(CreditsMusic);
            _scrollCoroutine = StartCoroutine(AutoScroll());
        });
    }

    private void ClearContent()
    {
        if (ContentRoot == null) return;
        var children = new List<GameObject>();
        foreach (Transform child in ContentRoot)
            children.Add(child.gameObject);
        foreach (var child in children)
            Destroy(child);
    }

    // ── Build Content dengan TextMeshPro langsung (tidak butuh prefab) ────────
    private void BuildContent()
    {
        if (ContentRoot == null)
        {
            Debug.LogError("[CreditsUI] ContentRoot tidak di-assign!");
            return;
        }
        if (Sections == null || Sections.Length == 0)
        {
            Debug.LogWarning("[CreditsUI] Sections kosong — isi data di Inspector!");
            CreateText("— No Credits Data —", TitleFontSize, TitleColor, true);
            return;
        }

        // Spacing atas
        AddSpacing(60f);

        foreach (var section in Sections)
        {
            // Judul seksi
            if (!string.IsNullOrEmpty(section.SectionTitle))
            {
                CreateText(section.SectionTitle.ToUpper(), TitleFontSize, TitleColor, true);
                AddSpacing(8f);
            }

            // Nama-nama
            if (section.Names != null)
            {
                foreach (var name in section.Names)
                {
                    if (!string.IsNullOrEmpty(name))
                        CreateText(name, NameFontSize, NameColor, false);
                }
            }

            // Jarak antar seksi
            AddSpacing(40f);
        }

        // Padding bawah
        AddSpacing(BottomPadding);
    }

    private void CreateText(string content, int fontSize, Color color, bool bold)
    {
        var go  = new GameObject(bold ? $"Title_{content}" : $"Name_{content}");
        go.transform.SetParent(ContentRoot, false);

        var tmp         = go.AddComponent<TextMeshProUGUI>();
        tmp.text        = content;
        tmp.fontSize    = fontSize;
        tmp.color       = color;
        tmp.alignment   = TextAlignmentOptions.Center;
        tmp.fontStyle   = bold ? FontStyles.Bold : FontStyles.Normal;
        tmp.raycastTarget = false;

        // LayoutElement supaya height otomatis
        var le            = go.AddComponent<LayoutElement>();
        le.minHeight      = fontSize + 8f;
        le.preferredHeight= fontSize + 12f;
        le.flexibleWidth  = 1f;
    }

    private void AddSpacing(float height)
    {
        var go  = new GameObject("Spacer");
        go.transform.SetParent(ContentRoot, false);
        var le            = go.AddComponent<LayoutElement>();
        le.minHeight      = height;
        le.preferredHeight= height;
        le.flexibleWidth  = 1f;
    }

    private void PositionContentAtBottom()
    {
        if (ContentRoot == null) return;
        // Ambil tinggi viewport
        var viewport = ContentRoot.parent as RectTransform;
        float viewH  = viewport != null ? viewport.rect.height : Screen.height;

        // Posisi awal: content dimulai tepat di bawah viewport
        ContentRoot.anchoredPosition = new Vector2(0f, -viewH);
    }

    // ── Manual Scroll Only ────────────────────────────────────────────────────
    // Auto-scroll dimatikan — player scroll sendiri pakai mouse wheel / drag
    private IEnumerator AutoScroll()
    {
        yield return new WaitForSecondsRealtime(StartDelay);

        LayoutRebuilder.ForceRebuildLayoutImmediate(ContentRoot);
        yield return null;

        var viewport  = ContentRoot.parent as RectTransform;
        float viewH   = viewport != null ? viewport.rect.height : Screen.height;
        float contentH= ContentRoot.rect.height;

        // Batas scroll: atas = 0, bawah = contentH - viewH
        float minY    = 0f;
        float maxY    = Mathf.Max(0f, contentH - viewH);
        float currentY= 0f;
        float velocity= 0f;
        float scrollSensitivity = 25f;
        float smoothing         = 8f;

        ContentRoot.anchoredPosition = new Vector2(0f, minY);

        while (true)
        {
            float wheel = Input.mouseScrollDelta.y;

            if (Mathf.Abs(wheel) > 0.01f)
                velocity += wheel * scrollSensitivity;

            // Smooth deceleration
            velocity  = Mathf.Lerp(velocity, 0f, smoothing * Time.unscaledDeltaTime);
            currentY  = Mathf.Clamp(currentY + velocity, minY, maxY);

            ContentRoot.anchoredPosition = new Vector2(0f, currentY);
            yield return null;
        }
    }

    private void OnBackClicked()
    {
        AudioManager.Instance?.PlayUI(ClickSFX);
        Close();
    }

    // ── Setup ContentRoot (panggil dari Inspector kalau perlu) ─────────────────
    [ContextMenu("Setup ContentRoot Layout")]
    public void SetupContentRootLayout()
    {
        if (ContentRoot == null) return;

        var vlg = ContentRoot.GetComponent<VerticalLayoutGroup>();
        if (vlg == null) vlg = ContentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment        = TextAnchor.UpperCenter;
        vlg.childControlWidth     = true;
        vlg.childControlHeight    = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight= false;
        vlg.spacing               = 4f;
        vlg.padding               = new RectOffset(20, 20, 10, 10);

        var csf = ContentRoot.GetComponent<ContentSizeFitter>();
        if (csf == null) csf = ContentRoot.gameObject.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;

        var rt        = ContentRoot;
        rt.anchorMin  = new Vector2(0f, 1f);
        rt.anchorMax  = new Vector2(1f, 1f);
        rt.pivot      = new Vector2(0.5f, 1f);
        rt.offsetMin  = new Vector2(0f, rt.offsetMin.y);
        rt.offsetMax  = new Vector2(0f, rt.offsetMax.y);

        Debug.Log("[CreditsUI] ContentRoot layout sudah di-setup!");
    }
}