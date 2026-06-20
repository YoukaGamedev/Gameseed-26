using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class FirstPersonController : MonoBehaviour
{
    public static FirstPersonController Instance { get; private set; }

    [Header("References")]
    public Transform Orientation;   // child transform, pegang rotasi yaw untuk arah gerak
    public Transform CameraRoot;    // child transform, pegang yaw+pitch untuk kamera
    public Camera    MainCamera;

    [Header("Mouse Look")]
    public float MouseSensitivity = 1f;
    public float MaxLookAngleUp   = 80f;
    public float MaxLookAngleDown = 80f;
    public bool  InvertY          = false;
    [Range(1f, 30f)]
    public float LookSmoothing    = 15f;

    [Header("Movement")]
    public float WalkSpeed    = 4f;
    public float SprintSpeed  = 7f;
    public float CrouchSpeed  = 2f;
    public float GroundDrag   = 5f;
    public float AirMultiplier = 0.4f;
    private float moveSpeed;

    [Header("Jump")]
    public float   JumpForce    = 6f;
    public float   JumpCooldown = 0.25f;
    public KeyCode jumpKey      = KeyCode.Space;
    private bool   readyToJump;

    [Header("Ground Check")]
    public float      StandHeight = 2f;   // dipakai juga sebagai tinggi capsule saat berdiri
    public LayerMask  GroundMask;
    private bool      grounded;

    [Header("Crouch")]
    public float CrouchHeight     = 1f;
    public float CrouchTransition = 8f;
    public float CapsuleRadius    = 0.4f;

    [Header("Head Bob")]
    public float BobFrequencyWalk   = 1.8f;
    public float BobFrequencySprint = 2.8f;
    public float BobAmplitudeX      = 0.035f;
    public float BobAmplitudeY      = 0.025f;
    public float BobSmoothing       = 10f;

    [Header("Footstep Audio")]
    public AudioClip[] FootstepWalk;
    public AudioClip[] FootstepSprint;
    public AudioClip   LandSFX;
    public AudioClip   JumpSFX;
    public float FootstepIntervalWalk   = 0.5f;
    public float FootstepIntervalSprint = 0.3f;

    // ── State (dipakai oleh script lain) ────────────────────────────────────
    public bool  IsGrounded   { get; private set; }
    public bool  IsSprinting  { get; private set; }
    public bool  IsCrouching  { get; private set; }
    public bool  IsMoving     { get; private set; }
    public float CurrentSpeed { get; private set; }
    public bool  CanMove      { get; set; } = true;
    public bool  CanLook      { get; set; } = true;

    private Rigidbody      rb;
    private CapsuleCollider capsule;

    private float   horizontalInput;
    private float   verticalInput;
    private Vector3 moveDirection;

    private float   _yaw;
    private float   _pitch;
    private float   _targetHeight;
    private float   _bobTimer;
    private Vector3  _bobOffset = Vector3.zero;
    private Vector3  _bobTargetOffset;
    private Vector3  _camDefaultLocalPos;
    private float    _footstepTimer;
    private bool     _wasGrounded;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true; // rotasi yaw ditangani manual lewat Orientation/CameraRoot, bukan lewat fisika

        capsule = GetComponent<CapsuleCollider>();
        capsule.radius = CapsuleRadius;
        capsule.height = StandHeight;
        capsule.center = Vector3.zero; // pivot = tengah capsule

        _targetHeight = StandHeight;
        readyToJump   = true;

        if (Orientation == null)
            Orientation = transform.Find("Orientation");
        if (Orientation == null)
        {
            var go = new GameObject("Orientation");
            go.transform.SetParent(transform, false);
            Orientation = go.transform;
        }

        if (CameraRoot == null)
            CameraRoot = transform.Find("CameraRoot") ?? transform;
        if (MainCamera == null)
            MainCamera = CameraRoot.GetComponentInChildren<Camera>();

        _camDefaultLocalPos = CameraRoot.localPosition;
        _yaw   = transform.eulerAngles.y;
        _pitch = 0f;

        if (GroundMask.value == 0)
        {
            GroundMask = LayerMask.GetMask("Default", "Ground");
            Debug.Log("[FPC] GroundMask belum di-set di Inspector, fallback ke Default + Ground.");
        }

        LockCursor(true);
    }

    void Start()
    {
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

    // ── Update (input + non-physics) ────────────────────────────────────────
    void Update()
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState == GameManager.GameState.Paused)
        {
            if (Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible   = true;
            }
            return;
        }

        HandleGroundCheck();

        bool dialogActive = DialogManager.Instance != null &&
                            DialogManager.Instance.IsDialogActive;

        if (!dialogActive)
        {
            HandleMouseLook();
            HandleCrouchInput();
            MyInput();
        }
        else
        {
            horizontalInput = 0f;
            verticalInput   = 0f;
        }

        SpeedControl();
        HandleHeadBob();
        HandleFootsteps();

        rb.linearDamping = grounded ? GroundDrag : 0f;
    }

    // ── FixedUpdate (physics) ───────────────────────────────────────────────
    void FixedUpdate()
    {
        MovePlayer();
    }

    // ── Ground Check ─────────────────────────────────────────────────────────
    private void HandleGroundCheck()
    {
        bool g = Physics.Raycast(
            transform.position,
            Vector3.down,
            StandHeight * 0.5f + 0.3f,
            GroundMask,
            QueryTriggerInteraction.Ignore);

        if (g && !_wasGrounded && rb.linearVelocity.y < -2f)
            AudioManager.Instance?.PlaySFX(LandSFX, 0.6f);

        grounded     = g;
        IsGrounded   = g;
        _wasGrounded = g;
    }

    // ── Mouse Look ────────────────────────────────────────────────────────────
    private void HandleMouseLook()
    {
        if (!CanLook) return;

        float mouseX = Input.GetAxisRaw("Mouse X") * MouseSensitivity * 2f;
        float mouseY = Input.GetAxisRaw("Mouse Y") * MouseSensitivity * 2f;
        if (InvertY) mouseY = -mouseY;

        _yaw   += mouseX;
        _pitch -= mouseY;
        _pitch  = Mathf.Clamp(_pitch, -MaxLookAngleUp, MaxLookAngleDown);

        Quaternion targetCamRot = Quaternion.Euler(_pitch, _yaw, 0f);
        CameraRoot.rotation = Quaternion.Slerp(CameraRoot.rotation, targetCamRot, LookSmoothing * Time.deltaTime);

        Orientation.rotation = Quaternion.Euler(0f, _yaw, 0f);
    }

    // ── Movement Input ───────────────────────────────────────────────────────
    private void MyInput()
    {
        if (!CanMove)
        {
            horizontalInput = 0f;
            verticalInput   = 0f;
            return;
        }

        var im = InputManager.Instance;
        horizontalInput = im != null ? im.GetMoveX() : Input.GetAxisRaw("Horizontal");
        verticalInput   = im != null ? im.GetMoveY() : Input.GetAxisRaw("Vertical");

        IsSprinting = im != null
            ? im.GetKey(InputManager.GameAction.Sprint) && verticalInput > 0 && !IsCrouching
            : Input.GetKey(KeyCode.LeftShift) && verticalInput > 0 && !IsCrouching;

        moveSpeed = IsCrouching ? CrouchSpeed : IsSprinting ? SprintSpeed : WalkSpeed;

        KeyCode jumpBind = im != null ? im.GetBinding(InputManager.GameAction.Jump) : jumpKey;
        bool jumpPressed = Input.GetKeyDown(jumpBind) || Input.GetKeyDown(jumpKey);

        if (jumpPressed && readyToJump && grounded && !IsCrouching)
        {
            readyToJump = false;
            Jump();
            AudioManager.Instance?.PlaySFX(JumpSFX, 0.5f);
            Invoke(nameof(ResetJump), JumpCooldown);
        }
    }

    // ── Crouch ────────────────────────────────────────────────────────────────
    private void HandleCrouchInput()
    {
        if (!CanMove) return;

        var im = InputManager.Instance;
        bool crouchKey = im != null
            ? Input.GetKey(im.GetBinding(InputManager.GameAction.Crouch)) || Input.GetKey(KeyCode.C)
            : Input.GetKey(KeyCode.C);

        if (crouchKey && grounded && !IsCrouching)
        {
            IsCrouching   = true;
            _targetHeight = CrouchHeight;
            rb.AddForce(Vector3.down * 5f, ForceMode.Impulse); // cegah "melayang" pas mulai crouch
        }
        else if (IsCrouching && !crouchKey && HasHeadroomToStand())
        {
            IsCrouching   = false;
            _targetHeight = StandHeight;
        }

        float newHeight = Mathf.Lerp(capsule.height, _targetHeight, CrouchTransition * Time.deltaTime);
        capsule.height = newHeight;
        // kaki tetap nempel di tanah: bottom selalu di -StandHeight/2 relatif transform
        capsule.center = new Vector3(0f, newHeight * 0.5f - StandHeight * 0.5f, 0f);

        Vector3 camPos = _camDefaultLocalPos;
        camPos.y += IsCrouching ? -(StandHeight - CrouchHeight) * 0.5f : 0f;
        CameraRoot.localPosition = Vector3.Lerp(
            CameraRoot.localPosition,
            camPos + _bobOffset,
            CrouchTransition * Time.deltaTime);
    }

    private bool HasHeadroomToStand()
    {
        float castDistance = StandHeight - CrouchHeight - 0.05f;
        if (castDistance <= 0f) return true;

        Vector3 feetBase = transform.position + Vector3.down * (StandHeight * 0.5f);
        Vector3 origin   = feetBase + Vector3.up * (CrouchHeight - CapsuleRadius * 0.9f + 0.05f);

        bool blocked = Physics.SphereCast(
            origin,
            CapsuleRadius * 0.9f,
            Vector3.up,
            out _,
            castDistance,
            GroundMask,
            QueryTriggerInteraction.Ignore);

        return !blocked;
    }

    // ── Physics Movement ─────────────────────────────────────────────────────
    private void MovePlayer()
    {
        moveDirection = Orientation.forward * verticalInput + Orientation.right * horizontalInput;
        IsMoving = moveDirection.sqrMagnitude > 0.01f;

        if (!CanMove) return;

        if (grounded)
            rb.AddForce(moveDirection.normalized * moveSpeed * 10f, ForceMode.Force);
        else
            rb.AddForce(moveDirection.normalized * moveSpeed * 10f * AirMultiplier, ForceMode.Force);
    }

    private void SpeedControl()
    {
        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        CurrentSpeed = flatVel.magnitude;

        if (flatVel.magnitude > moveSpeed)
        {
            Vector3 limitedVel = flatVel.normalized * moveSpeed;
            rb.linearVelocity = new Vector3(limitedVel.x, rb.linearVelocity.y, limitedVel.z);
        }
    }

    private void Jump()
    {
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(transform.up * JumpForce, ForceMode.Impulse);
    }

    private void ResetJump()
    {
        readyToJump = true;
    }

    // ── Head Bob ──────────────────────────────────────────────────────────────
    private void HandleHeadBob()
    {
        if (IsMoving && grounded)
        {
            float freq = IsSprinting ? BobFrequencySprint : BobFrequencyWalk;
            _bobTimer += Time.deltaTime * freq * Mathf.PI * 2f;
            _bobTargetOffset = new Vector3(
                Mathf.Sin(_bobTimer * 0.5f) * BobAmplitudeX,
                Mathf.Sin(_bobTimer)        * BobAmplitudeY, 0f);
        }
        else
        {
            _bobTimer        = 0f;
            _bobTargetOffset = Vector3.zero;
        }

        _bobOffset = Vector3.Lerp(_bobOffset, _bobTargetOffset, BobSmoothing * Time.deltaTime);

        if (!IsCrouching)
            CameraRoot.localPosition = Vector3.Lerp(
                CameraRoot.localPosition,
                _camDefaultLocalPos + _bobOffset,
                BobSmoothing * Time.deltaTime);
    }

    // ── Footsteps ─────────────────────────────────────────────────────────────
    private void HandleFootsteps()
    {
        if (!IsMoving || !grounded) { _footstepTimer = 0f; return; }

        float interval = IsSprinting ? FootstepIntervalSprint : FootstepIntervalWalk;
        _footstepTimer += Time.deltaTime;
        if (_footstepTimer >= interval)
        {
            _footstepTimer = 0f;
            AudioClip[] clips = IsSprinting ? FootstepSprint : FootstepWalk;
            if (clips != null && clips.Length > 0)
            {
                var clip = clips[Random.Range(0, clips.Length)];
                AudioManager.Instance?.PlaySFX(clip,
                    IsSprinting ? 0.5f : 0.35f,
                    Random.Range(0.9f, 1.1f));
            }
        }
    }

    // ── Cursor ────────────────────────────────────────────────────────────────
    public void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible   = !locked;
        CanLook          = locked;
    }

    // ── Debug Gizmo ───────────────────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        Gizmos.color = IsGrounded ? Color.green : Color.red;
        Gizmos.DrawLine(transform.position, transform.position + Vector3.down * (StandHeight * 0.5f + 0.3f));
    }
}