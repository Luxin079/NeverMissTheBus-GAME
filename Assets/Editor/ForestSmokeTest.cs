using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Run with -batchmode -executeMethod ForestSmokeTest.Run (do not pass -quit).
[InitializeOnLoad]
public static class ForestSmokeTest
{
    const string Key="NeverMissTheBus.ForestSmoke";
    const BindingFlags DirectorFields = BindingFlags.Instance | BindingFlags.NonPublic;
    static double started;
    static bool checkedRoute;
    static bool startedCheckpoint;
    static bool crossedBusDoor;
    static bool sawForestTitle;
    static bool checkedStationEntry;
    static bool jumpedToGate, checkedGateEnding;
    static bool jumpedToCabin, checkedCabinLook, cabinExitStarted, sawBark, sawSniff, sawRanger, sawRush, sawHouseTitle;
    static bool gardenOpenedForTest, followedForestTrail, sawTrailTransition;
    static bool sawConfirmationBark;
    static int cabinBranch, dogOfferStage;
    static double dogOfferStarted;
    static bool rearGatePoseSeen;
    static bool steppedBackAtGate;
    static Vector3 massGripStart;
    static bool waitingForPlayMode;
    static bool originalRunInBackground;
    static int errors;
    const string Request = "Temp/validate-winter-forest";
    const string OriginalStartScene = Key + ".StartScene";
    static ForestSmokeTest()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(Request)) return;
            EditorApplication.update += StartRequestedTest;
        };
        EditorApplication.playModeStateChanged += state =>
        {
            if(!SessionState.GetBool(Key,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                started=EditorApplication.timeSinceStartup;
                originalRunInBackground=Application.runInBackground;
                Application.runInBackground=true;
                Application.logMessageReceived += OnLog;
                SceneManager.sceneLoaded += PrepareScene;
                SceneManager.LoadScene("Assets/Scenes/SampleScene.unity");
                EditorApplication.update += Tick;
            }
        };
    }
    static void StartRequestedTest()
    {
        if (EditorApplication.isCompiling) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            if(!waitingForPlayMode)
            {
                waitingForPlayMode=true;
                Debug.Log("FOREST_SMOKE: waiting for the current Play Mode session to finish.");
            }
            return;
        }
        EditorApplication.update -= StartRequestedTest;
        File.Delete(Request);
        Run();
    }
    static void PrepareScene(Scene scene, LoadSceneMode mode)
    {
        var director=UnityEngine.Object.FindFirstObjectByType<StoryCutsceneDirector>();
        if(director!=null) director.playOnStart=false;
    }
    public static void Run()
    {
        var savedScene=EditorSceneManager.OpenPreviewScene("Assets/Scenes/SampleScene.unity");
        try
        {
            var city=savedScene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Transform>(true))
                .SingleOrDefault(obj=>obj.name=="Connected city blocks");
            if (city==null || !PrefabUtility.IsPartOfPrefabInstance(city) || city.Find("Street and frontage details/Curbs, snow and drains")==null ||
                city.GetComponentsInChildren<Transform>().Count(obj=>obj.name.EndsWith(" - roadside"))<35)
                throw new Exception("The city extension is missing from SampleScene in Edit Mode.");
            Debug.Log("FOREST_SMOKE: the city, curbs and frontage props are present on disk before Play Mode.");
        }
        finally { EditorSceneManager.ClosePreviewScene(savedScene); }
        checkedRoute=false;
        startedCheckpoint=false;
        crossedBusDoor=false;
        sawForestTitle=false;
        checkedStationEntry=false;
        jumpedToGate=checkedGateEnding=false;
        jumpedToCabin=checkedCabinLook=cabinExitStarted=sawBark=sawSniff=sawRanger=sawRush=sawHouseTitle=false;
        gardenOpenedForTest=followedForestTrail=sawTrailTransition=false;
        sawConfirmationBark=false;
        cabinBranch=dogOfferStage=0;
        dogOfferStarted=0;
        rearGatePoseSeen=false;
        steppedBackAtGate=false;
        errors=0;
        SessionState.SetBool(Key,true);
        SessionState.SetString(OriginalStartScene,AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/SampleScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static void OnLog(string message,string trace,LogType type)
    {
        if (message.StartsWith("[Package Manager Window]") && trace.Contains("AssetStoreOAuth")) return;
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) errors++;
    }
    static void Tick()
    {
        double elapsed=EditorApplication.timeSinceStartup-started;
        var director=UnityEngine.Object.FindFirstObjectByType<StoryCutsceneDirector>();
        if(director!=null && !startedCheckpoint && elapsed>3)
        {
            director.chapterSecondsPerCharacter=.025f;
            director.chapterLinePause=.05f;
            director.chapterHoldSeconds=.6f;
            director.chapterFadeSeconds=.2f;
            typeof(StoryCutsceneDirector).GetField("resumeState",DirectorFields).SetValue(director,
                new GameSaveState { checkpoint="lastStop",glassesCollected=true,driverSeatFound=true });
            director.Play();
            startedCheckpoint=true;
        }
        if(director!=null && startedCheckpoint && !crossedBusDoor &&
            director.OpeningCheckpoint=="lastStop" && elapsed>5)
        {
            CheckHotbar(director);
            Vector3 exit=(Vector3)typeof(StoryCutsceneDirector).GetField("doorOutside",DirectorFields).GetValue(director);
            typeof(StoryCutsceneDirector).GetMethod("TeleportPlayer",DirectorFields)
                .Invoke(director,new object[]{exit+director.existingBus.right*2.4f,-director.existingBus.right});
            crossedBusDoor=true;
        }
        if (crossedBusDoor && !sawForestTitle)
        {
            var overlay=GameObject.Find("Chapter intro");
            var line=overlay?.transform.Find("Chapter lettering/Subtitle") as RectTransform;
            var artwork=line?.Find("Artwork")?.GetComponent<RawImage>();
            sawForestTitle=line!=null && line.gameObject.activeInHierarchy && line.anchorMax.x>=.749f &&
                artwork!=null && artwork.texture==Resources.Load<Texture2D>("Chapter2Title");
        }
        if(!checkedRoute && (sawForestTitle || elapsed>40))
        {
            checkedRoute=true;
            try
            {
                if(director==null)throw new Exception("Story director missing");
                if(!sawForestTitle || director.OpeningCheckpoint!="exploring")
                    throw new Exception($"The forest chapter title did not play after the bus exit. " +
                        $"Checkpoint: {director.OpeningCheckpoint}, exited: {crossedBusDoor}, time scale: {Time.timeScale}.");
                if(GameObject.Find("Ranger station nameplate")==null || GameObject.Find("Ranger sign post")!=null)
                    throw new Exception("The cabin needs its nameplate and no separate direction sign.");
                var terrain=GameObject.Find("Siberian forest terrain")?.GetComponent<Terrain>();
                if(terrain==null || terrain.GetComponent<TerrainCollider>()==null || terrain.terrainData.terrainLayers.Length!=3)
                    throw new Exception("Winter terrain or terrain collision is missing");
                var cityTerrain=(Terrain)typeof(StoryCutsceneDirector).GetField("runtimeTerrain",DirectorFields).GetValue(director);
                foreach(var surface in new[]{cityTerrain,terrain})
                {
                    var terrainShader=surface != null && surface.materialTemplate != null ? surface.materialTemplate.shader : null;
                    if(terrainShader==null || terrainShader.name!="Universal Render Pipeline/Terrain/Lit" ||
                        !terrainShader.isSupported || ShaderUtil.ShaderHasError(terrainShader))
                        throw new Exception("The winter terrain needs a supported URP Terrain Lit material.");
                    if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null) CheckTerrainRendering(surface);
                }
                var grove=GameObject.Find("European Forests woodland");
                var shrubs=GameObject.Find("Forest undergrowth");
                if(grove==null || grove.transform.childCount<350 || shrubs==null || shrubs.transform.childCount<100)
                    throw new Exception("The woodland was not populated with trees and shrubs.");
                bool spruce=false, birch=false, ash=false, largeTree=false;
                foreach(Transform tree in grove.transform)
                {
                    spruce |= tree.name.StartsWith("Spruce");
                    birch |= tree.name.StartsWith("Birch");
                    ash |= tree.name.StartsWith("Ash");
                    largeTree |= tree.localScale.y>=1.55f;
                }
                if(!spruce || !birch || !ash || !largeTree)
                    throw new Exception("The forest needs spruce, birch, ash and large trees.");
                var route=(Vector3[])typeof(StoryCutsceneDirector).GetField("trailPoints",DirectorFields).GetValue(director);
                var data=terrain.terrainData;
                var palette=Resources.Load<WinterForestPalette>("WinterForestPalette");
                if(data.terrainLayers[2]!=palette.forestGrass || data.terrainLayers[1]!=palette.forestTrail)
                    throw new Exception("The forest is missing the grass and dirt terrain layers.");
                foreach(var point in route)
                {
                    Vector3 local=point-terrain.transform.position;
                    int x=Mathf.RoundToInt(local.x/data.size.x*(data.alphamapWidth-1));
                    int z=Mathf.RoundToInt(local.z/data.size.z*(data.alphamapHeight-1));
                    if(data.GetAlphamaps(x,z,1,1)[0,0,1]<.8f)
                        throw new Exception("The dirt path does not cover a waypoint: "+point);
                }
                var terrainCollider=terrain.GetComponent<TerrainCollider>();
                foreach (var point in route)
                {
                    float y=terrain.SampleHeight(point)+terrain.transform.position.y;
                    // The exit point can overlap the player or boarding ramp in this save.
                    if(!terrainCollider.Raycast(new Ray(new Vector3(point.x,y+1,point.z),Vector3.down),out var hit,2) ||
                        Mathf.Abs(hit.point.y-y)>.2f)
                        throw new Exception("Trail waypoint does not touch walkable terrain: "+point);
                }
                var bus=director.existingBus;
                float wheelBottom=float.PositiveInfinity;
                foreach(var mesh in bus.GetComponentsInChildren<MeshRenderer>(true))
                    if(mesh.name.Contains("tire"))wheelBottom=Mathf.Min(wheelBottom,mesh.bounds.min.y);
                float road=terrain.SampleHeight(bus.position)+terrain.transform.position.y;
                if(Mathf.Abs(wheelBottom-road)>.12f)throw new Exception($"Road {road} misses bus tire bottoms {wheelBottom}");
                var station=GameObject.Find("Ranger Station");
                var verge=GameObject.Find("Forest grass and rocks");
                if(station==null || station.transform.Find("Cozy Mountain Cabin/Wooden chair")==null ||
                    station.transform.Find("Cozy Mountain Cabin/Storage shelves")==null)
                    throw new Exception("The imported cabin and its furniture are missing.");
                if(verge==null || verge.transform.childCount<40 || !Array.Exists(shrubs.GetComponentsInChildren<Transform>(),
                    shrub=>shrub.name=="Shrub(Clone)"))
                    throw new Exception("Grass, rocks or shrubs from the vegetation pack are missing.");
                CheckAddonMaterials(station.transform.Find("Cozy Mountain Cabin").gameObject);
                CheckAddonMaterials(verge);
                var sky=RenderSettings.skybox;
                var snow=GameObject.Find("Outdoor flurries")?.GetComponent<ParticleSystem>();
                if(sky==null || sky.shader.name!="NeverMissTheBus/Winter Dusk Sky" ||
                    !sky.shader.isSupported || ShaderUtil.ShaderHasError(sky.shader) || snow==null ||
                    ShaderUtil.ShaderHasError(snow.GetComponent<Renderer>().sharedMaterial.shader))
                    throw new Exception("The winter sky or snow particle shader did not render.");
                var ambience=(AudioSource)typeof(StoryCutsceneDirector).GetField("ambienceSource",DirectorFields).GetValue(director);
                if(ambience==null || ambience.clip==null || !ambience.isPlaying || !ambience.loop ||
                    ambience.GetComponent<AudioLowPassFilter>()==null)
                    throw new Exception("The layered outdoor ambience is missing.");
                director.StartCoroutine(CheckStationEntry(director,station.transform));
                foreach(string role in new[]{"Mass","Aremi","Dimash"})
                {
                    var art=Resources.Load<Texture2D>("Characters/"+role+"Crouch");
                    if(art==null || !art.isReadable)throw new Exception(role+" crouch sprite unavailable");
                }
                var shader=Resources.Load<Shader>("Characters/WinterSprite");
                if(shader==null || ShaderUtil.ShaderHasError(shader))throw new Exception("Character shader failed");
                Debug.Log($"FOREST_SMOKE: Chapter 2 after bus exit, winter terrain materials, dirt path and grass, bus clearance, {grove.transform.childCount} trees, {shrubs.transform.childCount} shrubs, station nameplate, and crouch textures validated in Play Mode.");
            }
            catch(Exception ex){ Debug.LogException(ex); }
        }
        if (checkedStationEntry && !jumpedToCabin && errors==0)
        {
            jumpedToCabin=true;
            typeof(StoryCutsceneDirector).GetMethod("JumpToSceneTest",DirectorFields).Invoke(director,new object[]{8});
            return;
        }
        if (jumpedToCabin && !jumpedToGate && director!=null && errors==0) DriveCabinScene(director);
        if (jumpedToGate && director!=null && errors==0) DriveGateScene(director);
        if(elapsed<20 || (!checkedGateEnding && errors==0 && elapsed<155))return;
        if (!checkedStationEntry && errors==0) Debug.LogError("The cabin entrance check did not finish.");
        if (!checkedGateEnding && errors==0)
            Debug.LogError($"The story did not reach Chapter 3. Scene: {director?.CurrentScene}, cabin branch: {cabinBranch}, glasses interaction step: {dogOfferStage}.");
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        SceneManager.sceneLoaded-=PrepareScene;
        Application.logMessageReceived-=OnLog;
        Application.runInBackground=originalRunInBackground;
        Debug.Log("FOREST_SMOKE: completed; errors="+errors);
        if(Application.isBatchMode) EditorApplication.Exit(errors==0?0:1);
        else
        {
            EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(OriginalStartScene,""));
            SessionState.EraseString(OriginalStartScene);
            EditorApplication.ExitPlaymode();
        }
    }

    static void CheckAddonMaterials(GameObject root)
    {
        foreach (var renderer in root.GetComponentsInChildren<Renderer>())
        foreach (var material in renderer.sharedMaterials)
            if (material==null || material.shader==null || !material.shader.isSupported ||
                !material.shader.name.StartsWith("Universal Render Pipeline/") ||
                ShaderUtil.ShaderHasError(material.shader))
                throw new Exception(root.name + " has an incompatible material on " + renderer.name);
    }

    static void CheckHotbar(StoryCutsceneDirector director)
    {
        var items=director.existingPlayer.GetComponent<InventorySystem>();
        if(!items.TryGetSlot(0,out var glasses,out var glassIcon) || glasses.itemTag!="BrokenGlasses" || glassIcon==null)
        {
            Debug.LogError("The glasses pickup is missing from its hotbar slot.");
            return;
        }
        if (InventorySystem.SlotCount!=3 || items.transform.Find("Inventory hotbar/Slots")?.childCount!=4)
            Debug.LogError("The hotbar must show exactly the first three number slots.");
        items.AddItem("flashlight");
        if(!items.TryGetSlot(1,out var lamp,out var lampIcon) || lamp.itemTag!="flashlight" || lampIcon==null ||
            lampIcon==glassIcon || lamp.droppedObject==null || lampIcon!=lamp.droppedObject.GetComponent<PickUp>()?.ArtworkSprite ||
            items.GetComponentInChildren<InventoryHotbar>()==null)
        {
            Debug.LogError("The hotbar needs two distinct icons from the actual pickups.");
            return;
        }
        typeof(InventorySystem).GetMethod("EquipItem",DirectorFields).Invoke(items,new object[]{1});
        if(items.SelectedSlot!=1 || !lamp.firstPersonObject.activeSelf ||
            lamp.firstPersonObject.GetComponentInChildren<Image>()?.sprite==null)
            Debug.LogError("Selecting the hotbar slot did not equip its matching item.");
        typeof(InventorySystem).GetMethod("EquipItem",DirectorFields).Invoke(items,new object[]{-1});
        Debug.Log("FOREST_SMOKE: real pickup sprites in the hotbar and matching held model checked.");
    }

    static IEnumerator CheckStationEntry(StoryCutsceneDirector director,Transform station)
    {
        var type = typeof(StoryCutsceneDirector);
        var numberKeys = (int[])type.GetField("NumberKeyDestinations", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        if (!numberKeys.SequenceEqual(new[] { 1, 6, 7, 8, 9, 10 }))
        {
            Debug.LogError("The 4–9 testing keys are out of story order.");
            yield break;
        }
        var art = station.Find("Cozy Mountain Cabin");
        if (art.Find("Curtain (3)")?.gameObject.activeSelf != false || art.Find("Curtain (2)")?.gameObject.activeSelf != true)
        {
            Debug.LogError("Only the curtain across the front doorway should be disabled.");
            yield break;
        }

        var teleport = type.GetMethod("TeleportPlayer", DirectorFields);
        var route = (Vector3[])type.GetField("trailPoints", DirectorFields).GetValue(director);
        director.secondsPerCharacter = .005f;
        yield return WaitForForestObjective(director, "Follow the dirt track with your friends.");
        if (errors > 0) yield break;
        teleport.Invoke(director, new object[] { route[2], station.forward });
        yield return WaitForForestObjective(director, "Follow the path to the forest edge.");
        if (errors > 0) yield break;
        teleport.Invoke(director, new object[] { route[3], station.forward });
        yield return WaitForForestObjective(director, "Follow the path into the forest.");
        if (errors > 0) yield break;
        // Pass the bend on the path without touching the old 1.5 m radius.
        teleport.Invoke(director, new object[] { Vector3.Lerp(route[4], route[5], .4f), station.forward });
        yield return WaitForForestObjective(director, "Walk to the Ranger Station.");
        if (errors > 0) yield break;
        var limit = type.GetMethod("ConstrainForestStep", DirectorFields);
        Vector3 away = station.right * 7;
        Vector3 limited = (Vector3)limit.Invoke(director, new object[] { route[5] - station.forward * 3, away });
        Vector3 towardDoor = station.forward * .5f;
        if (limited.magnitude >= 5f ||
            (Vector3)limit.Invoke(director, new object[] { route[5] - station.forward * 3, towardDoor }) != towardDoor)
        {
            Debug.LogError("The story boundary should stop off-route movement and allow the approach.");
            yield break;
        }

        var controller = director.existingPlayer.GetComponent<CharacterController>();
        teleport.Invoke(director,new object[]{station.TransformPoint(0,.045f,-3.6f),station.forward});
        yield return null;
        if (director.IsDialogueLinePlaying)
        {
            Debug.LogError("Cabin dialogue started before the player reached the porch.");
            yield break;
        }
        for(int i=0; i<32 && !director.IsDialogueLinePlaying; i++)
        {
            controller.Move(station.forward * .08f + Vector3.down * .025f);
            yield return null;
        }
        yield return WaitForForestObjective(director, "Walk up to the door and press E to knock.");
        if (errors > 0) yield break;

        Vector3 entry=station.TransformPoint(0,1,-1.2f);
        var door=(GameObject)type.GetField("rangerDoor",DirectorFields).GetValue(director);
        if (door==null || !Physics.Raycast(entry,station.forward,out var closedHit,2,~0,QueryTriggerInteraction.Ignore) ||
            closedHit.collider.gameObject != door)
        {
            Debug.LogError("The closed cabin door does not block the entry.");
            yield break;
        }
        var doorZone = type.GetField("rangerDoorZone", DirectorFields).GetValue(director);
        var inZone = type.GetMethod("PlayerInRangerZone", DirectorFields);
        var tryKnock = type.GetMethod("TryKnockAtRangerDoor", DirectorFields);
        teleport.Invoke(director, new object[] { station.TransformPoint(0,.045f,-2.2f), station.forward });
        if ((bool)tryKnock.Invoke(director, null))
        {
            Debug.LogError("Mass should have to walk up to the door before knocking.");
            yield break;
        }
        teleport.Invoke(director, new object[] { station.TransformPoint(0,.225f,-1.15f), station.forward });
        if (!(bool)inZone.Invoke(director, new[] { doorZone }) || !(bool)tryKnock.Invoke(director, null))
        {
            Debug.LogError("The porch does not allow interaction with the front door.");
            yield break;
        }
        bool sawWindup = false, sawContact = false;
        float animationDeadline = Time.realtimeSinceStartup + 2;
        while (!director.IsDialogueLinePlaying && Time.realtimeSinceStartup < animationDeadline)
        {
            var hand = (RawImage)type.GetField("rangerKnockHand", DirectorFields).GetValue(director);
            if (hand != null && hand.texture != null)
            {
                sawWindup |= hand.uvRect.x < .1f;
                sawContact |= hand.uvRect.x > .4f;
            }
            yield return null;
        }
        if (!sawWindup || !sawContact)
        {
            Debug.LogError("The front-door knock did not show both animation frames.");
            yield break;
        }
        yield return WaitForForestObjective(director, "Press E to open the front door.");
        if (errors > 0) yield break;
        yield return (IEnumerator)type.GetMethod("OpenRangerDoor",DirectorFields).Invoke(director, null);
        yield return WaitForForestObjective(director, "Enter the Ranger Station.");
        if (errors > 0) yield break;
        var dog = (SpriteRenderer)type.GetField("dogVisual", DirectorFields).GetValue(director);
        var ranger = (SpriteRenderer)type.GetField("rangerVisual", DirectorFields).GetValue(director);
        bool barking = (bool)type.GetField("dogBarking", DirectorFields).GetValue(director);
        if (director.CurrentScene != 7 || director.IsDialogueLinePlaying || barking ||
            dog == null || !dog.enabled || !dog.gameObject.activeInHierarchy ||
            ranger == null || !ranger.enabled || !ranger.gameObject.activeInHierarchy)
        {
            Debug.LogError("The open cabin should show the dog and ranger during the walk-in objective.");
            yield break;
        }
        Vector3 porchView = station.TransformPoint(0, 1.25f, -1.15f);
        foreach (var actor in new[] { dog, ranger })
        {
            if (!Physics.Linecast(porchView, actor.bounds.center, out var occluder, ~0, QueryTriggerInteraction.Ignore))
                continue;
            Debug.LogError($"{actor.name} is hidden from the porch by {occluder.collider.name}.");
            yield break;
        }
        Vector3 interior=station.Find("Interior arrival").position;
        Vector3 across=Vector3.ProjectOnPlane(interior-entry,Vector3.up);
        if (Physics.SphereCast(entry,.17f,across.normalized,out var obstruction,across.magnitude,
            ~0,QueryTriggerInteraction.Ignore) ||
            !Physics.Raycast(interior+Vector3.up*.3f,Vector3.down,out var floor,.65f,~0,QueryTriggerInteraction.Ignore) ||
            floor.collider.name!="Cabin floor")
        {
            Debug.LogError("Unable to cross the open cabin entrance and stand on its floor. " +
                "Obstruction: " + obstruction.collider?.name);
            yield break;
        }
        Vector3 porchStart=station.TransformPoint(0,.045f,-3.6f);
        teleport.Invoke(director,new object[]{porchStart,station.forward});
        for (int i=0;i<110;i++)
        {
            Vector3 step=Vector3.ProjectOnPlane(interior-controller.transform.position,Vector3.up);
            if (step.sqrMagnitude<.04f) break;
            controller.Move(Vector3.ClampMagnitude(step,.085f)+Vector3.down*.035f);
            yield return null;
        }
        if (Vector3.ProjectOnPlane(controller.transform.position-interior,Vector3.up).sqrMagnitude>.06f)
        {
            Debug.LogError("The player controller could not walk up the porch and into the cabin. " +
                "Player position in cabin: " + station.InverseTransformPoint(controller.transform.position));
            yield break;
        }
        if (director.CurrentScene != 8 || GameObject.Find("Forest ranger") == null)
        {
            Debug.LogError("Crossing the front doorway did not start the ranger scene.");
            yield break;
        }
        Vector3 eye=station.TransformPoint(.35f,1.58f,3);
        foreach (Vector3 direction in new[]{station.forward,station.right,-station.right})
        {
            if (Physics.Raycast(eye,direction,out var wall,6,~0,QueryTriggerInteraction.Ignore) &&
                wall.transform.IsChildOf(station)) continue;
            Debug.LogError("A cabin wall does not block movement from the inside.");
            yield break;
        }
        var rear=(Transform)type.GetField("backDoor",DirectorFields).GetValue(director);
        var garden=(Transform)type.GetField("gardenGate",DirectorFields).GetValue(director);
        if(rear==null || garden==null)
        {
            Debug.LogError("The cabin rear door and garden gate are missing.");
            yield break;
        }
        Vector3 rearEntry=station.TransformPoint(.966f,1,6.8f);
        if (!Physics.Raycast(rearEntry,station.forward,out var rearHit,1.2f,~0,QueryTriggerInteraction.Ignore) ||
            rearHit.collider.transform!=rear)
        {
            Debug.LogError("The closed rear cabin door does not block the doorway.");
            yield break;
        }
        yield return (IEnumerator)type.GetMethod("OpenTrailHinge",DirectorFields)
            .Invoke(director,new object[]{rear,rear.localRotation,102f,false});
        if (Physics.SphereCast(rearEntry,.15f,station.forward,out var blocker,1.8f,~0,QueryTriggerInteraction.Ignore))
        {
            Debug.LogError("The rear doorway is blocked by " + blocker.collider.name);
            yield break;
        }
        Vector3 yard=station.TransformPoint(.966f,.03f,8.8f);
        type.GetMethod("TeleportPlayer",DirectorFields).Invoke(director,new object[]{
            station.TransformPoint(.966f,.13f,6.45f),station.forward});
        for (int i=0;i<48;i++)
        {
            Vector3 step=Vector3.ProjectOnPlane(yard-controller.transform.position,Vector3.up);
            if(step.sqrMagnitude<.04f) break;
            controller.Move(Vector3.ClampMagnitude(step,.085f)+Vector3.down*.025f);
            yield return null;
        }
        if (Vector3.ProjectOnPlane(yard-controller.transform.position,Vector3.up).sqrMagnitude>.07f)
        {
            Debug.LogError("The player cannot cross the cabin back door.");
            yield break;
        }
        var trail=(Vector3[])type.GetField("trackingTrail",DirectorFields).GetValue(director);
        Vector3 gardenInside=trail[1]-station.forward*4.2f+Vector3.up*.62f;
        var sides=garden.parent.GetComponentsInChildren<BoxCollider>().Where(collider=>collider.name=="Fence boundary").ToArray();
        foreach(var direction in new[]{station.right,-station.right})
            if(!sides.Any(collider=>collider.Raycast(new Ray(gardenInside,direction),out _,5.1f)))
            {
                Debug.LogError($"A cabin garden side is open. Fence segment count: {sides.Length}, ray: {gardenInside} toward {direction}.");
                yield break;
            }
        Vector3 gardenEntry=trail[1]-station.forward*.7f+Vector3.up*.59f;
        if(!Physics.SphereCast(gardenEntry,.12f,station.forward,out var gardenHit,1.4f,~0,QueryTriggerInteraction.Ignore) ||
            !gardenHit.transform.IsChildOf(garden))
        {
            Debug.LogError("The garden gate does not block the path while closed.");
            yield break;
        }
        yield return (IEnumerator)type.GetMethod("OpenTrailHinge",DirectorFields)
            .Invoke(director,new object[]{garden,garden.localRotation,-102f,false});
        if(Physics.SphereCast(gardenEntry,.12f,station.forward,out _,1.4f,~0,QueryTriggerInteraction.Ignore))
        {
            Debug.LogError("The open garden gate still blocks the path.");
            yield break;
        }
        if (GameObject.Find("Town limits")?.GetComponentsInChildren<BoxCollider>().Length!=4 ||
            GameObject.Find("Forest and estate limits")?.GetComponentsInChildren<BoxCollider>().Length!=4)
        {
            Debug.LogError("The town and forest need four exterior boundaries each.");
            yield break;
        }
        var city=GameObject.Find("Connected city blocks");
        if(city==null || city.transform.childCount<20 || city.transform.Find("Residential side street")==null ||
            city.transform.Find("Raised sidewalk")==null || city.transform.Find("Pocket park")==null ||
            city.transform.Find("Bus stop waiting platform")==null || city.transform.Find("Snow-dusted front lawn")==null)
        {
            Debug.LogError("The city needs connected side streets, houses and sidewalks. " +
                $"Root: {city}, parts: {city?.transform.childCount}, terrain: {Terrain.activeTerrain?.terrainData.size}.");
            foreach(Transform piece in director.townSource.Find("Road"))
                if(piece.name.StartsWith("Road_Streight"))
                    Debug.Log($"CITY_TEST: {piece.name}, location {piece.position}, axis {piece.up}, bounds {piece.GetComponentInChildren<Renderer>()?.bounds.size}.");
            if(city!=null)
                foreach(Transform piece in city.transform) Debug.Log("CITY_PART: " + piece.name);
            yield break;
        }
        int visibleHouses=0;
        foreach(Transform lot in city.transform)
        {
            if(!lot.name.EndsWith(" - roadside") || !lot.gameObject.activeInHierarchy) continue;
            var renderer=lot.GetComponentInChildren<MeshRenderer>();
            if(renderer==null || PlanarDistance(renderer.bounds.center,lot.position)>16)
            {
                Debug.LogError($"{lot.name} has no mesh at its scene position. Mesh: {renderer?.bounds.center}, house: {lot.position}.");
                yield break;
            }
            visibleHouses++;
        }
        if (visibleHouses<14)
        {
            Debug.LogError("There are too few visible houses lining the new streets.");
            yield break;
        }
        Debug.Log($"FOREST_SMOKE: {visibleHouses} new houses are positioned in the city.");
        Debug.Log("FOREST_SMOKE: city blocks, cabin back door, garden gate and the cabin entry validated.");
        CheckCrouchFaces(director);
        yield return CheckDogLeading(director);
        yield return CheckCompanionSprint(director);
        checkedStationEntry=true;
        Debug.Log("FOREST_SMOKE: the player walked up the porch and through the open cabin door. The floor and walls have collision.");
    }

    static void CheckCrouchFaces(StoryCutsceneDirector director)
    {
        var poses = (Dictionary<Transform, Sprite[]>)typeof(StoryCutsceneDirector).GetField("directionalSprites", DirectorFields)
            .GetValue(director);
        foreach (var variants in poses.Values)
        {
            Sprite standing = variants[0], crouch = variants[3];
            if (standing == null || standing.texture.name != "WinterBoys") continue;
            if (crouch == null || crouch.texture.width != (int)standing.rect.width)
            {
                Debug.LogError("The original head was not reused for a crouching character.");
                continue;
            }
            Rect front = standing.rect;
            int rows = (int)(front.height * .35f);
            var original = standing.texture.GetPixels((int)front.x, (int)front.yMax - rows, (int)front.width, rows);
            var crouched = crouch.texture.GetPixels(0, crouch.texture.height - rows, crouch.texture.width, rows);
            if (!original.SequenceEqual(crouched))
                Debug.LogError($"The face artwork changes while crouching: {standing.name}.");
            File.WriteAllBytes("Temp/" + crouch.name + "-preview.png", crouch.texture.EncodeToPNG());
        }
    }

    static IEnumerator CheckDogLeading(StoryCutsceneDirector director)
    {
        var type = typeof(StoryCutsceneDirector);
        var dog = (Transform)type.GetField("dog", DirectorFields).GetValue(director);
        var route = (Vector3[])type.GetField("trailPoints", DirectorFields).GetValue(director);
        var lead = type.GetMethod("LeadDogAlong", DirectorFields);
        Vector3 start = route[3];
        Vector3 forward = Vector3.ProjectOnPlane(route[4] - start, Vector3.up).normalized;
        Vector3 end = start + forward * 36;
        var player = director.existingPlayer;
        Vector3 previous = start;
        player.position = start;
        dog.position = start + forward * 2.1f;
        var movement = player.GetComponent<PlayerMovement>();
        foreach (float pace in new[] { movement.crouchSpeed, movement.walkSpeed, movement.sprintSpeed, 0 })
        {
            for (float elapsed = 0; elapsed < .85f; elapsed += Time.deltaTime)
            {
                player.position += forward * (pace * Time.deltaTime);
                lead.Invoke(director, new object[] { start, end, previous });
                previous = player.position;
                float gap = Vector3.Dot(dog.position - player.position, forward);
                if (gap < 1.6f || gap > 2.3f)
                {
                    Debug.LogError($"The dog lost its lead at a movement speed of {pace:F1} m/s. Gap: {gap:F2} m.");
                    yield break;
                }
                yield return null;
            }
        }
        Debug.Log("FOREST_SMOKE: the dog kept its lead while crouching, walking, sprinting and stopping.");
    }

    static IEnumerator WaitForForestObjective(StoryCutsceneDirector director, string expected)
    {
        var objective = typeof(StoryCutsceneDirector).GetField("currentObjective", DirectorFields);
        var advance = typeof(StoryCutsceneDirector).GetField("advance", DirectorFields);
        float deadline = Time.realtimeSinceStartup + 12;
        while ((string)objective.GetValue(director) != expected && Time.realtimeSinceStartup < deadline)
        {
            if (director.IsDialogueLinePlaying) advance.SetValue(director, true);
            yield return null;
        }
        if ((string)objective.GetValue(director) != expected)
            Debug.LogError($"The forest did not reach the expected objective: {expected}");
    }

    static void DriveCabinScene(StoryCutsceneDirector director)
    {
        var type=typeof(StoryCutsceneDirector);
        if((int)type.GetField("sceneTestStart",DirectorFields).GetValue(director)!=8) return;
        director.secondsPerCharacter=.005f;
        if(director.IsDialogueLinePlaying) type.GetField("advance",DirectorFields).SetValue(director,true);
        var ranger=(Transform)type.GetField("rangerBody",DirectorFields).GetValue(director);
        if(ranger==null) return;
        var poses=(Sprite[])type.GetField("dogPoses",DirectorFields).GetValue(director);
        var dog=(SpriteRenderer)type.GetField("dogVisual",DirectorFields).GetValue(director);
        var blood=(Transform)type.GetField("rangerBlood",DirectorFields).GetValue(director);
        sawRanger |= ranger.gameObject.activeInHierarchy && blood.gameObject.activeInHierarchy &&
            ranger.GetComponent<SpriteRenderer>()?.sprite?.texture==Resources.Load<Texture2D>("Characters/ForestRangerProne");
        if(poses!=null && dog!=null)
        {
            sawBark |= dog.sprite==poses[1];
            var held=(GameObject)type.GetField("offeredGlasses",DirectorFields).GetValue(director);
            sawSniff |= dog.sprite==poses[2] && held!=null && held.activeInHierarchy && held.GetComponentInChildren<Image>()!=null;
            sawConfirmationBark |= sawSniff && dog.sprite==poses[1] && held==null;
        }
        var prompt=(PromptFade)type.GetField("dogOfferPrompt",DirectorFields).GetValue(director);
        if(prompt!=null) DriveGlassesInteraction(director,prompt);
        string objective=(string)type.GetField("currentObjective",DirectorFields).GetValue(director);
        var points=(Vector3[])type.GetField("trackingTrail",DirectorFields).GetValue(director);
        Vector3 forward=Vector3.ProjectOnPlane(points[1]-points[0],Vector3.up).normalized;
        var teleport=type.GetMethod("TeleportPlayer",DirectorFields);
        if(objective=="Follow the dog to the back door.")
            teleport.Invoke(director,new object[]{points[0]-forward*1.28f+Vector3.up*.125f,forward});

        if(!(bool)type.GetField("rangerDisappeared",DirectorFields).GetValue(director)) return;
        if(ranger.gameObject.activeSelf || !blood.gameObject.activeSelf)
            Debug.LogError("The cabin rush should leave only the pool of blood.");
        sawRush |= GameObject.Find("Fast footsteps behind the player")!=null;
        bool discussed=(bool)type.GetField("rangerDisappearanceDiscussed",DirectorFields).GetValue(director);
        if(cabinBranch==0 && !checkedCabinLook)
        {
            checkedCabinLook=true;
            teleport.Invoke(director,new object[]{blood.position+forward*1.08f,-forward});
            var camera=(Camera)type.GetField("gameCamera",DirectorFields).GetValue(director);
            var look=(MouseLook)type.GetField("playerLook",DirectorFields).GetValue(director);
            look.SetPitch(Mathf.DeltaAngle(0,Quaternion.LookRotation(blood.position-camera.transform.position).eulerAngles.x));
        }
        if(!cabinExitStarted && (cabinBranch==1 || discussed && !director.IsDialogueLinePlaying && objective=="Open the back door. Press E."))
        {
            cabinExitStarted=true;
            director.StartCoroutine(ExitCabinForTest(director,points[0],forward));
        }
        if(cabinBranch==1 && gardenOpenedForTest)
        {
            Vector3? target=objective switch
            {
                "Follow the dog through the garden." => points[1]-forward*1.15f,
                "Follow the dog through the garden gate." => points[1]+forward*1.6f,
                "Follow the dog along the narrow trail." => points[2],
                "Keep following the trail." => points[3],
                _ => null
            };
            if(target.HasValue && (bool)type.GetField("gardenGateOpened",DirectorFields).GetValue(director))
            {
                if(objective=="Keep following the trail.") followedForestTrail=true;
                teleport.Invoke(director,new object[]{target.Value,forward});
            }
            sawTrailTransition |= followedForestTrail && director.IsScreenFaded;
            if(director.CurrentScene==10)
            {
                if(!followedForestTrail || !sawTrailTransition)
                    Debug.LogError("The path past the garden must lead into the forest transition before the estate.");
                jumpedToGate=true;
            }
            return;
        }
        if(objective!="Follow the dog through the garden.") return;
        if(dogOfferStage!=3 || !sawRanger || !sawBark || !sawSniff || !sawConfirmationBark || !sawRush || discussed!=(cabinBranch==0))
        {
            Debug.LogError($"Cabin branch {cabinBranch} failed. Ranger: {sawRanger}, bark: {sawBark}, sniff: {sawSniff}, footsteps: {sawRush}, dialogue: {discussed}.");
            return;
        }
        if(cabinBranch==0)
        {
            cabinBranch=1;
            dogOfferStage=0;
            sawBark=sawSniff=sawConfirmationBark=sawRanger=sawRush=false;
            cabinExitStarted=false;
            type.GetMethod("JumpToSceneTest",DirectorFields).Invoke(director,new object[]{8});
            return;
        }
        Debug.Log("FOREST_SMOKE: dog interaction required equipped glasses, distance and a readable prompt; the held hand, sniff, bark and both cabin exits passed.");
        gardenOpenedForTest=true;
        director.StartCoroutine(OpenGardenForTest(director));
    }

    static void DriveGlassesInteraction(StoryCutsceneDirector director,PromptFade prompt)
    {
        var type=typeof(StoryCutsceneDirector);
        var tryOffer=type.GetMethod("TryOfferGlassesToDog",DirectorFields);
        var dog=(Transform)type.GetField("dog",DirectorFields).GetValue(director);
        var camera=(Camera)type.GetField("gameCamera",DirectorFields).GetValue(director);
        var look=(MouseLook)type.GetField("playerLook",DirectorFields).GetValue(director);
        var inventory=director.existingPlayer.GetComponent<InventorySystem>();
        var teleport=type.GetMethod("TeleportPlayer",DirectorFields);
        Vector3 fromDog=dog.forward;
        if(dogOfferStage==0)
        {
            teleport.Invoke(director,new object[]{dog.position+fromDog*.96f,-fromDog});
            if((bool)tryOffer.Invoke(director,null)) Debug.LogError("The dog accepted glasses with empty hands.");
            typeof(InventorySystem).GetMethod("EquipItem",DirectorFields).Invoke(inventory,new object[]{0});
            teleport.Invoke(director,new object[]{dog.position+fromDog*2.45f,-fromDog});
            if((bool)tryOffer.Invoke(director,null)) Debug.LogError("The dog accepted glasses from the doorway.");
            dogOfferStage=1;
            return;
        }
        if(dogOfferStage==1)
        {
            teleport.Invoke(director,new object[]{dog.position+fromDog*1.10f,-fromDog});
            look.SetPitch(Mathf.DeltaAngle(0,Quaternion.LookRotation(dog.position+Vector3.up*.69f-camera.transform.position).eulerAngles.x));
            dogOfferStarted=EditorApplication.timeSinceStartup;
            dogOfferStage=2;
            return;
        }
        if(dogOfferStage!=2) return;
        if (prompt.IsReadable(camera))
        {
            var label = prompt.GetComponentInChildren<TMPro.TMP_Text>();
            label.ForceMeshUpdate();
            Rect rect = label.rectTransform.rect;
            var bounds = label.textBounds;
            if (label.textInfo.lineCount != 2 || bounds.min.x < rect.xMin || bounds.max.x > rect.xMax ||
                bounds.min.y < rect.yMin || bounds.max.y > rect.yMax)
            {
                Debug.LogError("The dog interaction text does not fit its padded box.");
                return;
            }
            if ((bool)tryOffer.Invoke(director, null)) dogOfferStage = 3;
        }
        else if(EditorApplication.timeSinceStartup-dogOfferStarted>7)
        {
            var label=prompt.GetComponentInChildren<TMPro.TMP_Text>();
            Vector3 labelPoint=label.rectTransform.TransformPoint(label.rectTransform.rect.center);
            Vector3 screen=camera.WorldToViewportPoint(labelPoint);
            bool hit=Physics.Linecast(camera.transform.position,labelPoint,out var obstruction,~0,QueryTriggerInteraction.Ignore);
            Debug.LogError($"The dog prompt did not become usable. Range: {PlanarDistance(dog.position,director.existingPlayer.position):F2}, "+
                $"equipped: {inventory.SelectedSlot}, first person: {director.IsFirstPersonControlActive}, "+
                $"prompt color alpha: {label.color.a:F2}, screen: {screen}, obstruction: {(hit ? obstruction.collider.name : "none")}.");
        }
    }

    static IEnumerator ExitCabinForTest(StoryCutsceneDirector director,Vector3 threshold,Vector3 forward)
    {
        var type=typeof(StoryCutsceneDirector);
        var rear=(Transform)type.GetField("backDoor",DirectorFields).GetValue(director);
        yield return (IEnumerator)type.GetMethod("OpenTrailHinge",DirectorFields)
            .Invoke(director,new object[]{rear,rear.localRotation,102f,false});
        type.GetField("rearDoorOpened",DirectorFields).SetValue(director,true);
        type.GetMethod("TeleportPlayer",DirectorFields).Invoke(director,new object[]{threshold+forward*.9f,forward});
    }

    static IEnumerator OpenGardenForTest(StoryCutsceneDirector director)
    {
        var type=typeof(StoryCutsceneDirector);
        var gate=(Transform)type.GetField("gardenGate",DirectorFields).GetValue(director);
        yield return (IEnumerator)type.GetMethod("OpenTrailHinge",DirectorFields)
            .Invoke(director,new object[]{gate,gate.localRotation,-102f,false});
        type.GetField("gardenGateOpened",DirectorFields).SetValue(director,true);
    }

    static void DriveGateScene(StoryCutsceneDirector director)
    {
        var type=typeof(StoryCutsceneDirector);
        if(director.CurrentScene<10) return;
        director.secondsPerCharacter=.005f;
        if(director.IsDialogueLinePlaying) type.GetField("advance",DirectorFields).SetValue(director,true);
        var points=(Vector3[])type.GetField("estateTrail",DirectorFields).GetValue(director);
        Vector3 direction=(points[2]-points[1]).normalized;
        string objective=(string)type.GetField("currentObjective",DirectorFields).GetValue(director);
        if((bool)type.GetField("gatePullActive",DirectorFields).GetValue(director))
        {
            var boys=(Dictionary<string,Transform>)type.GetField("friends",DirectorFields).GetValue(director);
            var sheet=Resources.Load<Texture2D>("Characters/WinterBoysGatePull");
            bool seen=sheet!=null;
            foreach(var boy in boys.Values) seen &= boy.GetComponent<SpriteRenderer>()?.sprite?.texture==sheet;
            if(seen && !rearGatePoseSeen) massGripStart=boys["Ethan"].position;
            if(seen && Vector3.Dot(massGripStart-boys["Ethan"].position,direction)>.45f)
                steppedBackAtGate=true;
            rearGatePoseSeen |= seen;
        }
        if(objective=="Follow the dog." || objective=="Walk up to the iron gate.")
        {
            Vector3 destination=objective=="Follow the dog." ? points[1] : points[2]-direction*2.7f;
            type.GetMethod("TeleportPlayer",DirectorFields).Invoke(director,new object[]{destination,direction});
        }
        if(director.OpeningCheckpoint!="theHouse") return;
        var chapter=GameObject.Find("Chapter intro");
        var artwork=chapter?.transform.Find("Chapter lettering/Subtitle/Artwork")?.GetComponent<RawImage>();
        var divider=chapter?.transform.Find("Chapter lettering/Chapter divider")?.GetComponent<RawImage>();
        sawHouseTitle |= artwork!=null && artwork.texture==Resources.Load<Texture2D>("Chapter3Title") && divider!=null && divider.enabled;
        if (!director.IsFirstPersonControlActive) return;
        var left=(Transform)type.GetField("leftGate",DirectorFields).GetValue(director);
        var right=(Transform)type.GetField("rightGate",DirectorFields).GetValue(director);
        if(!sawHouseTitle || director.CurrentScene!=11 || GameObject.Find("Old estate house")==null || !rearGatePoseSeen || !steppedBackAtGate ||
            Quaternion.Angle(left.localRotation,Quaternion.identity)<90 ||
            Quaternion.Angle(right.localRotation,Quaternion.identity)<90)
        {
            Debug.LogError("Chapter 3 did not start after the boys opened the estate gate.");
            return;
        }
        checkedGateEnding=true;
        Debug.Log("FOREST_SMOKE: garden trail, forest transition, estate gate, Chapter 3 title and return to first person passed.");
    }

    static IEnumerator CheckCompanionSprint(StoryCutsceneDirector director)
    {
        var type=typeof(StoryCutsceneDirector);
        var route=(Vector3[])type.GetField("trailPoints",DirectorFields).GetValue(director);
        var terrain=GameObject.Find("Siberian forest terrain").GetComponent<Terrain>();
        Vector3 direction=Vector3.ProjectOnPlane(route[4]-route[3],Vector3.up).normalized;
        Vector3 side=Vector3.Cross(Vector3.up,direction);
        Vector3 player=route[3]+direction*2.8f;
        type.GetMethod("TeleportPlayer",DirectorFields).Invoke(director,new object[]{player,direction});
        var friends=(Dictionary<string,Transform>)type.GetField("friends",DirectorFields).GetValue(director);
        var left=friends["Lucas"];
        var right=friends["Noah"];
        left.position=player-direction*1.48f-side*.43f;
        right.position=player-direction*1.7f+side*.43f;
        type.GetField("companionFollowReady",DirectorFields).SetValue(director,false);
        type.GetField("companionsFollowing",DirectorFields).SetValue(director,true);
        var follow=type.GetMethod("MoveFollowingCompanions",DirectorFields);
        float travelled=0;
        float sprint=director.existingPlayer.GetComponent<PlayerMovement>().sprintSpeed;
        while(travelled<9)
        {
            float step=Mathf.Min(sprint*Time.deltaTime,9-travelled);
            travelled+=step;
            player+=direction*step;
            player.y=terrain.SampleHeight(player)+terrain.transform.position.y;
            follow.Invoke(director,new object[]{player,sprint});
            if (PlanarDistance(left.position,right.position)<.45f)
            {
                Debug.LogError("The following companions overlapped during a sprint.");
                yield break;
            }
            yield return null;
        }
        float leftGap=PlanarDistance(left.position,player), rightGap=PlanarDistance(right.position,player);
        if(leftGap>2.15f || rightGap>2.15f || Mathf.Min(leftGap,rightGap)<.96f)
            Debug.LogError($"Companions did not keep their sprint spacing. Distances: {leftGap:F2}, {rightGap:F2}.");
        else Debug.Log($"FOREST_SMOKE: sprinting companions stayed {leftGap:F2} m and {rightGap:F2} m back without touching.");
    }

    static float PlanarDistance(Vector3 a,Vector3 b) => Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;

    static void CheckTerrainRendering(Terrain terrain)
    {
        var cameraObject=new GameObject("Terrain render check");
        cameraObject.hideFlags=HideFlags.HideAndDontSave;
        var camera=cameraObject.AddComponent<Camera>();
        camera.enabled=false;
        camera.cullingMask=1 << terrain.gameObject.layer;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.black;
        camera.orthographic=true;
        camera.orthographicSize=8;
        camera.farClipPlane=100;
        Vector3 origin=terrain.transform.position;
        Vector3 point=origin+terrain.terrainData.size*.2f;
        point.y=origin.y+terrain.SampleHeight(point)+48;
        camera.transform.SetPositionAndRotation(point,Quaternion.Euler(90,0,0));
        var target=RenderTexture.GetTemporary(48,48,24);
        var pixels=new Texture2D(48,48,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        try
        {
            RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest { destination=target });
            RenderTexture.active=target;
            pixels.ReadPixels(new Rect(0,0,48,48),0,0);
            int magenta=0;
            int drawn=0;
            foreach(Color32 pixel in pixels.GetPixels32())
            {
                if(pixel.r>190 && pixel.b>190 && pixel.g<60) magenta++;
                if(pixel.r>8 || pixel.g>8 || pixel.b>8) drawn++;
            }
            if(magenta>3 || drawn<48)
                throw new Exception($"{terrain.name} failed rendering. Magenta pixels: {magenta}, drawn: {drawn}.");
            Debug.Log($"FOREST_SMOKE: {terrain.name} rendered with {magenta} magenta pixels.");
        }
        finally
        {
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.Destroy(pixels);
            UnityEngine.Object.Destroy(cameraObject);
        }
    }
}
