using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ItemMapping
{
    [Tooltip("The name of the item for your own organization.")]
    public string itemName;

    [Tooltip("The tag of the 3D world object the player touches (e.g., 'Flashlight').")]
    public string itemTag;

    [Tooltip("The first-person view object (2D or 3D) linked to the camera.")]
    public GameObject firstPersonObject;

    [Tooltip("The actual 3D pickup prefab (if you plan on adding dropping mechanics later).")]
    public GameObject droppedObject;
    [Tooltip("Optional hotbar icon. The actual pickup sprite is used when available.")]
    public Sprite hotbarIcon;
}

public class InventorySystem : MonoBehaviour
{
    [Header("Item Settings")]
    public List<ItemMapping> itemMappings = new List<ItemMapping>();

    // Keeps track of the unlocked first-person objects in the order they were picked up.
    public const int SlotCount = 3;
    private readonly List<(ItemMapping item, Sprite icon)> inventoryOrder = new();

    // Keeps track of the item tags we have already picked up.
    private HashSet<string> processedTags = new HashSet<string>();

    private int currentlyEquippedIndex = -1;
    private readonly HashSet<string> questItems = new HashSet<string>();
    PlayerMovement movement;
    Material heldSpriteMaterial;
    public event Action SlotsChanged;
    public int SelectedSlot => currentlyEquippedIndex;

    public bool TryGetSlot(int slot, out ItemMapping item, out Sprite icon)
    {
        if (slot >= 0 && slot < inventoryOrder.Count)
        {
            (item, icon) = inventoryOrder[slot];
            return true;
        }
        item = null;
        icon = null;
        return false;
    }

    public void AddQuestItem(string id, Sprite icon = null)
    {
        questItems.Add(id);
        // Quest progress and an equippable item are not mutually exclusive.
        // Quest-only items without a hand model remain valid, too.
        if (itemMappings.Exists(mapping => mapping.itemTag == id && mapping.firstPersonObject != null))
            AddItem(id, icon);
    }
    public bool HasQuestItem(string id) { return questItems.Contains(id); }

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        // A beam can be a sibling of its held item and survive SetActive(false).
        foreach (var flashlight in GetComponentsInChildren<Flashlight>(true))
            flashlight.ResetUnequipped();
        // Hide all first-person object visuals initially
        var foreground = Resources.Load<Shader>("PickupForeground");
        if (foreground != null) heldSpriteMaterial = new Material(foreground);
        foreach (var mapping in itemMappings)
        {
            if (mapping.firstPersonObject != null)
            {
                if (heldSpriteMaterial != null)
                    foreach (var sprite in mapping.firstPersonObject.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        sprite.sharedMaterial = heldSpriteMaterial;
                        sprite.sortingOrder = 32000;
                    }
                mapping.firstPersonObject.SetActive(false);
            }
        }
        if (!TryGetComponent<InventoryHotbar>(out _)) gameObject.AddComponent<InventoryHotbar>();
    }

    void OnDestroy()
    {
        if (heldSpriteMaterial != null) Destroy(heldSpriteMaterial);
    }

    void OnEnable()
    {
        if(TryGetSlot(currentlyEquippedIndex,out var held,out _) && held.firstPersonObject!=null)
            held.firstPersonObject.SetActive(true);
    }

    void OnDisable()
    {
        if(TryGetSlot(currentlyEquippedIndex,out var held,out _) && held.firstPersonObject!=null)
            held.firstPersonObject.SetActive(false);
    }

    void Update()
    {
        if (Time.timeScale <= 0 || (movement != null && !movement.isActiveAndEnabled)) return;
        for (int i = 0; i < SlotCount; i++)
        {
            if (!Input.GetKeyDown(KeyCode.Keypad1 + i) && !Input.GetKeyDown(KeyCode.Alpha1 + i)) continue;
            EquipItem(i < inventoryOrder.Count ? i : -1);
            break;
        }
    }

    private void EquipItem(int index)
    {
        if (currentlyEquippedIndex == index) return;

        // Unequip currently equipped item
        if (TryGetSlot(currentlyEquippedIndex, out var previous, out _) && previous.firstPersonObject != null)
        {
            previous.firstPersonObject.GetComponent<Flashlight>()?.PlayUnequipSound();
            previous.firstPersonObject.SetActive(false);
        }

        // Set the new index
        currentlyEquippedIndex = index;

        // Equip the new selected item, or leave hands empty if we passed -1
        if (TryGetSlot(currentlyEquippedIndex, out var selected, out _) && selected.firstPersonObject != null)
        {
            selected.firstPersonObject.SetActive(true);
            selected.firstPersonObject.GetComponent<Flashlight>()?.PlayEquipSound();
        }
        SlotsChanged?.Invoke();
    }

    // Called by the PickUp script when the player touches the 3D item
    public void AddItem(string itemTag, Sprite pickupSprite = null)
    {
        if (processedTags.Contains(itemTag)) return;
        bool itemFound = false;

        foreach (var mapping in itemMappings)
        {
            if (mapping.itemTag == itemTag && mapping.firstPersonObject != null)
            {
                processedTags.Add(itemTag);
                var droppedSprite = mapping.droppedObject != null
                    ? mapping.droppedObject.GetComponentInChildren<PickUp>(true)?.ArtworkSprite ??
                        mapping.droppedObject.GetComponent<SpriteRenderer>()?.sprite : null;
                var heldSprite = mapping.firstPersonObject.GetComponentInChildren<SpriteRenderer>(true)?.sprite;
                inventoryOrder.Add((mapping, pickupSprite ?? mapping.hotbarIcon ?? droppedSprite ?? heldSprite));
                itemFound = true;
                SlotsChanged?.Invoke();
                break; 
            }
        }

        if (!itemFound)
        {
            Debug.LogError($"FAILED: No item mapping with a first-person object for tag '{itemTag}'", this);
        }
    }
}
