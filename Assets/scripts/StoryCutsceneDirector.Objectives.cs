using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class StoryCutsceneDirector
{
    string currentObjective = "";
    RectTransform objectivePanel;
    TMP_Text objectiveText;
    CanvasGroup objectiveGroup;
    float objectiveAge;
    bool objectiveHandoffPending;

    void BuildObjectiveUI()
    {
        objectivePanel = UIRect("Objective notification", canvas.transform, Vector2.one, Vector2.one);
        objectivePanel.pivot = Vector2.one;
        objectivePanel.sizeDelta = new Vector2(460, 136);
        objectivePanel.anchoredPosition = new Vector2(-32, -32);
        var background = objectivePanel.gameObject.AddComponent<Image>();
        background.color = new Color(.015f, .02f, .03f, .93f); background.raycastTarget = false;
        objectiveGroup = objectivePanel.gameObject.AddComponent<CanvasGroup>();
        objectiveGroup.blocksRaycasts = false; objectiveGroup.interactable = false;
        var icon = UIRect("Exclamation", objectivePanel, new Vector2(.025f,.24f),new Vector2(.14f,.8f))
            .gameObject.AddComponent<TextMeshProUGUI>();
        icon.text = "!"; icon.font = subtitle.font; icon.fontSize = 52;
        icon.alignment = TextAlignmentOptions.Center; icon.color = new Color(.92f,.73f,.39f); icon.raycastTarget = false;
        var title = UIRect("Objective heading", objectivePanel,new Vector2(.18f,.70f),new Vector2(.96f,.92f))
            .gameObject.AddComponent<TextMeshProUGUI>();
        title.text = "OBJECTIVE"; title.font = subtitle.font; title.fontSize = 19;
        title.fontStyle = FontStyles.Bold; title.color = icon.color; title.raycastTarget = false;
        objectiveText = UIRect("Objective text",objectivePanel,new Vector2(.18f,.10f),new Vector2(.95f,.68f))
            .gameObject.AddComponent<TextMeshProUGUI>();
        objectiveText.font = subtitle.font; objectiveText.fontSize = 27;
        objectiveText.enableAutoSizing = true; objectiveText.fontSizeMin = 22; objectiveText.fontSizeMax = 27;
        objectiveText.color = subtitle.color; objectiveText.raycastTarget = false;
        objectivePanel.gameObject.SetActive(false);
    }

    void UpdateObjectiveHud()
    {
        if (objectivePanel == null) return;
        // Every handoff to playable first person has a task, including free exploration.
        if (IsFirstPersonControlActive && !HasActiveObjective)
            SetObjective(OpeningCheckpoint == "boarding" ? "Walk to your friends at the back of the bus."
                : OpeningCheckpoint == "lastStop" ? driverSeatFound
                    ? glassesCollected ? "Leave the bus." : "Pick up the driver's glasses. Press E."
                    : "Walk to the front and inspect the driver's seat."
                : "Explore your surroundings.");
        bool visible = IsPlaying && HasActiveObjective && !cinematicCamera &&
            !IsDialogueLinePlaying && !objectiveHandoffPending && !IsScreenFaded && Time.timeScale > 0;
        if (objectivePanel.gameObject.activeSelf != visible) objectivePanel.gameObject.SetActive(visible);
        if (!visible) return;
        objectiveAge += Time.unscaledDeltaTime;
        float progress = Mathf.SmoothStep(0,1,Mathf.Clamp01(objectiveAge/.25f));
        objectiveGroup.alpha = progress;
        objectivePanel.anchoredPosition = new Vector2(-32 + 30*(1-progress), -32);
    }
}
