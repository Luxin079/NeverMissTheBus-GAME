using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public partial class StoryCutsceneDirector
{
    const float EstateDoorSwing = 93f;
    Transform estateFrontDoor;
    Vector3 estateEntrance;
    Quaternion estateDoorClosed;
    bool estateDoorOpened;

    Vector3 EstateArrival => estateTrail[3] - EstateForward * 5f;

    void BuildEstateHouse(Material stone, Material timber)
    {
        if (oldHousePrefab == null) return;

        estateEntrance = estateTrail[3];
        var house = Instantiate(oldHousePrefab, estateEntrance, Quaternion.LookRotation(-EstateForward), lastStopSet.transform);
        house.name = "Old estate house";
        PrepareEstateMaterials(house);
        estateFrontDoor = house.transform.Find("Doors/Door04_pr");
        if (estateFrontDoor == null)
        {
            if (GetCityBounds(house.transform, out var bounds))
            {
                float depth = Vector3.Dot(bounds.extents, AbsCity(EstateForward));
                house.transform.position += estateEntrance + EstateForward * depth -
                    new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            }
            return;
        }

        // The imported porch is on +Z. Its entrance is offset from the model origin.
        estateDoorClosed = Quaternion.Euler(0, 90f, 0);
        estateFrontDoor.localRotation = estateDoorClosed;
        Bounds panel = estateFrontDoor.GetComponent<MeshFilter>().sharedMesh.bounds;
        Vector3 doorCenter = estateFrontDoor.TransformPoint(panel.center);
        house.transform.position += estateEntrance - new Vector3(doorCenter.x, house.transform.position.y, doorCenter.z);
        foreach (var collider in estateFrontDoor.GetComponentsInChildren<Collider>())
            collider.enabled = false;
        var doorCollider = estateFrontDoor.gameObject.AddComponent<BoxCollider>();
        doorCollider.center = panel.center;
        doorCollider.size = panel.size;

        var entry = new GameObject("Estate entry and steps").transform;
        entry.SetParent(lastStopSet.transform, false);
        entry.SetPositionAndRotation(estateEntrance, Quaternion.LookRotation(EstateForward));
        AddEstateSteps(entry, stone, timber);
        AddEstateLight(entry, "Dim porch lantern", new Vector3(-.92f, 2.17f, -.48f),
            new Color(.98f, .72f, .45f), 1.9f, 6.4f);
        AddEstateLight(entry, "Cold light through the hall windows", new Vector3(.24f, 2.15f, 1.75f),
            new Color(.49f, .61f, .78f), .65f, 5.2f);
        PlantEstateGrounds(entry);
    }

    void AddEstateSteps(Transform entry, Material stone, Material timber)
    {
        // Each tread rises less than the player's standing step offset.
        for (int i = 0; i < 3; i++)
        {
            const float tread = .42f;
            float rise = .145f * (i + 1);
            var step = StationPart(entry, "Porch step " + (i + 1),
                new Vector3(0, rise * .5f - .03f, -1.39f + i * tread),
                new Vector3(1.88f, rise + .06f, tread + .04f), i == 0 ? stone : timber);
            step.gameObject.layer = LayerMask.NameToLayer("ground");
        }
        var landing = StationPart(entry, "Doorstep", new Vector3(0, .19f, -.24f),
            new Vector3(1.52f, .48f, .49f), timber);
        landing.gameObject.layer = LayerMask.NameToLayer("ground");
    }

    static void AddEstateLight(Transform entry, string name, Vector3 position, Color color, float intensity, float range)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(entry, false);
        light.transform.localPosition = position;
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
    }

    void PlantEstateGrounds(Transform entry)
    {
        var grounds = new GameObject("Estate winter vegetation").transform;
        grounds.SetParent(entry, false);
        var rng = new System.Random(8493);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 6; i++)
            {
                float depth = -12f + i * 4.4f + NextRange(rng, -.8f, .8f);
                float width = depth < -2f ? NextRange(rng, 4.4f, 8.2f) : NextRange(rng, 10f, 12.6f);
                PlantTree(grounds, RouteGround(entry.TransformPoint(side * width, 0, depth)), rng, true, true);
            }
            AddEstateVerge(grounds, entry, winterPalette?.shrubs, rng, side, 12, 2.1f, .35f, .94f);
            AddEstateVerge(grounds, entry, winterPalette?.grassTufts, rng, side, 20, 1.55f, .23f, .62f);
            AddEstateVerge(grounds, entry, winterPalette?.rocks, rng, side, 6, 2.4f, .38f, 1f);
        }
    }

    void AddEstateVerge(Transform parent, Transform entry, GameObject[] variants, System.Random rng,
        int side, int count, float clearance, float minScale, float maxScale)
    {
        if (variants == null || variants.Length == 0) return;
        for (int i = 0; i < count; i++)
        {
            var prefab = variants[rng.Next(variants.Length)];
            if (prefab == null) continue;
            var local = new Vector3(side * NextRange(rng, clearance, clearance + 3.2f), 0, NextRange(rng, -13f, -1.8f));
            var detail = Instantiate(prefab, RouteGround(entry.TransformPoint(local)), Quaternion.Euler(0, NextRange(rng, 0, 360), 0), parent);
            detail.transform.localScale *= NextRange(rng, minScale, maxScale);
            foreach (var collider in detail.GetComponentsInChildren<Collider>()) collider.enabled = false;
            PrepareForestMaterials(detail);
        }
    }

    void PrepareEstateMaterials(GameObject house)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) return;
        var converted = new Dictionary<Material, Material>();
        foreach (var renderer in house.GetComponentsInChildren<MeshRenderer>())
        {
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                var source = slots[i];
                if (source == null || source.shader != null && source.shader.name.StartsWith("Universal Render Pipeline/")) continue;
                if (!converted.TryGetValue(source, out var material))
                {
                    material = new Material(shader) { name = source.name + " (Estate URP)" };
                    material.mainTexture = source.mainTexture;
                    material.mainTextureScale = source.mainTextureScale;
                    material.mainTextureOffset = source.mainTextureOffset;
                    Color original = source.HasProperty("_Color") ? source.color : Color.white;
                    material.color = original * new Color(.79f, .83f, .86f, 1f);
                    material.SetFloat("_Smoothness", .19f);
                    CopyEstateTexture(source, material, "_BumpMap", "_NORMALMAP");
                    CopyEstateTexture(source, material, "_OcclusionMap", "_OCCLUSIONMAP");
                    if (source.GetTag("RenderType", false) == "Transparent")
                    {
                        material.SetFloat("_Surface", 1);
                        material.SetFloat("_ZWrite", 0);
                        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                        material.SetOverrideTag("RenderType", "Transparent");
                        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        material.SetShaderPassEnabled("ShadowCaster", false);
                        material.renderQueue = (int)RenderQueue.Transparent;
                    }
                    converted.Add(source, material);
                    materials.Add(material);
                }
                slots[i] = material;
            }
            renderer.sharedMaterials = slots;
        }
    }

    static void CopyEstateTexture(Material source, Material target, string property, string keyword)
    {
        if (!source.HasProperty(property)) return;
        var texture = source.GetTexture(property);
        if (texture == null) return;
        target.SetTexture(property, texture);
        target.EnableKeyword(keyword);
    }

    bool CanOpenEstateDoor()
    {
        if (!IsFirstPersonControlActive) return false;
        Vector3 offset = existingPlayer.position - estateEntrance;
        float depth = Vector3.Dot(offset, EstateForward);
        return depth > -2.4f && depth < 0 && Mathf.Abs(Vector3.Dot(offset, estateGate.right)) < 1.15f;
    }

    bool PlayerHasEnteredEstate(Vector3 position)
    {
        Vector3 offset = position - estateEntrance;
        float depth = Vector3.Dot(offset, EstateForward);
        return depth > .65f && depth < 9.8f && Mathf.Abs(Vector3.Dot(offset, estateGate.right)) < 1.35f &&
            offset.y > .25f && offset.y < 3.9f;
    }

    IEnumerator OpenEstateFrontDoor()
    {
        yield return OpenTrailHinge(estateFrontDoor, estateDoorClosed, EstateDoorSwing, estateDoorOpened);
        SetEstateDoorOpen();
    }

    void SetEstateDoorOpen()
    {
        estateFrontDoor.localRotation = estateDoorClosed * Quaternion.Euler(0, EstateDoorSwing, 0);
        estateDoorOpened = true;
        Physics.SyncTransforms();
    }
}
