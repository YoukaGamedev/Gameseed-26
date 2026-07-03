using UnityEngine;

/// <summary>
/// EscapeItem - Item yang bisa diambil player untuk membuka pintu keluar.
/// Attach ke setiap item yang perlu dikumpulkan.
///
/// SETUP:
///   - Attach ke GameObject item
///   - Tambah Collider (Is Trigger = true) atau biarkan InteractableObject handle
///   - Set ItemId yang unik (misal: "key_red", "fuse_box", "diary_page_1")
///   - Assign ke EscapeDoor.RequiredItems[]
/// </summary>
public class EscapeItem : MonoBehaviour
{
    [Header("Item Info")]
    public string  ItemId;
    public string  ItemName       = "Item";
    public string  PickupPrompt   = "Ambil";
    public Sprite  ItemIcon;

    [Header("Visual")]
    [Tooltip("Rotate item di dunia untuk menarik perhatian.")]
    public bool  FloatAndRotate   = true;
    public float RotateSpeed      = 45f;
    public float FloatAmplitude   = 0.15f;
    public float FloatSpeed       = 1.5f;

    [Header("Audio")]
    public AudioClip PickupSFX;
    public AudioClip HoverSFX;

    [Header("Effects")]
    public GameObject PickupParticle;

    // Events
    public static event System.Action<EscapeItem> OnItemPickedUp;

    private Vector3 _startPos;
    private bool    _pickedUp = false;
    private bool    _playerNear = false;

    void Start()
    {
        _startPos = transform.position;

        // Tambahkan trigger collider untuk proximity
        var col = GetComponent<Collider>();
        if (col == null)
        {
            var sphere = gameObject.AddComponent<SphereCollider>();
            sphere.radius    = 1.5f;
            sphere.isTrigger = true;
        }
    }

    void Update()
    {
        if (_pickedUp) return;

        // Float dan rotate
        if (FloatAndRotate)
        {
            transform.Rotate(0f, RotateSpeed * Time.deltaTime, 0f);
            float newY = _startPos.y + Mathf.Sin(Time.time * FloatSpeed) * FloatAmplitude;
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);
        }

        // Input ambil item
        if (_playerNear)
        {
            bool pressE = InputManager.Instance != null
                ? InputManager.Instance.GetKeyDown(InputManager.GameAction.Interact)
                : Input.GetKeyDown(KeyCode.E);

            if (pressE) Pickup();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (_pickedUp || !other.CompareTag("Player")) return;
        _playerNear = true;
        InteractionPromptUI.Instance?.ShowPrompt($"{PickupPrompt} {ItemName}");
        if (HoverSFX) AudioManager.Instance?.PlaySFX(HoverSFX, 0.3f);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playerNear = false;
        InteractionPromptUI.Instance?.HidePrompt();
    }

    public void Pickup()
    {
        if (_pickedUp) return;
        _pickedUp = true;

        InteractionPromptUI.Instance?.HidePrompt();
        AudioManager.Instance?.PlaySFX(PickupSFX);

        if (PickupParticle != null)
            Instantiate(PickupParticle, transform.position, Quaternion.identity);

        // Notify EscapeDoor dan sistem lain
        OnItemPickedUp?.Invoke(this);

        gameObject.SetActive(false);
    }
}