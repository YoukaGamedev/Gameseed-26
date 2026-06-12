using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// NPCController - NPC dengan physics solid, interaksi dialog,
/// idle animation, dan optional patrol/follow.
///
/// HIERARCHY:
///   NPC [NPCController + CapsuleCollider + Rigidbody + NavMeshAgent]
///   └── Model [MeshRenderer / SkinnedMeshRenderer]
///       └── (Animator jika ada animasi)
///   └── InteractTrigger [CapsuleCollider - IsTrigger, radius lebih besar]
///   └── NameTag [optional - Canvas World Space]
///
/// SETUP CEPAT:
///   1. Buat Capsule GameObject
///   2. Add NPCController
///   3. Klik "Auto Setup" di Inspector (atau jalankan scene)
///   4. Assign DialogData
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
[RequireComponent(typeof(Rigidbody))]
public class NPCController : MonoBehaviour
{
    // ── Identity ──────────────────────────────────────────────────────────────
    [Header("Identity")]
    public string NPCName        = "Villager";
    public Sprite Portrait;

    // ── Dialog ────────────────────────────────────────────────────────────────
    [Header("Dialog")]
    public DialogData[] Dialogs;
    [Tooltip("Kalau true, dialog berganti setiap kali berinteraksi.")]
    public bool CycleDialogs     = true;
    private int _dialogIndex     = 0;

    // ── Interaction ───────────────────────────────────────────────────────────
    [Header("Interaction")]
    public string InteractLabel  = "Talk";
    public float  InteractRadius = 2.0f;
    [Tooltip("NPC menoleh ke player saat dialog.")]
    public bool   FacePlayerOnTalk = true;
    public float  FaceSpeed        = 5f;

    // ── Physics ───────────────────────────────────────────────────────────────
    [Header("Physics")]
    public float Height          = 1.8f;
    public float Radius          = 0.3f;

    // ── Behavior ──────────────────────────────────────────────────────────────
    [Header("Behavior")]
    public NPCBehavior Behavior  = NPCBehavior.Idle;
    public Transform[] PatrolPoints;
    public float PatrolWaitTime  = 2f;
    public float MoveSpeed       = 1.5f;

    // ── Audio ─────────────────────────────────────────────────────────────────
    [Header("Audio")]
    public AudioClip[] IdleSounds;
    public float IdleSoundInterval = 8f;

    // ── Visuals ───────────────────────────────────────────────────────────────
    [Header("Visuals")]
    public Animator Animator;
    public string   AnimWalk    = "Walk";
    public string   AnimTalk    = "Talk";
    public string   AnimIdle    = "Idle";

    public enum NPCBehavior { Idle, Patrol, Follow }

    // ── Private ───────────────────────────────────────────────────────────────
    private CapsuleCollider _col;
    private Rigidbody       _rb;
    private NavMeshAgent    _agent;
    private bool            _isTalking       = false;
    private bool            _playerNearby    = false;
    private GameObject      _player;
    private int             _patrolIndex     = 0;
    private float           _patrolWaitTimer = 0f;
    private float           _idleSoundTimer  = 0f;
    private bool            _waitingAtPoint  = false;

    // ── Init ──────────────────────────────────────────────────────────────────
    void Awake()
    {
        SetupPhysics();
        SetupInteractTrigger();

        _agent = GetComponent<NavMeshAgent>();
        if (_agent != null)
        {
            _agent.speed        = MoveSpeed;
            _agent.radius       = Radius;
            _agent.height       = Height;
            _agent.stoppingDistance = 0.5f;
        }

        if (Animator == null)
            Animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        _player = GameObject.FindWithTag("Player");

        // Subscribe ke dialog events
        DialogManager.OnDialogEnd += OnDialogEnded;
    }

    void OnDestroy()
    {
        DialogManager.OnDialogEnd -= OnDialogEnded;
    }

    // ── Physics Setup ─────────────────────────────────────────────────────────
    private void SetupPhysics()
    {
        // ── Collider solid (tidak bisa ditembus) ─────────────────────────────
        _col               = GetComponent<CapsuleCollider>();
        _col.height        = Height;
        _col.radius        = Radius;
        _col.center        = new Vector3(0, Height * 0.5f, 0);
        _col.isTrigger     = false;   // ← SOLID, tidak trigger

        // ── Rigidbody — tidak jatuh, tidak berputar ──────────────────────────
        _rb                      = GetComponent<Rigidbody>();
        _rb.mass                 = 70f;
        _rb.linearDamping        = 10f;
        _rb.angularDamping       = 10f;
        _rb.freezeRotation       = true;   // ← tidak bisa ditumbangkan
        _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        _rb.useGravity           = true;
        _rb.constraints          = RigidbodyConstraints.FreezeRotation;
    }

    // ── Interact Trigger Setup ────────────────────────────────────────────────
    private void SetupInteractTrigger()
    {
        // Buat collider kedua sebagai trigger untuk deteksi player nearby
        // Cari kalau sudah ada
        CapsuleCollider trigger = null;
        foreach (var c in GetComponents<CapsuleCollider>())
        {
            if (c.isTrigger) { trigger = c; break; }
        }
        if (trigger == null)
            trigger = gameObject.AddComponent<CapsuleCollider>();

        trigger.isTrigger = true;
        trigger.height    = Height;
        trigger.radius    = InteractRadius;
        trigger.center    = new Vector3(0, Height * 0.5f, 0);
    }

    // ── Update ────────────────────────────────────────────────────────────────
    void Update()
    {
        if (_isTalking)
        {
            HandleFacePlayer();
            return;
        }

        HandleBehavior();
        HandleIdleSound();
        HandleInteractInput();
    }

    // ── Behavior ─────────────────────────────────────────────────────────────
    private void HandleBehavior()
    {
        if (_agent == null || !_agent.isOnNavMesh) return;

        switch (Behavior)
        {
            case NPCBehavior.Idle:
                _agent.isStopped = true;
                PlayAnim(AnimIdle);
                break;

            case NPCBehavior.Patrol:
                HandlePatrol();
                break;

            case NPCBehavior.Follow:
                HandleFollow();
                break;
        }
    }

    private void HandlePatrol()
    {
        if (PatrolPoints == null || PatrolPoints.Length == 0) return;

        if (_waitingAtPoint)
        {
            _agent.isStopped = true;
            PlayAnim(AnimIdle);
            _patrolWaitTimer -= Time.deltaTime;
            if (_patrolWaitTimer <= 0f)
            {
                _waitingAtPoint = false;
                _patrolIndex    = (_patrolIndex + 1) % PatrolPoints.Length;
            }
            return;
        }

        var target = PatrolPoints[_patrolIndex];
        if (target == null) return;

        _agent.isStopped    = false;
        _agent.SetDestination(target.position);
        PlayAnim(AnimWalk);

        float dist = Vector3.Distance(transform.position, target.position);
        if (dist < 0.6f)
        {
            _waitingAtPoint  = true;
            _patrolWaitTimer = PatrolWaitTime;
        }
    }

    private void HandleFollow()
    {
        if (_player == null) return;
        float dist = Vector3.Distance(transform.position, _player.transform.position);

        if (dist > 2.5f)
        {
            _agent.isStopped = false;
            _agent.SetDestination(_player.transform.position);
            PlayAnim(AnimWalk);
        }
        else
        {
            _agent.isStopped = true;
            PlayAnim(AnimIdle);
        }
    }

    // ── Interact Input ────────────────────────────────────────────────────────
    private void HandleInteractInput()
    {
        if (!_playerNearby) return;

        bool pressed = InputManager.Instance != null
            ? InputManager.Instance.GetKeyDown(InputManager.GameAction.Interact)
            : Input.GetKeyDown(KeyCode.E);

        if (pressed) StartTalk();
    }

    // ── Talk ──────────────────────────────────────────────────────────────────
    public void StartTalk()
    {
        if (_isTalking || Dialogs == null || Dialogs.Length == 0) return;
        if (DialogManager.Instance == null) return;

        _isTalking = true;

        // Stop movement
        if (_agent != null) _agent.isStopped = true;

        PlayAnim(AnimTalk);

        var dialog = Dialogs[_dialogIndex];
        DialogManager.Instance.StartDialog(dialog);

        if (CycleDialogs)
            _dialogIndex = (_dialogIndex + 1) % Dialogs.Length;
    }

    private void OnDialogEnded()
    {
        _isTalking = false;
        PlayAnim(AnimIdle);

        if (_agent != null) _agent.isStopped = false;
    }

    // ── Face Player ───────────────────────────────────────────────────────────
    private void HandleFacePlayer()
    {
        if (!FacePlayerOnTalk || _player == null) return;

        Vector3 dir = _player.transform.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;

        Quaternion target = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, target,
                                               FaceSpeed * Time.deltaTime);
    }

    // ── Trigger Detection (player nearby) ────────────────────────────────────
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playerNearby = true;

        // Tampilkan prompt
        string key = InputManager.Instance != null
            ? InputManager.Instance.GetBindingName(InputManager.GameAction.Interact)
            : "E";
        InteractionPromptUI.Instance?.ShowPrompt($"{NPCName}");
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        _playerNearby = false;
        InteractionPromptUI.Instance?.HidePrompt();
    }

    // ── Audio ─────────────────────────────────────────────────────────────────
    private void HandleIdleSound()
    {
        if (IdleSounds == null || IdleSounds.Length == 0) return;
        _idleSoundTimer -= Time.deltaTime;
        if (_idleSoundTimer <= 0f)
        {
            _idleSoundTimer = IdleSoundInterval + Random.Range(-2f, 2f);
            var clip = IdleSounds[Random.Range(0, IdleSounds.Length)];
            AudioManager.Instance?.PlaySFX(clip, 0.4f,
                                            Random.Range(0.95f, 1.05f));
        }
    }

    // ── Animator Helper ───────────────────────────────────────────────────────
    private void PlayAnim(string stateName)
    {
        if (Animator == null || string.IsNullOrEmpty(stateName)) return;
        Animator.Play(stateName);
    }

    // ── Gizmos ────────────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        // Solid collider
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * Height * 0.5f, Radius);

        // Interact radius
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * Height * 0.5f, InteractRadius);

        // Patrol path
        if (PatrolPoints != null && PatrolPoints.Length > 1)
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < PatrolPoints.Length; i++)
            {
                if (PatrolPoints[i] == null) continue;
                Gizmos.DrawSphere(PatrolPoints[i].position, 0.2f);
                int next = (i + 1) % PatrolPoints.Length;
                if (PatrolPoints[next] != null)
                    Gizmos.DrawLine(PatrolPoints[i].position,
                                    PatrolPoints[next].position);
            }
        }
    }
}