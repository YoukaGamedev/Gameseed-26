using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// AnomalyAI - Musuh/anomali yang mengejar player menggunakan NavMesh.
///
/// BEHAVIOR STATES:
///   Idle      → Diam di tempat, tidak tahu posisi player
///   Patrol    → Berjalan ke patrol point secara berurutan
///   Chase     → Berlari mengejar player (terdeteksi)
///   Stunned   → Kena item stun sementara waktu
///   Caught    → Menyentuh player → trigger Game Over
///
/// DETECTION:
///   - LineOfSight: raycast dari mata anomali ke player
///   - HearingRadius: kalau player lari dalam radius ini, langsung chase
///   - LoseRadius: jarak lebih besar, kalau player di luar ini saat chase → kembali patrol
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(BoxCollider))]
public class AnomalyAI : MonoBehaviour
{
    public static AnomalyAI Instance { get; private set; }

    // ── State ─────────────────────────────────────────────────────────────────
    public enum AnomalyState { Idle, Patrol, Chase, Stunned, Caught }
    public AnomalyState CurrentState { get; private set; } = AnomalyState.Patrol;

    // ── References ────────────────────────────────────────────────────────────
    [Header("References")]
    public Transform EyePosition;   // titik "mata" anomali untuk raycast
    public Transform Player;

    // ── Detection ─────────────────────────────────────────────────────────────
    [Header("Detection")]
    public float SightRange    = 12f;   // jarak pandang
    public float SightAngle    = 90f;   // sudut pandang (cone) dalam derajat
    public float HearingRadius = 6f;    // radius dengar saat player sprint
    public float LoseRadius    = 18f;   // jarak kehilangan player saat chase
    public LayerMask SightMask;         // layer untuk raycast (Default + obstacle)

    // ── Speed ─────────────────────────────────────────────────────────────────
    [Header("Speed")]
    public float PatrolSpeed = 2f;
    public float ChaseSpeed  = 5.5f;
    public float StunSpeed   = 0f;

    // ── Patrol ────────────────────────────────────────────────────────────────
    [Header("Patrol")]
    public Transform[] PatrolPoints;
    public float       PatrolWaitTime = 2f;
    private int        _patrolIndex   = 0;
    private float      _patrolWait    = 0f;
    private bool       _waitingAtPoint= false;

    // ── Chase ─────────────────────────────────────────────────────────────────
    [Header("Chase")]
    public float CatchDistance = 1.2f;     // jarak untuk trigger caught
    public float ChaseMemory   = 5f;       // detik chase terakhir posisi diketahui
    private Vector3 _lastKnownPos;
    private float   _chaseTimer = 0f;

    // ── Stun ──────────────────────────────────────────────────────────────────
    [Header("Stun")]
    public float StunDuration = 4f;
    private float _stunTimer  = 0f;

    // ── Audio ─────────────────────────────────────────────────────────────────
    [Header("Audio")]
    public AudioClip IdleSFX;
    public AudioClip ChaseSFX;
    public AudioClip CaughtSFX;
    public AudioClip StunSFX;
    private AudioSource _audioSource;
    private bool        _chaseAudioPlaying = false;

    // ── Events ────────────────────────────────────────────────────────────────
    public static event System.Action         OnAnomalySpotted;   // player terdeteksi
    public static event System.Action         OnAnomalyLost;      // player lolos
    public static event System.Action         OnPlayerCaught;     // game over

    // ── Private ───────────────────────────────────────────────────────────────
    private NavMeshAgent _agent;
    private bool         _playerDetected = false;

    // ── Init ──────────────────────────────────────────────────────────────────
    void Awake()
    {
        BoxCollider mesh = GetComponent<BoxCollider>();

        mesh.isTrigger = true;

        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _agent = GetComponent<NavMeshAgent>();
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();

        if (Player == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) Player = p.transform;
        }

        if (EyePosition == null) EyePosition = transform;

        if (SightMask.value == 0)
            SightMask = LayerMask.GetMask("Default", "Ground");

        SetState(AnomalyState.Patrol);
    }

    // ── Update ────────────────────────────────────────────────────────────────
    void Update()
    {
        if (Player == null) return;

        switch (CurrentState)
        {
            case AnomalyState.Idle:
                UpdateIdle();
                break;
            case AnomalyState.Patrol:
                UpdatePatrol();
                DetectPlayer();
                break;
            case AnomalyState.Chase:
                UpdateChase();
                break;
            case AnomalyState.Stunned:
                UpdateStunned();
                break;
        }
    }

    // ── State Machine ─────────────────────────────────────────────────────────
    private void SetState(AnomalyState newState)
    {
        CurrentState = newState;

        switch (newState)
        {
            case AnomalyState.Idle:
                _agent.isStopped = true;
                _agent.speed     = 0f;
                break;

            case AnomalyState.Patrol:
                _agent.isStopped = false;
                _agent.speed     = PatrolSpeed;
                StopChaseAudio();
                if (PatrolPoints != null && PatrolPoints.Length > 0)
                    _agent.SetDestination(PatrolPoints[_patrolIndex].position);
                break;

            case AnomalyState.Chase:
                _agent.isStopped = false;
                _agent.speed     = ChaseSpeed;
                _chaseTimer      = ChaseMemory;
                PlayChaseAudio();
                OnAnomalySpotted?.Invoke();
                break;

            case AnomalyState.Stunned:
                _agent.isStopped = true;
                _agent.speed     = StunSpeed;
                _stunTimer       = StunDuration;
                StopChaseAudio();
                AudioManager.Instance?.PlaySFX(StunSFX);
                break;

            case AnomalyState.Caught:
                _agent.isStopped = true;
                AudioManager.Instance?.PlaySFX(CaughtSFX);
                OnPlayerCaught?.Invoke();
                break;
        }
    }

    // ── Idle ──────────────────────────────────────────────────────────────────
    private void UpdateIdle()
    {
        DetectPlayer();
    }

    // ── Patrol ────────────────────────────────────────────────────────────────
    private void UpdatePatrol()
    {
        if (PatrolPoints == null || PatrolPoints.Length == 0) return;

        if (_waitingAtPoint)
        {
            _patrolWait -= Time.deltaTime;
            if (_patrolWait <= 0f)
            {
                _waitingAtPoint = false;
                _patrolIndex    = (_patrolIndex + 1) % PatrolPoints.Length;
                _agent.SetDestination(PatrolPoints[_patrolIndex].position);
            }
            return;
        }

        if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + 0.1f)
        {
            _waitingAtPoint = true;
            _patrolWait     = PatrolWaitTime;
        }
    }

    // ── Chase ─────────────────────────────────────────────────────────────────
    private void UpdateChase()
    {
        float dist = Vector3.Distance(transform.position, Player.position);

        // Cek masih bisa lihat player
        if (CanSeePlayer())
        {
            _lastKnownPos = Player.position;
            _chaseTimer   = ChaseMemory;
            _agent.SetDestination(_lastKnownPos);
        }
        else
        {
            _chaseTimer -= Time.deltaTime;

            // Pergi ke posisi terakhir diketahui
            _agent.SetDestination(_lastKnownPos);

            // Kehilangan player
            if (_chaseTimer <= 0f || dist > LoseRadius)
            {
                _playerDetected = false;
                OnAnomalyLost?.Invoke();
                SetState(AnomalyState.Patrol);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (CurrentState != AnomalyState.Chase)
            return;

        if (!other.CompareTag("Player"))
            return;

        SetState(AnomalyState.Caught);
    }

    // ── Stunned ───────────────────────────────────────────────────────────────
    private void UpdateStunned()
    {
        _stunTimer -= Time.deltaTime;
        if (_stunTimer <= 0f)
            SetState(AnomalyState.Patrol);
    }

    // ── Detection ─────────────────────────────────────────────────────────────
    private void DetectPlayer()
    {
        if (CanSeePlayer() || CanHearPlayer())
        {
            _lastKnownPos   = Player.position;
            _playerDetected = true;
            SetState(AnomalyState.Chase);
        }
    }

    private bool CanSeePlayer()
    {
        Vector3 toPlayer = Player.position - EyePosition.position;
        float   dist     = toPlayer.magnitude;

        if (dist > SightRange) return false;

        // Cek sudut pandang
        float angle = Vector3.Angle(transform.forward, toPlayer);
        if (angle > SightAngle * 0.5f) return false;

        // Raycast — cek ada penghalang
        if (Physics.Raycast(EyePosition.position, toPlayer.normalized, out RaycastHit hit,
            dist, SightMask, QueryTriggerInteraction.Ignore))
        {
            return hit.transform == Player || hit.transform.IsChildOf(Player);
        }

        return false;
    }

    private bool CanHearPlayer()
    {
        if (Player == null) return false;
        float dist = Vector3.Distance(transform.position, Player.position);

        // Dengar hanya saat player sprint
        bool playerSprinting = FirstPersonController.Instance != null &&
                               FirstPersonController.Instance.IsSprinting;

        return playerSprinting && dist <= HearingRadius;
    }

    // ── Public API ────────────────────────────────────────────────────────────
    /// <summary>Pukul anomali dengan item stun.</summary>
    public void Stun()
    {
        if (CurrentState == AnomalyState.Caught) return;
        SetState(AnomalyState.Stunned);
    }

    /// <summary>Aktifkan anomali dari luar (misal: trigger event).</summary>
    public void Activate()
    {
        if (CurrentState == AnomalyState.Idle)
            SetState(AnomalyState.Patrol);
    }

    public bool IsChasing  => CurrentState == AnomalyState.Chase;
    public bool IsStunned  => CurrentState == AnomalyState.Stunned;

    // ── Audio ─────────────────────────────────────────────────────────────────
    private void PlayChaseAudio()
    {
        if (_audioSource == null || ChaseSFX == null || _chaseAudioPlaying) return;
        _audioSource.clip   = ChaseSFX;
        _audioSource.loop   = true;
        _audioSource.volume = 0.8f;
        _audioSource.Play();
        _chaseAudioPlaying = true;
    }

    private void StopChaseAudio()
    {
        if (_audioSource == null || !_chaseAudioPlaying) return;
        _audioSource.Stop();
        _chaseAudioPlaying = false;
    }

    // ── Gizmos ────────────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        // Sight range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, SightRange);

        // Sight cone
        Vector3 left  = Quaternion.Euler(0, -SightAngle * 0.5f, 0) * transform.forward;
        Vector3 right = Quaternion.Euler(0,  SightAngle * 0.5f, 0) * transform.forward;
        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(transform.position, left  * SightRange);
        Gizmos.DrawRay(transform.position, right * SightRange);

        // Hearing
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, HearingRadius);

        // Catch distance
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, 1.2f);

        // Lose radius
        Gizmos.color = new Color(0f, 1f, 0f, 0.15f);
        Gizmos.DrawWireSphere(transform.position, LoseRadius);
    }
}