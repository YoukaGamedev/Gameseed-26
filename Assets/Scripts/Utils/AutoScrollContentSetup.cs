using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class AutoVerticalScrollSetup : MonoBehaviour
{
    [Header("Content Layout")]
    public float spacing = 5f;

    // FIX: jangan inisialisasi RectOffset langsung di field declaration.
    // Unity melarang RectOffset (dan beberapa tipe lain) dibuat di
    // constructor/field initializer MonoBehaviour. Inisialisasi
    // dipindah ke Awake() lewat EnsurePadding().
    public RectOffset padding;

    public bool controlChildWidth = true;
    public bool controlChildHeight = true;

    public bool childForceExpandWidth = true;
    public bool childForceExpandHeight = false;

    [Header("Scroll Settings")]
    public bool inertia = true;
    public ScrollRect.MovementType movementType = ScrollRect.MovementType.Clamped;
    public float scrollSensitivity = 50f;

    [Header("Auto Refresh")]
    public bool autoRefresh = true;

    private ScrollRect scrollRect;
    private RectTransform viewport;
    private RectTransform content;

    private int lastChildCount = -1;

    private void Awake()
    {
        EnsurePadding();
        Setup();
    }

    private void OnEnable()
    {
        EnsurePadding();
        Setup();
        RefreshLayout();
    }

    /// <summary>
    /// Buat RectOffset default di sini (bukan di field initializer)
    /// supaya tidak melanggar batasan Unity.
    /// </summary>
    private void EnsurePadding()
    {
        if (padding == null)
            padding = new RectOffset(10, 10, 10, 10);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // OnValidate juga bisa dipanggil sebelum Awake di editor,
        // jadi pastikan padding sudah ada sebelum dipakai.
        EnsurePadding();
        Setup();
        RefreshLayout();
    }
#endif

    private void Update()
    {
        if (!autoRefresh || content == null)
            return;

        if (content.childCount != lastChildCount)
        {
            RefreshLayout();
        }
    }

    [ContextMenu("Setup Scroll View")]
    public void Setup()
    {
        EnsurePadding();

        // ScrollRect
        scrollRect = GetComponent<ScrollRect>();
        if (scrollRect == null)
            scrollRect = gameObject.AddComponent<ScrollRect>();

        // Viewport
        Transform viewportTransform = transform.Find("Viewport");
        if (viewportTransform == null)
        {
            Debug.LogWarning($"[{name}] Viewport tidak ditemukan.");
            return;
        }

        viewport = viewportTransform.GetComponent<RectTransform>();

        // Content
        Transform contentTransform = viewport.Find("Content");
        if (contentTransform == null)
        {
            Debug.LogWarning($"[{name}] Content tidak ditemukan di dalam Viewport.");
            return;
        }

        content = contentTransform.GetComponent<RectTransform>();

        // RectMask2D
        if (viewport.GetComponent<RectMask2D>() == null)
        {
            viewport.gameObject.AddComponent<RectMask2D>();
        }

        // Vertical Layout Group
        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        if (layout == null)
        {
            layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        }

        layout.spacing = spacing;
        layout.padding = padding;

        layout.childControlWidth = controlChildWidth;
        layout.childControlHeight = controlChildHeight;

        layout.childForceExpandWidth = childForceExpandWidth;
        layout.childForceExpandHeight = childForceExpandHeight;

        // Content Size Fitter
        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        if (fitter == null)
        {
            fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        }

        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // ScrollRect Settings
        scrollRect.content = content;
        scrollRect.viewport = viewport;

        scrollRect.horizontal = false;
        scrollRect.vertical = true;

        scrollRect.inertia = inertia;
        scrollRect.movementType = movementType;
        scrollRect.scrollSensitivity = scrollSensitivity;
    }

    [ContextMenu("Refresh Layout")]
    public void RefreshLayout()
    {
        if (content == null)
            return;

        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(content);

        lastChildCount = content.childCount;
    }
}