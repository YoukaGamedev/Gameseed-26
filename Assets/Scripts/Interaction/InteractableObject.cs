using UnityEngine;

/// <summary>
/// InteractableObject - Base class for all interactable objects.
/// Attach to any GameObject. Override OnInteract() in subclasses.
/// </summary>
public class InteractableObject : MonoBehaviour
{
    [Header("Interaction")]
    public string    InteractLabel    = "Interact";
    public string    KeyHint          = "[E]";
    public float     InteractRange    = 2.5f;
    public bool      Repeatable       = true;
    public bool      HighlightOnHover = true;

    [Header("Dialog (optional)")]
    public DialogData Dialog;

    [Header("Audio")]
    public AudioClip InteractSFX;

    public bool IsInteractable { get; set; } = true;
    private bool      _hasInteracted;
    private Renderer[] _renderers;
    private MaterialPropertyBlock _mpb;
    private static readonly int _emissionID = Shader.PropertyToID("_EmissionColor");

    protected virtual void Awake()
    {
        _renderers = GetComponentsInChildren<Renderer>();
        _mpb       = new MaterialPropertyBlock();
    }

    public void Interact(GameObject interactor)
    {
        if (!IsInteractable) return;
        if (_hasInteracted && !Repeatable) return;
        _hasInteracted = true;

        AudioManager.Instance?.PlaySFX(InteractSFX);
        if (Dialog != null) DialogManager.Instance?.StartDialog(Dialog);
        OnInteract(interactor);
        if (!Repeatable) IsInteractable = false;
    }

    protected virtual void OnInteract(GameObject interactor) { }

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

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, InteractRange);
    }
}
