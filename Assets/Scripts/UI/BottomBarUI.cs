// BottomBarUI.cs
// ------------------------------------------------------------
// The bar across the bottom (agreed layout):
//   Kingdom | People | [ BUILD ] | Diplomacy | Military | Records
//
// Only BUILD works so far. It opens the build menu: a list of buildings
// with their cost. Picking one starts placement (see BuildingPlacer.cs).
// The other tabs are placeholders for later milestones.
// ------------------------------------------------------------
using UnityEngine;

public class BottomBarUI : MonoBehaviour
{
    public static BottomBarUI Instance { get; private set; }

    public bool BuildMenuOpen { get; set; }
    public const float BarHeight = 56f;

    string comingSoonText = "";
    float comingSoonUntil;

    void Awake() => Instance = this;

    void OnGUI()
    {
        // Hide the bar while placing a building (the placer shows its own buttons).
        if (BuildingPlacer.Instance != null && BuildingPlacer.Instance.IsPlacing) return;

        UIStyle.Begin();
        float w = UIStyle.Width;
        float h = UIStyle.Height;

        Rect bar = new Rect(0f, h - BarHeight, w, BarHeight);
        UIStyle.DrawPanel(bar);

        float buildWidth = 160f;
        float tabWidth = Mathf.Min(130f, (w - buildWidth - 40f) / 5f);
        float cx = w / 2f;
        float y = h - BarHeight + 7f;

        // Left side
        Tab(new Rect(cx - buildWidth / 2f - tabWidth * 2f - 10f, y, tabWidth, 42f), "Kingdom");
        Tab(new Rect(cx - buildWidth / 2f - tabWidth - 5f, y, tabWidth, 42f), "People");

        // Centre: Build (bigger)
        if (GUI.Button(new Rect(cx - buildWidth / 2f, y - 10f, buildWidth, 52f), "BUILD",
                       BuildMenuOpen ? UIStyle.ButtonSelected : UIStyle.ButtonBig))
        {
            BuildMenuOpen = !BuildMenuOpen;
            if (BuildMenuOpen) SelectionManager.Instance.ClearSelection();
        }
        UIBlocker.Block(new Rect(cx - buildWidth / 2f, y - 10f, buildWidth, 52f));

        // Right side
        Tab(new Rect(cx + buildWidth / 2f + 5f, y, tabWidth, 42f), "Diplomacy");
        Tab(new Rect(cx + buildWidth / 2f + tabWidth + 10f, y, tabWidth, 42f), "Military");
        Tab(new Rect(cx + buildWidth / 2f + tabWidth * 2f + 15f, y, tabWidth, 42f), "Records");

        if (BuildMenuOpen) DrawBuildMenu(w, h);

        if (Time.unscaledTime < comingSoonUntil)
        {
            Rect r = new Rect(cx - 150f, h - BarHeight - 50f, 300f, 36f);
            UIStyle.DrawPanel(r);
            GUI.Label(new Rect(r.x + 10f, r.y + 7f, r.width - 20f, 24f), comingSoonText, UIStyle.Label);
        }
    }

    void Tab(Rect r, string label)
    {
        if (GUI.Button(r, label, UIStyle.Button))
        {
            comingSoonText = label + " is coming in a later version.";
            comingSoonUntil = Time.unscaledTime + 2f;
        }
    }

    void DrawBuildMenu(float w, float h)
    {
        var defs = Game.Settings.buildings;
        float rowH = 64f;
        int count = 0;
        foreach (var d in defs) if (d.buildable) count++;

        float panelW = 420f;
        float panelH = 50f + count * (rowH + 6f);
        Rect panel = new Rect(w / 2f - panelW / 2f, h - BarHeight - 12f - panelH, panelW, panelH);
        UIStyle.DrawPanel(panel);
        GUI.Label(new Rect(panel.x + 12f, panel.y + 8f, 300f, 30f), "Build", UIStyle.Title);

        float y = panel.y + 46f;
        foreach (var def in defs)
        {
            if (!def.buildable) continue;
            bool affordable = ResourceBank.Instance.CanAfford(def);

            Rect row = new Rect(panel.x + 10f, y, panelW - 20f, rowH);
            GUI.enabled = affordable;
            if (GUI.Button(row, GUIContent.none, UIStyle.Button))
            {
                BuildMenuOpen = false;
                BuildingPlacer.Instance.Begin(def);
            }
            GUI.enabled = true;

            string cost = def.costWood + " wood" + (def.costStone > 0 ? ", " + def.costStone + " stone" : "");
            GUI.Label(new Rect(row.x + 10f, row.y + 4f, 200f, 24f), def.displayName, UIStyle.LabelBold);
            GUI.Label(new Rect(row.x + 200f, row.y + 4f, row.width - 210f, 24f), cost,
                      affordable ? UIStyle.Label : UIStyle.LabelSmall);
            GUI.Label(new Rect(row.x + 10f, row.y + 28f, row.width - 20f, 36f), def.description, UIStyle.LabelSmall);
            y += rowH + 6f;
        }
    }
}
