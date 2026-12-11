// Game.cs
// ------------------------------------------------------------
// A tiny shortcut so any script can reach the settings file:
//     Game.Settings.walkSpeed
// KinfolkBootstrap fills this in when the game starts.
//
// Each big system (GameClock, ResourceBank, GridMap, BuildingManager,
// VillagerManager ...) also has its own "Instance" shortcut, e.g.
//     ResourceBank.Instance.Add(ResourceType.Wood, 5);
// ------------------------------------------------------------
public static class Game
{
    public static GameSettings Settings;
}
