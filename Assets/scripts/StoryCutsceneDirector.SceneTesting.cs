using UnityEngine;
using UnityEngine.SceneManagement;

public partial class StoryCutsceneDirector
{
    [Header("Temporary scene testing")]
    [Tooltip("4: Chapter 1, 5: Chapter 2, 6: Ranger Station entrance, 7: the ranger and dog, 8: estate gate, 9: Chapter 3. Available in the Editor and Development Builds.")]
    [SerializeField] bool sceneTestKeys = true;
    int sceneTestStart;
    static int pendingSceneTest;
    static string pendingScenePath;
    bool sceneTestReloading;
    static readonly int[] NumberKeyDestinations = { 1, 6, 7, 8, 9, 10 };

    bool CheckSceneTestKeys()
    {
        if (!sceneTestKeys || !(Application.isEditor || Debug.isDebugBuild) ||
            sceneTestReloading || !IsPlaying || Time.timeScale <= 0) return false;
        for (int i = 0; i < NumberKeyDestinations.Length; i++)
            if (Input.GetKeyDown(KeyCode.Alpha4 + i) || Input.GetKeyDown(KeyCode.Keypad4 + i))
            {
                JumpToSceneTest(NumberKeyDestinations[i]);
                return true;
            }
        for (int i = 0; i < 9; i++)
            if (Input.GetKeyDown(KeyCode.F1 + i))
            {
                JumpToSceneTest(i + 1);
                return true;
            }
        return false;
    }

    void JumpToSceneTest(int number)
    {
        if (sceneTestReloading || number < 1 || number > 10) return;
        sceneTestReloading = true;
        pendingSceneTest = number;
        pendingScenePath = gameObject.scene.path;
        SetPlayerControl(false);
        fade.alpha = 1;
        SceneManager.LoadScene(pendingScenePath);
    }

    GameSaveState TakeSceneTestStart()
    {
        if (pendingSceneTest == 0 || pendingScenePath != gameObject.scene.path) return null;
        sceneTestStart = pendingSceneTest;
        pendingSceneTest = 0;
        pendingScenePath = null;
        return new GameSaveState
        {
            sceneName = gameObject.scene.name,
            checkpoint = sceneTestStart switch
            {
                1 => "school",
                2 => "busStop",
                3 or 4 => "seated",
                5 => "lastStop",
                10 => "theHouse",
                _ => "exploring"
            },
            storyScene = sceneTestStart switch { 7 => 7, 8 => 8, 9 => 10, 10 => 11, _ => 5 },
            driverSeatFound = sceneTestStart >= 6,
            glassesCollected = sceneTestStart >= 6
        };
    }
}
