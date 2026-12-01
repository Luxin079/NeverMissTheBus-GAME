using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerAnimations : MonoBehaviour
{
    [Header("Sprite Renderer")]
    [SerializeField] private SpriteRenderer animationSpriteRenderer; // Gewijzigd van Image

    [Header("Pickup Animation")]
    [SerializeField] private Sprite[] pickupFrames;
    [SerializeField] private float pickupFrameTime = 0.06f;

    private Coroutine currentAnimation;
    private Material foregroundMaterial;
    private Material originalMaterial;
    private InventorySystem inventory;
    private readonly List<Renderer> hiddenRenderers = new();
    private readonly List<Graphic> hiddenGraphics = new();

    private void Awake()
    {
        inventory = GetComponentInParent<InventorySystem>(true);
        if (animationSpriteRenderer != null)
        {
            originalMaterial = animationSpriteRenderer.sharedMaterial;
            var shader = Resources.Load<Shader>("PickupForeground");
            if (shader != null)
            {
                foregroundMaterial = new Material(shader);
                animationSpriteRenderer.sharedMaterial = foregroundMaterial;
                animationSpriteRenderer.sortingOrder = 32767;
            }
            animationSpriteRenderer.enabled = false;
        }
    }

    private void OnDisable()
    {
        CancelPickupAnimation();
    }

    private void OnDestroy()
    {
        if (animationSpriteRenderer != null && foregroundMaterial != null)
            animationSpriteRenderer.sharedMaterial = originalMaterial;
        if (foregroundMaterial != null) Destroy(foregroundMaterial);
    }

    public void PlayPickupAnimation()
    {
        if (animationSpriteRenderer == null || pickupFrames == null || pickupFrames.Length == 0)
        {
            Debug.LogWarning("Assign a SpriteRenderer and pickup frames to PlayerAnimations.", this);
            return;
        }
        if (!isActiveAndEnabled) return;
        CancelPickupAnimation();
        if (inventory != null) inventory.SlotsChanged += HideHeldArtwork;
        HideHeldArtwork();

        currentAnimation = StartCoroutine(PlayAnimation(pickupFrames, pickupFrameTime));
    }

    private IEnumerator PlayAnimation(Sprite[] frames, float frameTime)
    {
        animationSpriteRenderer.enabled = true;

        foreach (Sprite frame in frames)
        {
            animationSpriteRenderer.sprite = frame;
            yield return new WaitForSecondsRealtime(Mathf.Max(.01f, frameTime));
        }

        currentAnimation = null;
        FinishPickupAnimation();
    }

    private void CancelPickupAnimation()
    {
        if (currentAnimation != null) StopCoroutine(currentAnimation);
        currentAnimation = null;
        FinishPickupAnimation();
    }

    private void FinishPickupAnimation()
    {
        if (animationSpriteRenderer != null) animationSpriteRenderer.enabled = false;
        if (inventory != null) inventory.SlotsChanged -= HideHeldArtwork;
        RestoreHeldArtwork();
    }

    private void HideHeldArtwork()
    {
        RestoreHeldArtwork();
        if (inventory == null || !inventory.TryGetSlot(inventory.SelectedSlot, out var item, out _) ||
            item.firstPersonObject == null) return;

        // Hide the artwork without unequipping the item or turning off its light.
        foreach (var renderer in item.firstPersonObject.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == animationSpriteRenderer || renderer.forceRenderingOff) continue;
            renderer.forceRenderingOff = true;
            hiddenRenderers.Add(renderer);
        }
        foreach (var graphic in item.firstPersonObject.GetComponentsInChildren<Graphic>(true))
        {
            if (!graphic.enabled) continue;
            graphic.enabled = false;
            hiddenGraphics.Add(graphic);
        }
    }

    private void RestoreHeldArtwork()
    {
        foreach (var renderer in hiddenRenderers)
            if (renderer != null) renderer.forceRenderingOff = false;
        foreach (var graphic in hiddenGraphics)
            if (graphic != null) graphic.enabled = true;
        hiddenRenderers.Clear();
        hiddenGraphics.Clear();
    }
}
