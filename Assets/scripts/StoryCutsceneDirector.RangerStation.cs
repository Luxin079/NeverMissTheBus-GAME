using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class StoryCutsceneDirector
{
    Vector3 RangerApproach => Vector3.ProjectOnPlane(routeHouse-routeMiddle,Vector3.up).normalized;
    Transform rangerEntryApproach, rangerInteriorArrival;
    Transform rangerDoorHinge;
    BoxCollider rangerArrivalZone, rangerDoorZone, rangerInteriorZone;
    bool rangerKnockRequested;
    RawImage rangerKnockHand;

    void BuildRangerStation()
    {
        Vector3 forward = RangerApproach;
        var metal = StationMaterial(new Color(.10f,.12f,.13f));

        if (rangerHousePrefab != null)
        {
            var authored = Instantiate(rangerHousePrefab,routeHouse,Quaternion.LookRotation(forward),lastStopSet.transform);
            authored.name = "Ranger Station";
            foreach (var child in authored.GetComponentsInChildren<Transform>(true))
                if (child != authored.transform && child.name == "Door") { rangerDoor = child.gameObject; break; }
            rangerDoorHinge = rangerDoor != null ? rangerDoor.transform : null;
            ConfigureRangerEntrance(authored.transform);
            var plaqueAnchor = authored.transform.Find("Nameplate");
            AddStationPlaque(authored.transform,metal,plaqueAnchor != null ? plaqueAnchor.localPosition : new Vector3(0,2.33f,-.166f));
            return;
        }

        var timber = winterPalette != null && winterPalette.stationTimber != null
            ? winterPalette.stationTimber : StationMaterial(new Color(.23f,.17f,.13f));
        var roof = winterPalette != null && winterPalette.stationRoof != null
            ? winterPalette.stationRoof : StationMaterial(new Color(.12f,.15f,.17f));
        var snow = StationMaterial(new Color(.75f,.82f,.88f), snowTexture);
        var stone = StationMaterial(new Color(.21f,.24f,.25f));
        var house = new GameObject("Forest ranger station").transform;
        house.SetParent(lastStopSet.transform,false);
        house.SetPositionAndRotation(routeHouse,Quaternion.LookRotation(forward));
        StationPart(house,"Stone foundation",new Vector3(0,-.24f,2.9f),new Vector3(6.5f,.48f,6.2f),stone);
        StationPart(house,"Timber floor",new Vector3(0,.04f,2.9f),new Vector3(6.3f,.16f,6.1f),timber);
        StationPart(house,"Covered porch",new Vector3(0,.02f,-.85f),new Vector3(3.1f,.12f,1.5f),timber);
        StationPart(house,"Porch threshold",new Vector3(0,-.015f,-1.65f),new Vector3(2.3f,.105f,.4f),stone);
        StationPart(house,"Left wall",new Vector3(-3.15f,1.35f,2.9f),new Vector3(.24f,2.7f,6.1f),timber);
        StationPart(house,"Right wall",new Vector3(3.15f,1.35f,2.9f),new Vector3(.24f,2.7f,6.1f),timber);
        StationPart(house,"Rear wall left",new Vector3(-1.37f,1.35f,5.9f),new Vector3(3.54f,2.7f,.24f),timber);
        StationPart(house,"Rear wall right",new Vector3(2.34f,1.35f,5.9f),new Vector3(1.62f,2.7f,.24f),timber);
        StationPart(house,"Rear lintel",new Vector3(.968f,2.45f,5.9f),new Vector3(1.15f,.5f,.24f),timber);
        var rearHinge=new GameObject("Back door").transform;
        rearHinge.SetParent(house,false);
        rearHinge.localPosition=new Vector3(1.54f,0,5.9f);
        StationPart(rearHinge,"Door panel",new Vector3(-.57f,1.1f,0),new Vector3(1.13f,2.2f,.14f),timber);
        StationPart(house,"Front wall left",new Vector3(-1.98f,1.35f,0),new Vector3(2.34f,2.7f,.24f),timber);
        StationPart(house,"Front wall right",new Vector3(1.98f,1.35f,0),new Vector3(2.34f,2.7f,.24f),timber);
        StationPart(house,"Door lintel",new Vector3(0,2.47f,0),new Vector3(1.62f,.46f,.28f),timber);
        AddStationPlaque(house,metal,new Vector3(0,2.33f,-.166f));
        rangerDoor = StationPart(house,"Door",new Vector3(0,1.13f,0),new Vector3(1.57f,2.1f,.14f),timber).gameObject;
        ConfigureRangerEntrance(house);
        StationPart(rangerDoor.transform,"Iron handle",new Vector3(.34f,-.06f,-.9f),new Vector3(.085f,.045f,.45f),metal,false);
        for (int sideIndex = -1; sideIndex <= 1; sideIndex += 2)
        {
            float x = sideIndex * 1.72f;
            var pitch = Quaternion.Euler(0,0,-sideIndex*26);
            StationPart(house,"Shingled roof",new Vector3(x,3.50f,2.75f),new Vector3(3.94f,.20f,6.95f),roof).localRotation = pitch;
            StationPart(house,"Roof snow",new Vector3(x,3.65f,2.75f),new Vector3(3.91f,.13f,6.89f),snow,false).localRotation = pitch;
            StationPart(house,"Porch support",new Vector3(sideIndex*1.41f,1.17f,-1.42f),new Vector3(.14f,2.3f,.14f),timber);
            StationPart(house,"Window frame",new Vector3(sideIndex*1.92f,1.57f,-.154f),new Vector3(1.09f,.86f,.075f),metal,false);
            StationPart(house,"Window pane",new Vector3(sideIndex*1.92f,1.57f,-.20f),new Vector3(.91f,.67f,.03f),StationMaterial(new Color(.20f,.27f,.30f)),false);
            StationPart(house,"Window mullion",new Vector3(sideIndex*1.92f,1.57f,-.224f),new Vector3(.05f,.69f,.035f),timber,false);
            StationPart(house,"Snowy sill",new Vector3(sideIndex*1.92f,1.18f,-.23f),new Vector3(1.17f,.07f,.23f),snow,false);
        }
        // Close the gables with stepped courses of the same siding under the eaves.
        for (int course=0; course<7; course++)
        {
            float height=2.79f+course*.18f;
            float width=6.3f-course*.88f;
            StationPart(house,"Front gable",new Vector3(0,height,0),new Vector3(width,.18f,.22f),timber);
            StationPart(house,"Rear gable",new Vector3(0,height,5.9f),new Vector3(width,.18f,.22f),timber);
        }
        StationPart(house,"Porch canopy",new Vector3(0,2.42f,-.82f),new Vector3(3.42f,.14f,1.82f),roof).localRotation = Quaternion.Euler(-7,0,0);
        StationPart(house,"Porch snow",new Vector3(0,2.53f,-.82f),new Vector3(3.39f,.08f,1.80f),snow,false).localRotation = Quaternion.Euler(-7,0,0);
        StationPart(house,"Stove chimney",new Vector3(1.48f,3.67f,3.94f),new Vector3(.45f,1.9f,.45f),stone);
        StationPart(house,"Chimney cap",new Vector3(1.48f,4.65f,3.94f),new Vector3(.62f,.14f,.62f),metal);
        StationPart(house,"Workbench",new Vector3(1.86f,.54f,4.6f),new Vector3(1.65f,1.04f,.68f),timber);
        StationPart(house,"Wood stove",new Vector3(-2.15f,.48f,4.88f),new Vector3(.84f,.72f,.69f),metal);
        var lamp = new GameObject("Porch lantern").AddComponent<Light>();
        lamp.transform.SetParent(house,false);
        lamp.transform.localPosition = new Vector3(1,2.08f,-.42f);
        lamp.type = LightType.Point; lamp.color = new Color(1,.64f,.36f);
        lamp.intensity = 2.8f; lamp.range = 7;
    }

    void ConfigureRangerEntrance(Transform station)
    {
        rangerEntryApproach = station.Find("Entry approach");
        if (rangerEntryApproach == null)
        {
            rangerEntryApproach = new GameObject("Entry approach").transform;
            rangerEntryApproach.SetParent(station, false);
            rangerEntryApproach.localPosition = new Vector3(0, .13f, -.85f);
        }
        rangerInteriorArrival = station.Find("Interior arrival");
        // The entry marker sits on the porch in front of the physical door.
        rangerArrivalZone = RangerTrigger("Ranger porch arrival", rangerEntryApproach,
            new Vector3(0, 1.05f, -.35f), new Vector3(4.6f, 2.9f, 2.3f));
        rangerDoorZone = RangerTrigger("Ranger front door interaction", rangerEntryApproach,
            new Vector3(0, 1.05f, .04f), new Vector3(1.65f, 2.9f, 1.14f));
        rangerInteriorZone = RangerTrigger("Ranger interior arrival", station,
            new Vector3(0, 1.1f, 2.24f), new Vector3(3.1f, 3.2f, 3.2f));
    }

    static BoxCollider RangerTrigger(string label, Transform anchor, Vector3 localPosition, Vector3 size)
    {
        // Ignore Raycast keeps story volumes out of proximity and camera collision probes.
        var trigger = new GameObject(label) { layer = 2 }.AddComponent<BoxCollider>();
        trigger.transform.SetParent(anchor, false);
        trigger.transform.localPosition = localPosition;
        trigger.size = size;
        trigger.isTrigger = true;
        return trigger;
    }

    bool PlayerInRangerZone(BoxCollider zone)
    {
        Vector3 local = zone.transform.InverseTransformPoint(existingPlayer.position) - zone.center;
        Vector3 half = zone.size * .5f;
        return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
    }

    bool TryKnockAtRangerDoor()
    {
        if (!IsFirstPersonControlActive || Time.timeScale <= 0 || rangerDoorOpened || !PlayerInRangerZone(rangerDoorZone))
            return false;
        rangerKnockRequested = true;
        return true;
    }

    IEnumerator PlayRangerKnock()
    {
        var frames = Resources.Load<Texture2D>("Characters/RangerDoorKnock");
        if (frames != null)
        {
            var anchor = new Vector2(.65f, 0);
            var rect = UIRect("Ranger door knock hand", canvas.transform, anchor, anchor);
            rect.SetSiblingIndex(fade.transform.GetSiblingIndex());
            rect.pivot = new Vector2(.5f, 0);
            const float height = 575;
            rect.sizeDelta = new Vector2(height * frames.width / (2f * frames.height), height);
            rect.anchoredPosition = new Vector2(12, -44);
            rangerKnockHand = rect.gameObject.AddComponent<RawImage>();
            rangerKnockHand.texture = frames;
            rangerKnockHand.raycastTarget = false;
            rangerKnockHand.uvRect = new Rect(0, 0, .5f, 1);
        }

        yield return WaitUnpaused(.12f);
        effectsSource.PlayOneShot(KeepSound(WinterSoundDesign.MakeEffect(WinterSoundDesign.Effect.DoorKnock)), .55f);
        for (int knock = 0; knock < 3; knock++)
        {
            yield return WaitUnpaused(.02f);
            if (rangerKnockHand != null) rangerKnockHand.uvRect = new Rect(.5f, 0, .5f, 1);
            yield return WaitUnpaused(.075f);
            if (rangerKnockHand != null) rangerKnockHand.uvRect = new Rect(0, 0, .5f, 1);
            yield return WaitUnpaused(.08f);
        }
        if (rangerKnockHand != null) Destroy(rangerKnockHand.gameObject);
        rangerKnockHand = null;
        yield return WaitUnpaused(.52f);
    }

    IEnumerator OpenRangerDoor()
    {
        if (rangerDoorOpened) yield break;
        RevealRanger();
        dog.gameObject.SetActive(true);
        PlayEffect(busDoorSound,3);
        if (rangerDoorHinge != null)
        {
            Transform hinge = rangerDoorHinge;
            Quaternion closed = hinge.localRotation;
            Quaternion open = closed * Quaternion.Euler(0,-105,0);
            for (float elapsed = 0; elapsed < .65f; elapsed += Time.deltaTime)
            {
                hinge.localRotation = Quaternion.Slerp(closed,open,Mathf.SmoothStep(0,1,elapsed/.65f));
                yield return null;
            }
            hinge.localRotation = open;
            Physics.SyncTransforms();
        }
        else if (rangerDoor != null) rangerDoor.SetActive(false);
        rangerDoorOpened = true;
    }

    void AddStationPlaque(Transform station, Material material, Vector3 position)
    {
        StationPart(station,"Ranger station nameplate",position,new Vector3(1.20f,.22f,.035f),material,false);
        var label = new GameObject("Station name").AddComponent<TextMeshPro>();
        label.transform.SetParent(station,false);
        label.transform.localPosition = position + Vector3.back*.021f;
        label.rectTransform.sizeDelta = new Vector2(1.14f,.20f);
        label.fontSize = 1.25f;
        label.alignment = TextAlignmentOptions.Center;
        label.text = "RANGER STATION";
        label.color = new Color(.84f,.88f,.84f);
    }

    Material StationMaterial(Color color, Texture texture = null)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = color;
        if (texture != null) material.mainTexture = texture;
        material.SetFloat("_Smoothness",.05f);
        materials.Add(material);
        return material;
    }

    Transform StationPart(Transform parent, string name, Vector3 center, Vector3 size, Material material, bool collision = true)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent,false);
        part.transform.localPosition = center;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
        if (!collision) part.GetComponent<Collider>().enabled = false;
        return part.transform;
    }
}
