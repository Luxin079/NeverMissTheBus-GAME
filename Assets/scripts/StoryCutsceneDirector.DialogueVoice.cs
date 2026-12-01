using System;
using System.Collections.Generic;
using UnityEngine;

public partial class StoryCutsceneDirector
{
    [Range(0f, 1f)] public float boysDialogueVolume = .78f;

    [Serializable]
    sealed class DialogueVoiceSheet
    {
        public DialogueVoiceCue[] lines;
    }

    [Serializable]
    sealed class DialogueVoiceCue
    {
        public int scene;
        public string role;
        public string text;
        public int offset;
        public int samples;
    }

    readonly Dictionary<(int scene, string role, string text), DialogueVoiceCue> boyVoiceCues = new();
    AudioClip boyVoiceBank, boyVoiceLine;
    AudioSource boyVoiceSource;
    bool boyVoicePaused;

    void PrepareBoyVoices()
    {
        boyVoiceBank = Resources.Load<AudioClip>("BoysDialogueVoice");
        var manifest = Resources.Load<TextAsset>("BoysDialogueCues");
        if (boyVoiceBank == null || manifest == null) return;
        var sheet = JsonUtility.FromJson<DialogueVoiceSheet>(manifest.text);
        if (sheet?.lines == null) return;
        foreach (var cue in sheet.lines)
        {
            if (cue.samples < 1 || cue.offset < 0 || cue.offset > boyVoiceBank.samples - cue.samples) continue;
            boyVoiceCues[(cue.scene, cue.role, cue.text)] = cue;
        }

        boyVoiceSource = gameObject.AddComponent<AudioSource>();
        boyVoiceSource.playOnAwake = false;
        boyVoiceSource.spatialBlend = 0;
    }

    void PlayBoyVoice(string speaker, string words, float typingDuration)
    {
        StopBoyVoice();
        if (boyVoiceSource == null || !boyVoiceCues.TryGetValue((CurrentScene, ActorRole(speaker), words), out var cue)) return;

        var samples = new float[cue.samples * boyVoiceBank.channels];
        if (!boyVoiceBank.GetData(samples, cue.offset)) return;
        boyVoiceLine = AudioClip.Create(speaker + " dialogue", cue.samples, boyVoiceBank.channels, boyVoiceBank.frequency, false);
        boyVoiceLine.SetData(samples, 0);
        boyVoiceSource.clip = boyVoiceLine;
        boyVoiceSource.volume = boysDialogueVolume;
        boyVoiceSource.pitch = Mathf.Clamp(boyVoiceLine.length / Mathf.Max(.1f, typingDuration), .87f, 1.22f);
        boyVoiceSource.Play();
        UpdateBoyVoicePause();
    }

    void UpdateBoyVoicePause()
    {
        if (boyVoiceSource == null || boyVoiceLine == null) return;
        bool paused = Time.timeScale <= 0;
        if (paused == boyVoicePaused) return;
        boyVoicePaused = paused;
        if (paused) boyVoiceSource.Pause();
        else boyVoiceSource.UnPause();
    }

    void StopBoyVoice()
    {
        if (boyVoiceSource != null)
        {
            boyVoiceSource.Stop();
            boyVoiceSource.clip = null;
        }
        if (boyVoiceLine != null) Destroy(boyVoiceLine);
        boyVoiceLine = null;
        boyVoicePaused = false;
    }

    void CleanupBoyVoices()
    {
        StopBoyVoice();
        if (boyVoiceSource != null) Destroy(boyVoiceSource);
        boyVoiceSource = null;
        boyVoiceBank = null;
        boyVoiceCues.Clear();
    }
}
