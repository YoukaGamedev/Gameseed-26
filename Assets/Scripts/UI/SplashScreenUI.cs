using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class SplashScreenUI : MonoBehaviour
{
    public enum SplashType
    {
        Image,
        Video
    }

    [System.Serializable]
    public class SplashItem
    {
        public SplashType Type;

        [Header("Image")]
        public Sprite Image;

        [Header("Video")]
        public VideoClip Video;

        [Header("Image Settings")]
        [Tooltip("Total waktu tampil gambar (termasuk fade in dan fade out).")]
        public float Duration = 3f;

        public float FadeIn = 0.5f;
        public float FadeOut = 0.5f;
    }

    [Header("Splash Sequence")]
    public SplashItem[] SplashItems;

    [Header("Skip")]
    public bool AllowSkip = true;

    [Header("UI References")]
    public Image SplashImage;
    public RawImage VideoDisplay;
    public VideoPlayer VideoPlayer;

    [Header("Scene Transition")]
    public float FinalFadeDuration = 0.5f;

    [Header("Optional")]
    public Image FadeOverlay;

    private bool skipped;

    private void Start()
    {
        InitializeUI();
        StartCoroutine(RunSequence());
    }

    private void Update()
    {
        if (!AllowSkip)
            return;

        if (Input.anyKeyDown)
            skipped = true;
    }

    void InitializeUI()
    {
        if (SplashImage != null)
        {
            SplashImage.gameObject.SetActive(false);
            SetImageAlpha(SplashImage, 0);
        }

        if (VideoDisplay != null)
            VideoDisplay.gameObject.SetActive(false);

        if (FadeOverlay != null)
            FadeOverlay.color = Color.black;
    }

    IEnumerator RunSequence()
    {
        yield return FadeOverlayTo(0, 0.5f);

        foreach (var item in SplashItems)
        {
            if (skipped)
                break;

            switch (item.Type)
            {
                case SplashType.Image:
                    yield return ShowImage(item);
                    break;

                case SplashType.Video:
                    yield return ShowVideo(item);
                    break;
            }
        }

        yield return FadeOverlayTo(1, FinalFadeDuration);

        GameManager.Instance.LoadMainMenu();
    }

    IEnumerator ShowImage(SplashItem item)
    {
        if (SplashImage == null || item.Image == null)
            yield break;

        SplashImage.gameObject.SetActive(true);

        if (VideoDisplay != null)
            VideoDisplay.gameObject.SetActive(false);

        SplashImage.sprite = item.Image;

        float visibleTime =
            Mathf.Max(
                0,
                item.Duration - item.FadeIn - item.FadeOut
            );

        yield return FadeImage(
            SplashImage,
            0,
            1,
            item.FadeIn
        );

        float timer = 0;

        while (timer < visibleTime && !skipped)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        yield return FadeImage(
            SplashImage,
            1,
            0,
            item.FadeOut
        );

        SplashImage.gameObject.SetActive(false);
    }

    IEnumerator ShowVideo(SplashItem item)
    {
        if (VideoPlayer == null)
        {
            Debug.LogError("SplashScreenUI: VideoPlayer belum diassign.");
            yield break;
        }

        if (VideoDisplay == null)
        {
            Debug.LogError("SplashScreenUI: VideoDisplay belum diassign.");
            yield break;
        }

        if (item.Video == null)
        {
            Debug.LogWarning("SplashScreenUI: Video clip kosong.");
            yield break;
        }

        if (SplashImage != null)
            SplashImage.gameObject.SetActive(false);

        VideoDisplay.gameObject.SetActive(true);

        VideoPlayer.Stop();
        VideoPlayer.clip = item.Video;

        bool prepared = false;

        VideoPlayer.prepareCompleted += OnPrepared;

        void OnPrepared(VideoPlayer vp)
        {
            prepared = true;
        }

        VideoPlayer.Prepare();

        while (!prepared)
            yield return null;

        VideoPlayer.prepareCompleted -= OnPrepared;

        VideoPlayer.Play();

        while (VideoPlayer.isPlaying && !skipped)
        {
            yield return null;
        }

        VideoPlayer.Stop();
        VideoDisplay.gameObject.SetActive(false);
    }

    IEnumerator FadeOverlayTo(float targetAlpha, float duration)
    {
        if (FadeOverlay == null)
            yield break;

        float startAlpha = FadeOverlay.color.a;

        float t = 0;

        while (t < duration)
        {
            t += Time.deltaTime;

            Color c = FadeOverlay.color;
            c.a = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                t / duration
            );

            FadeOverlay.color = c;

            yield return null;
        }

        Color final = FadeOverlay.color;
        final.a = targetAlpha;
        FadeOverlay.color = final;
    }

    IEnumerator FadeImage(
        Image image,
        float from,
        float to,
        float duration)
    {
        if (image == null)
            yield break;

        float t = 0;

        while (t < duration)
        {
            t += Time.deltaTime;

            SetImageAlpha(
                image,
                Mathf.Lerp(from, to, t / duration)
            );

            yield return null;
        }

        SetImageAlpha(image, to);
    }

    void SetImageAlpha(Image image, float alpha)
    {
        Color c = image.color;
        c.a = alpha;
        image.color = c;
    }
}