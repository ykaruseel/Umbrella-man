
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FMODUnity;
using FMOD.Studio;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;

    [Serializable]
    public class MusicTrack
    {
        public string trackID;
        public EventReference musicEvent;
        public string parameterName = "MusicSwitch";
        public float introState;
        public float questState;
    }

    [Header("Legacy Music")]
    public EventReference musicEvent;
    public string sectionParameterName = "MusicSwitch";
    public float defaultVolume = 1f;

    [Header("Multiple Music Tracks")]
    [SerializeField] private List<MusicTrack> musicTracks = new List<MusicTrack>();

    private EventInstance musicInstance;
    private float currentVolume = 1f;
    private Coroutine fadeCoroutine;

    private Dictionary<string, EventInstance> musicInstances =
        new Dictionary<string, EventInstance>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (!musicEvent.IsNull)
        {
            musicInstance = RuntimeManager.CreateInstance(musicEvent);
            musicInstance.start();
            currentVolume = defaultVolume;
            SetVolumeImmediate(currentVolume);
            SetSection("Value A");
        }
        else
        {
            Debug.Log("[MusicManager] Legacy music event is not assigned.");
        }
    }

    private MusicTrack GetTrack(string trackID)
    {
        MusicTrack track = musicTracks.Find(item => item.trackID == trackID);

        if (track == null)
            Debug.LogError("[MusicManager] Track not found: " + trackID);

        return track;
    }

    public void StartTrackAtState(string trackID, float state)
    {
        MusicTrack track = GetTrack(trackID);

        if (track == null)
            return;

        if (musicInstances.TryGetValue(trackID, out EventInstance existingInstance)
            && existingInstance.isValid())
        {
            existingInstance.setParameterByName(track.parameterName, state);
            return;
        }

        if (track.musicEvent.IsNull)
        {
            Debug.LogError("[MusicManager] Event is not assigned: " + trackID);
            return;
        }

        EventInstance instance = RuntimeManager.CreateInstance(track.musicEvent);
        instance.setParameterByName(track.parameterName, state);
        instance.start();

        musicInstances[trackID] = instance;

        Debug.Log("[MusicManager] Started track: " + trackID);
    }

    public void SetTrackState(string trackID, float state)
    {
        if (!musicInstances.TryGetValue(trackID, out EventInstance instance)
            || !instance.isValid())
        {
            Debug.LogWarning("[MusicManager] Track is not playing: " + trackID);
            return;
        }

        MusicTrack track = GetTrack(trackID);

        if (track == null)
            return;

        instance.setParameterByName(track.parameterName, state);
    }

    public void StopTrack(string trackID, bool fadeOut = true)
    {
        if (!musicInstances.TryGetValue(trackID, out EventInstance instance))
            return;

        if (instance.isValid())
        {
            instance.stop(
                fadeOut
                    ? FMOD.Studio.STOP_MODE.ALLOWFADEOUT
                    : FMOD.Studio.STOP_MODE.IMMEDIATE
            );

            instance.release();
            instance.clearHandle();
        }

        musicInstances.Remove(trackID);

        Debug.Log("[MusicManager] Stopped track: " + trackID);
    }

    public void SetSection(string section)
    {
        if (!musicInstance.isValid())
            return;

        musicInstance.setParameterByNameWithLabel(sectionParameterName, section);
    }

    public void EnsureMusicPlaying()
    {
        if (!musicInstance.isValid())
            return;

        PLAYBACK_STATE state;
        musicInstance.getPlaybackState(out state);

        if (state != PLAYBACK_STATE.PLAYING)
            musicInstance.start();
    }

    public void FadeToVolume(float targetVolume, float duration)
    {
        if (!musicInstance.isValid())
            return;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeVolumeRoutine(targetVolume, duration));
    }

    private IEnumerator FadeVolumeRoutine(float target, float duration)
    {
        float start = currentVolume;
        float t = 0f;

        if (duration <= 0f)
        {
            SetVolumeImmediate(target);
            fadeCoroutine = null;
            yield break;
        }

        while (t < duration)
        {
            t += Time.deltaTime;
            currentVolume = Mathf.Lerp(start, target, Mathf.Clamp01(t / duration));
            musicInstance.setVolume(currentVolume);
            yield return null;
        }

        currentVolume = target;
        musicInstance.setVolume(currentVolume);
        fadeCoroutine = null;
    }

    public void SetVolumeImmediate(float v)
    {
        if (!musicInstance.isValid())
            return;

        currentVolume = v;
        musicInstance.setVolume(currentVolume);
    }

    public void StopMusicAllowFade()
    {
        if (!musicInstance.isValid())
            return;

        musicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        musicInstance.release();
        musicInstance.clearHandle();
    }

    public void StopMusicImmediate()
    {
        if (!musicInstance.isValid())
            return;

        musicInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
        musicInstance.release();
        musicInstance.clearHandle();
    }

    public void RestartMusic()
    {
        if (musicEvent.IsNull)
            return;

        if (musicInstance.isValid())
        {
            musicInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            musicInstance.release();
            musicInstance.clearHandle();
        }

        musicInstance = RuntimeManager.CreateInstance(musicEvent);
        musicInstance.start();
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        if (musicInstance.isValid())
        {
            musicInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            musicInstance.release();
            musicInstance.clearHandle();
        }

        foreach (EventInstance instance in musicInstances.Values)
        {
            if (instance.isValid())
            {
                instance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                instance.release();
                instance.clearHandle();
            }
        }

        musicInstances.Clear();
        Instance = null;
    }
}
