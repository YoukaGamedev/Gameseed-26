using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EscapeDoor : MonoBehaviour
{
    [Header("Required Items")]
    [Tooltip("List ItemId yang harus dikumpulkan sebelum pintu bisa dibuka.")]
    public List<string> RequiredItemIds = new List<string>();

    [Header("Scene Tujuan")]
    public int  NextSceneBuildIndex = -1;    // -1 = tidak load scene baru (cukup trigger event)
    public bool TriggerWinOnEscape  = true;

    [Header("Door Visual")]
    public Animator    DoorAnimator;
    public AudioClip   DoorOpenSFX;
    public AudioClip   DoorLockedSFX;
    public AudioClip   DoorUnlockedSFX;
    public GameObject  LockIndicator;    // visual gembok/lock yang hilang saat terbuka

    public string UnlockAnimTrigger = "Unlock"; // Trigger saat semua item terkumpul
    public string OpenAnimTrigger = "Open";     // Trigger saat player membuka pintu

    [Header("UI — Checklist Item")]
    public Transform           ChecklistRoot;     // parent layout group untuk item rows
    public GameObject          ChecklistRowPrefab;// prefab satu row (Image + Text)
    public TextMeshProUGUI     StatusText;        // "Kumpulkan 2/3 item"
    public Image               FadeOverlay;
    public float               FadeOutDuration = 0.8f;

    [Header("Interaction")]
    public string LockedPrompt   = "Pintu terkunci — cari semua item!";
    public string UnlockedPrompt = "Keluar";
    public float  InteractRadius = 2f;

    // ── State ─────────────────────────────────────────────────────────────────
    private HashSet<string>            _collectedIds  = new HashSet<string>();
    private Dictionary<string, GameObject> _checklistRows = new Dictionary<string, GameObject>();
    private bool _isUnlocked     = false;
    private bool _isOpening      = false;
    private bool _playerNear     = false;

    // ── Init ──────────────────────────────────────────────────────────────────
    void OnEnable()
    {
        EscapeItem.OnItemPickedUp += OnItemPickedUp;
    }

    void OnDisable()
    {
        EscapeItem.OnItemPickedUp -= OnItemPickedUp;
    }

    void Start()
    {
        BuildChecklist();
        UpdateUI();

        if (LockIndicator) LockIndicator.SetActive(true);

        // Setup trigger collider
        var col = GetComponent<Collider>();
        if (col == null)
        {
            var sphere     = gameObject.AddComponent<SphereCollider>();
            sphere.radius  = InteractRadius;
            sphere.isTrigger = true;
        }
    }

    void Update()
    {
        if (!_playerNear || _isOpening) return;

        bool pressE = InputManager.Instance != null
            ? InputManager.Instance.GetKeyDown(InputManager.GameAction.Interact)
            : Input.GetKeyDown(KeyCode.E);

        if (!pressE) return;

        if (_isUnlocked)
            StartCoroutine(OpenDoorRoutine());
        else
        {
            AudioManager.Instance?.PlaySFX(DoorLockedSFX);
            InteractionPromptUI.Instance?.ShowPrompt(LockedPrompt);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playerNear = true;
        InteractionPromptUI.Instance?.ShowPrompt(
            _isUnlocked ? UnlockedPrompt : LockedPrompt);

        if (_isUnlocked && DoorUnlockedSFX != null)
            AudioManager.Instance?.PlaySFX(DoorUnlockedSFX, 0.5f);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playerNear = false;
        InteractionPromptUI.Instance?.HidePrompt();
    }

    // ── Item Collection ───────────────────────────────────────────────────────
    private void OnItemPickedUp(EscapeItem item)
    {
        if (!RequiredItemIds.Contains(item.ItemId)) return;
        if (_collectedIds.Contains(item.ItemId))    return;

        _collectedIds.Add(item.ItemId);
        UpdateUI();
        UpdateChecklistRow(item.ItemId, true);

        // Cek apakah semua item sudah terkumpul
        if (_collectedIds.Count >= RequiredItemIds.Count)
            UnlockDoor();
    }

    private void UnlockDoor()
    {
        _isUnlocked = true;

        if (DoorAnimator != null)
            DoorAnimator.SetTrigger(UnlockAnimTrigger);

        if (LockIndicator)
            LockIndicator.SetActive(false);

        if (DoorUnlockedSFX)
            AudioManager.Instance?.PlaySFX(DoorUnlockedSFX);

        if (StatusText)
            StatusText.text = "Pintu sudah terbuka!";

        if (_playerNear)
            InteractionPromptUI.Instance?.ShowPrompt(UnlockedPrompt);
    }

    // ── Open Door ─────────────────────────────────────────────────────────────
    private IEnumerator OpenDoorRoutine()
    {
        _isOpening = true;
        InteractionPromptUI.Instance?.HidePrompt();

        // Matikan movement player
        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = false;
            FirstPersonController.Instance.CanLook = false;
        }

        // SFX & animasi
        AudioManager.Instance?.PlaySFX(DoorOpenSFX);
        if (DoorAnimator) DoorAnimator.SetTrigger(OpenAnimTrigger);

        yield return new WaitForSeconds(1.2f);

        // Fade ke hitam
        if (FadeOverlay != null)
        {
            FadeOverlay.gameObject.SetActive(true);
            float t = 0f;
            while (t < FadeOutDuration)
            {
                t += Time.deltaTime;
                FadeOverlay.color = new Color(0f, 0f, 0f, t / FadeOutDuration);
                yield return null;
            }
            FadeOverlay.color = Color.black;
        }

        yield return new WaitForSeconds(0.3f);

        // Win / load scene
        if (TriggerWinOnEscape)
            GameEvents.PlayerEscaped();

        if (NextSceneBuildIndex >= 0)
            GameManager.Instance?.LoadGame(NextSceneBuildIndex);
    }

    // ── Checklist UI ──────────────────────────────────────────────────────────
    private void BuildChecklist()
    {
        if (ChecklistRoot == null || ChecklistRowPrefab == null) return;

        foreach (var id in RequiredItemIds)
        {
            var row = Instantiate(ChecklistRowPrefab, ChecklistRoot);
            var txt = row.GetComponentInChildren<TextMeshProUGUI>();
            if (txt) txt.text = id;
            _checklistRows[id] = row;
        }
    }

    private void UpdateChecklistRow(string id, bool completed)
    {
        if (!_checklistRows.TryGetValue(id, out var row)) return;
        var txt = row.GetComponentInChildren<TextMeshProUGUI>();
        if (txt) txt.color = completed ? Color.green : Color.white;

        // Strikethrough
        if (txt) txt.fontStyle = completed
            ? FontStyles.Strikethrough
            : FontStyles.Normal;
    }

    private void UpdateUI()
    {
        if (StatusText)
            StatusText.text = $"Item: {_collectedIds.Count}/{RequiredItemIds.Count}";
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = _isUnlocked ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, InteractRadius);
    }
}