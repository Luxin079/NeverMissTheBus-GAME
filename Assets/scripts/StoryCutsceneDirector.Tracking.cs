using System.Collections;
using TMPro;
using UnityEngine;

public partial class StoryCutsceneDirector
{
    [Header("The forest trail")]
    [SerializeField] GameObject oldHousePrefab;
    [SerializeField] PromptFade dogInteractionPrompt;
    [SerializeField] AudioClip dogBarkSound;
    [SerializeField] AudioClip dogSniffSound;
    Vector3[] trackingTrail, estateTrail;
    Vector3 EstateForward => Vector3.ProjectOnPlane(estateTrail[2]-estateTrail[1],Vector3.up).normalized;
    Transform trackingCabin, rangerBody, rangerBlood, dog, dogHead, backDoor, gardenGate, estateGate, leftGate, rightGate, trailLook;
    Transform[] dogLegs;
    SpriteRenderer dogVisual, rangerVisual;
    Sprite[] dogPoses;
    bool dogMoving, dogBarking, dogSniffing, dogRearView;
    Mesh rangerBloodMesh;
    AudioSource dogAudio;
    AudioClip generatedBark, generatedSniff;
    AudioClip[] cabinRushSteps;
    PromptFade dogOfferPrompt;
    GameObject offeredGlasses;
    RectTransform offeringHand;
    ItemBobbing offeringHandBob;
    bool offeringHandBobEnabled;
    Vector2 offeringHandRest;
    Vector3 offeringHandScale;
    Quaternion rearClosed, gardenClosed;
    bool rearDoorOpened, gardenGateOpened;
    bool rangerDisappeared, rangerDisappearanceDiscussed;
    Mesh cabinDoorwayMesh;

    void RevealRanger()
    {
        rangerBody.gameObject.SetActive(true);
        rangerBlood.gameObject.SetActive(true);
    }

    void PlanChapterTwoTrails()
    {
        Vector3 forward = RangerApproach;
        Vector3 side = Vector3.Cross(Vector3.up,forward);
        Vector3 rear = routeHouse + forward*(rangerHousePrefab!=null ? 7.45f : 5.94f) + side*.966f;
        trackingTrail = new[] { rear, rear+forward*5.2f, rear+forward*13-side*3, rear+forward*26-side*10 };
        Vector3 arrival = rear+forward*48-side*15;
        Vector3 approach = arrival + forward * 8 + side * 3;
        Vector3 gate = arrival + forward * 16 + side * 5;
        estateTrail = new[] { arrival, approach, gate, gate + (gate - approach).normalized * 16 };
    }

    void BuildChapterTwoSets()
    {
        for (int i=0; i<trackingTrail.Length; i++) trackingTrail[i] = RouteGround(trackingTrail[i]);
        for (int i=0; i<estateTrail.Length; i++) estateTrail[i] = RouteGround(estateTrail[i]);
        trailLook = new GameObject("Forest camera target").transform;
        trailLook.SetParent(lastStopSet.transform,false);
        BuildTrackingCabin();
        BuildGardenAndEstate();
    }

    IEnumerator TrackingStoryAction(string action)
    {
        switch (action)
        {
            case "The dog barks beside the ranger.":
                LookAtForestPoint(Vector3.Lerp(dog.position+Vector3.up*.45f,rangerBody.position+Vector3.up*.24f,.48f));
                yield return WaitUnpaused(.3f);
                yield return BarkDog(2);
                LookAtForestPoint(rangerBody.position+Vector3.up*.25f);
                yield return WaitUnpaused(.55f);
                break;
            case "Mass shows the broken glasses to the dog.":
                yield return WaitToShowGlassesToDog();
                yield return ShowGlassesToDog();
                break;
            case "Mass notices the flashlight on the table.":
                yield return NoticeCabinFlashlight();
                break;
            case "The boys follow the dog to the back door.":
                yield return FollowDogTo(dog.position, trackingTrail[0]-RangerApproach*1.10f,
                    "Follow the dog to the back door.", .55f);
                break;
            case "They open the back door and cross the garden.":
                yield return LeaveCabinWithDog();
                yield return FollowDogTo(trackingTrail[0], trackingTrail[1]-RangerApproach*1.15f,
                    "Follow the dog through the garden.");
                break;
            case "They pass through the garden gate and follow a narrow trail.":
                if (!gardenGateOpened)
                {
                    yield return WaitForTrailInteraction(trackingTrail[1],"Press E to open the garden gate.");
                    yield return OpenTrailHinge(gardenGate,gardenClosed,-102,false);
                    gardenGateOpened = true;
                }
                Vector3 pastGate = trackingTrail[1] + RangerApproach * 1.6f;
                yield return FollowDogTo(trackingTrail[1]-RangerApproach*1.15f, pastGate, "Follow the dog through the garden gate.");
                yield return FollowDogTo(pastGate, trackingTrail[2], "Follow the dog along the narrow trail.");
                yield return FollowDogTo(trackingTrail[2], trackingTrail[3], "Keep following the trail.");
                yield return CrossDeeperIntoForest();
                break;
            case "The dog leads them to a tall iron gate.":
                yield return FollowDogTo(estateTrail[0], estateTrail[1], "Follow the dog.");
                yield return FollowDogTo(estateTrail[1], estateTrail[2]-EstateForward*2.7f, "Walk up to the iron gate.");
                LookAtForestPoint(estateGate.position+Vector3.up*1.45f);
                yield return WaitUnpaused(.65f);
                break;
            case "The dog barks at the gate.":
                LookAtForestPoint(dog.position+Vector3.up*.50f);
                yield return BarkDog(3);
                break;
            case "All three boys pull the iron gate open.":
                yield return PullEstateGate();
                break;
            case "They walk toward the old house with the dog.":
                yield return WalkToOldHouse();
                break;
        }
    }

    IEnumerator WaitToShowGlassesToDog()
    {
        var inventory = existingPlayer.GetComponent<InventorySystem>();
        var mapping = inventory.itemMappings.Find(item => item.itemTag == "BrokenGlasses");
        var template = mapping?.droppedObject != null
            ? mapping.droppedObject.GetComponentInChildren<PromptFade>(true)
            : null;
        if (template == null) template = dogInteractionPrompt;
        if (template == null)
        {
            Debug.LogError("The dog needs the broken glasses pickup prompt.", this);
            yield break;
        }

        dogOfferPrompt = Instantiate(template, dog, false);
        dogOfferPrompt.name = "Show glasses prompt";
        dogOfferPrompt.transform.localPosition = Vector3.zero;
        var label = dogOfferPrompt.GetComponentInChildren<TMP_Text>(true);
        FitDogPromptLabel(label);
        float labelHeight = label.rectTransform.TransformPoint(label.rectTransform.rect.center).y - dog.position.y;
        dogOfferPrompt.transform.localPosition = Vector3.up * (.97f - labelHeight);
        dogOfferPrompt.SetInteractionVisible(false);
        seatedDialogueCamera = false;
        SetPlayerControl(true);
        offeredGlasses = null;
        while (offeredGlasses == null)
        {
            bool equipped = TryGetHeldGlasses(inventory, out _);
            string objective = equipped ? "Walk up to the dog and show him the glasses." :
                "Equip the driver's glasses and approach the dog.";
            if (currentObjective != objective) SetObjective(objective);
            dogOfferPrompt.SetInteractionVisible(equipped && IsInReachOfDog());
            if (Input.GetKeyDown(KeyCode.E)) TryOfferGlassesToDog();
            FollowFriendsNearPlayer();
            yield return null;
        }
        Destroy(dogOfferPrompt.gameObject);
        dogOfferPrompt = null;
        SetPlayerControl(false);
    }

    void FitDogPromptLabel(TMP_Text label)
    {
        label.text = "Press E to\nshow glasses";
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Masking;
        label.enableAutoSizing = true;
        label.fontSizeMin = 9;
        label.fontSizeMax = label.fontSize;

        SpriteRenderer backing = null;
        foreach (var sprite in dogOfferPrompt.GetComponentsInChildren<SpriteRenderer>(true))
            if (sprite.sprite != null && (backing == null || sprite.sortingOrder > backing.sortingOrder))
                backing = sprite;
        if (backing == null) return;

        var rect = label.rectTransform;
        var bounds = backing.sprite.bounds;
        var parent = rect.parent;
        Vector3 a = parent.InverseTransformPoint(backing.transform.TransformPoint(bounds.min));
        Vector3 b = parent.InverseTransformPoint(backing.transform.TransformPoint(bounds.max));
        Vector3 center = (a + b) * .5f;
        center.z = rect.localPosition.z;
        rect.localPosition = center;
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Abs(b.x - a.x) * .90f);
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Abs(b.y - a.y) * .88f);
    }

    bool IsInReachOfDog()
    {
        if (!IsFirstPersonControlActive || HorizontalDistance(existingPlayer.position, dog.position) > 1.32f) return false;
        Vector3 toDog = dog.position + Vector3.up * .66f - gameCamera.transform.position;
        return Vector3.Angle(gameCamera.transform.forward, toDog) <= 44;
    }

    static bool TryGetHeldGlasses(InventorySystem inventory, out GameObject held)
    {
        if (inventory.TryGetSlot(inventory.SelectedSlot, out var item, out _) && item.itemTag == "BrokenGlasses" &&
            item.firstPersonObject != null && item.firstPersonObject.activeInHierarchy)
        {
            held = item.firstPersonObject;
            return true;
        }
        held = null;
        return false;
    }

    bool TryOfferGlassesToDog()
    {
        if (offeredGlasses != null || dogOfferPrompt == null || !IsInReachOfDog() ||
            !dogOfferPrompt.IsReadable(gameCamera) || !TryGetHeldGlasses(existingPlayer.GetComponent<InventorySystem>(), out var held)) return false;
        offeredGlasses = held;
        return true;
    }

    IEnumerator LeaveCabinWithDog()
    {
        Vector3 threshold = trackingTrail[0];
        Vector3 forward = RangerApproach;
        seatedDialogueCamera = false;
        SetPlayerControl(true);
        SetObjective("Open the back door. Press E.");
        if (!rangerDisappeared)
        {
            rangerDisappeared = true;
            rangerBody.gameObject.SetActive(false);
            rangerBlood.gameObject.SetActive(true);
            StartCoroutine(PlayCabinRush());
        }

        float lookSeconds = 0;
        Vector3 previousPlayerPosition = existingPlayer.position;
        while (!rearDoorOpened || Vector3.Dot(existingPlayer.position - threshold, forward) < .6f)
        {
            bool inside = Vector3.Dot(existingPlayer.position - threshold, forward) < .1f;
            if (inside && !rangerDisappearanceDiscussed)
            {
                lookSeconds = CanSeeRangerBlood() ? lookSeconds + Time.deltaTime : 0;
                if (lookSeconds >= 1.05f || (HorizontalDistance(existingPlayer.position, rangerBlood.position) < .85f &&
                    Vector3.Dot(Vector3.ProjectOnPlane(playerController.velocity, Vector3.up),
                        rangerBlood.position - existingPlayer.position) > .12f))
                {
                    yield return DiscussRangerDisappearance();
                    SetObjective(rearDoorOpened ? "Follow the dog outside." : "Open the back door. Press E.");
                }
            }
            if (!rearDoorOpened && Time.timeScale > 0 && HorizontalDistance(existingPlayer.position, threshold) < 1.8f && Input.GetKeyDown(KeyCode.E))
            {
                SetPlayerControl(false);
                yield return OpenTrailHinge(backDoor, rearClosed, 102, false);
                rearDoorOpened = true;
                SetPlayerControl(true);
                SetObjective("Follow the dog outside.");
            }
            if (rearDoorOpened) LeadDogAlong(threshold - forward * 1.1f, threshold + forward * 1.7f, previousPlayerPosition);
            previousPlayerPosition = existingPlayer.position;
            FollowFriendsNearPlayer();
            yield return null;
        }
    }

    bool CanSeeRangerBlood()
    {
        Vector3 eye = gameCamera.transform.position;
        Vector3 offset = rangerBlood.position + Vector3.up * .035f - eye;
        float distance = offset.magnitude;
        if (distance > 5.5f || Vector3.Angle(gameCamera.transform.forward, offset) > 24) return false;
        return !Physics.Linecast(eye, eye + offset, out var hit, ~0, QueryTriggerInteraction.Ignore) ||
            hit.transform.IsChildOf(existingPlayer);
    }

    IEnumerator DiscussRangerDisappearance()
    {
        rangerDisappearanceDiscussed = true;
        SetPlayerControl(false);
        seatedDialogueCamera = true;
        holdSeatedView = true;
        WalkDog(dog.position, 0);
        yield return Say("Noah", "He was right there.");
        yield return Say("Lucas", "Where did he go?!");
        yield return Say("Ethan", "We gotta go right now.");
        yield return Say("Lucas", "We have to follow the dog. Fast!");
        seatedDialogueCamera = false;
        SetPlayerControl(true);
    }

    void LookAtForestPoint(Vector3 position)
    {
        trailLook.position = position;
        seatedDialogueCamera = true;
        holdSeatedView = false;
        seatedLookTarget = trailLook;
    }

    IEnumerator FollowDogTo(Vector3 start, Vector3 target, string objective, float arrivalDistance = 1.35f)
    {
        seatedDialogueCamera = false;
        SetPlayerControl(true);
        SetObjective(objective);
        Vector3 previousPlayerPosition = existingPlayer.position;
        while (HorizontalDistance(existingPlayer.position,target)>arrivalDistance)
        {
            LeadDogAlong(start, target, previousPlayerPosition);
            previousPlayerPosition = existingPlayer.position;
            FollowFriendsNearPlayer();
            yield return null;
        }
        SetPlayerControl(false);
        WalkDog(dog.position,0);
        seatedDialogueCamera = true;
        holdSeatedView = true;
    }

    void LeadDogAlong(Vector3 start, Vector3 end, Vector3 previousPlayerPosition)
    {
        if (Time.deltaTime <= 0) return;
        Vector3 path = Vector3.ProjectOnPlane(end - start, Vector3.up);
        float length = path.magnitude;
        if (length < .01f) return;
        Vector3 direction = path / length;
        Vector3 position = existingPlayer.position;
        float progress = Vector3.Dot(position - start, direction);
        float dogProgress = Vector3.Dot(dog.position - start, direction);
        float pace = Mathf.Clamp(Vector3.Dot(position - previousPlayerPosition, direction) / Time.deltaTime,
            0, Mathf.Max(playerMovement.walkSpeed, playerMovement.sprintSpeed, playerMovement.crouchSpeed));
        const float lead = 2.1f;
        float goal = Mathf.Clamp(progress + lead, 0, length);
        float gap = goal - dogProgress;
        if (gap <= .06f)
        {
            WalkDog(dog.position, 0);
            return;
        }
        WalkDog(start + direction * goal, pace + Mathf.Min(gap * 4, 2.5f));
    }

    IEnumerator WaitForTrailInteraction(Vector3 position,string objective)
    {
        seatedDialogueCamera = false;
        SetPlayerControl(true);
        SetObjective(objective);
        while (Time.timeScale<=0 || HorizontalDistance(existingPlayer.position,position)>1.75f ||
            !Input.GetKeyDown(KeyCode.E))
        {
            FollowFriendsNearPlayer();
            yield return null;
        }
        SetPlayerControl(false);
        LookAtForestPoint(position+Vector3.up*.75f);
    }

    IEnumerator OpenTrailHinge(Transform hinge, Quaternion closed, float angle, bool opened)
    {
        if (hinge==null || opened) yield break;
        PlayEffect(busDoorSound,3);
        Quaternion open=closed*Quaternion.Euler(0,angle,0);
        for (float time=0;time<.75f;time+=Time.deltaTime)
        {
            hinge.localRotation=Quaternion.Slerp(closed,open,Mathf.SmoothStep(0,1,time/.75f));
            yield return null;
        }
        hinge.localRotation=open;
        Physics.SyncTransforms();
    }

    IEnumerator CrossDeeperIntoForest()
    {
        yield return FadeTo(1,.48f);
        yield return WaitUnpaused(.28f);
        PlaceAtEstateTrail();
        CurrentScene=10;
        yield return FadeTo(0,.65f);
    }

    void PlaceAtEstateTrail()
    {
        estateMist=true;
        Vector3 direction = estateTrail[1]-estateTrail[0];
        TeleportPlayer(estateTrail[0]+Vector3.up*.04f,direction);
        PlaceFriends(10,estateTrail[0]-direction.normalized*1.5f);
        dog.SetPositionAndRotation(RouteGround(estateTrail[0]+direction.normalized*2),Quaternion.LookRotation(direction));
        dog.gameObject.SetActive(true);
    }

    IEnumerator WalkToOldHouse()
    {
        Vector3 forward=EstateForward;
        Vector3 side=estateGate.right;
        Vector3 destination = EstateArrival;
        SetCamera(estateGate.position-forward*3+side*2+Vector3.up*2, estateTrail[3]+Vector3.up*2.1f, true);
        var starts=new Vector3[BoyRoles.Length];
        for (int i=0;i<BoyRoles.Length;i++) starts[i]=friends[BoyRoles[i]].position;
        for (float time=0;time<4.4f;time+=Time.deltaTime)
        {
            float progress=Mathf.SmoothStep(0,1,time/4.4f);
            for (int i=0;i<BoyRoles.Length;i++)
            {
                Transform friend=friends[BoyRoles[i]];
                friend.rotation=Quaternion.LookRotation(forward);
                Vector3 through=estateGate.position-forward*1.35f+side*(i-1)*.7f;
                Vector3 walk=progress<.26f ? Vector3.Lerp(starts[i],through,progress/.26f) :
                    Vector3.Lerp(through,destination+side*(i-1)*.7f,(progress-.26f)/.74f);
                friend.position=RouteGround(walk);
            }
            WalkDog(destination+forward*1.9f,3.4f);
            yield return null;
        }
        yield return FadeTo(1,1.15f);
        yield return EnterHouseChapter(true);
    }

    IEnumerator EnterHouseChapter(bool showIntro)
    {
        SetObjective("");
        CurrentScene = 11;
        OpeningCheckpoint = "theHouse";
        Vector3 forward = EstateForward;
        Vector3 playerEntry = RouteGround(EstateArrival);
        leftGate.localRotation = Quaternion.Euler(0, 98, 0);
        rightGate.localRotation = Quaternion.Euler(0, -98, 0);
        if (!showIntro && resumeState?.checkpoint=="theHouse" && resumeState.hasPlayerPosition)
        {
            playerEntry=existingPlayer.position-Vector3.up*PlayerFeetOffset;
            forward=existingPlayer.forward;
        }
        if (estateFrontDoor != null && !showIntro && resumeState?.checkpoint == "theHouse" &&
            (resumeState.estateDoorOpened || PlayerHasEnteredEstate(playerEntry)))
            SetEstateDoorOpen();
        TeleportPlayer(playerEntry, forward);
        PlaceFriends(11, playerEntry - forward * 1.6f);
        dog.SetPositionAndRotation(RouteGround(playerEntry + forward * 1.8f), Quaternion.LookRotation(forward));
        dog.gameObject.SetActive(true);
        WalkDog(dog.position, 0);
        cinematicCamera = false;
        storyCamera.enabled = false;
        gameCamera.enabled = true;
        if (showIntro) yield return ShowChapterIntro(3);
        yield return FadeTo(0,.95f);
        SetPlayerControl(true);
        SetObjective(estateDoorOpened ? "Enter the house." : "Approach the house.");
        if (estateDoorOpened && PlayerHasEnteredEstate(playerEntry)) SetObjective("");
        Vector3 frontPath=estateTrail[3]+EstateForward*.55f;
        Vector3 previousPlayerPosition = existingPlayer.position;
        while (IsPlaying)
        {
            if (currentObjective.Length > 0)
            {
                Vector3 dogTarget = estateFrontDoor != null
                    ? estateEntrance + EstateForward * (estateDoorOpened ? 1.85f : -2.2f) : frontPath;
                LeadDogAlong(estateTrail[2], dogTarget, previousPlayerPosition);
                if (estateFrontDoor != null)
                {
                    if (!estateDoorOpened)
                    {
                        bool atDoor = CanOpenEstateDoor();
                        string next = atDoor ? "Press E to open the front door." : "Approach the house.";
                        if (next != currentObjective) SetObjective(next);
                        if (atDoor && Input.GetKeyDown(KeyCode.E))
                        {
                            yield return OpenEstateFrontDoor();
                            SetObjective("Enter the house.");
                        }
                    }
                    else if (PlayerHasEnteredEstate(existingPlayer.position - Vector3.up * PlayerFeetOffset))
                    {
                        WalkDog(dog.position, 0);
                        SetObjective("");
                    }
                }
                else if (HorizontalDistance(existingPlayer.position, frontPath) < 1.2f)
                {
                    WalkDog(dog.position, 0);
                    SetObjective("");
                }
            }
            previousPlayerPosition = existingPlayer.position;
            FollowFriendsNearPlayer();
            yield return null;
        }
    }

    void CleanupChapterTwo()
    {
        RestoreOfferingHand();
        dogOfferPrompt=null;
        dog=null; dogHead=null; dogLegs=null; dogAudio=null; dogVisual=null; dogPoses=null; rangerVisual=null;
        dogMoving=dogBarking=dogSniffing=dogRearView=false;
        dogWalkUntil = dogStride = dogBob = 0;
        cabinFlashlight = null;
        cabinFlashlightArtwork = null;
        flashlightCollected = false;
        trackingCabin=null; rangerBody=null; rangerBlood=null; backDoor=null; gardenGate=null; estateGate=null;
        leftGate=null; rightGate=null; trailLook=null;
        rearDoorOpened=gardenGateOpened=false;
        rangerDisappeared=rangerDisappearanceDiscussed=false;
        gatePullActive=false;
        estateFrontDoor = null;
        estateDoorOpened = false;
        if(rangerBloodMesh!=null) Destroy(rangerBloodMesh);
        rangerBloodMesh=null;
        if(cabinDoorwayMesh!=null) Destroy(cabinDoorwayMesh);
        cabinDoorwayMesh=null;
    }
}
