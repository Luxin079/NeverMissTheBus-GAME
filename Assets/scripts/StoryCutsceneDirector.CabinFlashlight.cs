using System.Collections;
using UnityEngine;

public partial class StoryCutsceneDirector
{
    const string FlashlightItem = "flashlight";
    PickUp cabinFlashlight;
    SpriteRenderer cabinFlashlightArtwork;
    bool flashlightCollected;

    void PlaceCabinFlashlight()
    {
        if (resumeState?.flashlightCollected == true) return;
        var inventory = existingPlayer.GetComponent<InventorySystem>();
        var mapping = inventory?.itemMappings.Find(item => item.itemTag == FlashlightItem);
        if (mapping?.droppedObject == null || mapping.firstPersonObject == null) return;

        var table = trackingCabin.Find("Cozy Mountain Cabin/Ranger's table") ?? trackingCabin.Find("Workbench");
        if (table == null || !table.TryGetComponent<Renderer>(out var desktop)) return;

        var instance = Instantiate(mapping.droppedObject, trackingCabin);
        instance.name = "Ranger's flashlight";
        cabinFlashlight = instance.GetComponent<PickUp>();
        var spin = instance.GetComponent<ItemSpin>();
        cabinFlashlightArtwork = spin?.objectToSpin != null
            ? spin.objectToSpin.GetComponentInChildren<SpriteRenderer>() : instance.GetComponentInChildren<SpriteRenderer>();
        if (cabinFlashlight == null || cabinFlashlightArtwork == null)
        {
            Destroy(instance);
            return;
        }

        // Align the visible sprite. The original prefab's pivot sits beside its model and prompt.
        instance.transform.localScale *= .48f;
        Bounds bounds = desktop.bounds;
        Vector3 tabletop = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        float bobClearance = spin != null && spin.enabled ? Mathf.Abs(spin.bobHeight) : 0;
        Vector3 artwork = cabinFlashlightArtwork.bounds.center;
        artwork.y = cabinFlashlightArtwork.bounds.min.y;
        instance.transform.position += tabletop + Vector3.up * (bobClearance + .015f) - artwork;
        cabinFlashlight.enabled = resumeState != null && resumeState.storyScene >= 9;
        cabinFlashlight.Collected += _ => flashlightCollected = true;
    }

    IEnumerator NoticeCabinFlashlight()
    {
        if (cabinFlashlight == null || flashlightCollected) yield break;
        LookAtForestPoint(cabinFlashlightArtwork.bounds.center);
        yield return Say("Ethan", "A flashlight. That could come in handy.", false);
        cabinFlashlight.enabled = true;
    }

    void RestoreCabinFlashlight()
    {
        flashlightCollected = resumeState?.flashlightCollected == true;
        if (flashlightCollected)
            existingPlayer.GetComponent<InventorySystem>()?.AddItem(FlashlightItem);
    }
}
