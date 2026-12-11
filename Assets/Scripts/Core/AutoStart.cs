// AutoStart.cs
// ------------------------------------------------------------
// Makes the game start in ANY scene: when you press Play, if there is
// no KinfolkBootstrap in the scene yet, this creates one for you.
// So you can open the project and press Play without setting anything up.
// ------------------------------------------------------------
using UnityEngine;

public static class AutoStart
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartGame()
    {
        if (Object.FindAnyObjectByType<KinfolkBootstrap>() != null) return;
        new GameObject("Game").AddComponent<KinfolkBootstrap>();
    }
}
