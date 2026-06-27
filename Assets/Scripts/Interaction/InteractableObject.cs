using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// InteractableObject - Base class untuk semua object yang bisa diinteraksi.
/// Versi extended: bisa collect item ke inventory, trigger GameEvents spesifik,
/// dan fire UnityEvent custom — semua bisa dikonfigurasi dari Inspector tanpa subclass.
///
/// CARA PAKAI (tanpa subclass):
///   1. Attach ke GameObject
///   2. Pilih InteractMode di Inspector:
///      - DialogOnly    : cukup tampilkan dialog (perilaku asli)
///      - CollectItem   : tambah ItemData ke inventory saat diinteraksi
///      - TriggerEvent  : fire GameEventType yang dipilih
///      - DialogThenCollect : dialog dulu, saat dialog selesai baru collect item
///      - DialogThenEvent   : dialog dulu, saat dialog selesai baru fire event
///   3. Isi field yang relevan sesuai mode yang dipilih
///   4. UnityEvent OnInteracted selalu di-fire apapun modenya (untuk sambungan ke
///      sistem lain via Inspector tanpa coding)
///
/// SUBCLASS (untuk perilaku custom):
///   Override OnInteract(GameObject interactor) seperti biasa.
///   Semua fitur base (item, event, dialog) tetap berjalan sebelum OnInteract dipanggil.
/// </summary>
public class InteractableObject : MonoBehaviour
{
    // ── Enums ─────────────────────────────────────────────────────────────────
    public enum InteractMode
    {
        DialogOnly,         // tampilkan dialog saja (perilaku asli)
        CollectItem,        // langsung collect item, tidak perlu dialog
        TriggerEvent,       // fire GameEventType saja
        DialogThenCollect,  // dialog dulu -> selesai -> collect item
        DialogThenEvent,    // dialog dulu -> selesai -> fire event
        DialogAndCollect,   // dialog + collect bersamaan (tidak nunggu dialog selesai)
    }

    public enum GameEventType
    {
        None,
        IceCreamAdvertisementRead,
        PlayerReachedIceCreamStall,
        IceCreamPurchased,
        BonusKasetReceived,
        PlayerArrivedHome,
        CassettePlayerBroken,
        ScrewdriverCollected,
        PliersCollected,
        RepairPuzzleCompleted,
        CassettePlaybackStarted,
        Custom,             // pakai OnInteracted UnityEvent untuk logika sendiri
    }

    // ── Struct: satu entry item dalam daftar collect ─────────────────────────
    [System.Serializable]
    public class CollectEntry
    {
        [Tooltip("ScriptableObject InventoryItemData item yang diberikan")]
        public InventoryItemData ItemData;
        [Tooltip("Jumlah item yang ditambahkan")]
        public int Quantity = 1;
    }

    // ── Inspector: Interaction Base ───────────────────────────────────────────
    [Header("Interaction")]
    public string InteractLabel    = "Interact";
    public string KeyHint          = "[E]";
    public float  InteractRange    = 2.5f;
    public bool   Repeatable       = false;
    public bool   HighlightOnHover = true;

    // ── Inspector: Mode ───────────────────────────────────────────────────────
    [Header("Interact Mode")]
    [Tooltip("Pilih apa yang terjadi saat player berinteraksi dengan object ini")]
    public InteractMode Mode = InteractMode.DialogOnly;

    // ── Inspector: Dialog ─────────────────────────────────────────────────────
    [Header("Dialog (opsional)")]
    [Tooltip("Dialog yang ditampilkan. Wajib diisi untuk mode Dialog*.")]
    public DialogData Dialog;

    // ── Inspector: Collect Item ───────────────────────────────────────────────
    [Header("Collect Item (untuk mode CollectItem / DialogThenCollect / DialogAndCollect)")]
    [Tooltip("Daftar item yang masuk inventory sekaligus saat diinteraksi. Bisa lebih dari 1 jenis item.")]
    public CollectEntry[] Items = new CollectEntry[0];
    [Tooltip("Opsional: efek partikel yang di-spawn saat item dipungut")]
    public GameObject PickupVfx;
    [Tooltip("Kalau true, GameObject ini dinonaktifkan setelah item di-collect. Uncheck kalau object tidak perlu hilang (misal NPC yang kasih item tapi tetap ada di scene).")]
    public bool DeactivateOnCollect = true;

    // ── Inspector: Game Event ─────────────────────────────────────────────────
    [Header("Game Event (untuk mode TriggerEvent / DialogThenEvent)")]
    [Tooltip("GameEvent mana yang di-fire saat interaksi. Pilih Custom untuk pakai UnityEvent.")]
    public GameEventType EventType = GameEventType.None;

    // ── Inspector: Unity Event ────────────────────────────────────────────────
    [Header("Unity Event (selalu di-fire, apapun modenya)")]
    [Tooltip("Sambungkan ke method lain di scene via Inspector (misal enable GameObject, play animation, dll)")]
    public UnityEvent OnInteracted;

    // ── Inspector: Audio ──────────────────────────────────────────────────────
    [Header("Audio")]
    public AudioClip InteractSFX;
    public AudioClip CollectSFX;

    // ── Public State ──────────────────────────────────────────────────────────
    public bool IsInteractable { get; set; } = true;

    // ── Private ───────────────────────────────────────────────────────────────
    private bool       _hasInteracted;
    private Renderer[] _renderers;
    private MaterialPropertyBlock _mpb;
    private static readonly int _emissionID = Shader.PropertyToID("_EmissionColor");

    // ── Init ──────────────────────────────────────────────────────────────────
    protected virtual void Awake()
    {
        _renderers = GetComponentsInChildren<Renderer>();
        _mpb       = new MaterialPropertyBlock();
    }

    // ── Entry Point (dipanggil InteractionSystem) ─────────────────────────────
    public void Interact(GameObject interactor)
    {
        if (!IsInteractable) return;
        if (_hasInteracted && !Repeatable) return;
        _hasInteracted = true;

        // SFX interaksi umum
        if (InteractSFX != null)
            AudioManager.Instance?.PlaySFX(InteractSFX);

        // UnityEvent selalu di-fire dulu
        OnInteracted?.Invoke();

        // Jalankan mode
        switch (Mode)
        {
            case InteractMode.DialogOnly:
                PlayDialog();
                break;

            case InteractMode.CollectItem:
                DoCollectItem();
                break;

            case InteractMode.TriggerEvent:
                DoFireEvent();
                break;

            case InteractMode.DialogThenCollect:
                PlayDialog();
                ListenDialogFinished(DoCollectItem);
                break;

            case InteractMode.DialogThenEvent:
                PlayDialog();
                ListenDialogFinished(DoFireEvent);
                break;

            case InteractMode.DialogAndCollect:
                PlayDialog();
                DoCollectItem();
                break;
        }

        // Override hook untuk subclass
        OnInteract(interactor);

        if (!Repeatable)
            IsInteractable = false;
    }

    // ── Dialog ────────────────────────────────────────────────────────────────
    private void PlayDialog()
    {
        if (Dialog != null)
            DialogManager.Instance?.StartDialog(Dialog);
    }

    /// <summary>Subscribe ke OnDialogFinished sekali, lalu jalankan action dan unsubscribe.</summary>
    private void ListenDialogFinished(Action action)
    {
        if (Dialog == null)
        {
            // Tidak ada dialog — langsung jalankan action sekarang
            action?.Invoke();
            return;
        }

        Action wrapper = null;
        wrapper = () =>
        {
            DialogManager.OnDialogFinished -= wrapper;
            action?.Invoke();
        };
        DialogManager.OnDialogFinished += wrapper;
    }

    // ── Collect Item ──────────────────────────────────────────────────────────
    private void DoCollectItem()
    {
        if (Items == null || Items.Length == 0)
            return;

        // LANGSUNG MATIKAN OBJECT
        if (DeactivateOnCollect)
        {
            IsInteractable = false;
            gameObject.SetActive(false);
        }

        foreach (CollectEntry entry in Items)
        {
            if (entry == null || entry.ItemData == null)
                continue;

            int qty = Mathf.Max(1, entry.Quantity);

            InventorySystem.Instance?.AddItem(
                entry.ItemData,
                qty
            );

            GameEvents.ItemCollected(entry.ItemData.Id);
            FireItemSpecificEvent(entry.ItemData.Id);
        }

        if (CollectSFX != null)
            AudioManager.Instance?.PlaySFX(CollectSFX);

        if (PickupVfx != null)
            Instantiate(
                PickupVfx,
                transform.position,
                Quaternion.identity
            );
        
    }

    private void FireItemSpecificEvent(string itemId)
    {
        switch (itemId)
        {
            case "obeng":        GameEvents.ScrewdriverCollected(); break;
            case "tang":         GameEvents.PliersCollected();      break;
            case "kaset_bonus":  GameEvents.BonusKasetReceived();   break;
        }
    }

    // ── Game Event ────────────────────────────────────────────────────────────
    private void DoFireEvent()
    {
        switch (EventType)
        {
            case GameEventType.IceCreamAdvertisementRead:   GameEvents.IceCreamAdvertisementRead();   break;
            case GameEventType.PlayerReachedIceCreamStall:  GameEvents.PlayerReachedIceCreamStall();  break;
            case GameEventType.IceCreamPurchased:           GameEvents.IceCreamPurchased();           break;
            case GameEventType.BonusKasetReceived:          GameEvents.BonusKasetReceived();          break;
            case GameEventType.PlayerArrivedHome:           GameEvents.PlayerArrivedHome();           break;
            case GameEventType.CassettePlayerBroken:        GameEvents.CassettePlayerBroken();        break;
            case GameEventType.ScrewdriverCollected:        GameEvents.ScrewdriverCollected();        break;
            case GameEventType.PliersCollected:             GameEvents.PliersCollected();             break;
            case GameEventType.RepairPuzzleCompleted:       GameEvents.RepairPuzzleCompleted();       break;
            case GameEventType.CassettePlaybackStarted:     GameEvents.CassettePlaybackStarted();     break;
            case GameEventType.Custom:
            case GameEventType.None:
            default:
                // Custom = hanya pakai OnInteracted UnityEvent di atas
                break;
        }
    }

    // ── Override Hook ─────────────────────────────────────────────────────────
    /// <summary>Override di subclass untuk perilaku custom tambahan.</summary>
    protected virtual void OnInteract(GameObject interactor) { }

    // ── Hover Highlight ───────────────────────────────────────────────────────
    public virtual void OnHoverEnter()
    {
        if (!HighlightOnHover) return;
        SetEmission(new Color(0.25f, 0.25f, 0.05f));
    }

    public virtual void OnHoverExit()
    {
        if (!HighlightOnHover) return;
        SetEmission(Color.black);
    }

    private void SetEmission(Color c)
    {
        foreach (var r in _renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor(_emissionID, c);
            r.SetPropertyBlock(_mpb);
        }
    }

    // ── Gizmo ─────────────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, InteractRange);
    }
}