using UnityEngine;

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

    private void HandleDialogFinished()
    {
        DialogManager.OnDialogFinished -= HandleDialogFinished;

        Debug.Log("Dialog iklan selesai");

        GameEvents.IceCreamAdvertisementRead();
    }

    private void OnDestroy()
    {
        DialogManager.OnDialogFinished -= HandleDialogFinished;
    }
}