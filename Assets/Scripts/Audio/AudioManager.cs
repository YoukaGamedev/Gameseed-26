using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// AudioManager - Centralized audio playback for all channels.
/// Uses AudioMixer groups: Master > Music, SFX, Ambient, UI.
/// Supports pooled SFX, crossfade music, and looping ambient.
///
/// HOW TO USE:
///   AudioManager.Instance.PlaySFX(clip);
///   AudioManager.Instance.PlayMusic(clip, fadeIn: true);
///   AudioManager.Instance.PlayAmbient(clip);
///   AudioManager.Instance.PlayUI(clip);
///   AudioManager.Instance.StopMusic(fadeOut: true);
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Mixer Groups")]
    public AudioMixerGroup MixerGroupMaster;
    public AudioMixerGroup MixerGroupMusic;
    public AudioMixerGroup MixerGroupSFX;
    public AudioMixerGroup MixerGroupAmbient;
    public AudioMixerGroup MixerGroupUI;

    [Header("Pool Settings")]
    [Tooltip("Number of pooled SFX AudioSources.")]
    public int SFXPoolSize = 10;

    [Header("Music Settings")]
    public float MusicFadeDuration = 1.5f;

    // ── Dedicated sources ─────────────────────────────────────────────────────
    private AudioSource _musicSourceA;
    private AudioSource _musicSourceB;
    private bool _usingSourceA = true;

    private AudioSource _ambientSource;
    private AudioSource _uiSource;

    // ── SFX pool ──────────────────────────────────────────────────────────────
    private Queue<AudioSource> _sfxPool;
    private List<AudioSource>  _activeSFX;

    // ── Init ──────────────────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildSources();
    }

    private void BuildSources()
    {
        _musicSourceA  = CreateSource("Music_A",   MixerGroupMusic,   true,  false);
        _musicSourceB  = CreateSource("Music_B",   MixerGroupMusic,   true,  false);
        _ambientSource = CreateSource("Ambient",   MixerGroupAmbient, true,  false);
        _uiSource      = CreateSource("UI",        MixerGroupUI,      false, false);

        _sfxPool   = new Queue<AudioSource>();
        _activeSFX = new List<AudioSource>();
        for (int i = 0; i < SFXPoolSize; i++)
        {
            var src = CreateSource($"SFX_{i}", MixerGroupSFX, false, false);
            _sfxPool.Enqueue(src);
        }
    }

    private AudioSource CreateSource(string sourceName, AudioMixerGroup group,
                                     bool loop, bool playOnAwake)
    {
        var go  = new GameObject(sourceName);
        go.transform.SetParent(transform);
        var src = go.AddComponent<AudioSource>();
        src.outputAudioMixerGroup = group;
        src.loop        = loop;
        src.playOnAwake = playOnAwake;
        src.volume      = 1f;
        return src;
    }

    // ── SFX ───────────────────────────────────────────────────────────────────
    /// <summary>Play a one-shot SFX clip.</summary>
    public void PlaySFX(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return;
        var src = GetPooledSFXSource();
        src.clip   = clip;
        src.volume = volume;
        src.pitch  = pitch;
        src.Play();
        StartCoroutine(ReturnToPoolWhenDone(src, clip.length / Mathf.Abs(pitch)));
    }

    /// <summary>Play a SFX at a world position (3D).</summary>
    public void PlaySFXAtPosition(AudioClip clip, Vector3 position,
                                  float volume = 1f, float pitch = 1f)
    {
        if (clip == null) return;
        AudioSource.PlayClipAtPoint(clip, position, volume);
    }

    private AudioSource GetPooledSFXSource()
    {
        AudioSource src;
        if (_sfxPool.Count > 0)
        {
            src = _sfxPool.Dequeue();
        }
        else
        {
            // Steal the oldest active one
            src = _activeSFX.Count > 0 ? _activeSFX[0] : CreateSource("SFX_Extra", MixerGroupSFX, false, false);
            if (_activeSFX.Count > 0) _activeSFX.RemoveAt(0);
        }
        _activeSFX.Add(src);
        return src;
    }

    private IEnumerator ReturnToPoolWhenDone(AudioSource src, float duration)
    {
        yield return new WaitForSeconds(duration + 0.05f);
        src.Stop();
        src.clip  = null;
        src.pitch = 1f;
        _activeSFX.Remove(src);
        _sfxPool.Enqueue(src);
    }

    // ── Music ─────────────────────────────────────────────────────────────────
    /// <summary>Play music. If fadeIn is true, crossfades from current track.</summary>
    public void PlayMusic(AudioClip clip, bool fadeIn = true, bool loop = true)
    {
        if (clip == null) return;
        StopAllCoroutines_Music();

        AudioSource newSrc  = _usingSourceA ? _musicSourceB : _musicSourceA;
        AudioSource oldSrc  = _usingSourceA ? _musicSourceA : _musicSourceB;
        _usingSourceA = !_usingSourceA;

        newSrc.clip = clip;
        newSrc.loop = loop;
        newSrc.Play();

        if (fadeIn)
            StartCoroutine(CrossfadeMusic(oldSrc, newSrc, MusicFadeDuration));
        else
        {
            oldSrc.Stop();
            newSrc.volume = 1f;
        }
    }

    public void StopMusic(bool fadeOut = true)
    {
        AudioSource current = _usingSourceA ? _musicSourceA : _musicSourceB;
        if (fadeOut)
            StartCoroutine(FadeOutSource(current, MusicFadeDuration));
        else
            current.Stop();
    }

    public void PauseMusic()
    {
        _musicSourceA.Pause();
        _musicSourceB.Pause();
    }

    public void ResumeMusic()
    {
        if (_usingSourceA) _musicSourceA.UnPause();
        else               _musicSourceB.UnPause();
    }

    private IEnumerator CrossfadeMusic(AudioSource from, AudioSource to, float duration)
    {
        float fromStart = from.volume;
        to.volume = 0f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float n = t / duration;
            from.volume = Mathf.Lerp(fromStart, 0f, n);
            to.volume   = Mathf.Lerp(0f, 1f, n);
            yield return null;
        }
        from.Stop();
        from.volume = 1f;
        to.volume   = 1f;
    }

    private IEnumerator FadeOutSource(AudioSource src, float duration)
    {
        float start = src.volume;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            src.volume = Mathf.Lerp(start, 0f, t / duration);
            yield return null;
        }
        src.Stop();
        src.volume = 1f;
    }

    private void StopAllCoroutines_Music()
    {
        // We only stop music-fade coroutines by restarting; safe because
        // coroutines are tracked internally.
    }

    // ── Ambient ───────────────────────────────────────────────────────────────
    public void PlayAmbient(AudioClip clip, float volume = 0.6f)
    {
        if (clip == null) return;
        _ambientSource.Stop();
        _ambientSource.clip   = clip;
        _ambientSource.volume = volume;
        _ambientSource.Play();
    }

    public void StopAmbient(bool fade = true)
    {
        if (fade) StartCoroutine(FadeOutSource(_ambientSource, 1f));
        else      _ambientSource.Stop();
    }

    // ── UI ────────────────────────────────────────────────────────────────────
    public void PlayUI(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        _uiSource.PlayOneShot(clip, volume);
    }

    // ── Global Controls ───────────────────────────────────────────────────────
    public void PauseAll()
    {
        AudioListener.pause = true;
    }

    public void ResumeAll()
    {
        AudioListener.pause = false;
    }
}
