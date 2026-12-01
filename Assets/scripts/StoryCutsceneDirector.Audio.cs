using System.Collections.Generic;
using UnityEngine;

public partial class StoryCutsceneDirector
{
    [Header("Audio placeholders - replace any clip in Inspector")]
    public AudioClip schoolAmbience;
    public AudioClip streetAmbience;
    public AudioClip busInteriorAmbience;
    public AudioClip horrorAmbience;
    public AudioClip busEngineIdle;
    public AudioClip busEngineDriving;
    public AudioClip busDoorSound;
    public AudioClip busDepartureSound;
    public AudioClip footstepsSound;
    public AudioClip crashSound;
    public AudioClip dialogueBlipClip;
    [Header("Original ambient score")]
    public AudioClip gameplayMusic;
    [Range(0, 1)] public float musicVolume = .12f;
    AudioSource musicSource;
    [Min(0)] public float crashMusicSilenceSeconds = 7f;
    [Min(1)] public float horrorMusicBuildSeconds = 45f;
    public AudioClip postCrashMusic;
    AudioClip horrorScore;
    float crashMusicElapsed = -1;

    void BeginCrashMusic()
    {
        crashMusicElapsed = 0;
        if (musicSource != null) { musicSource.Stop(); musicSource.volume = 0; }
        if (nightSource != null) nightSource.Stop();
    }

    void UpdateStoryMusic()
    {
        if (musicSource == null) return;
        if (Time.timeScale <= 0) { musicSource.Pause(); return; }
        float target = musicVolume * (IsDialogueLinePlaying ? .45f : 1);
        if (crashMusicElapsed >= 0)
        {
            crashMusicElapsed += Time.deltaTime;
            if (crashMusicElapsed < crashMusicSilenceSeconds) return;
            target *= Mathf.SmoothStep(0, 1, (crashMusicElapsed-crashMusicSilenceSeconds)/horrorMusicBuildSeconds);
            if (musicSource.clip != horrorScore) { musicSource.clip = horrorScore; musicSource.Play(); }
        }
        musicSource.UnPause();
        musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, Time.deltaTime*.06f);
    }
    [Range(0, 1)] public float ambientVolume = .35f;
    [Range(0, 1)] public float engineVolume = .45f;
    [Range(0, 1)] public float effectsVolume = .6f;

    AudioSource ambienceSource, previousAmbienceSource, engineSource, effectsSource, gateAudio;
    AudioLowPassFilter ambienceFilter, previousAmbienceFilter;
    readonly AudioClip[] winterBeds=new AudioClip[4];
    [Header("Occasional night sounds - original placeholders when empty")]
    public AudioClip owlCall, cricketCall, distantUnsettlingSound;
    public Vector2 nightSoundInterval = new Vector2(18, 38);
    [Range(0,1)] public float nightSoundVolume = .22f;
    AudioSource nightSource;
    AudioClip[] nightClips;
    float nextNightSound;
    int lastNightSound=-1;
    bool nightPaused;
    AudioListener storyListener;
    readonly Dictionary<AudioListener,bool> savedListeners = new Dictionary<AudioListener,bool>();

    void UpdateNightSounds()
    {
        Camera listeningCamera = cinematicCamera && storyCamera != null ? storyCamera : gameCamera;
        if(storyListener != null && listeningCamera != null)
            storyListener.transform.SetPositionAndRotation(listeningCamera.transform.position,listeningCamera.transform.rotation);
        UpdateAmbienceMix();
        if(nightSource==null)return;
        bool quiet=Time.timeScale<=0 || IsDialogueLinePlaying;
        if(quiet && !nightPaused) { nightSource.Pause();nightPaused=true; }
        if(!quiet && nightPaused) { nightSource.UnPause();nightPaused=false; }
        if(quiet || !arrivedAtLastStop || playerMovement==null || !playerMovement.isActiveAndEnabled || Time.time<nextNightSound || nightSource.isPlaying)return;
        int choice=Random.Range(0,3);
        if(choice==lastNightSound)choice=(choice+1)%3;
        if(cameraIndoors)choice=2;
        lastNightSound=choice;
        Vector2 offset=Random.insideUnitCircle.normalized*Random.Range(6f,12f);
        nightSource.transform.position=existingPlayer.position+new Vector3(offset.x,2,offset.y);
        nightSource.clip=nightClips[choice];nightSource.volume=nightSoundVolume*(cameraIndoors?.55f:1f);
        nightSource.Play();
        nextNightSound=Time.time+Random.Range(Mathf.Max(8,nightSoundInterval.x),Mathf.Max(9,nightSoundInterval.y));
    }

    AudioClip generatedEngine, generatedDriving, generatedStep, generatedDoor, generatedCrash, gateRattle, gateGroan;
    readonly List<AudioClip> generatedSounds = new List<AudioClip>();

    void PrepareStoryAudio()
    {
        PrepareBoyVoices();
        foreach(var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
        { savedListeners[listener]=listener.enabled;listener.enabled=false; }
        var listenerObject=new GameObject("Story audio listener");listenerObject.transform.SetParent(transform);
        storyListener=listenerObject.AddComponent<AudioListener>();
        var nightObject=new GameObject("Occasional spatial night ambience");
        nightObject.transform.SetParent(transform);
        nightSource=nightObject.AddComponent<AudioSource>();nightSource.playOnAwake=false;
        nightSource.spatialBlend=1;nightSource.minDistance=4;nightSource.maxDistance=30;
        nightClips=new[]{owlCall!=null?owlCall:KeepSound(WinterSoundDesign.NightDetail(0)),
            cricketCall!=null?cricketCall:KeepSound(WinterSoundDesign.NightDetail(1)),
            distantUnsettlingSound!=null?distantUnsettlingSound:KeepSound(WinterSoundDesign.NightDetail(2))};
        nextNightSound=Time.time+13;
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true; musicSource.spatialBlend = 0; musicSource.playOnAwake = false;
        var score = gameplayMusic;
        if (score == null) { score = OriginalAmbientScore.Create(false); generatedSounds.Add(score); }
        musicSource.clip = score; musicSource.volume = musicVolume; musicSource.Play();
        crashMusicElapsed = -1;
        horrorScore = postCrashMusic;
        if (horrorScore == null) { horrorScore = OriginalAmbientScore.CreateHorror(); generatedSounds.Add(horrorScore); }
        ambienceSource = MakeAmbienceSource(out ambienceFilter);
        previousAmbienceSource = MakeAmbienceSource(out previousAmbienceFilter);
        engineSource = existingBus.gameObject.AddComponent<AudioSource>();
        engineSource.loop = true; engineSource.spatialBlend = .55f; engineSource.minDistance = 5;
        engineSource.maxDistance = 80; engineSource.volume = engineVolume;
        effectsSource = gameObject.AddComponent<AudioSource>();
        effectsSource.spatialBlend = 0; effectsSource.volume = 1;
        generatedEngine = KeepSound(WinterSoundDesign.MakeEffect(WinterSoundDesign.Effect.IdleMotor));
        generatedDriving = KeepSound(WinterSoundDesign.MakeEffect(WinterSoundDesign.Effect.MovingMotor));
        generatedStep = KeepSound(WinterSoundDesign.Footstep(WinterSoundDesign.Surface.Stone,1));
        generatedDoor = KeepSound(WinterSoundDesign.MakeEffect(WinterSoundDesign.Effect.BusDoor));
        generatedCrash = KeepSound(WinterSoundDesign.MakeEffect(WinterSoundDesign.Effect.Collision));
        gateRattle = KeepSound(WinterSoundDesign.MakeEffect(WinterSoundDesign.Effect.GateRattle));
        gateGroan = KeepSound(WinterSoundDesign.MakeEffect(WinterSoundDesign.Effect.GateCreak));
    }

    AudioClip KeepSound(AudioClip clip)
    {
        generatedSounds.Add(clip);
        return clip;
    }

    AudioSource MakeAmbienceSource(out AudioLowPassFilter filter)
    {
        var ambience=new GameObject("Winter soundscape");
        ambience.transform.SetParent(transform,false);
        var source=ambience.AddComponent<AudioSource>();
        source.loop=true;
        source.spatialBlend=0;
        source.playOnAwake=false;
        source.volume=0;
        filter=ambience.AddComponent<AudioLowPassFilter>();
        filter.lowpassResonanceQ=1;
        return source;
    }

    void UpdateAmbienceMix()
    {
        if(ambienceSource==null || Time.timeScale<=0) return;
        float target=ambientVolume*Mathf.Lerp(1,.47f,interiorBlend)*(IsDialogueLinePlaying ? .69f : 1);
        ambienceSource.volume=Mathf.MoveTowards(ambienceSource.volume,target,Time.deltaTime*.30f);
        ambienceFilter.cutoffFrequency=Mathf.Lerp(18500,1450,interiorBlend);
        if(previousAmbienceSource==null || !previousAmbienceSource.isPlaying) return;
        previousAmbienceSource.volume=Mathf.MoveTowards(previousAmbienceSource.volume,0,Time.deltaTime*.30f);
        if(previousAmbienceSource.volume<=0) previousAmbienceSource.Stop();
    }

    void PlayAmbience(AudioClip assigned, WinterSoundDesign.Location location)
    {
        if (ambienceSource == null) return;
        int choice=(int)location;
        if(assigned==null && winterBeds[choice]==null)
            winterBeds[choice]=KeepSound(WinterSoundDesign.Ambience(location));
        AudioClip chosen = assigned != null ? assigned : winterBeds[choice];
        if (ambienceSource.clip == chosen && ambienceSource.isPlaying) return;
        (ambienceSource,previousAmbienceSource)=(previousAmbienceSource,ambienceSource);
        (ambienceFilter,previousAmbienceFilter)=(previousAmbienceFilter,ambienceFilter);
        ambienceSource.clip=chosen;
        ambienceSource.volume=0;
        ambienceSource.Play();
    }
    void PlayEngine(bool driving)
    {
        if (engineSource == null) return;
        engineSource.clip = driving
            ? busEngineDriving != null ? busEngineDriving : generatedDriving
            : busEngineIdle != null ? busEngineIdle : generatedEngine;
        engineSource.volume = engineVolume;
        engineSource.Play();
    }
    void StopEngine() { if (engineSource != null) engineSource.Stop(); }
    void PlayEffect(AudioClip assigned, int placeholder)
    {
        if (effectsSource == null) return;
        AudioClip clip = assigned != null ? assigned : placeholder == 2 ? generatedStep : placeholder == 3 ? generatedDoor : generatedCrash;
        effectsSource.PlayOneShot(clip, effectsVolume);
    }

    void PlayGateSound(int cue)
    {
        if(gateAudio==null)
        {
            gateAudio=estateGate.gameObject.AddComponent<AudioSource>();
            gateAudio.spatialBlend=1;
            gateAudio.minDistance=3;
            gateAudio.maxDistance=27;
            gateAudio.dopplerLevel=0;
        }
        gateAudio.pitch=cue==0 ? 1.04f : cue==1 ? .88f : 1;
        gateAudio.PlayOneShot(cue==2 ? gateGroan : gateRattle,cue==2 ? .74f : .50f);
    }
    void CleanupStoryAudio()
    {
        CleanupBoyVoices();
        if(storyListener!=null) { storyListener.enabled=false;Destroy(storyListener.gameObject); }
        foreach(var pair in savedListeners)if(pair.Key!=null)pair.Key.enabled=pair.Value;
        savedListeners.Clear();
        if(nightSource!=null)Destroy(nightSource.gameObject);
        if (musicSource != null) Destroy(musicSource);
        if (ambienceSource != null) Destroy(ambienceSource.gameObject);
        if (previousAmbienceSource != null) Destroy(previousAmbienceSource.gameObject);
        if (engineSource != null) Destroy(engineSource);
        if (effectsSource != null) Destroy(effectsSource);
        foreach (var clip in generatedSounds) if (clip != null) Destroy(clip);
        generatedSounds.Clear();
        System.Array.Clear(winterBeds,0,winterBeds.Length);
        gateAudio=null;
    }
}

public static class OriginalAmbientScore
{
    public static AudioClip CreateHorror() => WinterSoundDesign.Score(2);
    public static AudioClip Create(bool menu) => WinterSoundDesign.Score(menu ? 0 : 1);
}
