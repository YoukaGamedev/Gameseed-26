using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WinPanelController : MonoBehaviour
{
    public static WinPanelController Instance;

    [Header("UI")]
    [SerializeField] private CanvasGroup panel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI subtitleText;
    [SerializeField] private Image fadeOverlay;

    [Header("Settings")]
    [SerializeField] private float fadeDuration = 1f;
    [SerializeField] private float displayDuration = 5f;

    [Header("Audio")]
    [SerializeField] private AudioClip winSFX;

    private bool showing = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        panel.alpha = 0;
        panel.interactable = false;
        panel.blocksRaycasts = false;

        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(false);
            fadeOverlay.color = new Color(0, 0, 0, 0);
        }
    }

    private void OnEnable()
    {
        GameEvents.OnPlayerEscaped += ShowWin;
    }

    private void OnDisable()
    {
        GameEvents.OnPlayerEscaped -= ShowWin;
    }

    public void ShowWin()
    {
        if (showing) return;

        StartCoroutine(WinRoutine());
    }

    private IEnumerator WinRoutine()
    {
        showing = true;

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (FirstPersonController.Instance != null)
        {
            FirstPersonController.Instance.CanMove = false;
            FirstPersonController.Instance.CanLook = false;
        }

        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);

            float t = 0f;

            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;

                fadeOverlay.color = new Color(
                    0,
                    0,
                    0,
                    Mathf.Lerp(0, 1, t / fadeDuration));

                yield return null;
            }

            fadeOverlay.color = Color.black;
        }

        if (winSFX != null)
            AudioManager.Instance?.PlayUI(winSFX);

        titleText.text = "TO BE CONTINUED...";
        subtitleText.text = "The story is just beginning.";

        panel.gameObject.SetActive(true);

        yield return StartCoroutine(FadeCanvas(0, 1));

        yield return new WaitForSecondsRealtime(displayDuration);

        Time.timeScale = 1f;

        GameManager.Instance?.LoadMainMenu();
    }

    private IEnumerator FadeCanvas(float from, float to)
    {
        float t = 0f;

        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;

            panel.alpha = Mathf.Lerp(from, to, t / fadeDuration);

            yield return null;
        }

        panel.alpha = to;
        panel.interactable = true;
        panel.blocksRaycasts = true;
    }
}