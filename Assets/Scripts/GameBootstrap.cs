using UnityEngine;

public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        // If the loaded scene runs MergEra (detected by the bootstrap component), skip the legacy
        // grid-game managers — they own a different HUD/score that would clash with MergEra's.
        if (Object.FindAnyObjectByType<MergEra.MergEraSceneBootstrap>() != null) return;

        GameObject go = new GameObject("GameManagers");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<SaveManager>();
        go.AddComponent<ScoreManager>();
        go.AddComponent<AudioManager>();
        go.AddComponent<HUDManager>();
    }
}
