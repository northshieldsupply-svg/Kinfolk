// KinfolkBootstrap.cs
// ------------------------------------------------------------
// The ONE script that starts the game (AutoStart adds it for you).
// It creates every game system in the right order:
//
//   1. Settings      (your GameSettings file, or defaults)
//   2. Map           (ground, trees, rocks) from a seed
//   3. Systems       (clock, food, resources, buildings, villagers,
//                     families, happiness, records, kingdoms, military,
//                     politics, technology, disasters, trade, sound...)
//   4. Starting town (Chieftain's Hut + king, queen and 15 villagers)
//      OR a loaded saved game
//   5. Rival villages on the map, fog of war, weather
//   6. Camera + input + UI
//
// Adding a new system later? Create it in here, in the right spot.
// ------------------------------------------------------------
using System.Collections;
using UnityEngine;

public class KinfolkBootstrap : MonoBehaviour
{
    [Tooltip("Optional. Create one with: right-click in Project > Create > Kinfolk > Game Settings. " +
             "If empty, default settings are used.")]
    public GameSettings settings;

    void Awake()
    {
        SaveData loading = SaveSystem.Pending;
        SaveSystem.Pending = null;
        Time.timeScale = 1f;
        Settings.Apply();

        // ---- 1. Settings ----
        if (settings == null) settings = ScriptableObject.CreateInstance<GameSettings>();
        settings.EnsureAllBuildings();
        Game.Settings = settings;
        if (loading == null) ReignStats.Current = new ReignStats();

        transform.position = Vector3.zero;
        transform.rotation = Quaternion.identity;

        // ---- 2 + 3. Systems ----
        // The ORDER matters: systems that react to the end of a season run
        // in the order they're added. Food is eaten first, then the bank
        // starts counting the new season, then everything else.
        GameObject systems = new GameObject("Systems");
        systems.transform.SetParent(transform, false);

        if (loading != null) GridMap.PendingSeed = loading.seed;

        systems.AddComponent<GameClock>();
        systems.AddComponent<FoodSystem>();
        systems.AddComponent<ResourceBank>();
        systems.AddComponent<GridMap>();
        systems.AddComponent<BuildingManager>();
        systems.AddComponent<VillagerManager>();
        systems.AddComponent<FamilyManager>();
        systems.AddComponent<HallOfRecords>();     // before anyone spawns, so it records everyone
        systems.AddComponent<KingdomManager>();    // the other kingdoms + diplomacy
        systems.AddComponent<MilitaryManager>();   // army, battles, duels, spies
        systems.AddComponent<SuccessionManager>();
        systems.AddComponent<TechManager>();
        systems.AddComponent<DisasterManager>();
        systems.AddComponent<HappinessManager>();  // after food + disasters, so it sees this season's results
        systems.AddComponent<PoliticsManager>();   // council and coups
        systems.AddComponent<TradeManager>();
        systems.AddComponent<GameOverManager>();
        systems.AddComponent<AchievementManager>();
        systems.AddComponent<SeasonVisuals>();
        systems.AddComponent<WeatherSystem>();
        systems.AddComponent<SoundManager>();
        systems.AddComponent<RivalMap>();
        systems.AddComponent<FogOfWar>();
        systems.AddComponent<AutoSaver>();

        // ---- 4. Starting town, or the saved game ----
        if (loading != null)
        {
            SaveSystem.Apply(loading);
        }
        else
        {
            BuildingDef hutDef = settings.GetDef(BuildingType.ChieftainsHut);
            Vector2Int hutCell = GridMap.Instance.FootprintOriginFromPoint(Vector3.zero, hutDef.size);
            Building hut = BuildingManager.Instance.Place(hutDef, hutCell, startComplete: true);
            VillagerManager.Instance.SpawnStartingPeople(hut.DoorPosition + new Vector3(0f, 0f, -2f));
        }

        // ---- 5. Rival villages and fog ----
        RivalMap.Instance.Build();
        FogOfWar.Instance.Build(loading != null ? loading.explored : null);
        foreach (var k in KingdomManager.Instance.Kingdoms)
            if (k.discovered) { FogOfWar.Instance.RevealAround(k.villagePosition, 7f); RivalMap.Instance.SetVisible(k, true); }

        // ---- 6. Camera, input, UI ----
        SetupCamera();
        CreateLightIfMissing();

        GameObject input = new GameObject("Input");
        input.transform.SetParent(transform, false);
        input.AddComponent<TapTracker>();
        input.AddComponent<SelectionManager>();
        input.AddComponent<BuildingPlacer>();

        GameObject ui = new GameObject("UI");
        ui.transform.SetParent(transform, false);
        ui.AddComponent<TopBarUI>();
        ui.AddComponent<BottomBarUI>();
        ui.AddComponent<InfoPanelUI>();
        ui.AddComponent<AlertsUI>();
        ui.AddComponent<MinimapUI>();
        ui.AddComponent<TabWindowUI>();   // Kingdom / People / Diplomacy / Military / Records
        ui.AddComponent<BattleUI>();
        ui.AddComponent<PopupUI>();
        ui.AddComponent<SettingsUI>();
        ui.AddComponent<TutorialUI>();

        if (loading == null)
            GameEvents.RaiseNotify("Welcome! Tap BUILD to place a Farm, then tap it to assign workers.", GameEvents.News);
    }

    void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            cam = camObj.AddComponent<Camera>();
        }
        if (FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();

        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.farClipPlane = 600f;

        BirdsEyeCamera birdsEye = cam.GetComponent<BirdsEyeCamera>();
        if (birdsEye == null) birdsEye = cam.gameObject.AddComponent<BirdsEyeCamera>();
        birdsEye.mapHalfSize = GridMap.Instance.HalfSize;
        birdsEye.maxDistance = Mathf.Max(birdsEye.maxDistance, 110f);
        birdsEye.LookAt(Vector3.zero);
    }

    void CreateLightIfMissing()
    {
        if (FindFirstObjectByType<Light>() != null) return;
        GameObject lightObj = new GameObject("Sun");
        Light sun = lightObj.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.1f;
        sun.shadows = LightShadows.Soft;
        lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    // ---------- New game / load: throw everything away and start again ----------

    public static void Restart(SaveData load)
    {
        var helper = new GameObject("KinfolkRestarter").AddComponent<Restarter>();
        helper.Begin(load);
    }

    class Restarter : MonoBehaviour
    {
        public void Begin(SaveData load) => StartCoroutine(Run(load));

        IEnumerator Run(SaveData load)
        {
            var old = FindAnyObjectByType<KinfolkBootstrap>();
            if (old != null) Destroy(old.gameObject);
            Time.timeScale = 1f;
            yield return null; // let Unity finish destroying the old game
            SaveSystem.Pending = load;
            new GameObject("Game").AddComponent<KinfolkBootstrap>();
            Destroy(gameObject);
        }
    }
}

// Saves automatically at the start of every spring.
public class AutoSaver : MonoBehaviour
{
    void Awake() => GameEvents.SeasonChanged += OnSeason;
    void OnDestroy() => GameEvents.SeasonChanged -= OnSeason;
    void OnSeason(Season s, int year)
    {
        if (s == Season.Spring && GameOverManager.Instance != null && !GameOverManager.Instance.IsOver) SaveSystem.SaveGame(auto: true);
    }
}
