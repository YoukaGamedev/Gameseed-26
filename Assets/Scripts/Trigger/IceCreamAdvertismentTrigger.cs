using UnityEngine;

/// <summary>
/// IceCreamAdvertisement - Iklan es krim yang bisa diinteraksi player.
///
/// FLOW:
///   Player berinteraksi (via sistem InteractableObject) -> DialogManager tampilkan dialog iklan
///   -> Dialog selesai -> GameEvents.IceCreamAdvertisementRead()
///   -> ObjectiveSystem: selesaikan obj 0 ("Baca iklan"), mulai obj 1 ("Pergi ke kedai")
///
/// CARA PAKAI:
///   - Attach ke GameObject papan iklan / poster di scene
///   - Setup dialog iklan di DialogManager seperti biasa
///   - Tidak perlu assign apapun di Inspector selain yang dibutuhkan InteractableObject
/// </summary>
public class IceCreamAdvertisement : InteractableObject
{
    private bool _alreadyRead;

    protected override void OnInteract(GameObject interactor)
    {
        if (_alreadyRead)
            return;

        _alreadyRead = true;

        DialogManager.OnDialogFinished += HandleDialogFinished;
    }

    public void HandleDialogFinished()
    {
        DialogManager.OnDialogFinished -= HandleDialogFinished;

        Debug.Log("[IceCreamAdvertisement] Dialog iklan selesai.");

        GameEvents.IceCreamAdvertisementRead();
    }

    private void OnDestroy()
    {
        // Pastikan tidak ada listener yang tersisa kalau object dihancurkan
        // sebelum dialog selesai (misal scene di-reload saat dialog masih terbuka)
        DialogManager.OnDialogFinished -= HandleDialogFinished;
    }
}