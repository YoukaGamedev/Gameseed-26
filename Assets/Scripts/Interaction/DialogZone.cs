using UnityEngine;

/// <summary>
/// DialogZone - Trigger zone that automatically starts a dialog
/// when the player enters it (no button press required).
/// Attach to a GameObject with a Trigger Collider.
///
/// Set Layer to "Interactable" and Collider to IsTrigger = true.
/// </summary>
public class DialogZone : MonoBehaviour
{
    [Header("Dialog")]
    public DialogData Dialog;
    [Tooltip("Only trigger once, or every time player enters?")]
    public bool OneShot = true;

    [Header("Optional Interaction Prompt")]
    [Tooltip("If true, shows prompt instead of auto-triggering.")]
    public bool RequireButtonPress = false;
    public string PromptLabel = "Talk";

    [Header("Audio")]
    public AudioClip EnterSFX;

    private bool _triggered = false;
    private bool _playerInside = false;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (_triggered && OneShot) return;

        _playerInside = true;
        AudioManager.Instance?.PlaySFX(EnterSFX, 0.4f);

        if (!RequireButtonPress)
            TriggerDialog();
        else
            InteractionPromptUI.Instance?.ShowPrompt(PromptLabel);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playerInside = false;
        if (RequireButtonPress)
            InteractionPromptUI.Instance?.HidePrompt();
    }

    void Update()
    {
        if (!_playerInside || !RequireButtonPress) return;
        bool press = InputManager.Instance != null
            ? InputManager.Instance.GetKeyDown(InputManager.GameAction.Interact)
            : Input.GetKeyDown(KeyCode.E);
        if (press) TriggerDialog();
    }

    private void TriggerDialog()
    {
        if (_triggered && OneShot) return;
        _triggered = true;
        if (Dialog != null)
            DialogManager.Instance?.StartDialog(Dialog);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.25f);
        var col = GetComponent<Collider>();
        if (col is BoxCollider box)
            Gizmos.DrawCube(transform.position + box.center,
                             Vector3.Scale(box.size, transform.lossyScale));
        else
            Gizmos.DrawSphere(transform.position, 3f);
    }
}
