using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class InventoryHotbar : MonoBehaviour
{
    static readonly Color graphite = new Color32(27,31,36,220);
    static readonly Color occupied = new Color32(49,54,59,242);
    static readonly Color steel = new Color32(145,172,187,255);
    readonly Image[] frames = new Image[InventorySystem.SlotCount];
    readonly Image[] faces = new Image[InventorySystem.SlotCount];
    readonly Image[] icons = new Image[InventorySystem.SlotCount];
    readonly TMP_Text[] numbers = new TMP_Text[InventorySystem.SlotCount];
    readonly TMP_Text[] fallbackNames = new TMP_Text[InventorySystem.SlotCount];
    InventorySystem inventory;
    StoryCutsceneDirector story;
    PlayerMovement movement;
    Canvas canvas;
    TMP_Text selectedName;

    void Awake()
    {
        inventory = GetComponent<InventorySystem>();
        movement = GetComponent<PlayerMovement>();
        story = FindFirstObjectByType<StoryCutsceneDirector>();
        var root = new GameObject("Inventory hotbar", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 270;
        canvas.enabled = false;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .35f;
        var row = Rect("Slots", root.transform, new Vector2(.5f, 0), new Vector2(0, 61), new Vector2(212, 66));
        selectedName = Label("Equipped item", row, new Vector2(0, 53), new Vector2(290, 28), 18);
        for (int i=0; i<frames.Length; i++)
        {
            var cell = Rect("Slot " + (i+1), row, Vector2.one*.5f, new Vector2((i-(frames.Length-1)*.5f)*70,0), new Vector2(64,64));
            var shade = Fill("Slot shadow",cell,new Vector2(2,-3),new Vector2(64,64),new Color32(7,9,12,185));
            shade.raycastTarget = false;
            frames[i] = Fill("Bevel", cell, Vector2.zero, new Vector2(64,64), new Color32(78,85,91,205));
            faces[i] = Fill("Graphite", cell, new Vector2(0,0), new Vector2(60,59), graphite);
            Fill("Lower edge", cell, new Vector2(0,-29), new Vector2(60,3), new Color32(8,10,13,190));
            icons[i] = Fill("Item sprite", cell, new Vector2(3,-3), new Vector2(48,43), Color.white);
            icons[i].preserveAspect = true;
            numbers[i] = Label("Key", cell, new Vector2(-20,20), new Vector2(18,18), 14);
            numbers[i].text = (i+1).ToString();
            fallbackNames[i] = Label("Item name", cell, Vector2.zero, new Vector2(52,32), 12);
        }
        inventory.SlotsChanged += Refresh;
        Refresh();
    }

    void LateUpdate()
    {
        canvas.enabled = inventory.isActiveAndEnabled && Time.timeScale > 0 &&
            (story != null && story.IsPlaying ? story.IsFirstPersonControlActive :
                movement == null || movement.isActiveAndEnabled);
    }

    void OnDestroy()
    {
        if (inventory != null) inventory.SlotsChanged -= Refresh;
    }

    void Refresh()
    {
        selectedName.text = "";
        for (int i=0; i<frames.Length; i++)
        {
            bool found = inventory.TryGetSlot(i, out var item, out var sprite);
            bool selected = i == inventory.SelectedSlot;
            frames[i].color = selected ? steel : new Color32(78,85,91,205);
            faces[i].color = found ? occupied : graphite;
            numbers[i].color = selected ? Color.white : new Color32(151,159,166,255);
            icons[i].sprite = sprite;
            icons[i].enabled = sprite != null;
            string label = found ? ObjectNames(item) : "";
            fallbackNames[i].text = sprite == null ? label : "";
            if (selected) selectedName.text = label;
        }
    }

    static string ObjectNames(ItemMapping item) => item.itemTag == "BrokenGlasses" ? "Broken glasses" :
        item.itemTag == "flashlight" ? "Flashlight" : item.itemName;

    static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    static Image Fill(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        var image = Rect(name,parent,Vector2.one*.5f,position,size).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static TMP_Text Label(string name, Transform parent, Vector2 position, Vector2 size, float fontSize)
    {
        var label = Rect(name,parent,Vector2.one*.5f,position,size).gameObject.AddComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = fontSize;
        label.color = new Color32(207,213,218,255);
        label.raycastTarget = false;
        return label;
    }
}
