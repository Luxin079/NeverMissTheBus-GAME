using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 3.0f;
    public float sprintSpeed = 6.0f;
    public float crouchSpeed = 1.5f;
    public float gravity = -9.81f;
    public float jumpHeight = 1.2f;

    [Header("Crouch")]
    [Tooltip("Fraction of the scene-authored CharacterController height while crouching. Standing dimensions and camera position come directly from the scene.")]
    [Range(.4f, .9f)] public float crouchFraction = .65f;

    [Header("Ground Detection")]
    public Transform groundCheck;
    public float groundDistance = 0.4f;
    public LayerMask groundMask;
    [Min(1f)] public float fallRecoveryDistance = 2.5f;

    [Header("Audio Settings")]
    public AudioClip movementSound;
    public AudioClip jumpSound;
    public AudioClip landSound;

    [Tooltip("Reset the stride this many seconds after stopping.")]
    public float soundCutoffDelay = 0.1f;

    private CharacterController controller;
    private Transform viewTransform;
    private float standingHeight, standingStepOffset, crouchCameraOffset;
    private Vector3 standingCenter, standingCameraLocal;
    private Vector3 velocity;
    private bool isGrounded;
    private bool wasGrounded;
    private float inactiveTimer = 0f;
    private float strideDistance;
    private int footstep;
    private AudioSource footsteps;
    private AudioClip[] pavedSteps;
    private readonly AudioClip[,] winterSteps = new AudioClip[4,3];
    private readonly RaycastHit[] surfaceHits = new RaycastHit[10];
    private Vector3 lastSafePosition;
    private bool hasSafePosition;
    private Coroutine landing;
    public bool IsCrouching => isActiveAndEnabled && Input.GetKey(KeyCode.C);
    public bool IsSprinting => isActiveAndEnabled && !IsCrouching && Input.GetKey(KeyCode.LeftShift);
    public float CurrentMoveSpeed => IsCrouching ? crouchSpeed : IsSprinting ? sprintSpeed : walkSpeed;
    internal System.Func<Vector3, Vector3, Vector3> LimitHorizontalStep { get; set; }

    // Cutscene teleports must not carry a stored falling velocity into gameplay.
    public void ResetMotion()
    {
        StopLanding();
        velocity = Vector3.zero;
        inactiveTimer = 0f;
        strideDistance = 0;
        if(footsteps!=null) footsteps.Stop();
        lastSafePosition = transform.position;
        hasSafePosition = true;
    }

    public void SuspendInput()
    {
        if (!isActiveAndEnabled) return;
        bool airborne = controller.enabled && (!controller.isGrounded || velocity.y > 0);
        enabled = false;
        if (airborne) landing = StartCoroutine(FinishLanding());
    }

    void OnEnable() => StopLanding();

    void StopLanding()
    {
        if (landing == null) return;
        StopCoroutine(landing);
        landing = null;
    }

    IEnumerator FinishLanding()
    {
        // Dialogue disables Update, but a jump already in progress still has to land.
        while (true)
        {
            yield return null;
            if (!controller.enabled) break;
            if (Time.deltaTime <= 0) continue;
            if ((MoveVertically() & CollisionFlags.Below) != 0)
            {
                velocity.y = -2f;
                break;
            }
            if (hasSafePosition && transform.position.y < lastSafePosition.y - fallRecoveryDistance)
            {
                landing = null;
                RecoverFromFall();
                yield break;
            }
        }
        landing = null;
    }

    void OnDisable()
    {
        inactiveTimer = 0f;
        strideDistance = 0;
        if(footsteps!=null) footsteps.Stop();
        if (controller != null)
        {
            controller.height = standingHeight;
            controller.center = standingCenter;
            controller.stepOffset = standingStepOffset;
        }
        if (viewTransform != null && crouchCameraOffset > 0)
        {
            Vector3 local = viewTransform.localPosition;
            local.y = standingCameraLocal.y;
            viewTransform.localPosition = local;
            crouchCameraOffset = 0;
        }
    }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        standingHeight = controller.height;
        standingCenter = controller.center;
        standingStepOffset = controller.stepOffset;
        var look = GetComponentInChildren<MouseLook>(true);
        viewTransform = look != null ? look.transform : null;
        if (viewTransform != null) standingCameraLocal = viewTransform.localPosition;
        footsteps=gameObject.AddComponent<AudioSource>();
        footsteps.spatialBlend=.14f;
        footsteps.dopplerLevel=0;
        footsteps.playOnAwake=false;
        var winter=Resources.Load<WinterForestPalette>("WinterForestPalette");
        pavedSteps=winter!=null ? winter.pavedSteps : null;
    }

    void OnDestroy()
    {
        foreach(var clip in winterSteps)
            if(clip!=null) Destroy(clip);
    }

    void ApplyBodyDimensions(bool crouched)
    {
        if (controller == null) return;
        controller.height = crouched ? Mathf.Max(standingHeight * crouchFraction, controller.radius * 2) : standingHeight;
        // Lower the top while crouching without moving the feet through the floor.
        controller.center = standingCenter + Vector3.up * ((controller.height - standingHeight) * .5f);
        controller.stepOffset = Mathf.Min(standingStepOffset, controller.height * .5f);
    }

    void SetViewHeight(bool crouched, bool instant)
    {
        if (viewTransform == null) return;
        float targetOffset = crouched ? standingHeight - controller.height : 0;
        if (targetOffset == 0 && crouchCameraOffset == 0) return;
        crouchCameraOffset = instant ? targetOffset : Mathf.MoveTowards(crouchCameraOffset, targetOffset, 3f * Time.deltaTime);
        Vector3 local = viewTransform.localPosition;
        local.y = standingCameraLocal.y - crouchCameraOffset;
        viewTransform.localPosition = local;
    }

    private bool CheckGround()
    {
        if (controller.isGrounded) return true;
        float scale = Mathf.Abs(transform.lossyScale.y);
        Vector3 feet = transform.TransformPoint(controller.center) - Vector3.up * controller.height * scale * .5f;
        float radius = Mathf.Max(.05f, controller.radius * Mathf.Min(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z)) * .8f);
        float reach = .12f + Mathf.Min(groundDistance, .22f);
        RaycastHit[] hits = Physics.SphereCastAll(feet + Vector3.up * .12f, radius, Vector3.down,
            reach, ~0, QueryTriggerInteraction.Ignore);
        foreach (var hit in hits)
            if (hit.collider != null && !hit.transform.IsChildOf(transform) && hit.normal.y > .55f)
                return true;
        return false;
    }

    void Update()
    {
        if (Time.timeScale<=0) return;
        wasGrounded = isGrounded;
        isGrounded = CheckGround();
        if (isGrounded)
        {
            lastSafePosition = transform.position;
            hasSafePosition = true;
        }
        else if (hasSafePosition && transform.position.y < lastSafePosition.y - fallRecoveryDistance)
        {
            RecoverFromFall();
            isGrounded = CheckGround();
        }

        if (isGrounded && !wasGrounded && velocity.y < -2.8f && landSound != null)
        {
            footsteps.pitch=1;
            footsteps.PlayOneShot(landSound,Mathf.Lerp(.25f,.62f,-velocity.y/9));
        }

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        float currentSpeed = walkSpeed;

        if (Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.C))
        {
            currentSpeed = sprintSpeed;
        }

        ApplyBodyDimensions(IsCrouching);

        SetViewHeight(Input.GetKey(KeyCode.C), false);

        if (Input.GetKey(KeyCode.C)) currentSpeed = crouchSpeed;

        Vector3 move = Vector3.ClampMagnitude(transform.right*x+transform.forward*z,1);
        Vector3 step = move * currentSpeed * Time.deltaTime;
        if (LimitHorizontalStep != null) step = LimitHorizontalStep(transform.position, step);
        controller.Move(step);

        Vector3 horizontalVelocity = Vector3.ProjectOnPlane(controller.velocity, Vector3.up);
        UpdateFootsteps(isGrounded && move.sqrMagnitude>.01f ? horizontalVelocity.magnitude : 0);

        if (Input.GetButtonDown("Jump") && isGrounded && !Input.GetKey(KeyCode.C))
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            SoundManager.Instance?.PlayOneShot(jumpSound);
        }

        MoveVertically();
    }

    CollisionFlags MoveVertically()
    {
        velocity.y = Mathf.Max(velocity.y + gravity * Time.deltaTime, -30f);
        CollisionFlags contacts = controller.Move(velocity * Time.deltaTime);
        if ((contacts & CollisionFlags.Above) != 0 && velocity.y > 0) velocity.y = 0;
        return contacts;
    }

    void RecoverFromFall()
    {
        controller.enabled = false;
        transform.position = lastSafePosition + Vector3.up * .08f;
        controller.enabled = true;
        ResetMotion();
    }

    void UpdateFootsteps(float actualSpeed)
    {
        if(actualSpeed<.08f)
        {
            inactiveTimer+=Time.deltaTime;
            if(inactiveTimer>=soundCutoffDelay) strideDistance=0;
            return;
        }
        inactiveTimer=0;
        strideDistance+=actualSpeed*Time.deltaTime;
        float stride=IsCrouching ? .72f : IsSprinting ? 1.45f : .94f;
        if(strideDistance<stride) return;
        strideDistance%=stride;
        var surface=GroundSound();
        int variation=(footstep++)%3;
        AudioClip clip=null;
        if(surface==WinterSoundDesign.Surface.Stone)
        {
            if(pavedSteps!=null && pavedSteps.Length>0) clip=pavedSteps[variation%pavedSteps.Length];
            if(clip==null && movementSound!=null && movementSound.length<.55f) clip=movementSound;
        }
        if(clip==null)
        {
            int index=(int)surface;
            if(winterSteps[index,variation]==null) winterSteps[index,variation]=WinterSoundDesign.Footstep(surface,variation);
            clip=winterSteps[index,variation];
        }
        footsteps.pitch=Random.Range(.94f,1.07f);
        footsteps.PlayOneShot(clip,IsCrouching ? .24f : IsSprinting ? .56f : .42f);
    }

    WinterSoundDesign.Surface GroundSound()
    {
        Vector3 origin=controller.bounds.center;
        int count=Physics.RaycastNonAlloc(origin,Vector3.down,surfaceHits,controller.bounds.extents.y+.34f,
            ~0,QueryTriggerInteraction.Ignore);
        float distance=float.PositiveInfinity;
        Collider nearest=null;
        Vector3 point=origin;
        for(int i=0;i<count;i++)
        {
            var hit=surfaceHits[i];
            if(hit.transform.IsChildOf(transform) || hit.normal.y<.55f || hit.distance>=distance) continue;
            nearest=hit.collider;
            distance=hit.distance;
            point=hit.point;
        }
        if(nearest is TerrainCollider terrain)
        {
            var data=terrain.terrainData;
            Vector3 local=point-terrain.transform.position;
            int x=Mathf.Clamp(Mathf.RoundToInt(local.x/data.size.x*(data.alphamapWidth-1)),0,data.alphamapWidth-1);
            int z=Mathf.Clamp(Mathf.RoundToInt(local.z/data.size.z*(data.alphamapHeight-1)),0,data.alphamapHeight-1);
            var weights=data.GetAlphamaps(x,z,1,1);
            return weights.GetLength(2)>1 && weights[0,0,1]>.55f ?
                WinterSoundDesign.Surface.Gravel : WinterSoundDesign.Surface.Snow;
        }
        if(nearest!=null && (nearest.name.Contains("Cabin") || nearest.name.Contains("interior") ||
            nearest.name.Contains("Deck") || nearest.name.Contains("Timber"))) return WinterSoundDesign.Surface.Wood;
        return WinterSoundDesign.Surface.Stone;
    }
}
