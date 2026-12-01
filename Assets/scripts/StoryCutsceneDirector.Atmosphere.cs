using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public partial class StoryCutsceneDirector
{
    [Header("Last stop atmosphere")]
    public Color normalFog = new Color(.52f, .59f, .62f);
    public Color horrorFog = new Color(.13f, .19f, .20f);
    [Range(0, .08f)] public float horrorFogDensity = .027f;
    public float forestSpacing = 8;
    [Header("Winter dusk atmosphere")]
    public Color winterDuskFog = new Color(.18f, .24f, .32f);
    public Color winterNightFog = new Color(.055f, .18f, .26f);
    [Range(0, .08f)] public float winterFogDensity = .018f;
    public Color winterAmbient = new Color(.26f, .32f, .43f);
    public Color streetLampColor = new Color(1f, .55f, .25f);
    readonly System.Collections.Generic.Dictionary<Light, Color> originalLampColors = new System.Collections.Generic.Dictionary<Light, Color>();
    bool atmosphereCaptured;
    FogMode previousFogMode;
    AmbientMode previousAmbientMode;
    [Header("Terrain surface")]
    [Tooltip("Base ground layer used beneath the snow; the original asset is preserved.")]
    public TerrainLayer terrainSurfaceLayer;
    [Header("City outskirts - existing building assets")]
    public bool extendCity = true;
    [Range(1, 4)] public int cityBlocksPerRoad = 3;
    GameObject cityExtension;
    [Header("Interior darkness")]
    [Range(.05f, 1)] public float interiorAmbientMultiplier = .32f;
    [Min(.1f)] public float interiorBlendSeconds = 1.8f;
    [Tooltip("Optional explicit indoor volumes. Use BoxColliders marked Is Trigger.")]
    public BoxCollider[] interiorVolumes;
    float interiorBlend, nextInteriorCheck;
    bool cameraIndoors;
    [Header("Forest route - optional authored markers and house")]
    [UnityEngine.Serialization.FormerlySerializedAs("forestSignPoint")]
    public Transform forestTrailheadPoint;
    public Transform rangerHousePoint;
    public GameObject rangerHousePrefab;
    GameObject rangerDoor;
    bool rangerDoorOpened;
    Vector3 routeTrailhead, routeMiddle, routeHouse;
    readonly System.Collections.Generic.Dictionary<Material, Material> forestMaterials = new();
    [Header("Separate crash location")]
    public Vector3 crashLocation = new Vector3(1800, 0, 1800);
    bool crashLocationReady;
    Vector3 crashLocationDelta;
    readonly System.Collections.Generic.Dictionary<Light, float> daylightIntensity = new System.Collections.Generic.Dictionary<Light, float>();
    readonly System.Collections.Generic.Dictionary<Light, LightShadows> daylightShadows = new System.Collections.Generic.Dictionary<Light, LightShadows>();

    void MoveToCrashLocation()
    {
        if (crashLocationReady) return;
        crashLocationReady = true;
        crashLocationDelta = crashLocation - doorOutside;
        bool controllerOn = playerController.enabled;
        playerController.enabled = false;
        existingBus.position += crashLocationDelta;
        var movedMarkers = new System.Collections.Generic.HashSet<Transform>();
        foreach (var marker in new[] { postCrashStandPoint, driverSeatInspectionAnchor, driverSeatLookTarget })
            if (marker != null && !marker.IsChildOf(existingBus) && movedMarkers.Add(marker))
                marker.position += crashLocationDelta;
        if (!existingPlayer.IsChildOf(existingBus)) existingPlayer.position += crashLocationDelta;
        foreach (var boy in friends.Values)
            if (boy != null && !boy.IsChildOf(existingBus)) boy.position += crashLocationDelta;
        doorOutside += crashLocationDelta; doorThreshold += crashLocationDelta;
        aisleFeet += crashLocationDelta; seatFeet += crashLocationDelta;
        parkedBusPosition += crashLocationDelta;
        playerController.enabled = controllerOn;
        companionRoutes.Clear();
        Physics.SyncTransforms();
    }

    void UpdateInteriorAtmosphere()
    {
        if (!atmosphereCaptured || gameCamera == null) return;
        Vector3 eye = (cinematicCamera && storyCamera != null ? storyCamera : gameCamera).transform.position;
        if (Time.time > nextInteriorCheck)
        {
            nextInteriorCheck = Time.time + .25f;
            cameraIndoors = false;
            if (interiorVolumes != null) foreach (var volume in interiorVolumes)
                if (volume != null && volume.gameObject.activeInHierarchy &&
                    (volume.ClosestPoint(eye)-eye).sqrMagnitude < .001f) cameraIndoors = true;
            // A roof plus walls distinguishes buildings/bus from a tree canopy.
            bool roof = Physics.Raycast(eye, Vector3.up, 5, ~0, QueryTriggerInteraction.Ignore);
            int walls = 0;
            foreach (var direction in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                if (Physics.Raycast(eye, direction, 4, ~0, QueryTriggerInteraction.Ignore)) walls++;
            cameraIndoors |= roof && walls >= 2;
        }
        interiorBlend = Mathf.MoveTowards(interiorBlend, cameraIndoors ? 1 : 0, Time.deltaTime / Mathf.Max(.1f, interiorBlendSeconds));
        RenderSettings.ambientLight = winterAmbient * (arrivedAtLastStop ? .35f : 1f) * Mathf.Lerp(1, interiorAmbientMultiplier, interiorBlend);
        Shader.SetGlobalFloat("_StoryInteriorDarkness", interiorBlend);
    }

    Vector3 RouteGround(Vector3 point)
    {
        if (ForestHeight(point, out float forestY)) point.y = forestY;
        else if (TryWalkableGroundHeight(point, out float y)) point.y = y;
        else if (crashLocationReady) point.y = crashLocation.y;
        else if (Terrain.activeTerrain != null)
            point.y = Terrain.activeTerrain.SampleHeight(point) + Terrain.activeTerrain.transform.position.y;
        return point;
    }

    void BuildForestRoute()
    {
        routeTrailhead = RouteGround(routeTrailhead);
        routeHouse = RouteGround(routeHouse);
        routeMiddle = RouteGround(routeMiddle);
        BuildRangerStation();
    }

    Vector3 ForestMarkerPosition(Transform marker, int scene)
    {
        if (marker == null) return DestinationForScene(scene);
        Vector3 position = marker.position;
        // Existing authored city markers retain their offsets at the new stop.
        if (crashLocationReady && Vector3.Distance(position, crashLocation) > 300)
            position += crashLocationDelta;
        return position;
    }

    System.Collections.IEnumerator ForestStoryAction(string action)
    {
        if (lastStopSet == null) yield break;
        switch (action)
        {
            case "They follow the dirt track, looking for someone.":
                yield return WalkForestLeg(2, "Follow the dirt track with your friends.");
                break;
            case "They reach the edge of the clearing. In front of them is a large forest.":
                yield return WalkForestLeg(3, "Follow the path to the forest edge.");
                break;
            case "They walk into the forest.":
                yield return WalkForestLeg(4, "Follow the path into the forest.");
                break;
            case "They approach the small wooden house.":
                yield return WalkForestObjective("Walk to the Ranger Station.", () => PlayerInRangerZone(rangerArrivalZone));
                break;
            case "Mass knocks at the front door.":
                if (rangerDoorOpened) break;
                yield return WalkForestObjective("Walk up to the door and press E to knock.", () => rangerKnockRequested ||
                    (Input.GetKeyDown(KeyCode.E) && TryKnockAtRangerDoor()));
                LookAtForestPoint(rangerEntryApproach.position + RangerApproach * .85f + Vector3.up * 1.05f);
                yield return PlayRangerKnock();
                break;
            case "Ethan slowly opens the door.":
                if (rangerDoorOpened) break;
                yield return WalkForestObjective("Press E to open the front door.", () => rangerDoorOpened ||
                    (PlayerInRangerZone(rangerDoorZone) && Input.GetKeyDown(KeyCode.E)));
                yield return OpenRangerDoor();
                break;
            case "They enter the house.":
                yield return WalkForestObjective("Enter the Ranger Station.", () => PlayerInRangerZone(rangerInteriorZone));
                break;
        }
    }

    System.Collections.IEnumerator WalkForestLeg(int waypoint, string objective)
    {
        // Passing a waypoint along the trail also counts, even if the player cuts the corner.
        yield return WalkForestObjective(objective, () => TrailDistance(existingPlayer.position, trailPoints, waypoint) <= ForestPathWidth);
    }

    System.Collections.IEnumerator WalkForestObjective(string objective, System.Func<bool> arrived)
    {
        seatedDialogueCamera = false;
        SetObjective(objective);
        SetPlayerControl(true);
        while (Time.timeScale <= 0 || !arrived())
        {
            FollowFriendsNearPlayer();
            yield return null;
        }
        SetPlayerControl(false);
        SetObjective("");
        seatedDialogueCamera = true;
        holdSeatedView = true;
    }

    GameObject lastStopSet;
    Terrain runtimeTerrain;
    TerrainCollider runtimeTerrainCollider;
    TerrainData originalTerrainData, temporaryTerrainData;
    bool previousFog;
    Color previousFogColor, previousAmbient;
    float previousFogDensity;
    float previousPostExposure;
    bool hadPostExposure;

    void PrepareTerrainSurface()
    {
        runtimeTerrain = FindFirstObjectByType<Terrain>();
        if (runtimeTerrain == null || runtimeTerrain.terrainData == null) return;
        originalTerrainData = runtimeTerrain.terrainData;
        temporaryTerrainData = Instantiate(originalTerrainData);
        temporaryTerrainData.name = originalTerrainData.name + " (winter surface)";
        temporaryTerrainData.alphamapResolution = 256;
        PaintWinterTerrain(temporaryTerrainData,runtimeTerrain.transform.position,false);
        originalCityTerrainMaterial = runtimeTerrain.materialTemplate;
        ApplyWinterTerrainMaterial(runtimeTerrain);
        runtimeTerrain.terrainData = temporaryTerrainData;
        runtimeTerrainCollider = runtimeTerrain.GetComponent<TerrainCollider>();
        if (runtimeTerrainCollider != null) runtimeTerrainCollider.terrainData = temporaryTerrainData;
    }

    void RestoreTerrainSurface()
    {
        if (cityExtension != null && generatedCityExtension) Destroy(cityExtension);
        cityExtension = null;
        if (cityBoundary != null) Destroy(cityBoundary);
        if (cityWindbreak != null) Destroy(cityWindbreak);
        if (snowLayer != null) Destroy(snowLayer);
        if (packedLayer != null) Destroy(packedLayer);
        if (snowTexture != null) Destroy(snowTexture);
        if (packedTexture != null) Destroy(packedTexture);
        if (temporaryTerrainData == null) return;
        if (runtimeTerrain != null)
        {
            runtimeTerrain.terrainData = originalTerrainData;
            runtimeTerrain.materialTemplate = originalCityTerrainMaterial;
        }
        if (runtimeTerrainCollider != null) runtimeTerrainCollider.terrainData = originalTerrainData;
        Destroy(temporaryTerrainData);
        temporaryTerrainData = null;
    }

    void ApplyAtmosphere(bool horror)
    {
        if (!atmosphereCaptured)
        {
            atmosphereCaptured = true;
            previousFogMode = RenderSettings.fogMode;
            previousAmbientMode = RenderSettings.ambientMode;
            previousFog = RenderSettings.fog;
            previousFogColor = RenderSettings.fogColor;
            previousFogDensity = RenderSettings.fogDensity;
            previousAmbient = RenderSettings.ambientLight;
        }
        RenderSettings.fog = true;
        RenderSettings.fogColor = horror ? winterNightFog : winterDuskFog;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = horror ? horrorFogDensity : winterFogDensity;
        SetWinterSky(horror);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = horror ? winterAmbient * .35f : winterAmbient;
        Shader.SetGlobalFloat("_StoryNightDarkness", horror ? 1 : 0);
        foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type != LightType.Directional) continue;
            if (!daylightIntensity.ContainsKey(light))
            { daylightIntensity.Add(light,light.intensity); daylightShadows.Add(light,light.shadows); }
            light.intensity = horror ? Mathf.Min(daylightIntensity[light]*.2f,.22f) : daylightIntensity[light];
            light.shadows = horror ? LightShadows.Soft : daylightShadows[light];
        }
        if (townSource != null)
            foreach (var lamp in townSource.GetComponentsInChildren<Light>(true))
            {
                if (lamp.type == LightType.Directional || (existingBus != null && lamp.transform.IsChildOf(existingBus))) continue;
                if (!originalLampColors.ContainsKey(lamp)) originalLampColors.Add(lamp, lamp.color);
                lamp.color = streetLampColor;
            }
        var volume = FindFirstObjectByType<Volume>();
        if (volume != null && volume.profile != null && volume.profile.TryGet<ColorAdjustments>(out var adjustment))
        {
            if (!hadPostExposure) { previousPostExposure = adjustment.postExposure.value; hadPostExposure = true; }
            adjustment.postExposure.value = horror ? -1.1f : -.15f;
        }
    }

    void BuildLastStop()
    {
        if (lastStopSet != null) return;
        MoveToCrashLocation();
        lastStopSet = new GameObject("Last stop - inspector configurable");
        lastStopSet.transform.position = existingBus.position;
        BuildWinterForestTerrain();
        BuildForestRoute();
        BuildChapterTwoSets();
        BuildForestBoundary();
        playerMovement.LimitHorizontalStep = ConstrainForestStep;
        PlantWinterForest();
        Physics.SyncTransforms();
    }

    const string TreePackAlbedo = "Texture2D_bfb8accc76d9413bad4df77aa898cfaf";

    void PrepareForestMaterials(GameObject vegetation, bool foliageOnly = false)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var winterFoliage = Resources.Load<Shader>("WinterFoliage");
        if (lit == null || GraphicsSettings.currentRenderPipeline == null) return;
        foreach (var renderer in vegetation.GetComponentsInChildren<MeshRenderer>(true))
        {
            var slots = renderer.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < slots.Length; i++)
            {
                var source = slots[i];
                if (source == null || source.shader == winterFoliage) continue;
                string name = source.name.ToLowerInvariant();
                bool fromTreePack = source.HasProperty(TreePackAlbedo);
                bool isLeaf = fromTreePack || name.Contains("leaves") || name.Contains("leavas") || name.Contains("leaf") ||
                    name.Contains("foliage") || name.Contains("bush") || name.Contains("shrub") || name.Contains("fern") ||
                    name.Contains("grass") && renderer.name.Contains("grass", System.StringComparison.OrdinalIgnoreCase);
                bool compatible = source.shader != null && source.shader.isSupported &&
                    (source.shader.name.StartsWith("Universal Render Pipeline/") || source.GetTag("RenderPipeline", false) == "UniversalPipeline");
                if (!isLeaf && (foliageOnly || compatible)) continue;

                if (!forestMaterials.TryGetValue(source, out var material))
                {
                    var shader = isLeaf && winterFoliage != null ? winterFoliage : lit;
                    material = new Material(shader) { name = source.name + " (winter vegetation)" };
                    string albedo = fromTreePack ? TreePackAlbedo : source.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
                    if (source.HasProperty(albedo))
                    {
                        material.mainTexture = source.GetTexture(albedo);
                        material.mainTextureScale = source.GetTextureScale(albedo);
                        material.mainTextureOffset = source.GetTextureOffset(albedo);
                    }
                    Color tint = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") :
                        source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
                    if (isLeaf) tint = Color.Lerp(tint, Color.white, .32f);
                    material.color = tint;
                    if (shader == winterFoliage)
                    {
                        bool conifer = name.Contains("spruce") || name.Contains("pine");
                        material.SetFloat("_FrostAmount", conifer ? .88f : .69f);
                    }
                    else material.SetFloat("_Smoothness", .05f);
                    material.SetFloat("_AlphaClip", 1);
                    material.EnableKeyword("_ALPHATEST_ON");
                    material.SetFloat("_Cutoff", source.HasProperty("_Cutoff") ? source.GetFloat("_Cutoff") : .42f);
                    material.SetFloat("_Cull", 0);
                    material.renderQueue = (int)RenderQueue.AlphaTest;
                    forestMaterials.Add(source, material);
                    materials.Add(material);
                }
                slots[i] = material;
                changed = true;
            }
            if (changed) renderer.sharedMaterials = slots;
        }
    }

    Vector3 DestinationForScene(int index)
    {
        if (crashLocationReady && index >= 5)
            return crashLocation + existingBus.forward * (index == 6 ? 30 : index >= 7 ? 60 : 8);
        if (index < shots.Length && shots[index] != null && shots[index].stage != null &&
            !shots[index].stage.IsChildOf(transform))
            return shots[index].stage.position;
        Vector3 local;
        if (index == 6) local = new Vector3(0, 0, 39);
        else if (index == 7) local = new Vector3(0, 0, 63);
        else if (index == 8) local = new Vector3(0, 0, 68);
        else if (index == 9) local = new Vector3(0, 0, 28);
        else if (index == 10) local = new Vector3(-22, 0, 10);
        else local = new Vector3(-22 + (index % 2 == 0 ? 2 : -2), 0, 15 + index % 3);
        return existingBus.position + existingBus.right * local.x + existingBus.forward * local.z + Vector3.up * .7f;
    }

    void CleanupAtmosphere()
    {
        RestoreWinterWeather();
        crashLocationReady = false;
        Shader.SetGlobalFloat("_StoryNightDarkness",0);
        foreach(var pair in daylightIntensity) if(pair.Key!=null)
        { pair.Key.intensity=pair.Value;pair.Key.shadows=daylightShadows[pair.Key]; }
        daylightIntensity.Clear(); daylightShadows.Clear();
        Shader.SetGlobalFloat("_StoryInteriorDarkness",0);
        interiorBlend=0; rangerDoorOpened=false; rangerDoor=null; rangerDoorHinge=null;
        rangerKnockRequested = false;
        if (rangerKnockHand != null) Destroy(rangerKnockHand.gameObject);
        rangerKnockHand = null;
        rangerEntryApproach = null;
        rangerInteriorArrival = null;
        rangerArrivalZone = rangerDoorZone = rangerInteriorZone = null;
        if (playerMovement != null) playerMovement.LimitHorizontalStep = null;
        CleanupChapterTwo();
        if (lastStopSet != null) Destroy(lastStopSet);
        lastStopSet = null;
        if (forestTerrain != null) Destroy(forestTerrain.terrainData);
        forestTerrain = null;
        if (!atmosphereCaptured) return;
        atmosphereCaptured = false;
        RenderSettings.fogMode = previousFogMode;
        RenderSettings.ambientMode = previousAmbientMode;
        foreach (var pair in originalLampColors) if (pair.Key != null) pair.Key.color = pair.Value;
        originalLampColors.Clear();
        RenderSettings.fog = previousFog;
        RenderSettings.fogColor = previousFogColor;
        RenderSettings.fogDensity = previousFogDensity;
        RenderSettings.ambientLight = previousAmbient;
        if (hadPostExposure)
        {
            var volume = FindFirstObjectByType<Volume>();
            if (volume != null && volume.profile != null && volume.profile.TryGet<ColorAdjustments>(out var adjustment))
                adjustment.postExposure.value = previousPostExposure;
            hadPostExposure = false;
        }
    }
}
