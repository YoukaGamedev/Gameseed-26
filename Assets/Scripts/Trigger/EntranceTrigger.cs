using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// </summary>
[RequireComponent(typeof(Collider))]
public class EntranceTrigger : MonoBehaviour
{
    [Header("Scene Tujuan")]
    [Tooltip("Build index scene tujuan di File → Build Settings.")]
    public int  TargetSceneBuildIndex = 3;
    [Tooltip("Nama scene (untuk debug saja).")]
    public string TargetSceneName     = "House";

    [Header("Player")]
    public string PlayerTag           = "Player";

    [Header("Spawn Point di Scene Tujuan (opsional)")]
    [Tooltip("Nama GameObject SpawnPoint di scene tujuan.\n" +
             "Kalau diisi, SceneEntryPoint.cs akan posisikan player ke sana saat scene load.")]
    public string SpawnPointName      = "";

    [Header("Syarat Masuk (opsional)")]
    public bool   RequireItem         = false;
    public string RequiredItemId      = "";
    [Tooltip("Pesan yang muncul kalau syarat belum terpenuhi.")]
    public string BlockedMessage      = "Kamu belum punya item yang diperlukan!";
    public float  BlockedMessageDuration = 2.5f;

    [Header("Prompt Interaksi")]
    [Tooltip("Tampilkan prompt saat player dekat trigger (opsional).")]
    public bool   ShowProximityPrompt = true;
    public string PromptText          = "Masuk";

    [Header("Fade")]
    public Image FadeOverlay;
    public float FadeOutDuration      = 0.5f;

    [Header("Audio")]
    public AudioClip EnterSFX;
    public AudioClip BlockedSFX;

    // ── Private ───────────────────────────────────────────────────────────────
    private bool _transitioning  = false;
    private bool _playerInside   = false;

    // ── Trigger Enter / Exit ──────────────────────────────────────────────────
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(PlayerTag)) return;
        _playerInside = true;

        if (ShowProximityPrompt)
            InteractionPromptUI.Instance?.ShowPrompt(PromptText);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(PlayerTag)) return;
        _playerInside = false;
        InteractionPromptUI.Instance?.HidePrompt();
    }

    void Update()
    {
        if (!_playerInside || _transitioning) return;

        
        bool triggered = !ShowProximityPrompt;   

        if (ShowProximityPrompt)
        {
            bool pressE = InputManager.Instance != null
                ? InputManager.Instance.GetKeyDown(InputManager.GameAction.Interact)
                : Input.GetKeyDown(KeyCode.E);
            triggered = pressE;
        }

        if (triggered) StartTransition();
    }

    // ── Transition ────────────────────────────────────────────────────────────
    public void StartTransition()
    {
        // Cek syarat item
        if (RequireItem && !string.IsNullOrEmpty(RequiredItemId))
        {
            bool hasItem = InventorySystem.Instance != null &&
                           InventorySystem.Instance.HasItem(RequiredItemId);
            if (!hasItem)
            {
                StartCoroutine(ShowBlockedMessage());
                return;
            }
        }

        _transitioning = true;
        InteractionPromptUI.Instance?.HidePrompt();
        StartCoroutine(TransitionRoutine());
    }

    private IEnumerator TransitionRoutine()
    {
        // Lock player
        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = false;
            FirstPersonController.Instance.CanLook = false;
        }

        // SFX
        if (EnterSFX != null)
            AudioManager.Instance?.PlaySFX(EnterSFX);

        // Simpan spawn point yang diminta supaya scene tujuan bisa pakai
        if (!string.IsNullOrEmpty(SpawnPointName))
            SceneEntryPoint.RequestedSpawnPoint = SpawnPointName;

        // Fade ke hitam
        yield return StartCoroutine(FadeTo(1f, FadeOutDuration));

        // Load scene
        if (TargetSceneBuildIndex >= 0)
        {
            GameManager.Instance?.LoadGame(TargetSceneBuildIndex);
        }
        else
        {
            Debug.LogError($"[HouseEntranceTrigger] TargetSceneBuildIndex belum diisi!");
            _transitioning = false;
        }
    }

    // ── Blocked Message ───────────────────────────────────────────────────────
    private IEnumerator ShowBlockedMessage()
    {
        if (BlockedSFX != null)
            AudioManager.Instance?.PlaySFX(BlockedSFX);

        InteractionPromptUI.Instance?.ShowPrompt(BlockedMessage);
        yield return new WaitForSeconds(BlockedMessageDuration);
        InteractionPromptUI.Instance?.ShowPrompt(PromptText);
    }

    // ── Fade Helper ───────────────────────────────────────────────────────────
    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        if (FadeOverlay == null) yield break;

        FadeOverlay.gameObject.SetActive(true);
        FadeOverlay.raycastTarget = true;

        float start = FadeOverlay.color.a;
        float t     = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            FadeOverlay.color = new Color(0f, 0f, 0f,
                Mathf.Lerp(start, targetAlpha, t / duration));
            yield return null;
        }
        FadeOverlay.color = new Color(0f, 0f, 0f, targetAlpha);
    }

    // ── Gizmos ────────────────────────────────────────────────────────────────
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0f, 1f, 0.5f, 0.25f);
        var col = GetComponent<Collider>();
        if (col is BoxCollider box)
            Gizmos.DrawCube(transform.position + box.center,
                            Vector3.Scale(box.size, transform.lossyScale));
        else if (col is SphereCollider sphere)
            Gizmos.DrawSphere(transform.position + sphere.center,
                              sphere.radius * transform.lossyScale.x);
    }
}