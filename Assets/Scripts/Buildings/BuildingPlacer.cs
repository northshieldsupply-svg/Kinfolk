// BuildingPlacer.cs
// ------------------------------------------------------------
// Placing a new building, after picking it in the Build menu.
//
//   Phone: tap where you want it (a green/red outline appears),
//          then tap the same spot again OR press "Place".
//   PC:    the outline follows the mouse; click to place.
//
//   Green = OK, red = blocked (another building / map edge) or too expensive.
//   "Cancel" leaves build mode.
// ------------------------------------------------------------
using UnityEngine;
using UnityEngine.InputSystem;

public class BuildingPlacer : MonoBehaviour
{
    public static BuildingPlacer Instance { get; private set; }

    public bool IsPlacing => current != null;

    BuildingDef current;
    Vector2Int cell;
    bool hasSpot;          // has the player chosen a spot yet?
    GameObject ghost;
    Renderer ghostRenderer;

    static readonly Plane Ground = new Plane(Vector3.up, Vector3.zero);

    void Awake() => Instance = this;

    public void Begin(BuildingDef def)
    {
        Cancel();
        current = def;
        hasSpot = false;
        SelectionManager.Instance.ClearSelection();

        // The "ghost" is a flat slab showing the footprint.
        ghost = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ghost.name = "PlacementGhost";
        Destroy(ghost.GetComponent<Collider>());
        ghost.transform.localScale = new Vector3(def.size, 0.25f, def.size);
        ghostRenderer = ghost.GetComponent<Renderer>();
        ghost.SetActive(false);
    }

    public void Cancel()
    {
        current = null;
        if (ghost != null) Destroy(ghost);
        ghost = null;
    }

    void Update()
    {
        if (!IsPlacing) return;

        // PC: follow the mouse when no finger is down.
        bool mouseHover = Mouse.current != null && PointerInput.TouchCount == 0 &&
                          !UIBlocker.IsOverUI(Mouse.current.position.ReadValue());
        if (mouseHover && TryGetCell(Mouse.current.position.ReadValue(), out Vector2Int hoverCell))
            SetSpot(hoverCell);

        if (TapTracker.TapThisFrame && TryGetCell(TapTracker.TapPosition, out Vector2Int tapCell))
        {
            // Tapping the spot that's already chosen = place it.
            if (hasSpot && tapCell == cell) TryPlace();
            else SetSpot(tapCell);
        }

        // Keyboard shortcut for PC: Escape cancels.
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Cancel();
    }

    bool TryGetCell(Vector2 screenPos, out Vector2Int result)
    {
        result = default;
        Camera cam = Camera.main;
        if (cam == null) return false;
        Ray ray = cam.ScreenPointToRay(screenPos);
        if (!Ground.Raycast(ray, out float enter)) return false;
        result = GridMap.Instance.FootprintOriginFromPoint(ray.GetPoint(enter), current.size);
        return true;
    }

    void SetSpot(Vector2Int c)
    {
        cell = c;
        hasSpot = true;
        ghost.SetActive(true);
        ghost.transform.position = GridMap.Instance.FootprintCenter(cell, current.size) + Vector3.up * 0.13f;
        ghostRenderer.material.color = IsValid() ? new Color(0.3f, 0.9f, 0.3f) : new Color(0.95f, 0.25f, 0.2f);
    }

    bool IsValid()
    {
        return hasSpot && BuildingManager.Instance.CanPlace(current, cell) && ResourceBank.Instance.CanAfford(current);
    }

    void TryPlace()
    {
        if (!BuildingManager.Instance.CanPlace(current, cell))
        {
            GameEvents.RaiseNotify("Can't build there.", GameEvents.Attention);
            return;
        }
        if (!ResourceBank.Instance.CanAfford(current))
        {
            GameEvents.RaiseNotify("Not enough materials for a " + current.displayName + ".", GameEvents.Attention);
            Cancel();
            return;
        }

        ResourceBank.Instance.Pay(current);
        BuildingManager.Instance.Place(current, cell);

        // Stay in build mode if we can afford another one (handy for houses and farms).
        if (ResourceBank.Instance.CanAfford(current)) SetSpot(cell);
        else Cancel();
    }

    // ---------- Buttons shown while placing ----------
    void OnGUI()
    {
        if (!IsPlacing) return;
        UIStyle.Begin();
        float w = UIStyle.Width, h = UIStyle.Height;

        Rect panel = new Rect(w / 2f - 230f, h - 96f, 460f, 86f);
        UIStyle.DrawPanel(panel);

        string cost = current.costWood + " wood" + (current.costStone > 0 ? ", " + current.costStone + " stone" : "");
        GUI.Label(new Rect(panel.x + 12f, panel.y + 6f, 436f, 24f),
                  "Placing " + current.displayName + " (" + cost + "). Tap the map to choose a spot.", UIStyle.LabelSmall);

        GUI.enabled = IsValid();
        if (GUI.Button(new Rect(panel.x + 12f, panel.y + 34f, 210f, 42f), "Place", UIStyle.ButtonBig)) TryPlace();
        GUI.enabled = true;
        if (GUI.Button(new Rect(panel.x + 238f, panel.y + 34f, 210f, 42f), "Cancel", UIStyle.ButtonBig)) Cancel();
    }
}
