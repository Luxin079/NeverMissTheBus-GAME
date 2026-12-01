using UnityEngine;

public partial class StoryCutsceneDirector
{
    [Header("Outdoor snow")]
    [Range(0, 140)] public float citySnowfall = 34;
    [Range(0, 140)] public float forestSnowfall = 62;
    Material authoredSky, winterSky;
    ParticleSystem flurries;
    bool estateMist;
    bool snowIndoors;

    void SetWinterSky(bool afterCrash)
    {
        if (winterSky == null)
        {
            var shader=Resources.Load<Shader>("WinterDuskSky");
            if(shader==null) return;
            authoredSky=RenderSettings.skybox;
            winterSky=authoredSky != null && authoredSky.shader == shader ? new Material(authoredSky) : new Material(shader);
            winterSky.name = "Northern winter dusk";
            materials.Add(winterSky);
        }
        winterSky.SetColor("_Horizon",Color.Lerp(RenderSettings.fogColor,afterCrash ?
            new Color(.14f,.26f,.39f) : new Color(.28f,.40f,.54f),.33f));
        winterSky.SetColor("_Zenith",afterCrash ? new Color(.014f,.031f,.072f) : new Color(.035f,.067f,.125f));
        winterSky.SetColor("_CloudTint",afterCrash ? new Color(.046f,.089f,.157f) : new Color(.097f,.148f,.231f));
        winterSky.SetFloat("_CloudCover",afterCrash ? .74f : .63f);
        RenderSettings.skybox=winterSky;
        estateMist=false;
    }

    void UpdateWinterWeather()
    {
        var view=cinematicCamera ? storyCamera : gameCamera;
        if(view==null) return;
        if(flurries==null)
        {
            var shader=Resources.Load<Shader>("WinterFlurries");
            if(shader==null) return;
            var snow=new GameObject("Outdoor flurries");
            snow.transform.SetParent(transform,false);
            snow.SetActive(false);
            flurries=snow.AddComponent<ParticleSystem>();
            var main=flurries.main;
            main.playOnAwake=false;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=760;
            main.startLifetime=new ParticleSystem.MinMaxCurve(6.5f,9.5f);
            main.startSpeed=0;
            main.startSize=new ParticleSystem.MinMaxCurve(.031f,.102f);
            main.startColor=new ParticleSystem.MinMaxGradient(new Color(.68f,.81f,.96f,.45f),new Color(.86f,.93f,.99f,.82f));
            var shape=flurries.shape;
            shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new Vector3(25,7,25);
            var velocity=flurries.velocityOverLifetime;
            velocity.enabled=true;
            velocity.space=ParticleSystemSimulationSpace.World;
            velocity.x=new ParticleSystem.MinMaxCurve(.27f,.92f);
            velocity.y=new ParticleSystem.MinMaxCurve(-1.65f,-.82f);
            velocity.z=new ParticleSystem.MinMaxCurve(-.24f,.42f);
            var noise=flurries.noise;
            noise.enabled=true;
            noise.strength=.36f;
            noise.frequency=.26f;
            var renderer=snow.GetComponent<ParticleSystemRenderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.sharedMaterial=new Material(shader);
            materials.Add(renderer.sharedMaterial);
            snow.transform.position=view.transform.position+Vector3.up*4.2f;
            snow.SetActive(true);
            flurries.Play();
        }
        flurries.transform.position=view.transform.position+Vector3.up*4.2f;
        var emission=flurries.emission;
        bool inside=cameraIndoors;
        emission.enabled=!inside;
        emission.rateOverTime=arrivedAtLastStop ? forestSnowfall : citySnowfall;
        if(inside && !snowIndoors) flurries.Clear();
        snowIndoors=inside;

        float outdoorFog=arrivedAtLastStop ? estateMist ? Mathf.Min(horrorFogDensity,.034f) : horrorFogDensity : winterFogDensity;
        RenderSettings.fogDensity=Mathf.Lerp(outdoorFog,outdoorFog*.43f,interiorBlend);
        if(view.clearFlags==CameraClearFlags.SolidColor) view.clearFlags=CameraClearFlags.Skybox;
    }

    void RestoreWinterWeather()
    {
        if(flurries!=null) Destroy(flurries.gameObject);
        flurries=null;
        snowIndoors=false;
        estateMist=false;
        if(winterSky!=null && RenderSettings.skybox==winterSky)
            RenderSettings.skybox=authoredSky;
    }
}
