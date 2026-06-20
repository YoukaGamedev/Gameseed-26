using System;

/// <summary>
/// GameEvents - Hub event statis global.
/// Semua sistem (TutorialUI, ObjectiveSystem, trigger-trigger di scene)
/// saling komunikasi lewat sini tanpa perlu saling reference langsung.
///
/// CARA PAKAI:
///   - Subscribe   : GameEvents.OnTutorialCompleted += MethodKamu;
///   - Unsubscribe : GameEvents.OnTutorialCompleted -= MethodKamu;
///     (WAJIB unsubscribe di OnDisable/OnDestroy biar gak memory leak / error)
///   - Trigger     : GameEvents.TutorialCompleted();
/// </summary>
public static class GameEvents
{
    // ── Objective Awal : Iklan Es Krim ───────────────────────────────────────
    /// <summary>Dipanggil saat player membaca / berinteraksi dengan iklan es krim.</summary>
    public static event Action OnIceCreamAdvertisementRead;
    public static void IceCreamAdvertisementRead() => OnIceCreamAdvertisementRead?.Invoke();

    // ── Cutscene ──────────────────────────────────────────────────────────────
    /// <summary>Dipanggil saat IntroCutscene selesai dan kontrol sudah diserahkan ke player.</summary>
    public static event Action OnCutsceneCompleted;
    public static void CutsceneCompleted() => OnCutsceneCompleted?.Invoke();

    // ── Tutorial ──────────────────────────────────────────────────────────────
    /// <summary>Dipanggil saat seluruh step tutorial movement selesai.</summary>
    public static event Action OnTutorialCompleted;
    public static void TutorialCompleted() => OnTutorialCompleted?.Invoke();

    // ── Objective: lifecycle umum ────────────────────────────────────────────
    /// <summary>Dipanggil setiap objective baru dimulai. Param: ObjectiveData.</summary>
    public static event Action<ObjectiveData> OnObjectiveStarted;
    public static void ObjectiveStarted(ObjectiveData data) => OnObjectiveStarted?.Invoke(data);

    /// <summary>Dipanggil setiap objective selesai. Param: ObjectiveData.</summary>
    public static event Action<ObjectiveData> OnObjectiveCompleted;
    public static void ObjectiveCompleted(ObjectiveData data) => OnObjectiveCompleted?.Invoke(data);

    // ── Objective spesifik: Es Krim ──────────────────────────────────────────
    /// <summary>Dipanggil saat player MASUK area kedai es krim (belum beli).</summary>
    public static event Action OnPlayerReachedIceCreamStall;
    public static void PlayerReachedIceCreamStall() => OnPlayerReachedIceCreamStall?.Invoke();

    /// <summary>Dipanggil saat player KELUAR area kedai.</summary>
    public static event Action OnPlayerLeftIceCreamStall;
    public static void PlayerLeftIceCreamStall() => OnPlayerLeftIceCreamStall?.Invoke();

    /// <summary>Dipanggil saat player benar-benar membeli es krim (tekan E di dalam area).</summary>
    public static event Action OnIceCreamPurchased;
    public static void IceCreamPurchased() => OnIceCreamPurchased?.Invoke();

    /// <summary>Dipanggil saat reward kaset bonus diberikan ke player.</summary>
    public static event Action OnBonusKasetReceived;
    public static void BonusKasetReceived() => OnBonusKasetReceived?.Invoke();

    // ── Interact prompt umum (opsional dipakai UI "Tekan E") ─────────────────
    /// <summary>show = true untuk tampilkan prompt, false untuk sembunyikan.</summary>
    public static event Action<bool, string> OnInteractPromptChanged;
    public static void InteractPromptChanged(bool show, string label = "") => OnInteractPromptChanged?.Invoke(show, label);

    // ── Inventory ─────────────────────────────────────────────────────────────
    /// <summary>Dipanggil setiap kali isi inventory berubah (item ditambah/dihapus).
    /// InventoryUI mendengarkan ini untuk refresh tampilan grid.</summary>
    public static event Action OnInventoryChanged;
    public static void InventoryChanged() => OnInventoryChanged?.Invoke();

    /// <summary>Dipanggil saat player mengambil item collectible dari dunia.
    /// Param: itemId item yang dipungut (misal "obeng", "tang").</summary>
    public static event Action<string> OnItemCollected;
    public static void ItemCollected(string itemId) => OnItemCollected?.Invoke(itemId);

    // ── Scene Transition ──────────────────────────────────────────────────────
    /// <summary>Dipanggil saat player masuk trigger area rumah (scene 1 -> scene rumah).
    /// HouseEntranceTrigger invoke ini sesaat sebelum LoadScene dipanggil,
    /// supaya sistem lain (misal fade overlay) bisa bereaksi dulu.</summary>
    public static event Action OnPlayerEnteringHouse;
    public static void PlayerEnteringHouse() => OnPlayerEnteringHouse?.Invoke();

    /// <summary>Dipanggil di scene rumah saat scene selesai dimuat dan siap dimainkan.</summary>
    public static event Action OnHouseSceneReady;
    public static void HouseSceneReady() => OnHouseSceneReady?.Invoke();

    // ── Objective spesifik: Rumah ─────────────────────────────────────────────
    /// <summary>Dipanggil saat player sampai di rumah (setelah scene rumah dimuat).</summary>
    public static event Action OnPlayerArrivedHome;
    public static void PlayerArrivedHome() => OnPlayerArrivedHome?.Invoke();

    /// <summary>Dipanggil saat player mencoba menyalakan TV/tape player dan gagal
    /// (trigger objective "cari tang dan obeng").</summary>
    public static event Action OnCassettePlayerBroken;
    public static void CassettePlayerBroken() => OnCassettePlayerBroken?.Invoke();

    // ── Collectible Tools ─────────────────────────────────────────────────────
    /// <summary>Dipanggil saat player mengambil obeng.</summary>
    public static event Action OnScrewdriverCollected;
    public static void ScrewdriverCollected() => OnScrewdriverCollected?.Invoke();

    /// <summary>Dipanggil saat player mengambil tang.</summary>
    public static event Action OnPliersCollected;
    public static void PliersCollected() => OnPliersCollected?.Invoke();

    // ── Puzzle: Perbaikan Tape Player ─────────────────────────────────────────
    /// <summary>Dipanggil saat player membuka mini-game puzzle perbaikan tape player.</summary>
    public static event Action OnRepairPuzzleStarted;
    public static void RepairPuzzleStarted() => OnRepairPuzzleStarted?.Invoke();

    /// <summary>Dipanggil saat fase obeng selesai (baut sudah dikendurkan, casing terbuka).
    /// CassettePlayerRepair menggunakan ini untuk lanjut ke fase tang.</summary>
    public static event Action OnScrewdriverPhaseCompleted;
    public static void ScrewdriverPhaseCompleted() => OnScrewdriverPhaseCompleted?.Invoke();

    /// <summary>Dipanggil saat fase tang selesai (sampah/pita sudah dicabut).</summary>
    public static event Action OnPliersPhaseCompleted;
    public static void PliersPhaseCompleted() => OnPliersPhaseCompleted?.Invoke();

    /// <summary>Dipanggil saat SEMUA fase puzzle selesai — tape player sudah diperbaiki.</summary>
    public static event Action OnRepairPuzzleCompleted;
    public static void RepairPuzzleCompleted() => OnRepairPuzzleCompleted?.Invoke();

    /// <summary>Dipanggil saat player menutup/membatalkan puzzle (tekan Escape di tengah).</summary>
    public static event Action OnRepairPuzzleCancelled;
    public static void RepairPuzzleCancelled() => OnRepairPuzzleCancelled?.Invoke();

    // ── Akhir Game (placeholder, bisa dipakai nanti) ──────────────────────────
    /// <summary>Dipanggil saat kaset berhasil diputar — akhir dari alur cerita.</summary>
    public static event Action OnCassettePlaybackStarted;
    public static void CassettePlaybackStarted() => OnCassettePlaybackStarted?.Invoke();
}