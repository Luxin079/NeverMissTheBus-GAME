using UnityEngine;

public partial class StoryCutsceneDirector
{
    WinterForestPalette winterPalette;
    Terrain forestTerrain;
    TerrainLayer snowLayer, packedLayer;
    Texture2D snowTexture, packedTexture;
    Material originalCityTerrainMaterial;
    GameObject cityWindbreak;
    Vector3 trailStart;
    Vector3[] trailPoints;
    float forestRoadY;
    const float TrailHalfWidth = 1.75f;

    void ApplyWinterTerrainMaterial(Terrain terrain)
    {
        if (winterPalette != null && winterPalette.terrainMaterial != null)
            terrain.materialTemplate = winterPalette.terrainMaterial;
        else if (originalCityTerrainMaterial != null)
            terrain.materialTemplate = originalCityTerrainMaterial;
    }

    void CreateWinterLayers()
    {
        if (winterPalette == null) winterPalette = Resources.Load<WinterForestPalette>("WinterForestPalette");
        if (snowLayer != null) return;
        snowLayer = MakeWinterLayer("Windblown snow", new Color(.63f,.72f,.78f), new Color(.87f,.91f,.94f), out snowTexture);
        packedLayer = MakeWinterLayer("Packed snow and gravel", new Color(.22f,.23f,.24f), new Color(.55f,.58f,.60f), out packedTexture);
    }

    TerrainLayer MakeWinterLayer(string name, Color low, Color high, out Texture2D texture)
    {
        const int size = 128;
        texture = new Texture2D(size, size, TextureFormat.RGB24, true) { name = name };
        var pixels = new Color32[size * size];
        for (int z = 0; z < size; z++)
        for (int x = 0; x < size; x++)
        {
            // Tileable fine snow grains over broader drifts.
            float wave = .5f + .24f * Mathf.Sin((x + 2*z) * Mathf.PI / 16) + .11f * Mathf.Sin(z*Mathf.PI/8);
            uint hash = unchecked((uint)(x * 73856093 ^ z * 19349663));
            hash ^= hash >> 13;
            pixels[z*size+x] = Color.Lerp(low,high,wave + ((hash & 255)/255f-.5f)*.28f);
        }
        texture.SetPixels32(pixels);
        texture.Apply(true,true);
        return new TerrainLayer { name = name, diffuseTexture = texture, tileSize = Vector2.one * 5, smoothness = .03f };
    }

    void PaintWinterTerrain(TerrainData data, Vector3 origin, bool forest)
    {
        CreateWinterLayers();
        var substrate = terrainSurfaceLayer;
        if (substrate == null && data.terrainLayers.Length > 0) substrate = data.terrainLayers[0];
        var grass = forest && winterPalette != null && winterPalette.forestGrass != null ? winterPalette.forestGrass : substrate;
        var trail = forest && winterPalette != null && winterPalette.forestTrail != null ? winterPalette.forestTrail : packedLayer;
        data.terrainLayers = new[] { snowLayer, trail, grass != null ? grass : packedLayer };
        int resolution = data.alphamapResolution;
        var weights = new float[resolution,resolution,3];
        for (int z = 0; z < resolution; z++)
        for (int x = 0; x < resolution; x++)
        {
            Vector3 sample = origin + new Vector3(x * data.size.x / (resolution-1), 0, z * data.size.z / (resolution-1));
            float noise = Mathf.PerlinNoise(sample.x*.19f,sample.z*.19f);
            float packed = forest ? (1 - Mathf.SmoothStep(0,1,TrailEdge(sample)/.85f)) * (.89f+noise*.1f) : 0;
            float grassCover = forest
                ? Mathf.Lerp(.09f,.64f,Mathf.SmoothStep(0,1,(Mathf.PerlinNoise(sample.x*.083f,sample.z*.083f)-.32f)/.36f))
                : Mathf.Clamp01((noise-.53f)*1.5f) * .42f;
            float grassy = (1-packed) * grassCover;
            weights[z,x,0] = 1-packed-grassy;
            weights[z,x,1] = packed;
            weights[z,x,2] = grassy;
        }
        data.SetAlphamaps(0,0,weights);
    }

    void BuildWinterForestTerrain()
    {
        Vector3 forward = Vector3.ProjectOnPlane(existingBus.forward,Vector3.up).normalized;
        Vector3 side = Vector3.Cross(Vector3.up,forward);
        trailStart = doorOutside + forward * 4;
        routeTrailhead = ForestMarkerPosition(forestTrailheadPoint,6);
        routeHouse = ForestMarkerPosition(rangerHousePoint,7);
        routeMiddle = Vector3.Lerp(routeTrailhead,routeHouse,.5f) + side*6;
        trailPoints = new[] { doorOutside,trailStart,Vector3.Lerp(trailStart,routeTrailhead,.47f)-side*4,
            routeTrailhead,routeMiddle,routeHouse };
        PlanChapterTwoTrails();

        // Match the actual imported wheel bottoms to the clearing, preserving all interior offsets.
        float bottom = float.PositiveInfinity;
        foreach (var wheel in existingBus.GetComponentsInChildren<MeshRenderer>(true))
            if (wheel.name.IndexOf("tire",System.StringComparison.OrdinalIgnoreCase) >= 0)
                bottom = Mathf.Min(bottom,wheel.bounds.min.y);
        forestRoadY = float.IsPositiveInfinity(bottom) ? crashLocation.y : bottom-.025f;

        var bounds = new Bounds(doorOutside,Vector3.zero);
        foreach (Vector3 point in trailPoints) bounds.Encapsulate(point);
        foreach (Vector3 point in trackingTrail) bounds.Encapsulate(point);
        foreach (Vector3 point in estateTrail) bounds.Encapsulate(point);
        bounds.Expand(new Vector3(240,0,240));
        Vector3 origin = new Vector3(bounds.min.x,forestRoadY-7,bounds.min.z);
        const int resolution = 257;
        var data = new TerrainData { name = "Siberian forest heightfield", heightmapResolution = resolution,
            alphamapResolution = 512, size = new Vector3(bounds.size.x,28,bounds.size.z) };
        var heights = new float[resolution,resolution];
        for (int z = 0; z < resolution; z++)
        for (int x = 0; x < resolution; x++)
        {
            Vector3 point = origin + new Vector3(x*data.size.x/(resolution-1),0,z*data.size.z/(resolution-1));
            float remote=Mathf.SmoothStep(0,1,(TrailEdge(point)-14)/41);
            float ridges=Mathf.Pow(Mathf.PerlinNoise(point.x*.012f,point.z*.016f),2.5f)*7.4f*remote;
            float terrain = (Mathf.PerlinNoise(point.x*.026f,point.z*.026f)-.38f)*7+ridges
                + (Mathf.PerlinNoise(point.x*.11f,point.z*.11f)-.5f)*.95f;
            float apron = HorizontalDistance(point,existingBus.position);
            float foundation = Mathf.Min(HorizontalDistance(point,routeHouse + RangerApproach * 3),
                Mathf.Min(HorizontalDistance(point,estateTrail[2] + EstateForward * 5),
                    HorizontalDistance(point,estateTrail[3] + EstateForward * 6)));
            float clearings = Mathf.SmoothStep(0,1,(Mathf.Min(apron,foundation)-10)/9);
            float verge = Mathf.SmoothStep(0,1,TrailEdge(point)/5);
            heights[z,x] = (7+terrain*clearings*Mathf.Lerp(.22f,1,verge))/data.size.y;
        }
        data.SetHeights(0,0,heights);
        PaintWinterTerrain(data,origin,true);
        var ground = Terrain.CreateTerrainGameObject(data);
        ground.name = "Siberian forest terrain";
        ground.transform.SetParent(lastStopSet.transform,false);
        ground.transform.position = origin;
        int groundLayer = LayerMask.NameToLayer("ground");
        if (groundLayer >= 0) ground.layer = groundLayer;
        forestTerrain = ground.GetComponent<Terrain>();
        ApplyWinterTerrainMaterial(forestTerrain);
        forestTerrain.heightmapPixelError = 4;
        forestTerrain.drawInstanced = true;
        doorOutside.y = forestRoadY + .04f;
        if (boardingRamp != null) { boardingRamp.SetActive(false); Destroy(boardingRamp); }
        BuildBoardingRamp();
    }

    bool ForestHeight(Vector3 point, out float y)
    {
        y = 0;
        if (forestTerrain == null) return false;
        Vector3 origin = forestTerrain.transform.position;
        Vector3 local = point-origin;
        Vector3 size = forestTerrain.terrainData.size;
        if (local.x < 0 || local.x > size.x || local.z < 0 || local.z > size.z) return false;
        y = forestTerrain.SampleHeight(point)+origin.y;
        return true;
    }

    static float HorizontalDistance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));

    float TrailEdge(Vector3 point) => Mathf.Min(
        TrailDistance(point,trailPoints)-TrailHalfWidth,
        Mathf.Min(TrailDistance(point,trackingTrail)-.72f,TrailDistance(point,estateTrail)-1.42f));

    float TrailDistance(Vector3 point) => TrailEdge(point)+TrailHalfWidth;

    static float TrailDistance(Vector3 point, Vector3[] points, int firstPoint = 0)
    {
        var sample = new Vector2(point.x,point.z);
        float best = float.PositiveInfinity;
        for (int i = firstPoint + 1; i < points.Length; i++)
        {
            var a = new Vector2(points[i-1].x,points[i-1].z);
            var b = new Vector2(points[i].x,points[i].z);
            Vector2 segment = b-a;
            float t = Mathf.Clamp01(Vector2.Dot(sample-a,segment)/Mathf.Max(.001f,segment.sqrMagnitude));
            best = Mathf.Min(best,(sample-a-segment*t).sqrMagnitude);
        }
        return Mathf.Sqrt(best);
    }

    void PlantWinterForest()
    {
        var rng = new System.Random(38542);
        var grove = new GameObject("European Forests woodland");
        grove.transform.SetParent(lastStopSet.transform,false);
        Vector3 center = (trailStart+estateTrail[1])*.5f;
        // Fill a broad woodland around the trail. Jitter plus spacing keeps the tree line irregular.
        for (int z = -15; z <= 15; z++)
        for (int x = -15; x <= 15; x++)
        {
            var p = center + new Vector3(x*6.6f+NextRange(rng,-1.8f,1.8f),0,z*6.6f+NextRange(rng,-1.8f,1.8f));
            if (TrailDistance(p) < 3.8f || HorizontalDistance(p,existingBus.position) < 12 || IsInsideCabinGarden(p) ||
                HorizontalDistance(p,routeHouse) < 9 || HorizontalDistance(p,estateTrail[3]) < 17 ||
                !ForestHeight(p,out float y) || rng.NextDouble() < .19) continue;
            p.y = y;
            PlantTree(grove.transform,p,rng,HorizontalDistance(p,center)<58,true);
        }
        PlantForestShrubs((trailStart+routeHouse)*.5f,rng);
        if (winterPalette == null) return;
        var detail = new GameObject("Forest grass and rocks").transform;
        detail.SetParent(lastStopSet.transform,false);
        PlantTrailVerge(detail,winterPalette.grassTufts,rng,16,.21f,.54f);
        PlantTrailVerge(detail,winterPalette.rocks,rng,5,.3f,1.15f);
    }

    void PlantTrailVerge(Transform parent, GameObject[] variants, System.Random rng, int perSide, float minScale, float maxScale)
    {
        if (variants == null || variants.Length == 0) return;
        for (int segment = 1; segment < trailPoints.Length; segment++)
        {
            Vector3 start = trailPoints[segment-1];
            Vector3 end = trailPoints[segment];
            Vector3 side = Vector3.Cross(Vector3.up,(end-start).normalized);
            for (int i = 0; i < perSide * 2; i++)
            {
                Vector3 point = Vector3.Lerp(start,end,NextRange(rng,0,1))
                    + side * (i%2==0 ? -1 : 1) * NextRange(rng,2.7f,9);
                if (TrailDistance(point)<2.65f || HorizontalDistance(point,existingBus.position)<5 || IsInsideCabinGarden(point) ||
                    HorizontalDistance(point,routeHouse)<4 || !ForestHeight(point,out float y)) continue;
                var prefab = variants[rng.Next(variants.Length)];
                if (prefab == null) continue;
                point.y = y;
                var prop = Instantiate(prefab,point,Quaternion.Euler(0,NextRange(rng,0,360),0),parent);
                prop.transform.localScale *= NextRange(rng,minScale,maxScale);
                PrepareForestMaterials(prop);
            }
        }
    }

    void PlantForestShrubs(Vector3 center, System.Random rng)
    {
        var shrubs = winterPalette != null ? winterPalette.shrubs : null;
        if (shrubs == null || shrubs.Length == 0) return;
        var undergrowth = new GameObject("Forest undergrowth");
        undergrowth.transform.SetParent(lastStopSet.transform,false);
        for (int i=0; i<270; i++)
        {
            var p = center + new Vector3(NextRange(rng,-43,43),0,NextRange(rng,-43,43));
            if (TrailDistance(p) < 3.1f || HorizontalDistance(p,existingBus.position) < 8 || IsInsideCabinGarden(p) ||
                HorizontalDistance(p,routeHouse) < 9 || !ForestHeight(p,out float y)) continue;
            var prefab=shrubs[rng.Next(shrubs.Length)];
            if (prefab == null) continue;
            p.y = y;
            var shrub=Instantiate(prefab,p,Quaternion.Euler(0,NextRange(rng,0,360),0),undergrowth.transform);
            shrub.transform.localScale *= NextRange(rng,.48f,1.20f);
            foreach (var collider in shrub.GetComponentsInChildren<Collider>()) collider.enabled=false;
            PrepareForestMaterials(shrub);
        }
    }

    void PlantCityWindbreak()
    {
        if (!extendCity || (cityExtension!=null && !generatedCityExtension)) return;
        if (runtimeTerrain == null || townSource == null || winterPalette == null ||
            winterPalette.spruce == null || winterPalette.spruce.Length == 0) return;
        var buildings = townSource.Find("Buildings");
        if (buildings == null) return;
        var renderers = buildings.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0) return;
        Bounds city = renderers[0].bounds;
        foreach (var renderer in renderers) city.Encapsulate(renderer.bounds);
        if (cityExtension != null)
            foreach (var renderer in cityExtension.GetComponentsInChildren<MeshRenderer>()) city.Encapsulate(renderer.bounds);
        var roads = townSource.Find("Road");
        var roadMeshes = roads != null ? roads.GetComponentsInChildren<MeshRenderer>() : System.Array.Empty<MeshRenderer>();
        cityWindbreak = new GameObject("European Forests - town windbreak");
        cityWindbreak.transform.SetParent(townSource,false);
        var rng = new System.Random(318);
        TerrainData data = runtimeTerrain.terrainData;
        Vector3 origin = runtimeTerrain.transform.position;
        for (int i = 0; i < 86; i++)
        {
            float angle = i*2*Mathf.PI/86;
            Vector3 position = city.center + new Vector3(Mathf.Cos(angle)*(city.extents.x+NextRange(rng,10,21)),0,
                Mathf.Sin(angle)*(city.extents.z+NextRange(rng,10,21)));
            Vector3 local = position-origin;
            if (local.x < 2 || local.z < 2 || local.x > data.size.x-2 || local.z > data.size.z-2 ||
                data.GetSteepness(local.x/data.size.x,local.z/data.size.z) > 28) continue;
            bool onRoad = false;
            foreach (var road in roadMeshes)
            {
                Bounds bounds = road.bounds;
                bounds.Expand(new Vector3(4,0,4));
                if (position.x >= bounds.min.x && position.x <= bounds.max.x && position.z >= bounds.min.z && position.z <= bounds.max.z)
                { onRoad = true; break; }
            }
            if (onRoad) continue;
            position.y = runtimeTerrain.SampleHeight(position)+origin.y;
            PlantTree(cityWindbreak.transform,position,rng,true);
        }
    }

    void PlantTree(Transform parent, Vector3 point, System.Random rng, bool solid, bool forest = false)
    {
        GameObject[] pool = null;
        if (winterPalette != null)
        {
            int species = rng.Next(10);
            pool = forest && species == 0 ? winterPalette.ash : species < (forest ? 3 : 2) ? winterPalette.birch : winterPalette.spruce;
            if (pool == null || pool.Length == 0) pool = winterPalette.spruce;
        }
        GameObject prefab = pool != null && pool.Length > 0 ? pool[rng.Next(pool.Length)] : forestTreePrefab;
        if (prefab == null) return;
        var tree = Instantiate(prefab,point,Quaternion.Euler(0,NextRange(rng,0,360),0),parent);
        float scale = forest && TrailDistance(point)>5 && rng.Next(7)==0
            ? NextRange(rng,1.57f,1.85f) : NextRange(rng,.77f,forest ? 1.42f : 1.24f);
        tree.transform.localScale *= scale;
        foreach (var leaves in tree.GetComponentsInChildren<ParticleSystem>(true))
            leaves.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        PrepareForestMaterials(tree);
        if (!solid) return;
        if (tree.GetComponentInChildren<Collider>() == null)
        {
            var trunk = tree.AddComponent<CapsuleCollider>();
            trunk.center = Vector3.up*1.6f; trunk.height = 3.2f; trunk.radius = .24f;
        }
    }

    static float NextRange(System.Random rng,float min,float max) => Mathf.Lerp(min,max,(float)rng.NextDouble());
}
