using System.Collections.Generic;
using UnityEngine;

public partial class StoryCutsceneDirector
{
    [SerializeField] Transform cityLayout;
    bool generatedCityExtension;
    GameObject cityBoundary;

    void BuildCityOutskirts()
    {
        if (townSource==null || cityExtension!=null || runtimeTerrain==null) return;
        var authored=cityLayout!=null ? cityLayout : townSource.Find("Connected city blocks");
        if (authored != null)
        {
            cityExtension=authored.gameObject;
            generatedCityExtension=false;
            return;
        }
        if (!extendCity) return;
        Transform road=townSource.Find("Road");
        if (road==null || winterPalette==null || winterPalette.cityHouses==null) return;
        var straight=new List<Transform>();
        var houses=new List<Transform>();
        var occupiedLots=new List<Bounds>();
        var roadClearance=new List<Bounds>();
        var parcels=new List<(Vector3 center, Vector3 along, Vector3 outward, float roadWidth, bool park)>();
        Transform junction=null;
        foreach(Transform tile in road)
        {
            if(tile.name.StartsWith("Road_Streight")) straight.Add(tile);
            if(tile.name.StartsWith("Road_Cross")) junction=tile;
            if(tile.name.StartsWith("Road_") && GetCityBounds(tile,out var existingRoad))
                roadClearance.Add(RoadFootprint(existingRoad));
        }
        var built=townSource.Find("Buildings");
        if(built!=null)
            foreach(Transform house in built)
                if(GetCityBounds(house,out var footprint)) occupiedLots.Add(footprint);
        // Copy prefab assets. Scene renderers may share a static batch whose
        // vertices and bounds remain at the original building's world position.
        foreach(var house in winterPalette.cityHouses)
            if(house!=null) houses.Add(house.transform);
        if(straight.Count==0 || houses.Count==0) return;

        cityExtension=new GameObject("Connected city blocks");
        generatedCityExtension=true;
        cityExtension.transform.SetParent(townSource,false);
        // Fill the original road frontages as well as the outlying streets.
        foreach (var tile in straight)
        {
            if (!GetCityBounds(tile,out var bounds)) continue;
            Vector3 axis=Vector3.ProjectOnPlane(tile.up,Vector3.up).normalized;
            Vector3 cross=Vector3.Cross(Vector3.up,axis);
            float halfLength=Vector3.Dot(bounds.extents,AbsCity(axis));
            if (halfLength<5) continue;
            float width=Vector3.Dot(bounds.size,AbsCity(cross));
            Vector3 center=new Vector3(bounds.center.x,tile.position.y+.026f,bounds.center.z);
            for (int side=-1;side<=1;side+=2)
            for (int lot=-1;lot<=1;lot+=2)
                parcels.Add((center+axis*(lot*halfLength*.47f),axis,cross*side,width,false));
        }
        foreach(Vector3 axis in new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left})
        {
            Transform end=null;
            foreach(var tile in straight)
            {
                if(Mathf.Abs(Vector3.Dot(Vector3.ProjectOnPlane(tile.up,Vector3.up).normalized,axis))<.9f) continue;
                if(end==null || Vector3.Dot(tile.position,axis)>Vector3.Dot(end.position,axis)) end=tile;
            }
            if(end==null || !GetCityBounds(end,out var sourceBounds)) continue;
            Vector3 cross=Vector3.Cross(Vector3.up,axis);
            float length=Mathf.Round(Vector3.Dot(sourceBounds.size,AbsCity(axis)));
            float width=Vector3.Dot(sourceBounds.size,AbsCity(cross));
            if(length<8 || width<4) continue;
            for(int block=1;block<=cityBlocksPerRoad;block++)
            {
                Vector3 center=end.position+axis*(length*block)+Vector3.up*.026f;
                if(!CityTerrainContains(center,length*.7f)) break;
                bool crossStreet=block==2 && junction!=null;
                var tile=CloneCityPart(crossStreet ? junction : end,center,end.rotation,cityExtension.transform);
                tile.name=crossStreet ? "Outskirts intersection" : "Connected street";
                if(GetCityBounds(tile,out var pavement))
                {
                    roadClearance.Add(RoadFootprint(pavement));
                    GradeCityTerrain(pavement.center,pavement.extents+new Vector3(2,0,2),center.y-.045f);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 outward=cross*side;
                    if(crossStreet)
                    {
                        Vector3 branch=center+outward*length;
                        if(!CityTerrainContains(branch,length*.65f)) continue;
                        Quaternion branchRotation=Quaternion.AngleAxis(90,Vector3.up)*end.rotation;
                        var branchRoad=CloneCityPart(end,branch,branchRotation,cityExtension.transform);
                        branchRoad.name="Residential side street";
                        if(GetCityBounds(branchRoad,out var branchBounds))
                        {
                            roadClearance.Add(RoadFootprint(branchBounds));
                            GradeCityTerrain(branchBounds.center,branchBounds.extents+new Vector3(1,0,1),branch.y-.045f);
                        }
                        AddCityWalkway(branch,outward,axis,length,width);
                        AddCityWalkway(branch,outward,-axis,length,width);
                        parcels.Add((branch,outward,axis,width,false));
                        parcels.Add((branch,outward,-axis,width,true));
                        continue;
                    }
                    AddCityWalkway(center,axis,outward,length,width);
                    for(int lot=0;lot<2;lot++)
                        parcels.Add((center+axis*((lot==0 ? -.25f : .25f)*length),axis,outward,width,false));
                    var streetlamp=winterPalette.cityStreetlamp;
                    if(streetlamp!=null && side==(block%2==0 ? -1 : 1))
                    {
                        Vector3 post=center-axis*(length*.37f)+outward*(width*.5f+.77f);
                        var lamp=Instantiate(streetlamp,post,
                            Quaternion.LookRotation(outward)*streetlamp.transform.localRotation,cityExtension.transform).transform;
                        if(GetCityBounds(lamp,out var lampBounds))
                        {
                            lamp.position+=Vector3.up*(post.y-lampBounds.min.y);
                            GetCityBounds(lamp,out lampBounds);
                        }
                        var beam=lamp.Find("LightShape");
                        if(beam!=null) beam.gameObject.SetActive(false);
                        var light=new GameObject("Warm street light").AddComponent<Light>();
                        light.transform.SetParent(lamp,false);
                        light.transform.position=post+Vector3.up*(lampBounds.size.y-.15f)-outward*.62f;
                        light.color=new Color(1,.67f,.37f); light.intensity=2.7f; light.range=13;
                    }
                }
            }
        }
        var grass=StationMaterial(new Color(.59f,.66f,.60f),
            winterPalette.forestGrass!=null ? winterPalette.forestGrass.diffuseTexture : null);
        grass.mainTextureScale=new Vector2(2.8f,1.8f);
        var paving=StationMaterial(new Color(.32f,.37f,.41f),packedTexture);
        var frost=StationMaterial(new Color(.71f,.80f,.85f),snowTexture);
        int houseIndex=0;
        foreach(var parcel in parcels)
        {
            if (parcel.park)
                AddCityGreen(parcel.center,parcel.along,parcel.outward,parcel.roadWidth,occupiedLots,roadClearance,grass,paving,frost);
            else
                AddCityHouse(houses[houseIndex++%houses.Count],parcel.center,parcel.along,parcel.outward,parcel.roadWidth,
                    occupiedLots,roadClearance,grass,paving,frost);
        }
        BuildBusStopLanding(paving);
        Physics.SyncTransforms();
    }

    void BuildCityBoundary()
    {
        if (townSource==null || !GetCityBounds(townSource,out var bounds)) return;
        if (schoolExit!=null) bounds.Encapsulate(schoolExit.position);
        if (existingPlayer!=null) bounds.Encapsulate(existingPlayer.position);
        cityBoundary=new GameObject("Town limits");
        cityBoundary.transform.SetParent(townSource,false);
        AddBoundaryWalls(cityBoundary.transform,bounds,19);
    }

    void BuildForestBoundary()
    {
        var bounds=new Bounds(doorOutside,Vector3.zero);
        foreach (var point in trailPoints) bounds.Encapsulate(point);
        foreach (var point in trackingTrail) bounds.Encapsulate(point);
        foreach (var point in estateTrail) bounds.Encapsulate(point);
        var border=new GameObject("Forest and estate limits").transform;
        border.SetParent(lastStopSet.transform,false);
        AddBoundaryWalls(border,bounds,22);
    }

    const float ForestPathWidth = 4.25f;

    Vector3 ConstrainForestStep(Vector3 position, Vector3 step)
    {
        if (!exploringFirstPerson || CurrentScene < 5 || CurrentScene > 10 || step.sqrMagnitude == 0)
            return step;

        // An older save outside the route can always move back toward it.
        float allowed = Mathf.Max(0, ForestRouteExcess(position));
        if (ForestRouteExcess(position + step) <= allowed) return step;

        float low = 0, high = 1;
        for (int i = 0; i < 7; i++)
        {
            float middle = (low + high) * .5f;
            if (ForestRouteExcess(position + step * middle) <= allowed) low = middle;
            else high = middle;
        }
        return step * low;
    }

    float ForestRouteExcess(Vector3 point)
    {
        if (CurrentScene <= 7)
            return Mathf.Min(TrailDistance(point, trailPoints) - ForestPathWidth,
                HorizontalDistance(point, doorOutside) - 7f);

        if (CurrentScene == 10)
            return Mathf.Min(TrailDistance(point, estateTrail) - 5f,
                HorizontalDistance(point, estateTrail[estateTrail.Length - 1]) - 7f);

        Vector3 local = trackingCabin.InverseTransformPoint(point);
        float backLimit = trackingCabin.InverseTransformPoint(trackingTrail[rearDoorOpened ? 1 : 0]).z + .45f;
        float cabinExcess = Mathf.Max(Mathf.Abs(local.x - .65f) - 5f, Mathf.Max(-3.6f - local.z, local.z - backLimit));
        return gardenGateOpened ? Mathf.Min(cabinExcess, TrailDistance(point, trackingTrail) - 3.4f) : cabinExcess;
    }

    static void AddBoundaryWalls(Transform root, Bounds bounds, float margin)
    {
        bounds.Expand(new Vector3(margin*2,0,margin*2));
        const float height=34;
        for (int side=-1;side<=1;side+=2)
        {
            var xWall=new GameObject(side<0 ? "West boundary" : "East boundary").AddComponent<BoxCollider>();
            xWall.transform.SetParent(root,false);
            xWall.transform.position=bounds.center+Vector3.right*(side*bounds.extents.x);
            xWall.size=new Vector3(1,height,bounds.size.z+1);
            var zWall=new GameObject(side<0 ? "South boundary" : "North boundary").AddComponent<BoxCollider>();
            zWall.transform.SetParent(root,false);
            zWall.transform.position=bounds.center+Vector3.forward*(side*bounds.extents.z);
            zWall.size=new Vector3(bounds.size.x+1,height,1);
        }
    }

    static Vector3 AbsCity(Vector3 v) => new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));

    Transform CloneCityPart(Transform source,Vector3 position,Quaternion rotation,Transform parent)
    {
        var item=Instantiate(source.gameObject,parent).transform;
        item.SetPositionAndRotation(position,rotation);
        var scale=parent.lossyScale;
        item.localScale=new Vector3(source.lossyScale.x/scale.x,source.lossyScale.y/scale.y,source.lossyScale.z/scale.z);
        return item;
    }

    bool GetCityBounds(Transform root,out Bounds bounds)
    {
        bounds=default;
        bool found=false;
        foreach(var mesh in root.GetComponentsInChildren<MeshRenderer>())
        {
            if(found) bounds.Encapsulate(mesh.bounds);
            else { bounds=mesh.bounds; found=true; }
        }
        return found;
    }

    static Bounds RoadFootprint(Bounds bounds)
    {
        bounds.Expand(new Vector3(3.6f,0,3.6f));
        return bounds;
    }

    static bool CityOverlaps(Bounds a, List<Bounds> others, float clearance)
    {
        foreach(var b in others)
            if(a.min.x<b.max.x+clearance && a.max.x>b.min.x-clearance &&
                a.min.z<b.max.z+clearance && a.max.z>b.min.z-clearance) return true;
        return false;
    }

    void AddCityHouse(Transform source,Vector3 along,Vector3 roadAxis,Vector3 outward,float roadWidth,List<Bounds> occupied,
        List<Bounds> roads,Material grass,Material paving,Material frost)
    {
        Vector3 parcel=along+outward*(roadWidth*.5f+8);
        if(!CityTerrainContains(parcel,8)) return;
        var house=CloneCityPart(source,parcel,Quaternion.LookRotation(outward),cityExtension.transform);
        house.name=source.name+" - roadside";
        if(!GetCityBounds(house,out var bounds)) return;
        // Size each lot from its actual mesh so the facade faces the sidewalk.
        float span=Vector3.Dot(bounds.size,AbsCity(roadAxis));
        float depth=Vector3.Dot(bounds.size,AbsCity(outward));
        float fit=Mathf.Min(1,12.2f/span,13.2f/depth);
        if(fit<1)
        {
            house.localScale*=fit;
            GetCityBounds(house,out bounds);
        }
        Vector3 front=along+outward*(roadWidth*.5f+4.35f);
        Vector3 floor=front+outward*Vector3.Dot(bounds.extents,AbsCity(outward));
        Vector3 offset=floor-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        house.position+=offset;
        bounds.center+=offset;
        if(CityOverlaps(bounds,occupied,1.20f) || CityOverlaps(bounds,roads,.42f))
        {
            house.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(house.gameObject);
            else DestroyImmediate(house.gameObject);
            return;
        }
        occupied.Add(bounds);
        GradeCityTerrain(floor,bounds.extents+new Vector3(1,0,1),floor.y-.035f);
        float verge=roadWidth*.5f+2.02f;
        var entrance=along+outward*(verge+1.13f);
        CitySurface("Paved front walk",entrance,roadAxis,outward,1.15f,2.32f,.045f,paving);
        for(int side=-1;side<=1;side+=2)
        {
            var lawn=entrance+roadAxis*(side*3.52f);
            CitySurface("Snow-dusted front lawn",lawn,roadAxis,outward,5.45f,2.18f,.027f,grass);
            CitySurface("Snow along the curb",lawn-outward*.88f,roadAxis,outward,5.36f,.34f,.041f,frost);
        }
    }

    void AddCityGreen(Vector3 along,Vector3 roadAxis,Vector3 outward,float roadWidth,List<Bounds> occupied,
        List<Bounds> roads, Material grass,Material paving,Material frost)
    {
        Vector3 center=along+outward*(roadWidth*.5f+7.2f);
        Vector3 size=AbsCity(roadAxis)*15+AbsCity(outward)*9;
        var reserve=new Bounds(center,size+Vector3.up);
        if(CityOverlaps(reserve,roads,.13f) || CityOverlaps(reserve,occupied,.75f)) return;
        occupied.Add(reserve);
        GradeCityTerrain(center,reserve.extents,center.y-.035f);
        CitySurface("Pocket park",center,roadAxis,outward,14.8f,8.8f,.039f,grass);
        CitySurface("Park footpath",center,roadAxis,outward,1.50f,8.85f,.061f,paving);
        CitySurface("Park snow bank",center+outward*3.92f,roadAxis,outward,14.8f,.78f,.055f,frost);
        CitySurface("Park pavement",center-outward*4.22f,roadAxis,outward,14.8f,.90f,.058f,paving);
        var spruce=winterPalette.spruce;
        if(spruce==null || spruce.Length==0) return;
        for(int i=-1;i<=1;i+=2)
        {
            var tree=Instantiate(spruce[0],center+roadAxis*(i*5.2f)+outward*1.4f,Quaternion.Euler(0,i*37,0),cityExtension.transform);
            tree.transform.localScale*=.61f;
        }
    }

    void CitySurface(string label,Vector3 center,Vector3 axis,Vector3 outward,float length,float width,float height,
        Material material,bool collision=false)
    {
        var p=cityExtension.transform;
        Vector3 size=AbsCity(axis)*length+AbsCity(outward)*width+Vector3.up*height;
        StationPart(p,label,p.InverseTransformPoint(center+Vector3.up*(height*.5f)),size,material,collision);
    }

    void BuildBusStopLanding(Material paving)
    {
        if(waitingShelterAnchor==null || !GetCityBounds(waitingShelterAnchor,out var shelter)) return;
        bool wideX=shelter.size.x>=shelter.size.z;
        Vector3 axis=wideX ? Vector3.right : Vector3.forward;
        Vector3 cross=wideX ? Vector3.forward : Vector3.right;
        Vector3 center=shelter.center;
        float terrain=runtimeTerrain.SampleHeight(center)+runtimeTerrain.transform.position.y;
        center.y=Mathf.Clamp(shelter.min.y,terrain-.06f,terrain+.28f);
        CitySurface("Bus stop waiting platform",center,axis,cross,
            Vector3.Dot(shelter.size,axis)+.7f,Vector3.Dot(shelter.size,cross)+.33f,.095f,paving,true);
        var lantern=new GameObject("Shelter light").AddComponent<Light>();
        lantern.transform.SetParent(cityExtension.transform,false);
        lantern.transform.position=new Vector3(center.x,shelter.max.y-.22f,center.z);
        lantern.type=LightType.Point;
        lantern.color=new Color(1,.71f,.43f);
        lantern.range=4.1f;
        lantern.intensity=1.5f;
    }

    void AddCityWalkway(Vector3 center,Vector3 axis,Vector3 outward,float length,float width)
    {
        var sidewalk=winterPalette.citySidewalk;
        if(sidewalk==null) return;
        var group=new GameObject("Raised sidewalk").transform;
        group.SetParent(cityExtension.transform,false);
        Vector3 position=center+outward*(width*.5f+.84f);
        group.SetPositionAndRotation(position,Quaternion.LookRotation(axis));
        var first=Instantiate(sidewalk,group,false).transform;
        first.SetLocalPositionAndRotation(Vector3.zero,sidewalk.transform.localRotation);
        if(!GetCityBounds(first,out var bounds)) return;
        float along=Vector3.Dot(bounds.size,AbsCity(axis));
        float across=Vector3.Dot(bounds.size,AbsCity(outward));
        if(along<.05f || across<.05f) return;
        int count=Mathf.Clamp(Mathf.RoundToInt(length/along),1,14);
        float span=length/count;
        Vector3 scale=Vector3.one+
            AbsCity(first.InverseTransformDirection(outward))*(1.68f/across-1)+
            AbsCity(first.InverseTransformDirection(axis))*(span/along-1);
        first.localScale=Vector3.Scale(first.localScale,scale);
        Physics.SyncTransforms();
        GetCityBounds(first,out bounds);
        first.position+=position+axis*(span*.5f-length*.5f)-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        for(int i=1;i<count;i++)
            Instantiate(first.gameObject,first.position+axis*(i*span),first.rotation,group);
    }

    bool CityTerrainContains(Vector3 point,float margin)
    {
        Vector3 relative=point-runtimeTerrain.transform.position;
        Vector3 size=runtimeTerrain.terrainData.size;
        return relative.x>margin && relative.z>margin && relative.x<size.x-margin && relative.z<size.z-margin;
    }

    void GradeCityTerrain(Vector3 center,Vector3 extents,float worldHeight)
    {
        var data=runtimeTerrain.terrainData;
        Vector3 origin=runtimeTerrain.transform.position;
        float dx=data.size.x/(data.heightmapResolution-1), dz=data.size.z/(data.heightmapResolution-1);
        const float falloff=4;
        int x0=Mathf.Max(0,Mathf.FloorToInt((center.x-extents.x-falloff-origin.x)/dx));
        int z0=Mathf.Max(0,Mathf.FloorToInt((center.z-extents.z-falloff-origin.z)/dz));
        int x1=Mathf.Min(data.heightmapResolution-1,Mathf.CeilToInt((center.x+extents.x+falloff-origin.x)/dx));
        int z1=Mathf.Min(data.heightmapResolution-1,Mathf.CeilToInt((center.z+extents.z+falloff-origin.z)/dz));
        if(x1<x0 || z1<z0) return;
        var heights=data.GetHeights(x0,z0,x1-x0+1,z1-z0+1);
        float grade=Mathf.Clamp01((worldHeight-origin.y)/data.size.y);
        for(int z=0;z<heights.GetLength(0);z++)
        for(int x=0;x<heights.GetLength(1);x++)
        {
            float edge=Mathf.Max(Mathf.Abs(origin.x+(x+x0)*dx-center.x)-extents.x,
                Mathf.Abs(origin.z+(z+z0)*dz-center.z)-extents.z);
            heights[z,x]=Mathf.Lerp(grade,heights[z,x],Mathf.SmoothStep(0,1,edge/falloff));
        }
        data.SetHeightsDelayLOD(x0,z0,heights);
        data.SyncHeightmap();
    }
}
