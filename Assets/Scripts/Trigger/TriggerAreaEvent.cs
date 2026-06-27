using UnityEngine;

/// <summary>
/// TriggerAreaEvent - Fire GameEvent dan/atau UnityEvent otomatis saat player
/// memasuki area trigger collider. Tidak perlu input apapun dari player.
///
/// CARA PAKAI:
///   - Attach ke GameObject dengan Collider "Is Trigger" = true
///   - Pilih EventType yang mau di-fire di Inspector
///   - Opsional: sambungkan OnPlayerEntered UnityEvent ke method lain di scene
///
/// CONTOH PENGGUNAAN:
///   - Area depan kedai es krim  -> EventType = PlayerReachedIceCreamStall
///   - Area depan rumah          -> EventType = PlayerArrivedHome
///   - Area depan TV di rumah    -> EventType = CassettePlayerBroken
///   - Trigger custom (enable GameObject, play cutscene, dll) -> EventType = None + UnityEvent
/// </summary>
[RequireComponent(typeof(Collider))]
public class TriggerAreaEvent : MonoBehaviour
{
    [Header("Player")]
    [Tooltip("Tag GameObject player")]
    public string PlayerTag = "Player";

    [Header("Game Event")]
    [Tooltip("GameEvent yang di-fire saat player masuk area. Pilih None kalau hanya pakai UnityEvent.")]
    public InteractableObject.GameEventType EventType = InteractableObject.GameEventType.None;

    [Header("Trigger Settings")]
    [Tooltip("Kalau true, event hanya di-fire sekali. Kalau false, di-fire setiap kali player masuk.")]
    public bool TriggerOnce = true;
    [Tooltip("Delay sebelum event di-fire setelah player masuk (detik). 0 = langsung.")]
    public float Delay = 0f;

    [Header("Unity Event")]
    [Tooltip("Di-fire bersamaan dengan GameEvent saat player masuk area.")]
    public UnityEngine.Events.UnityEvent OnPlayerEntered;

    [Header("Audio")]
    public AudioClip EnterSfx;

    [Header("Debug")]
    public bool ShowGizmo = true;

    // Internal
    private bool _triggered = false;

    // ── Trigger ───────────────────────────────────────────────────────────────
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(PlayerTag)) return;
        if (TriggerOnce && _triggered)   return;

        _triggered = true;

        if (Delay > 0f)
            Invoke(nameof(FireEvents), Delay);
        else
            FireEvents();
    }

    // ── Fire ──────────────────────────────────────────────────────────────────
    private void FireEvents()
    {
        if (EnterSfx != null)
            AudioManager.Instance?.PlaySFX(EnterSfx);

        OnPlayerEntered?.Invoke();
        FireGameEvent();

        Debug.Log($"[TriggerAreaEvent] '{gameObject.name}' fired: {EventType}");
    }

    private void FireGameEvent()
    {
        switch (EventType)
        {
            case InteractableObject.GameEventType.IceCreamAdvertisementRead:  GameEvents.IceCreamAdvertisementRead();  break;
            case InteractableObject.GameEventType.PlayerReachedIceCreamStall: GameEvents.PlayerReachedIceCreamStall(); break;
            case InteractableObject.GameEventType.IceCreamPurchased:          GameEvents.IceCreamPurchased();          break;
            case InteractableObject.GameEventType.BonusKasetReceived:         GameEvents.BonusKasetReceived();         break;
            case InteractableObject.GameEventType.PlayerArrivedHome:          GameEvents.PlayerArrivedHome();          break;
            case InteractableObject.GameEventType.CassettePlayerBroken:       GameEvents.CassettePlayerBroken();       break;
            case InteractableObject.GameEventType.ScrewdriverCollected:       GameEvents.ScrewdriverCollected();       break;
            case InteractableObject.GameEventType.PliersCollected:            GameEvents.PliersCollected();            break;
            case InteractableObject.GameEventType.RepairPuzzleCompleted:      GameEvents.RepairPuzzleCompleted();      break;
            case InteractableObject.GameEventType.CassettePlaybackStarted:    GameEvents.CassettePlaybackStarted();    break;
            case InteractableObject.GameEventType.None:
            case InteractableObject.GameEventType.Custom:
            default:
                break;
        }
    }

    // ── Public: reset supaya bisa trigger lagi (kalau TriggerOnce = true) ────
    public void ResetTrigger() => _triggered = false;

    // ── Gizmo ─────────────────────────────────────────────────────────────────
    void OnDrawGizmos()
    {
        if (!ShowGizmo) return;

        var col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.2f);
        Gizmos.DrawCube(col.bounds.center, col.bounds.size);
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.8f);
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}