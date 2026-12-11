// KinfolkBootstrap.cs
// ------------------------------------------------------------
// The ONE script you add by hand. Put it on an empty GameObject in a new
// scene and press Play. It creates every game system in the right order:
//
//   1. Settings      (your GameSettings file, or defaults)
//   2. Map           (ground, trees, rocks)
//   3. Systems       (clock, food, resources, buildings, villagers,
//                     records, kingdoms, military)
//   4. Starting town (Chieftain's Hut + king, queen and 15 villagers)
//   5. Camera + input + UI
//
// Adding a new system later? Create it in here, in the right spot.
// ------------------------------------------------------------
using UnityEngine;

public class KinfolkBootstrap : MonoBehaviour
{
    [Tooltip("Optional. Create one with: right-click in Project > Create > Kinfolk > Game Settings. " +
             "If empty, default settings are used.")]
    public GameSettings settings;

    void Awake()
    {
        // ---- 1. Settings ----
        if (settings == null) settings = ScriptableObject.CreateInstance<GameSettings>();
        Game.Settings = settings;

        // Keep this object at the world origin, since the map is built under it.
        transform.position = Vector3.zero;
        transform.rotation = Quaternion.identity;

        // ---- 2 + 3. Systems ----
        // The ORDER matters: FoodSystem must be created before ResourceBank,
        // so that at the end of a season people eat first, and then the
        // bank starts counting the new season's trend.
        GameObject systems = new GameObject("Systems");
        systems.transform.SetParent(transform, false);

        systems.AddComponent<GameClock>();
        systems.AddComponent<FoodSystem>();
        systems.AddComponent<ResourceBank>();
        systems.AddComponent<GridMap>();
        systems.AddComponent<BuildingManager>();
        systems.AddComponent<VillagerManager>();
        systems.AddComponent<HallOfRecords>();     // before anyone spawns, so it records everyone
        systems.AddComponent<KingdomManager>();    // the other kingdoms + diplomacy
        systems.AddComponent<MilitaryManager>();   // army, battles, spies
        systems.AddComponent<SeasonVisuals>();

        // ---- 4. Starting town ----
        BuildingDef hutDef = settings.GetDef(BuildingType.ChieftainsHut);
        Vector2Int hutCell = GridMap.Instance.FootprintOriginFromPoint(Vector3.zero, hutDef.size);
        Building hut = BuildingManager.Instance.Place(hutDef, hutCell, startComplete: true);
        VillagerManager.Instance.SpawnStartingPeople(hut.DoorPosition + new Vector3(0f, 0f, -2f));

        // ---- 5. Camera, input, UI ----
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
        ui.AddComponent<TabWindowUI>();   // Kingdom / People / Diplomacy / Military / Records
        ui.AddComponent<BattleUI>();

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

        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.farClipPlane = 500f;

        BirdsEyeCamera birdsEye = cam.GetComponent<BirdsEyeCamera>();
        if (birdsEye == null) birdsEye = cam.gameObject.AddComponent<BirdsEyeCamera>();
        birdsEye.mapHalfSize = GridMap.Instance.HalfSize;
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
}
