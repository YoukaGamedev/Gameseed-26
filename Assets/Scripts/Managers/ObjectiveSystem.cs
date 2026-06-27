using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ObjectiveSystem - Manager untuk urutan objective di game.
///
/// FLOW LENGKAP:
///   Tutorial selesai -> objective 0 langsung aktif: "Baca iklan es krim"
///   0. "Baca iklan es krim"            -> selesai: OnIceCreamAdvertisementRead
///   1. "Pergi ke kedai es krim"        -> selesai: OnPlayerReachedIceCreamStall
///   2. "Beli es krim (tekan E)"        -> selesai: OnIceCreamPurchased
///   3. "Pulang ke rumah"               -> selesai: OnPlayerArrivedHome
///   4. "Coba putar kaset di TV"        -> selesai: OnCassettePlayerBroken
///   5. "Cari obeng & tang di rumah"    -> selesai: OnScrewdriverCollected + OnPliersCollected
///   6. "Benerin tape player"           -> selesai: OnRepairPuzzleCompleted
///   7. "Putar kaset!"                  -> selesai: OnCassettePlaybackStarted
/// </summary>
public class ObjectiveSystem : MonoBehaviour
{
    [System.Serializable]
    public class ObjectiveDefinition
    {
        public string Id;

        [TextArea]
        public string Description;

        public ObjectiveTriggerType TriggerType;
    }

    public enum ObjectiveTriggerType
    {
        ReadIceCreamAd,
        ReachIceCreamStall,
        BuyIceCream,
        GoHome,
        TryCassettePlayer,
        CollectBothTools,
        RepairCassettePlayer,
        PlayCassette,
        TalkToNPC,
        CollectItem,
        Custom
    }

    [Header("Animation")]
    public UIAnimator ObjectiveAnimator;
    public UIAnimator CompletedPopupAnimator;

    [Header("HUD References")]
    public GameObject ObjectivePanelRoot;
    public Text       ObjectiveLabel;

    [Header("Popup Selesai")]
    public GameObject CompletedPopupRoot;
    public Text       CompletedPopupLabel;
    public float      CompletedPopupDuration = 1.6f;

    [Header("Objectives")]
    public List<ObjectiveDefinition> Objectives = new List<ObjectiveDefinition>
    {
        new ObjectiveDefinition { Id = "obj_read_ad",    Description = "Baca iklan es krim",                  TriggerType = ObjectiveTriggerType.ReadIceCreamAd        },
        new ObjectiveDefinition { Id = "obj_go_stall",   Description = "Pergi ke kedai es krim",              TriggerType = ObjectiveTriggerType.ReachIceCreamStall    },
        new ObjectiveDefinition { Id = "obj_buy",        Description = "Beli es krim (tekan E)",              TriggerType = ObjectiveTriggerType.BuyIceCream           },
        new ObjectiveDefinition { Id = "obj_go_home",    Description = "Pulang ke rumah",                     TriggerType = ObjectiveTriggerType.GoHome                },
        new ObjectiveDefinition { Id = "obj_try_tape",   Description = "Coba putar kaset di TV",             TriggerType = ObjectiveTriggerType.TryCassettePlayer     },
        new ObjectiveDefinition { Id = "obj_find_tools", Description = "Cari obeng & tang di sekitar rumah",  TriggerType = ObjectiveTriggerType.CollectBothTools      },
        new ObjectiveDefinition { Id = "obj_repair",     Description = "Benerin tape player",                 TriggerType = ObjectiveTriggerType.RepairCassettePlayer  },
        new ObjectiveDefinition { Id = "obj_play",       Description = "Putar kaset!",                       TriggerType = ObjectiveTriggerType.PlayCassette          },
    };

    [Header("Audio")]
    public AudioClip ObjectiveStartSound;
    public AudioClip ObjectiveCompleteSound;
    public AudioSource AudioSource;

    // Internal
    private ObjectiveData _currentObjective;
    private Coroutine     _popupRoutine;
    private int           _currentObjectiveIndex = -1;
    private bool          _hasObeng = false;
    private bool          _hasTang  = false;

    // ── Subscribe ─────────────────────────────────────────────────────────────
    void OnEnable()
    {
        GameEvents.OnTutorialCompleted          += HandleTutorialCompleted;
        GameEvents.OnIceCreamAdvertisementRead  += HandleAdRead;
        GameEvents.OnPlayerReachedIceCreamStall += HandlePlayerReachedStall;
        GameEvents.OnIceCreamPurchased          += HandleIceCreamPurchased;
        GameEvents.OnPlayerArrivedHome          += HandleArrivedHome;
        GameEvents.OnCassettePlayerBroken       += HandleCassettePlayerBroken;
        GameEvents.OnScrewdriverCollected       += HandleScrewdriverCollected;
        GameEvents.OnPliersCollected            += HandlePliersCollected;
        GameEvents.OnRepairPuzzleCompleted      += HandleRepairCompleted;
        GameEvents.OnCassettePlaybackStarted    += HandleCassetteStarted;
    }

    void OnDisable()
    {
        GameEvents.OnTutorialCompleted          -= HandleTutorialCompleted;
        GameEvents.OnIceCreamAdvertisementRead  -= HandleAdRead;
        GameEvents.OnPlayerReachedIceCreamStall -= HandlePlayerReachedStall;
        GameEvents.OnIceCreamPurchased          -= HandleIceCreamPurchased;
        GameEvents.OnPlayerArrivedHome          -= HandleArrivedHome;
        GameEvents.OnCassettePlayerBroken       -= HandleCassettePlayerBroken;
        GameEvents.OnScrewdriverCollected       -= HandleScrewdriverCollected;
        GameEvents.OnPliersCollected            -= HandlePliersCollected;
        GameEvents.OnRepairPuzzleCompleted      -= HandleRepairCompleted;
        GameEvents.OnCassettePlaybackStarted    -= HandleCassetteStarted;
    }

    void Start()
    {
        if (ObjectiveAnimator != null)
            ObjectiveAnimator.HideImmediate();
        else if (ObjectivePanelRoot != null)
            ObjectivePanelRoot.SetActive(false);

        if (CompletedPopupAnimator != null)
            CompletedPopupAnimator.HideImmediate();
        else if (CompletedPopupRoot != null)
            CompletedPopupRoot.SetActive(false);
    }

    // ── Event Handlers ────────────────────────────────────────────────────────

    /// <summary>
    /// Tutorial selesai = player sudah bisa gerak. Tapi panel objective belum muncul —
    /// objective baru aktif saat player sendiri mentrigger iklan es krim.
    /// </summary>
    private void HandleTutorialCompleted() { /* sengaja kosong, tunggu player baca iklan */ }

    /// <summary>
    /// Player membaca iklan -> obj 0 ("Baca iklan") selesai seketika tanpa ditampilkan,
    /// langsung advance ke obj 1 ("Pergi ke kedai") yang pertama kali tampil di layar.
    /// </summary>
    public void HandleAdRead()
    {
        if (_currentObjectiveIndex >= 0) return;   // sudah pernah baca, abaikan

        // Tandai obj 0 selesai secara internal tanpa tampilkan panel
        _currentObjectiveIndex = 0;
        _currentObjective = new ObjectiveData(Objectives[0].Id, Objectives[0].Description);
        _currentObjective.IsCompleted = true;
        GameEvents.ObjectiveCompleted(_currentObjective);

        // Obj 1 = yang pertama MUNCUL di layar player
        StartObjective(1);
    }

    public void HandlePlayerReachedStall() => TryCompleteAndAdvance(ObjectiveTriggerType.ReachIceCreamStall);
    public void HandleIceCreamPurchased()  => TryCompleteAndAdvance(ObjectiveTriggerType.BuyIceCream);
    private void HandleArrivedHome()        => TryCompleteAndAdvance(ObjectiveTriggerType.GoHome);
    private void HandleCassettePlayerBroken() => TryCompleteAndAdvance(ObjectiveTriggerType.TryCassettePlayer);
    private void HandleRepairCompleted()    => TryCompleteAndAdvance(ObjectiveTriggerType.RepairCassettePlayer);
    private void HandleCassetteStarted()    => TryCompleteAndAdvance(ObjectiveTriggerType.PlayCassette);

    private void HandleScrewdriverCollected()
    {
        _hasObeng = true;
        CheckBothToolsCollected();
    }

    private void HandlePliersCollected()
    {
        _hasTang = true;
        CheckBothToolsCollected();
    }

    private void CheckBothToolsCollected()
    {
        if (_hasObeng && _hasTang)
            TryCompleteAndAdvance(ObjectiveTriggerType.CollectBothTools);
    }

    // ── Core Logic ────────────────────────────────────────────────────────────
    private void TryCompleteAndAdvance(ObjectiveTriggerType triggerType)
    {
        if (_currentObjectiveIndex < 0 || _currentObjectiveIndex >= Objectives.Count)
            return;

        if (Objectives[_currentObjectiveIndex].TriggerType != triggerType)
            return;

        CompleteCurrentObjective();
        StartNextObjective();
    }

    public void StartObjective(int index)
    {
        if (index < 0 || index >= Objectives.Count) return;

        _currentObjectiveIndex = index;
        var def = Objectives[index];

        _currentObjective = new ObjectiveData(def.Id, def.Description);

        if (ObjectiveLabel != null)
            ObjectiveLabel.text = def.Description;

        if (ObjectiveStartSound != null && AudioSource != null)
            AudioSource.PlayOneShot(ObjectiveStartSound);

        StartCoroutine(ShowObjectivePanelRoutine());

        GameEvents.ObjectiveStarted(_currentObjective);
    }

    private IEnumerator ShowObjectivePanelRoutine()
    {
        if (ObjectiveAnimator != null)
        {
            // Panel sudah visible (objective sebelumnya masih tampil)?
            // Cukup update teks saja, tidak perlu animasi ulang.
            if (ObjectiveAnimator.IsVisible)
                yield break;

            bool done = false;
            ObjectiveAnimator.Show(() => done = true);
            yield return new WaitUntil(() => done);
        }
        else if (ObjectivePanelRoot != null)
        {
            ObjectivePanelRoot.SetActive(true);
        }
    }

    public void StartNextObjective()
    {
        int next = _currentObjectiveIndex + 1;

        if (next >= Objectives.Count)
        {
            // Semua objective selesai — sembunyikan panel
            if (ObjectiveAnimator != null)
                ObjectiveAnimator.Hide();
            else if (ObjectivePanelRoot != null)
                ObjectivePanelRoot.SetActive(false);

            return;
        }

        StartObjective(next);
    }

    public void CompleteCurrentObjective()
    {
        if (_currentObjective == null) return;

        _currentObjective.IsCompleted = true;

        if (ObjectiveCompleteSound != null && AudioSource != null)
            AudioSource.PlayOneShot(ObjectiveCompleteSound);

        GameEvents.ObjectiveCompleted(_currentObjective);
        ShowCompletedPopup(_currentObjective.Description);
    }

    private void ShowCompletedPopup(string text)
    {
        if (CompletedPopupRoot == null && CompletedPopupAnimator == null) return;

        if (_popupRoutine != null)
            StopCoroutine(_popupRoutine);

        _popupRoutine = StartCoroutine(PopupRoutine(text));
    }

    private IEnumerator PopupRoutine(string text)
    {
        if (CompletedPopupLabel != null)
            CompletedPopupLabel.text = $"Selesai: {text}";

        if (CompletedPopupAnimator != null)
        {
            bool shown = false;
            CompletedPopupAnimator.Show(() => shown = true);
            yield return new WaitUntil(() => shown);
        }
        else if (CompletedPopupRoot != null)
        {
            CompletedPopupRoot.SetActive(true);
        }

        yield return new WaitForSeconds(CompletedPopupDuration);

        if (CompletedPopupAnimator != null)
        {
            bool hidden = false;
            CompletedPopupAnimator.Hide(() => hidden = true);
            yield return new WaitUntil(() => hidden);
        }
        else if (CompletedPopupRoot != null)
        {
            CompletedPopupRoot.SetActive(false);
        }
    }

    // ── Public Helper ─────────────────────────────────────────────────────────
    public ObjectiveData GetCurrentObjective() => _currentObjective;
}