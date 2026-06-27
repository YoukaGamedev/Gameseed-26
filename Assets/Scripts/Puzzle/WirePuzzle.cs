using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// WirePuzzle - Puzzle fase 2: sambungkan kabel dari kiri ke kanan sesuai warna.
/// 3 kabel: Merah, Kuning, Biru.
/// Player klik titik kiri -> drag -> lepas di titik kanan yang warnanya sama.
/// Semua 3 kabel tersambung -> OnPhaseCompleted.
///
/// HIERARCHY UI:
///   WirePuzzlePanel
///     ├─ WireContainer (RectTransform tempat line di-draw)
///     │    └─ LineTemplate (Image garis, inactive, akan di-clone)
///     ├─ LeftPlugs (parent 3 plug kiri)
///     │    ├─ PlugLeft_Red   (WirePlug component)
///     │    ├─ PlugLeft_Yellow
///     │    └─ PlugLeft_Blue
///     ├─ RightPlugs (parent 3 plug kanan, urutan diacak)
///     │    ├─ PlugRight_Red
///     │    ├─ PlugRight_Yellow
///     │    └─ PlugRight_Blue
///     ├─ InstructionLabel (Text)
///     └─ ConnectedCountLabel (Text "0 / 3")
/// </summary>
public class WirePuzzle : MonoBehaviour
{
    // ── Wire Color Definition ─────────────────────────────────────────────────
    public enum WireColor { Red, Yellow, Blue }

    [System.Serializable]
    public class WirePlug
    {
        public RectTransform Rect;
        public Image         Icon;          // lingkaran berwarna
        public WireColor     Color;
        [HideInInspector] public bool Connected = false;
        [HideInInspector] public WirePlug PairedWith = null;
    }

    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Plugs — Kiri (urutan tetap: Merah, Kuning, Biru)")]
    public WirePlug[] LeftPlugs  = new WirePlug[3];

    [Header("Plugs — Kanan (bisa urutan berbeda/acak di scene)")]
    public WirePlug[] RightPlugs = new WirePlug[3];

    [Header("Wire Visual")]
    [Tooltip("RectTransform container tempat garis kabel di-draw (pakai UI Image sebagai line)")]
    public RectTransform WireContainer;
    [Tooltip("Prefab/template Image untuk satu garis kabel (aktifkan anchors stretch)")]
    public Image         LineTemplate;

    [Header("Colors")]
    public Color ColorRed    = new Color(0.9f, 0.15f, 0.15f);
    public Color ColorYellow = new Color(0.95f, 0.85f, 0.1f);
    public Color ColorBlue   = new Color(0.15f, 0.4f, 0.9f);
    public Color ColorConnected = new Color(0.2f, 1f, 0.3f);  // hijau = berhasil
    public Color ColorDragging  = new Color(1f, 1f, 1f, 0.6f); // putih transparan saat drag

    [Header("UI")]
    public Text InstructionLabel;
    public Text ConnectedCountLabel;

    [Header("Audio")]
    public AudioClip ConnectSfx;
    public AudioClip WrongSfx;
    public AudioClip CompleteSfx;

    // ── Internal ──────────────────────────────────────────────────────────────
    private bool      _isActive       = false;
    private bool      _phaseCompleted = false;
    private WirePlug  _draggingFrom   = null;    // plug kiri yang sedang di-drag
    private Image     _dragLine       = null;    // garis sementara saat drag
    private int       _connectedCount = 0;

    // Garis permanen yang sudah terhubung
    private readonly Dictionary<WirePlug, Image> _connectedLines = new Dictionary<WirePlug, Image>();

    public event System.Action OnPhaseCompleted;

    // ── Setup ─────────────────────────────────────────────────────────────────
    public void Activate()
    {
        _isActive       = true;
        _phaseCompleted = false;
        _draggingFrom   = null;
        _connectedCount = 0;

        // Reset semua plug
        foreach (var p in LeftPlugs)  ResetPlug(p);
        foreach (var p in RightPlugs) ResetPlug(p);

        // Hapus garis lama
        foreach (var line in _connectedLines.Values)
            if (line != null) Destroy(line.gameObject);
        _connectedLines.Clear();

        if (_dragLine != null) { Destroy(_dragLine.gameObject); _dragLine = null; }

        // Warnai plug sesuai color
        ApplyPlugColors();

        UpdateCountLabel();
        if (InstructionLabel != null)
            InstructionLabel.text = "Sambungkan kabel sesuai warna!";
    }

    public void Deactivate()
    {
        _isActive     = false;
        _draggingFrom = null;
        if (_dragLine != null) { Destroy(_dragLine.gameObject); _dragLine = null; }
    }

    private void ResetPlug(WirePlug p)
    {
        if (p == null) return;
        p.Connected = false;
        p.PairedWith = null;
    }

    private void ApplyPlugColors()
    {
        foreach (var p in LeftPlugs)  { if (p?.Icon != null) p.Icon.color = GetColor(p.Color); }
        foreach (var p in RightPlugs) { if (p?.Icon != null) p.Icon.color = GetColor(p.Color); }
    }

    // ── Update: drag & drop detection ────────────────────────────────────────
    void Update()
    {
        if (!_isActive || _phaseCompleted) return;

        Vector2 mousePos = Input.mousePosition;

        if (Input.GetMouseButtonDown(0))
            TryStartDrag(mousePos);

        if (Input.GetMouseButton(0) && _draggingFrom != null)
            UpdateDragLine(mousePos);

        if (Input.GetMouseButtonUp(0) && _draggingFrom != null)
            TryConnect(mousePos);
    }

    // ── Drag Start: klik plug kiri ────────────────────────────────────────────
    private void TryStartDrag(Vector2 mousePos)
    {
        foreach (var plug in LeftPlugs)
        {
            if (plug == null || plug.Connected || plug.Rect == null) continue;
            if (!RectContainsMouse(plug.Rect, mousePos)) continue;

            _draggingFrom = plug;

            // Buat garis drag sementara
            _dragLine = CreateLine(GetColor(plug.Color) * ColorDragging);
            break;
        }
    }

    // ── Update garis drag mengikuti mouse ────────────────────────────────────
    private void UpdateDragLine(Vector2 mousePos)
    {
        if (_dragLine == null || _draggingFrom?.Rect == null) return;

        Vector2 startLocal, endLocal;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            WireContainer, GetPlugCenter(_draggingFrom.Rect), null, out startLocal);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            WireContainer, mousePos, null, out endLocal);

        DrawLine(_dragLine.rectTransform, startLocal, endLocal);
    }

    // ── Lepas mouse: cek apakah di atas plug kanan yang warnanya sama ─────────
    private void TryConnect(Vector2 mousePos)
    {
        WirePlug hitRight = null;

        foreach (var plug in RightPlugs)
        {
            if (plug == null || plug.Rect == null) continue;
            if (!RectContainsMouse(plug.Rect, mousePos)) continue;
            hitRight = plug;
            break;
        }

        if (hitRight == null || hitRight.Connected)
        {
            // Lepas di tempat kosong atau plug sudah tersambung — batalkan
            CancelDrag();
            return;
        }

        if (hitRight.Color != _draggingFrom.Color)
        {
            // Warna tidak cocok
            if (WrongSfx != null) AudioManager.Instance?.PlaySFX(WrongSfx);
            if (InstructionLabel != null) InstructionLabel.text = "Warna tidak cocok! Coba lagi.";
            CancelDrag();
            return;
        }

        // Cocok! Sambungkan
        ConnectPlugs(_draggingFrom, hitRight);
    }

    private void ConnectPlugs(WirePlug left, WirePlug right)
    {
        left.Connected  = true;
        right.Connected = true;
        left.PairedWith  = right;
        right.PairedWith = left;

        // Hapus garis drag sementara
        if (_dragLine != null) { Destroy(_dragLine.gameObject); _dragLine = null; }

        // Buat garis permanen berwarna solid
        Image line = CreateLine(ColorConnected);

        Vector2 startLocal, endLocal;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            WireContainer, GetPlugCenter(left.Rect), null, out startLocal);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            WireContainer, GetPlugCenter(right.Rect), null, out endLocal);

        DrawLine(line.rectTransform, startLocal, endLocal);
        _connectedLines[left] = line;

        // Warnai plug jadi hijau (tersambung)
        if (left.Icon  != null) left.Icon.color  = ColorConnected;
        if (right.Icon != null) right.Icon.color = ColorConnected;

        if (ConnectSfx != null) AudioManager.Instance?.PlaySFX(ConnectSfx);

        _connectedCount++;
        _draggingFrom = null;

        UpdateCountLabel();

        if (_connectedCount >= 3)
            StartCoroutine(CompleteRoutine());
        else
        {
            if (InstructionLabel != null)
                InstructionLabel.text = $"Bagus! {3 - _connectedCount} kabel lagi.";
        }
    }

    private void CancelDrag()
    {
        if (_dragLine != null) { Destroy(_dragLine.gameObject); _dragLine = null; }
        _draggingFrom = null;
    }

    // ── Complete ──────────────────────────────────────────────────────────────
    private IEnumerator CompleteRoutine()
    {
        _phaseCompleted = true;
        _isActive       = false;

        if (CompleteSfx      != null) AudioManager.Instance?.PlaySFX(CompleteSfx);
        if (InstructionLabel != null) InstructionLabel.text = "Semua kabel tersambung!";

        yield return new WaitForSeconds(0.5f);

        GameEvents.PliersPhaseCompleted();
        OnPhaseCompleted?.Invoke();
    }

    // ── UI Line Helper ────────────────────────────────────────────────────────
    private Image CreateLine(Color color)
    {
        if (LineTemplate == null || WireContainer == null) return null;

        Image line     = Instantiate(LineTemplate, WireContainer);
        line.color     = color;
        line.gameObject.SetActive(true);
        return line;
    }

    private void DrawLine(RectTransform rt, Vector2 start, Vector2 end)
    {
        if (rt == null) return;

        Vector2 dir    = end - start;
        float   length = dir.magnitude;
        float   angle  = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        rt.anchoredPosition = start + dir * 0.5f;
        rt.sizeDelta        = new Vector2(length, rt.sizeDelta.y);
        rt.localRotation    = Quaternion.Euler(0f, 0f, angle);
        rt.pivot            = new Vector2(0.5f, 0.5f);
    }

    // ── Utility ───────────────────────────────────────────────────────────────
    private bool RectContainsMouse(RectTransform rect, Vector2 screenPos)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(rect, screenPos, null);
    }

    private Vector2 GetPlugCenter(RectTransform rect)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return (corners[0] + corners[2]) * 0.5f;
    }

    private Color GetColor(WireColor wc)
    {
        return wc switch
        {
            WireColor.Red    => ColorRed,
            WireColor.Yellow => ColorYellow,
            WireColor.Blue   => ColorBlue,
            _                => Color.white
        };
    }

    private void UpdateCountLabel()
    {
        if (ConnectedCountLabel != null)
            ConnectedCountLabel.text = $"{_connectedCount} / 3 Kabel";
    }
}