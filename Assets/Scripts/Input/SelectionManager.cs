// SelectionManager.cs
// ------------------------------------------------------------
// Tap a villager or a building to select it and open its info panel.
// Tap empty ground to close the panel.
// (While placing a building, taps go to BuildingPlacer instead.)
// ------------------------------------------------------------
using UnityEngine;

public class SelectionManager : MonoBehaviour
{
    public static SelectionManager Instance { get; private set; }

    public Villager SelectedVillager { get; private set; }
    public Building SelectedBuilding { get; private set; }

    void Awake()
    {
        Instance = this;
        GameEvents.VillagerDied += OnVillagerDied;
    }

    void OnDestroy() => GameEvents.VillagerDied -= OnVillagerDied;

    void Update()
    {
        if (BuildingPlacer.Instance != null && BuildingPlacer.Instance.IsPlacing) return;
        if (!TapTracker.TapThisFrame) return;

        if (!TapTracker.RaycastWorld(TapTracker.TapPosition, out RaycastHit hit))
        {
            ClearSelection();
            return;
        }

        Villager v = hit.collider.GetComponentInParent<Villager>();
        if (v != null) { Select(v); return; }

        Building b = hit.collider.GetComponentInParent<Building>();
        if (b != null) { Select(b); return; }

        ClearSelection(); // tapped the ground
        if (BottomBarUI.Instance != null) BottomBarUI.Instance.BuildMenuOpen = false;
    }

    public void Select(Villager v)
    {
        ClearSelection();
        SelectedVillager = v;
        v.SetSelected(true);
    }

    public void Select(Building b)
    {
        ClearSelection();
        SelectedBuilding = b;
    }

    public void ClearSelection()
    {
        if (SelectedVillager != null) SelectedVillager.SetSelected(false);
        SelectedVillager = null;
        SelectedBuilding = null;
    }

    void OnVillagerDied(Villager v, string cause)
    {
        if (v == SelectedVillager) SelectedVillager = null;
    }
}
