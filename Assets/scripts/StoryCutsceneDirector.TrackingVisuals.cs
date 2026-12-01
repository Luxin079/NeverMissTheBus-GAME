using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public partial class StoryCutsceneDirector
{
    const float FirstGateBar = .05f;
    const float GateBarSpacing = .288f;
    float dogWalkUntil, dogStride, dogBob;

    void BuildTrackingCabin()
    {
        trackingCabin = rangerDoor != null ? rangerDoor.transform : lastStopSet.transform;
        while (trackingCabin.parent != null && trackingCabin.parent != lastStopSet.transform)
            trackingCabin = trackingCabin.parent;

        AddCabinBackDoor(trackingCabin);
        PlaceCabinFlashlight();
        var coat=StationMaterial(new Color(.20f,.25f,.17f));
        var trousers=StationMaterial(new Color(.14f,.15f,.14f));
        var leather=StationMaterial(new Color(.09f,.075f,.06f));
        var skin=StationMaterial(new Color(.55f,.44f,.34f));
        rangerBody=new GameObject("Forest ranger").transform;
        rangerBody.SetParent(trackingCabin,false);
        rangerBody.SetLocalPositionAndRotation(new Vector3(1.68f,.125f,4.9f),Quaternion.Euler(0,-17,0));
        var rangerArt = Resources.Load<Texture2D>("Characters/ForestRangerProne");
        if (rangerArt != null && rangerArt.isReadable)
        {
            Rect rect = OpaqueSpriteBounds(rangerArt.GetPixels32(), rangerArt.width, 0, rangerArt.width, 0, rangerArt.height);
            var body = Sprite.Create(rangerArt, rect, new Vector2(.5f,0), rect.width/1.67f, 0, SpriteMeshType.FullRect);
            winterSprites.Add(body);
            rangerVisual = CreateTrackingVisual(rangerBody, body);
        }
        else
        {
        BodyPart(rangerBody,"Winter coat",new Vector3(0,.19f,0),new Vector3(.52f,.34f,.75f),coat);
        BodyPart(rangerBody,"Face",new Vector3(.03f,.14f,.49f),new Vector3(.23f,.24f,.27f),skin);
        BodyPart(rangerBody,"Ranger cap",new Vector3(.02f,.19f,.56f),new Vector3(.25f,.24f,.20f),coat);
        BodyPart(rangerBody,"Arm",new Vector3(-.34f,.12f,.09f),new Vector3(.22f,.21f,.62f),coat).localRotation=Quaternion.Euler(0,24,0);
        BodyPart(rangerBody,"Arm",new Vector3(.27f,.1f,.13f),new Vector3(.19f,.18f,.56f),coat).localRotation=Quaternion.Euler(0,-28,0);
        for(int side=-1;side<=1;side+=2)
        {
            BodyPart(rangerBody,"Trouser leg",new Vector3(side*.132f,.10f,-.53f),new Vector3(.25f,.22f,.59f),trousers);
            BodyPart(rangerBody,"Boot",new Vector3(side*.141f,.105f,-.86f),new Vector3(.25f,.20f,.27f),leather);
        }
        }
        rangerBody.gameObject.SetActive(false);
        BuildRangerBlood();

        var fur=StationMaterial(new Color(.26f,.19f,.125f));
        var dark=StationMaterial(new Color(.085f,.069f,.054f));
        var tan=StationMaterial(new Color(.43f,.32f,.214f));
        dog=new GameObject("Tracking dog").transform;
        dog.SetParent(lastStopSet.transform,false);
        dog.position=trackingCabin.TransformPoint(.28f,.13f,4.45f);
        dog.rotation=Quaternion.LookRotation(-RangerApproach);
        var dogArt=actors!=null && actors.Length>4 ? actors[4]?.artPrefab : null;
        if (dogArt!=null) Instantiate(dogArt,dog,false);
        else if (!BuildDogSprite())
        {
            BodyPart(dog,"Body",new Vector3(0,.40f,0),new Vector3(.36f,.39f,.84f),fur);
            BodyPart(dog,"Back",new Vector3(0,.485f,-.11f),new Vector3(.35f,.26f,.68f),dark);
            BodyPart(dog,"Chest",new Vector3(0,.385f,.29f),new Vector3(.32f,.43f,.34f),tan);
            BodyPart(dog,"Tail",new Vector3(0,.47f,-.50f),new Vector3(.115f,.15f,.40f),dark).localRotation=Quaternion.Euler(28,0,0);
            dogHead=new GameObject("Head").transform;
            dogHead.SetParent(dog,false);
            dogHead.localPosition=new Vector3(0,.55f,.36f);
            BodyPart(dogHead,"Skull",new Vector3(0,.034f,.10f),new Vector3(.30f,.28f,.35f),fur);
            BodyPart(dogHead,"Muzzle",new Vector3(0,-.035f,.25f),new Vector3(.184f,.15f,.26f),tan);
            BodyPart(dogHead,"Nose",new Vector3(0,-.021f,.36f),new Vector3(.132f,.087f,.087f),dark);
            dogLegs=new Transform[4];
            for(int i=0;i<4;i++)
            {
                float side=i%2==0 ? -1 : 1;
                if(i<2)
                {
                    BodyPart(dogHead,"Ear",new Vector3(side*.106f,.167f,.04f),new Vector3(.116f,.23f,.11f),dark)
                        .localRotation=Quaternion.Euler(-14,0,-side*22);
                    BodyPart(dogHead,"Eye",new Vector3(side*.107f,.066f,.211f),new Vector3(.047f,.045f,.04f),dark);
                }
                var leg=new GameObject("Leg").transform;
                leg.SetParent(dog,false);
                leg.localPosition=new Vector3(side*.123f,.36f,i<2 ? .26f : -.29f);
                BodyPart(leg,"Leg fur",new Vector3(0,-.155f,0),new Vector3(.126f,.34f,.136f),tan);
                BodyPart(leg,"Paw",new Vector3(0,-.315f,.024f),new Vector3(.14f,.083f,.16f),dark);
                dogLegs[i]=leg;
            }
        }
        foreach(var collider in dog.GetComponentsInChildren<Collider>(true)) collider.enabled=false;
        dogAudio=dog.gameObject.AddComponent<AudioSource>();
        dogAudio.spatialBlend=1;
        dogAudio.minDistance=1.6f;
        dogAudio.maxDistance=24;
        dogAudio.dopplerLevel=0;
        generatedBark=MakeDogSound(false);
        generatedSniff=MakeDogSound(true);
        generatedSounds.Add(generatedBark);
        generatedSounds.Add(generatedSniff);
        cabinRushSteps = new AudioClip[3];
        for (int i=0; i<cabinRushSteps.Length; i++)
            cabinRushSteps[i] = KeepSound(WinterSoundDesign.Footstep(WinterSoundDesign.Surface.Wood, i));
        dog.gameObject.SetActive(false);
    }

    void BuildRangerBlood()
    {
        rangerBlood = new GameObject("Blood on the cabin floor").transform;
        rangerBlood.SetParent(trackingCabin, false);
        var floor = trackingCabin.Find("Cozy Mountain Cabin/Cabin floor");
        float floorY = floor != null ? floor.position.y + floor.lossyScale.y * .5f : rangerBody.position.y;
        Vector3 position = rangerBody.position - trackingCabin.forward * .35f - trackingCabin.right * .25f;
        position.y = floorY + .007f;
        rangerBlood.SetPositionAndRotation(position, rangerBody.rotation);
        const int edges = 23;
        var points = new Vector3[edges + 1];
        var triangles = new int[edges * 3];
        for (int i=0; i<edges; i++)
        {
            float angle = i * Mathf.PI * 2 / edges;
            float edge = .83f + .13f * Mathf.Sin(angle * 3 + .7f) + .08f * Mathf.Cos(angle * 7);
            points[i + 1] = new Vector3(Mathf.Sin(angle) * .49f, 0, Mathf.Cos(angle) * .64f) * edge;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = (i + 1) % edges + 1;
        }
        rangerBloodMesh = new Mesh { name = "Irregular puddle", vertices = points, triangles = triangles };
        rangerBloodMesh.RecalculateNormals();
        rangerBlood.gameObject.AddComponent<MeshFilter>().sharedMesh = rangerBloodMesh;
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        var shade = new Color(.22f,.016f,.022f);
        Material blood;
        if (shader == null) blood = StationMaterial(shade);
        else
        {
            blood = new Material(shader) { color = shade };
            materials.Add(blood);
        }
        rangerBlood.gameObject.AddComponent<MeshRenderer>().sharedMaterial = blood;
        rangerBlood.gameObject.SetActive(false);
    }

    bool BuildDogSprite()
    {
        var sheet = Resources.Load<Texture2D>("Characters/TrackingDogK9");
        if (sheet == null || !sheet.isReadable) return false;
        var pixels = sheet.GetPixels32();
        var poses = new Sprite[6];
        float pixelsPerUnit = 1;
        for (int pose=0; pose<poses.Length; pose++)
        {
            int column=pose%3;
            int row=pose<3 ? 1 : 0;
            Rect rect=OpaqueSpriteBounds(pixels,sheet.width,column*sheet.width/3,(column+1)*sheet.width/3,
                row*sheet.height/2,(row+1)*sheet.height/2);
            if (rect.width < 2 || rect.height < 2) return false;
            if (pose == 0) pixelsPerUnit = rect.height / .86f;
            poses[pose] = Sprite.Create(sheet, rect, new Vector2(.5f,0),pixelsPerUnit,0,SpriteMeshType.FullRect);
            winterSprites.Add(poses[pose]);
        }
        dogPoses = poses;
        var artwork = new GameObject("K9 sprite").transform;
        artwork.SetParent(dog, false);
        dogVisual = CreateTrackingVisual(artwork, poses[0]);
        for (int i = 1; i <= 3; i++) RegisterPoseGrade(poses[i], poses[0], .075f);
        RegisterPoseGrade(poses[4], poses[5], .075f);
        return true;
    }

    static Rect OpaqueSpriteBounds(Color32[] pixels,int width,int start,int end,int bottom,int top)
    {
        int minX=end,maxX=start,minY=top,maxY=bottom;
        for(int y=bottom;y<top;y++)
        for(int x=start;x<end;x++)
        {
            if(pixels[y*width+x].a<128) continue;
            minX=Mathf.Min(x,minX); maxX=Mathf.Max(x,maxX);
            minY=Mathf.Min(y,minY); maxY=Mathf.Max(y,maxY);
        }
        return new Rect(minX,minY,maxX-minX+1,maxY-minY+1);
    }

    SpriteRenderer CreateTrackingVisual(Transform target,Sprite sprite)
    {
        var visual=target.gameObject.AddComponent<SpriteRenderer>();
        visual.sprite=sprite;
        var shader = Resources.Load<Shader>("Characters/WinterSprite");
        if (shader != null)
        {
            var material = new Material(shader);
            visual.sharedMaterial = material;
            materials.Add(material);
        }
        return visual;
    }

    void UpdateDogBillboard()
    {
        Camera viewer = cinematicCamera ? storyCamera : gameCamera;
        if (viewer == null) return;
        if (rangerVisual != null && rangerVisual.gameObject.activeInHierarchy)
        {
            Vector3 rangerFacing = Vector3.ProjectOnPlane(rangerBody.position - viewer.transform.position, Vector3.up);
            if (rangerFacing.sqrMagnitude > .01f) rangerBody.rotation = Quaternion.LookRotation(rangerFacing);
        }
        if (dogVisual == null || !dog.gameObject.activeInHierarchy) return;
        dogMoving = Time.time < dogWalkUntil;
        Vector3 fromViewer = Vector3.ProjectOnPlane(dog.position - viewer.transform.position, Vector3.up);
        if (fromViewer.sqrMagnitude > .01f) dogVisual.transform.rotation = Quaternion.LookRotation(fromViewer);
        float facing = Vector3.Dot(dog.forward, fromViewer.normalized);
        if (facing > .38f) dogRearView = true;
        else if (facing < -.30f) dogRearView = false;
        int pose = dogBarking ? 1 : dogSniffing ? 2 : dogMoving ? (dogRearView ? 4 : 3) :
            rangerDisappeared && dogRearView ? 5 : 0;
        SetGradedSprite(dogVisual, dogPoses[pose], false);
    }

    IEnumerator PlayCabinRush()
    {
        var source = new GameObject("Fast footsteps behind the player").AddComponent<AudioSource>();
        source.transform.SetParent(lastStopSet.transform,false);
        source.spatialBlend = 1;
        source.minDistance = 1.6f;
        source.maxDistance = 12;
        source.dopplerLevel = 0;
        Vector3 start = rangerBody.position + RangerApproach * 1.45f;
        Vector3 end = rangerBody.position - RangerApproach * 2.8f - trackingCabin.right * 1.3f;
        const float interval = .105f;
        for (int step=0; step<6; step++)
        {
            source.transform.position = Vector3.Lerp(start,end,step/5f);
            source.pitch = 1.20f + .08f * (step % 3);
            source.PlayOneShot(cabinRushSteps[step % cabinRushSteps.Length], Mathf.Lerp(.9f,.24f,step/5f));
            yield return WaitUnpaused(interval);
        }
        yield return WaitUnpaused(.24f);
        Destroy(source.gameObject);
    }

    Transform BodyPart(Transform parent,string label,Vector3 point,Vector3 scale,Material material)
    {
        var part=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        part.name=label;
        part.transform.SetParent(parent,false);
        part.transform.localPosition=point;
        part.transform.localScale=scale;
        part.GetComponent<Renderer>().sharedMaterial=material;
        part.GetComponent<Collider>().enabled=false;
        return part.transform;
    }

    void WalkDog(Vector3 target,float speed)
    {
        if(dog==null || !dog.gameObject.activeSelf || Time.deltaTime<=0) return;
        Vector3 direction=Vector3.ProjectOnPlane(target-dog.position,Vector3.up);
        bool moving=speed>0 && direction.sqrMagnitude>.0025f;
        if(moving)
        {
            dog.rotation=Quaternion.Slerp(dog.rotation,Quaternion.LookRotation(direction),Time.deltaTime*9);
            Vector3 next=dog.position+Vector3.ClampMagnitude(direction,Time.deltaTime*speed);
            Vector3 local = trackingCabin.InverseTransformPoint(next);
            float insideLength = rangerHousePrefab != null ? 7.42f : 5.91f;
            next.y = local.z > 0 && local.z < insideLength && Mathf.Abs(local.x) < 3.1f
                ? trackingCabin.position.y + .126f : RouteGround(next).y;
            if (CurrentScene == 11 && estateFrontDoor != null && TryWalkableGroundHeight(next, out float floorHeight))
                next.y = floorHeight;
            dogStride += HorizontalDistance(next, dog.position) * 6.2f;
            dogWalkUntil = Time.time + .22f;
            dog.position=next;
        }
        if(dogVisual!=null)
        {
            float desiredBob = moving ? .024f * Mathf.Abs(Mathf.Sin(dogStride)) : 0;
            dogBob = Mathf.MoveTowards(dogBob, desiredBob, Time.deltaTime * .25f);
            dogVisual.transform.localPosition = Vector3.up * dogBob;
        }
        if(dogLegs!=null)
            for(int i=0;i<dogLegs.Length;i++)
                dogLegs[i].localRotation=Quaternion.Euler(moving ? Mathf.Sin(dogStride+(i==0 || i==3 ? 0 : Mathf.PI))*27 : 0,0,0);
    }

    IEnumerator BarkDog(int count)
    {
        if (dogAudio==null) yield break;
        for(int i=0;i<count;i++)
        {
            dogAudio.pitch=i%2==0 ? 1 : .91f;
            dogBarking=true;
            dogAudio.PlayOneShot(dogBarkSound!=null ? dogBarkSound : generatedBark,.80f);
            if(dogHead!=null) dogHead.localRotation=Quaternion.Euler(-13,0,0);
            yield return WaitUnpaused(.23f);
            dogBarking=false;
            if(dogHead!=null) dogHead.localRotation=Quaternion.identity;
            yield return WaitUnpaused(.32f);
        }
    }

    AudioClip MakeDogSound(bool sniff)
    {
        const int rate=22050;
        float seconds=sniff ? .95f : .38f;
        var samples=new float[(int)(rate*seconds)];
        var rng=new System.Random(sniff ? 613 : 83);
        float noise=0,phase=0;
        for(int i=0;i<samples.Length;i++)
        {
            float t=i/(float)rate;
            noise=Mathf.Lerp(noise,(float)rng.NextDouble()*2-1,sniff ? .32f : .15f);
            if(sniff)
            {
                float burst=t%.31f;
                samples[i]=noise*Mathf.Sin(Mathf.PI*Mathf.Clamp01(burst/.18f))*.23f;
                continue;
            }
            phase+=Mathf.Lerp(190,88,Mathf.Clamp01(t/.28f))*Mathf.PI*2/rate;
            float envelope=Mathf.Min(1,t*120)*Mathf.Exp(-t*9)*Mathf.Clamp01((seconds-t)*20);
            samples[i]=(Mathf.Sin(phase)*.25f+Mathf.Sin(phase*2)*.18f+Mathf.Sin(phase*3)*.12f+
                noise*.85f)*envelope;
        }
        var clip=AudioClip.Create(sniff ? "Dog sniffing" : "Dog bark",samples.Length,1,rate,false);
        clip.SetData(samples,0);
        return clip;
    }

    IEnumerator ShowGlassesToDog()
    {
        if (offeredGlasses == null) yield break;
        Vector3 muzzle = dog.position + Vector3.up * .23f;
        LookAtForestPoint(dog.position + Vector3.up * .45f);
        offeringHand = offeredGlasses.GetComponentInChildren<Image>(true)?.rectTransform;
        if (offeringHand != null)
        {
            offeringHandRest = offeringHand.anchoredPosition;
            offeringHandScale = offeringHand.localScale;
            offeringHandBob = offeringHand.GetComponent<ItemBobbing>();
            if (offeringHandBob != null)
            {
                offeringHandBobEnabled = offeringHandBob.enabled;
                offeringHandBob.enabled = false;
            }
        }
        offeredGlasses.SetActive(true);
        Canvas.ForceUpdateCanvases();
        yield return MoveOfferingHand(muzzle, true);
        dogAudio.pitch=1;
        dogAudio.PlayOneShot(dogSniffSound!=null ? dogSniffSound : generatedSniff,.75f);
        dogSniffing=true;
        if(dogHead!=null) dogHead.localRotation=Quaternion.Euler(19,0,0);
        yield return WaitUnpaused(1.08f);
        dogSniffing=false;
        if(dogHead!=null) dogHead.localRotation=Quaternion.identity;
        yield return MoveOfferingHand(muzzle, false);
        RestoreOfferingHand();
        yield return BarkDog(1);
        dog.rotation=Quaternion.LookRotation(RangerApproach);
        LookAtForestPoint(dog.position+dog.forward*.6f+Vector3.up*.4f);
    }

    IEnumerator MoveOfferingHand(Vector3 muzzle, bool reaching)
    {
        if (offeringHand == null || !(offeringHand.parent is RectTransform handCanvas)) yield break;
        Vector2 start = offeringHand.anchoredPosition;
        Vector2 anchor = (Vector2)offeringHand.localPosition - start;
        Vector3 startScale = offeringHand.localScale;
        Vector3 endScale = reaching ? Vector3.Scale(offeringHandScale, new Vector3(.82f,.82f,1)) : offeringHandScale;
        Vector2 artworkOffset = Vector2.Scale(offeringHand.rect.size, (Vector2)endScale) * .11f;
        for (float time=0; time<.32f; time+=Time.deltaTime)
        {
            Vector2 end = offeringHandRest;
            if (reaching && RectTransformUtility.ScreenPointToLocalPointInRectangle(handCanvas,
                gameCamera.WorldToScreenPoint(muzzle), null, out Vector2 aim))
                end = aim - anchor + new Vector2(artworkOffset.x + handCanvas.rect.width * .065f, -artworkOffset.y);
            float blend = Mathf.SmoothStep(0, 1, time/.32f);
            offeringHand.anchoredPosition = Vector2.Lerp(start, end, blend);
            offeringHand.localScale = Vector3.Lerp(startScale, endScale, blend);
            yield return null;
        }
    }

    void RestoreOfferingHand()
    {
        if (offeringHand != null)
        {
            offeringHand.anchoredPosition = offeringHandRest;
            offeringHand.localScale = offeringHandScale;
        }
        if (offeringHandBob != null) offeringHandBob.enabled = offeringHandBobEnabled;
        if (offeredGlasses != null) offeredGlasses.SetActive(false);
        offeredGlasses = null;
        offeringHand = null;
        offeringHandBob = null;
    }

    void BuildCabinGarden(Material timber, Material iron)
    {
        var garden=new GameObject("Ranger garden fence").transform;
        garden.SetParent(lastStopSet.transform,false);
        garden.SetPositionAndRotation(trackingTrail[1],Quaternion.LookRotation(RangerApproach));
        const float outer = 4.3f;
        const float gateHalf = .91f;
        const float near = -5.41f;
        for (int side=-1; side<=1; side+=2)
        {
            BuildFenceRun(garden, new Vector3(side*gateHalf,0,0), new Vector3(side*outer,0,0), timber);
            BuildFenceRun(garden, new Vector3(side*outer,0,0), new Vector3(side*outer,0,near), timber);
            BuildFenceRun(garden, new Vector3(side*outer,0,near), new Vector3(side*2.40f,0,near), timber);
        }

        gardenGate=new GameObject("Garden gate").transform;
        gardenGate.SetParent(garden,false);
        gardenGate.localPosition=new Vector3(-gateHalf,0,0);
        for(int i=0;i<7;i++)
            StationPart(gardenGate,"Gate slat",new Vector3(.12f+i*.26f,.625f,0),new Vector3(.225f,1.25f,.12f),timber,false);
        StationPart(gardenGate,"Gate crossbrace",new Vector3(.90f,.64f,-.075f),new Vector3(1.75f,.105f,.08f),timber,false)
            .localRotation=Quaternion.Euler(0,0,24);
        StationPart(gardenGate,"Gate latch",new Vector3(1.66f,.88f,-.12f),new Vector3(.17f,.075f,.095f),iron,false);
        var gateCollider=gardenGate.gameObject.AddComponent<BoxCollider>();
        gateCollider.center=new Vector3(.90f,.60f,0);
        gateCollider.size=new Vector3(1.80f,1.27f,.16f);
        gardenClosed=gardenGate.localRotation;

        var bedding = StationMaterial(new Color(.22f,.157f,.105f));
        var paving = StationMaterial(new Color(.37f,.40f,.38f));
        var snow = StationMaterial(new Color(.69f,.75f,.78f), snowTexture);
        var beds = new GameObject("Ranger garden beds and path").transform;
        beds.SetParent(garden,false);
        for (int i=0; i<7; i++)
        {
            Vector3 p=GardenGround(garden,new Vector3(Mathf.Sin(i*1.2f)*.13f,0,-.36f-i*.65f));
            StationPart(beds,"Garden stepping stone",p+Vector3.up*.013f,new Vector3(1.02f,.042f,.49f),paving,false)
                .localRotation=Quaternion.Euler(0,(i%3-1)*7,0);
        }
        for (int side=-1; side<=1; side+=2)
        {
            Vector3 center=GardenGround(garden,new Vector3(side*2.41f,0,-2.45f));
            StationPart(beds,"Raised garden soil",center+Vector3.up*.13f,new Vector3(1.35f,.26f,2.3f),bedding);
            for (int edge=-1; edge<=1; edge+=2)
            {
                StationPart(beds,"Planter long edge",center+new Vector3(edge*.71f,.15f,0),new Vector3(.10f,.30f,2.43f),timber);
                StationPart(beds,"Planter short edge",center+new Vector3(0,.15f,edge*1.17f),new Vector3(1.42f,.30f,.10f),timber);
                StationPart(beds,"Snow on planter",center+new Vector3(edge*.71f,.31f,0),new Vector3(.12f,.026f,2.11f),snow,false);
            }
            if (winterPalette == null || winterPalette.grassTufts.Length == 0) continue;
            for (int i=0; i<6; i++)
            {
                var tuft=winterPalette.grassTufts[i%winterPalette.grassTufts.Length];
                if (tuft==null) continue;
                var plant=Instantiate(tuft,beds,false);
                plant.transform.SetLocalPositionAndRotation(center+new Vector3((i%2-.5f)*.46f,.26f,(i/2-1)*.64f),
                    Quaternion.Euler(0,i*53,0));
                plant.transform.localScale*=.36f;
                PrepareForestMaterials(plant);
            }
        }
        Vector3 bench=GardenGround(garden,new Vector3(-3.22f,0,-.82f));
        StationPart(beds,"Garden bench seat",bench+Vector3.up*.43f,new Vector3(1.32f,.12f,.46f),timber);
        StationPart(beds,"Garden bench back",bench+new Vector3(0,.69f,.19f),new Vector3(1.32f,.39f,.09f),timber);
        for (int leg=-1; leg<=1; leg+=2)
            StationPart(beds,"Garden bench legs",bench+new Vector3(leg*.52f,.19f,0),new Vector3(.12f,.38f,.36f),iron);
    }

    Vector3 GardenGround(Transform garden,Vector3 point) => garden.InverseTransformPoint(RouteGround(garden.TransformPoint(point)));

    bool IsInsideCabinGarden(Vector3 point)
    {
        Vector3 delta=point-trackingTrail[1];
        Vector3 forward=RangerApproach;
        float length=Vector3.Dot(delta,forward);
        return length> -5.7f && length<.65f && Mathf.Abs(Vector3.Dot(delta,Vector3.Cross(Vector3.up,forward)))<4.7f;
    }

    void BuildFenceRun(Transform garden,Vector3 start,Vector3 end,Material timber)
    {
        float length=Vector3.Distance(start,end);
        int slats=Mathf.CeilToInt(length/.30f);
        Quaternion localRotation=Quaternion.LookRotation(Vector3.Cross(end-start,Vector3.up));
        for (int i=0; i<slats; i++)
        {
            Vector3 point=GardenGround(garden,Vector3.Lerp(start,end,(i+.5f)/slats));
            float height=1.24f+(i%3-1)*.028f;
            StationPart(garden,"Fence paling",point+Vector3.up*(height*.5f-.055f),
                new Vector3(length/slats-.034f,height+.11f,.092f),timber,false).localRotation=localRotation;
        }
        Vector3 center=GardenGround(garden,Vector3.Lerp(start,end,.5f));
        foreach (float height in new[]{.32f,.92f})
            StationPart(garden,"Fence rail",center+Vector3.up*height,new Vector3(length,.103f,.14f),timber,false)
                .localRotation=localRotation;
        var barrier=StationPart(garden,"Fence boundary",center+Vector3.up*.53f,new Vector3(length,1.47f,.12f),timber);
        barrier.localRotation=localRotation;
        barrier.GetComponent<Renderer>().enabled=false;
        foreach (Vector3 point in new[]{start,end})
            StationPart(garden,"Fence post",GardenGround(garden,point)+Vector3.up*.68f,new Vector3(.16f,1.44f,.16f),timber,false);
    }

    void BuildGardenAndEstate()
    {
        var timber=winterPalette!=null && winterPalette.stationTimber!=null ? winterPalette.stationTimber : StationMaterial(new Color(.22f,.16f,.13f));
        var iron=StationMaterial(new Color(.12f,.15f,.16f));
        var stone=StationMaterial(new Color(.28f,.31f,.29f));
        BuildCabinGarden(timber,iron);
        estateGate=new GameObject("Estate iron gate").transform;
        estateGate.SetParent(lastStopSet.transform,false);
        estateGate.SetPositionAndRotation(estateTrail[2],Quaternion.LookRotation(EstateForward));
        for(int sign=-1;sign<=1;sign+=2)
        {
            StationPart(estateGate,"Stone pillar",new Vector3(sign*2.2f,1.54f,0),new Vector3(.68f,3.1f,.72f),stone);
            StationPart(estateGate,"Pillar cap",new Vector3(sign*2.2f,3.16f,0),new Vector3(.85f,.22f,.88f),stone);
            StationPart(estateGate,"Low stone wall",new Vector3(sign*6.55f,.76f,0),new Vector3(8.2f,1.55f,.51f),stone);
            var hinge=new GameObject(sign<0 ? "Left gate hinge" : "Right gate hinge").transform;
            hinge.SetParent(estateGate,false);
            hinge.localPosition=new Vector3(sign*1.86f,0,0);
            if(sign<0) leftGate=hinge; else rightGate=hinge;
            for(int i=0;i<7;i++)
            {
                float x=-sign*(FirstGateBar+i*GateBarSpacing);
                float height=2.45f+i*.075f;
                StationPart(hinge,"Iron bar",new Vector3(x,height*.5f,0),new Vector3(.061f,height,.066f),iron,false);
                StationPart(hinge,"Spearhead",new Vector3(x,height+.04f,0),new Vector3(.102f,.115f,.09f),iron,false)
                    .localRotation=Quaternion.Euler(0,0,45);
            }
            foreach(float y in new[]{.32f,1.46f,2.21f})
                StationPart(hinge,"Iron crossbar",new Vector3(-sign*.91f,y,0),new Vector3(1.83f,.083f,.11f),iron,false);
            var collider=hinge.gameObject.AddComponent<BoxCollider>();
            collider.center=new Vector3(-sign*.93f,1.35f,0);
            collider.size=new Vector3(1.86f,2.7f,.15f);
        }
        BuildEstateHouse(stone, timber);
    }
}
