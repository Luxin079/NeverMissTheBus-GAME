using System;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ObjectiveHudValidation
{
    const string Request = "Temp/validate-objective-hud";
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static ObjectiveHudValidation() { EditorApplication.delayCall += RequestedRun; }
    static void RequestedRun()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request); Run();
    }
    static void Set(object value,string name,object field) => value.GetType().GetField(name,Flags).SetValue(value,field);
    static T Get<T>(object value,string name) => (T)value.GetType().GetField(name,Flags).GetValue(value);
    static void Call(object value,string method,params object[] args) => value.GetType().GetMethod(method,Flags).Invoke(value,args);
    static void Check(bool value,string message) { if(!value) throw new Exception(message); }

    [MenuItem("Tools/Never Miss The Bus/Validate Objective HUD")]
    public static void Run()
    {
        if(EditorApplication.isPlaying) throw new Exception("Stop Play Mode before validation.");
        var holder=new GameObject("Objective HUD validation"); holder.SetActive(false);
        var player=new GameObject("Objective test player");
        StoryCutsceneDirector story=null;
        float previousTimeScale=Time.timeScale;
        try
        {
            story=holder.AddComponent<StoryCutsceneDirector>();
            Call(story,"BuildUI");
            var canvas=Get<Canvas>(story,"canvas"); canvas.gameObject.SetActive(true);
            var movement=player.AddComponent<PlayerMovement>();
            var look=player.AddComponent<MouseLook>();
            var camera=player.AddComponent<Camera>();
            Set(story,"playerMovement",movement); Set(story,"playerLook",look); Set(story,"gameCamera",camera);
            Set(story,"<IsPlaying>k__BackingField",true); Get<CanvasGroup>(story,"fade").alpha=0;
            var crosshairObject=new GameObject("Crosshair",typeof(RectTransform)); crosshairObject.transform.SetParent(player.transform);
            var crosshair=player.AddComponent<PlayerCrosshair>();
            crosshair.crosshairCanvas=crosshairObject.AddComponent<Canvas>();
            Set(crosshair,"story",story); Set(crosshair,"movement",movement); Set(crosshair,"mouseLook",look);
            Call(crosshair,"LateUpdate"); Check(!crosshair.crosshairCanvas.enabled,"Crosshair visible without an objective");
            Call(story,"SetObjective","Walk to your friends at the back of the bus.");
            Call(story,"UpdateObjectiveHud"); Call(crosshair,"LateUpdate");
            var panel=Get<RectTransform>(story,"objectivePanel");
            Check(panel.gameObject.activeSelf && crosshair.crosshairCanvas.enabled,"Playable objective/crosshair hidden");
            Check(panel.anchorMin==Vector2.one && panel.pivot==Vector2.one,"Objective is not anchored top right");
            Check(!Get<TMP_Text>(story,"subtitle").transform.parent.gameObject.activeSelf,"Objective uses dialogue window");
            Check(panel.Find("Exclamation").GetComponent<TMP_Text>().text=="!","Objective icon missing");
            Set(story,"<IsDialogueLinePlaying>k__BackingField",true);
            Call(story,"UpdateObjectiveHud"); Call(crosshair,"LateUpdate");
            Check(!panel.gameObject.activeSelf && !crosshair.crosshairCanvas.enabled,"HUD/crosshair visible in dialogue");
            Set(story,"<IsDialogueLinePlaying>k__BackingField",false);
            Set(story,"objectiveHandoffPending",true); Call(story,"SetObjective","");
            Call(story,"UpdateObjectiveHud"); Call(crosshair,"LateUpdate");
            Check(!story.HasActiveObjective && !crosshair.crosshairCanvas.enabled,"Objective flashes between dialogue lines");
            Call(story,"SetObjective","Walk to your friends.");
            Set(story,"cinematicCamera",true); Call(crosshair,"LateUpdate");
            Check(!crosshair.crosshairCanvas.enabled,"Crosshair visible in cinematic camera");
            Set(story,"cinematicCamera",false); movement.enabled=false;
            Call(story,"SetObjective","Press Shift to stand up."); Call(story,"UpdateObjectiveHud"); Call(crosshair,"LateUpdate");
            Check(panel.gameObject.activeSelf && !crosshair.crosshairCanvas.enabled,"Seated interaction needs objective without crosshair");
            movement.enabled=true; Time.timeScale=0; Call(story,"UpdateObjectiveHud"); Call(crosshair,"LateUpdate");
            Check(!panel.gameObject.activeSelf && !crosshair.crosshairCanvas.enabled,"HUD visible while paused");
            Time.timeScale=previousTimeScale; Get<CanvasGroup>(story,"fade").alpha=1;
            Call(story,"UpdateObjectiveHud"); Call(crosshair,"LateUpdate");
            Check(!panel.gameObject.activeSelf && !crosshair.crosshairCanvas.enabled,"HUD visible under fade");
            Call(story,"SetObjective",""); Check(!story.HasActiveObjective && !panel.gameObject.activeSelf,"Objective does not clear");
            Directory.CreateDirectory("output");
            File.WriteAllText("output/objective-hud-validation.txt","PASS: top-right objective and ! icon; separate dialogue panel; crosshair requires objective and first-person control; hidden during dialogue, cutscene, pause and fade; seated Shift prompt; clearing objective.\n");
            Debug.Log("OBJECTIVE_HUD_VALIDATION: PASS");
        }
        catch(Exception error)
        {
            Directory.CreateDirectory("output"); File.WriteAllText("output/objective-hud-validation.txt",error.ToString()); Debug.LogException(error);
        }
        finally
        {
            Time.timeScale=previousTimeScale;
            if(story!=null) Set(story,"<IsPlaying>k__BackingField",false);
            UnityEngine.Object.DestroyImmediate(holder); UnityEngine.Object.DestroyImmediate(player);
        }
    }
}
