using System.Collections;
using UnityEngine;

/// <summary>
/// FirstPersonController - Complete FPS movement with:
/// - WASD movement, mouse look
/// - Walk / Sprint / Crouch
/// - Head bob saat berjalan dan berlari
/// - Footstep audio
/// - Jump dengan gravity
///
/// HIERARCHY:
///   Player [CharacterController, FirstPersonController]
///   └── CameraRoot [empty transform, di tinggi mata]
///       └── MainCamera [Camera]
///           └── (optional) WeaponHolder
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    public static FirstPersonController Instance { get; private set; }

    // ── References ────────────────────────────────────────────────────────────
    [Header("References")]
    public Transform CameraRoot;
    public Camera    MainCamera;

    // ── Look Settings ─────────────────────────────────────────────────────────
    [Header("Mouse Look")]
    public float MouseSensitivity  = 1f;
    public float MaxLookAngleUp    = 80f;
    public float MaxLookAngleDown  = 80f;
    public bool  InvertY           = false;
    [Range(1f, 30f)]
    public float LookSmoothing     = 15f;

    // ── Movement Settings ─────────────────────────────────────────────────────
    [Header("Movement")]
    public float WalkSpeed         = 3.5f;
    public float SprintSpeed       = 6.5f;
    public float CrouchSpeed       = 1.8f;
    public float Acceleration      = 10f;
    public float Deceleration      = 12f;

    // ── Jump & Gravity ────────────────────────────────────────────────────────
    [Header("Jump & Gravity")]
    public float JumpHeight        = 1.1f;
    public float Gravity           = -15f;
    public float GroundCheckRadius = 0.25f;
    public LayerMask GroundMask;

    // ── Crouch ────────────────────────────────────────────────────────────────
    [Header("Crouch")]
    public float StandHeight       = 1.8f;
    public float CrouchHeight      = 1.0f;
    public float CrouchTransition  = 8f;

    // ── Head Bob ──────────────────────────────────────────────────────────────
    [Header("Head Bob")]
    public float BobFrequencyWalk  = 1.8f;
    public float BobFrequencySprint= 2.8f;
    public float BobAmplitudeX     = 0.035f;
    public float BobAmplitudeY     = 0.025f;
    public float BobSmoothing      = 10f;

    // ── Footsteps ─────────────────────────────────────────────────────────────
    [Header("Footstep Audio")]
    public AudioClip[] FootstepWalk;
    public AudioClip[] FootstepSprint;
    public AudioClip   LandSFX;
    public AudioClip   JumpSFX;
    public float FootstepIntervalWalk   = 0.5f;
    public float FootstepIntervalSprint = 0.3f;

    // ── State (read-only) ─────────────────────────────────────────────────────
    public bool  IsGrounded   { get; private set; }
    public bool  IsSprinting  { get; private set; }
    public bool  IsCrouching  { get; private set; }
    public bool  IsMoving     { get; private set; }
    public float CurrentSpeed { get; private set; }
    public bool  CanMove      { get; set; } = true;
    public bool  CanLook      { get; set; } = true;

    // ── Private ───────────────────────────────────────────────────────────────
    private CharacterController _cc;
    private Vector3  _velocity;
    private Vector3  _moveVelocity;
    private float    _cameraPitch  = 0f;
    private float    _targetHeight;

    // Head bob
    private float    _bobTimer     = 0f;
    private Vector3  _bobOffset    = Vector3.zero;
    private Vector3  _bobTargetOffset;
    private Vector3  _camDefaultLocalPos;

    // Footstep
    private float _footstepTimer  = 0f;
    private bool  _wasGrounded    = false;

    // ── Init ──────────────────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _cc = GetComponent<CharacterController>();
        _cc.height = StandHeight;
        _targetHeight = StandHeight;

        if (CameraRoot == null)
            CameraRoot = transform.Find("CameraRoot") ?? transform;
        if (MainCamera == null)
            MainCamera = CameraRoot.GetComponentInChildren<Camera>();

        _camDefaultLocalPos = CameraRoot.localPosition;
        LockCursor(true);
    }

    void Start()
    {
        // Sync settings from SettingsManager
        SyncSettings();
        SettingsManager.OnSettingsChanged += SyncSettings;
    }

    void OnDestroy()
    {
        SettingsManager.OnSettingsChanged -= SyncSettings;
    }

    private void SyncSettings()
    {
        if (SettingsManager.Instance == null) return;
        MouseSensitivity = SettingsManager.Instance.MouseSensitivity;
        InvertY          = SettingsManager.Instance.InvertY;
    }

    // ── Update ────────────────────────────────────────────────────────────────
    void Update()
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState == GameManager.GameState.Paused)
        {
            // Pastikan cursor visible saat pause (safety net)
            if (Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible   = true;
            }
            return;
        }

        HandleGroundCheck();
        HandleMouseLook();
        HandleMovement();
        HandleCrouch();
        HandleHeadBob();
        HandleFootsteps();
        HandleJump();
        ApplyGravity();
    }

    // ── Ground Check ──────────────────────────────────────────────────────────
    private void HandleGroundCheck()
    {
        Vector3 origin = transform.position + Vector3.up * 0.1f;
        IsGrounded = Physics.CheckSphere(origin, GroundCheckRadius, GroundMask,
                                         QueryTriggerInteraction.Ignore);
        if (IsGrounded && _velocity.y < -2f)
        {
            if (!_wasGrounded)
                AudioManager.Instance?.PlaySFX(LandSFX, 0.6f);
            _velocity.y = -2f;
        }
        _wasGrounded = IsGrounded;
    }

    // ── Mouse Look ────────────────────────────────────────────────────────────
    private void HandleMouseLook()
    {
        if (!CanLook) return;

        float mouseX = Input.GetAxisRaw("Mouse X") * MouseSensitivity * 2f;
        float mouseY = Input.GetAxisRaw("Mouse Y") * MouseSensitivity * 2f;

        if (InvertY) mouseY = -mouseY;

        // Horizontal: rotate player body
        transform.Rotate(Vector3.up * mouseX);

        // Vertical: pitch camera
        _cameraPitch -= mouseY;
        _cameraPitch  = Mathf.Clamp(_cameraPitch, -MaxLookAngleUp, MaxLookAngleDown);

        // Smooth pitch
        Quaternion targetRot = Quaternion.Euler(_cameraPitch, 0f, 0f);
        CameraRoot.localRotation = Quaternion.Slerp(
            CameraRoot.localRotation, targetRot, LookSmoothing * Time.deltaTime);
    }

    // ── Movement ──────────────────────────────────────────────────────────────
    private void HandleMovement()
    {
        if (!CanMove) { _moveVelocity = Vector3.zero; return; }

        var input = InputManager.Instance;
        float h = input != null ? input.GetMoveX() : Input.GetAxisRaw("Horizontal");
        float v = input != null ? input.GetMoveY() : Input.GetAxisRaw("Vertical");

        IsSprinting = input != null
            ? input.GetKey(InputManager.GameAction.Sprint) && v > 0 && !IsCrouching
            : Input.GetKey(KeyCode.LeftShift) && v > 0 && !IsCrouching;

        float targetSpeed = IsCrouching ? CrouchSpeed
                          : IsSprinting ? SprintSpeed
                          : WalkSpeed;

        Vector3 moveDir = (transform.right * h + transform.forward * v).normalized;
        IsMoving = moveDir.magnitude > 0.1f;

        float accel = IsMoving ? Acceleration : Deceleration;
        _moveVelocity = Vector3.MoveTowards(_moveVelocity, moveDir * targetSpeed,
                                             accel * Time.deltaTime);
        CurrentSpeed = _moveVelocity.magnitude;

        _cc.Move(_moveVelocity * Time.deltaTime);
    }

    // ── Jump ──────────────────────────────────────────────────────────────────
    private void HandleJump()
    {
        if (!CanMove || IsCrouching) return;
        var input = InputManager.Instance;
        bool jump = input != null
            ? input.GetKeyDown(InputManager.GameAction.Jump)
            : Input.GetKeyDown(KeyCode.Space);

        if (jump && IsGrounded)
        {
            _velocity.y = Mathf.Sqrt(JumpHeight * -2f * Gravity);
            AudioManager.Instance?.PlaySFX(JumpSFX, 0.5f);
        }
    }

    // ── Gravity ───────────────────────────────────────────────────────────────
    private void ApplyGravity()
    {
        if (!IsGrounded)
            _velocity.y += Gravity * Time.deltaTime;
        _cc.Move(_velocity * Time.deltaTime);
    }

    // ── Crouch ────────────────────────────────────────────────────────────────
    private void HandleCrouch()
    {
        if (!CanMove) return;
        var input = InputManager.Instance;
        bool crouchKey = input != null
            ? input.GetKey(InputManager.GameAction.Crouch)
            : Input.GetKey(KeyCode.LeftControl);

        if (crouchKey && IsGrounded)
        {
            IsCrouching   = true;
            _targetHeight = CrouchHeight;
        }
        else if (IsCrouching)
        {
            // Check if there's room to stand
            if (!Physics.SphereCast(transform.position, _cc.radius,
                Vector3.up, out _, StandHeight - CrouchHeight + 0.1f,
                GroundMask, QueryTriggerInteraction.Ignore))
            {
                IsCrouching   = false;
                _targetHeight = StandHeight;
            }
        }

        // Smooth height transition
        float newHeight = Mathf.Lerp(_cc.height, _targetHeight, CrouchTransition * Time.deltaTime);
        float delta     = newHeight - _cc.height;
        _cc.height      = newHeight;
        _cc.center      = new Vector3(0, newHeight * 0.5f, 0);

        // Move camera root with crouch
        Vector3 camPos = _camDefaultLocalPos;
        camPos.y += (IsCrouching ? -(StandHeight - CrouchHeight) * 0.5f : 0f);
        CameraRoot.localPosition = Vector3.Lerp(CameraRoot.localPosition,
                                                 camPos + _bobOffset,
                                                 CrouchTransition * Time.deltaTime);
    }

    // ── Head Bob ──────────────────────────────────────────────────────────────
    private void HandleHeadBob()
    {
        if (IsMoving && IsGrounded)
        {
            float freq = IsSprinting ? BobFrequencySprint : BobFrequencyWalk;
            _bobTimer += Time.deltaTime * freq * Mathf.PI * 2f;

            _bobTargetOffset = new Vector3(
                Mathf.Sin(_bobTimer * 0.5f) * BobAmplitudeX,
                Mathf.Sin(_bobTimer)        * BobAmplitudeY,
                0f
            );
        }
        else
        {
            _bobTimer = 0f;
            _bobTargetOffset = Vector3.zero;
        }

        _bobOffset = Vector3.Lerp(_bobOffset, _bobTargetOffset, BobSmoothing * Time.deltaTime);

        // Apply bob to CameraRoot
        Vector3 targetPos = _camDefaultLocalPos + _bobOffset;
        if (!IsCrouching)
            CameraRoot.localPosition = Vector3.Lerp(
                CameraRoot.localPosition, targetPos, BobSmoothing * Time.deltaTime);
    }

    // ── Footsteps ─────────────────────────────────────────────────────────────
    private void HandleFootsteps()
    {
        if (!IsMoving || !IsGrounded) { _footstepTimer = 0f; return; }

        float interval = IsSprinting ? FootstepIntervalSprint : FootstepIntervalWalk;
        _footstepTimer += Time.deltaTime;

        if (_footstepTimer >= interval)
        {
            _footstepTimer = 0f;
            AudioClip[] clips = IsSprinting ? FootstepSprint : FootstepWalk;
            if (clips != null && clips.Length > 0)
            {
                var clip = clips[Random.Range(0, clips.Length)];
                float vol = IsSprinting ? 0.5f : 0.35f;
                AudioManager.Instance?.PlaySFX(clip, vol, Random.Range(0.9f, 1.1f));
            }
        }
    }

    // ── Cursor ────────────────────────────────────────────────────────────────
    public void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible   = !locked;
        CanLook  = locked;
    }
}