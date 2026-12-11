// BottomBarUI.cs
// ------------------------------------------------------------
// The bar across the bottom (agreed layout):
//   Kingdom | People | [ BUILD ] | Diplomacy | Military | Records
//
// BUILD opens the build menu: a list of buildings with their cost.
// Picking one starts placement (see BuildingPlacer.cs).
// The other tabs open the big window (see TabWindowUI.cs).
// ------------------------------------------------------------
using UnityEngine;

public class BottomBarUI : MonoBehaviour
{
    public static BottomBarUI Instance { get; private set; }

    public bool BuildMenuOpen { get; set; }
    public const float BarHeight = 56f;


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
        Tab(new Rect(cx - buildWidth / 2f - tabWidth * 2f - 10f, y, tabWidth, 42f), GameTab.Kingdom);
        Tab(new Rect(cx - buildWidth / 2f - tabWidth - 5f, y, tabWidth, 42f), GameTab.People);

        // Centre: Build (bigger)
        if (GUI.Button(new Rect(cx - buildWidth / 2f, y - 10f, buildWidth, 52f), "BUILD",
                       BuildMenuOpen ? UIStyle.ButtonSelected : UIStyle.ButtonBig))
        {
            BuildMenuOpen = !BuildMenuOpen;
            if (BuildMenuOpen)
            {
                SelectionManager.Instance.ClearSelection();
                if (TabWindowUI.Instance != null) TabWindowUI.Instance.Close();
            }
        }
        UIBlocker.Block(new Rect(cx - buildWidth / 2f, y - 10f, buildWidth, 52f));

        // Right side
        Tab(new Rect(cx + buildWidth / 2f + 5f, y, tabWidth, 42f), GameTab.Diplomacy);
        Tab(new Rect(cx + buildWidth / 2f + tabWidth + 10f, y, tabWidth, 42f), GameTab.Military);
        Tab(new Rect(cx + buildWidth / 2f + tabWidth * 2f + 15f, y, tabWidth, 42f), GameTab.Records);

        if (BuildMenuOpen) DrawBuildMenu(w, h);

    }

    void Tab(Rect r, GameTab tab)
    {
        bool open = TabWindowUI.Instance != null && TabWindowUI.Instance.Open == tab;
        if (GUI.Button(r, tab.ToString(), open ? UIStyle.ButtonSelected : UIStyle.Button))
        {
            if (TabWindowUI.Instance != null) TabWindowUI.Instance.Toggle(tab);
        }
    }

    BuildCategory category = BuildCategory.Homes;
    Vector2 buildScroll;

    void DrawBuildMenu(float w, float h)
    {
        float panelW = 560f;
        float panelH = Mathf.Min(470f, h - BarHeight - 70f);
        Rect panel = new Rect(w / 2f - panelW / 2f, h - BarHeight - 12f - panelH, panelW, panelH);
        UIStyle.DrawPanel(panel);
        GUI.Label(new Rect(panel.x + 12f, panel.y + 8f, 300f, 30f), "Build", UIStyle.Title);

        // Category tabs
        var cats = (BuildCategory[])System.Enum.GetValues(typeof(BuildCategory));
        float tw = (panelW - 20f) / cats.Length;
        for (int i = 0; i < cats.Length; i++)
        {
            Rect tr = new Rect(panel.x + 10f + i * tw, panel.y + 42f, tw - 4f, 30f);
            if (GUI.Button(tr, cats[i].ToString(), cats[i] == category ? UIStyle.ButtonSelected : UIStyle.Button))
            {
                category = cats[i];
                buildScroll = Vector2.zero;
            }
        }

        var list = new System.Collections.Generic.List<BuildingDef>();
        foreach (var d in Game.Settings.buildings) if (d.buildable && d.category == category) list.Add(d);

        float rowH = 62f;
        Rect view = new Rect(panel.x + 10f, panel.y + 80f, panelW - 20f, panelH - 90f);
        Rect content = new Rect(0f, 0f, view.width - 20f, list.Count * (rowH + 6f));
        buildScroll = GUI.BeginScrollView(view, buildScroll, content);
        float y = 0f;
        foreach (var def in list)
        {
            bool affordable = ResourceBank.Instance.CanAfford(def);
            Rect row = new Rect(0f, y, content.width, rowH);
            GUI.enabled = affordable;
            if (GUI.Button(row, GUIContent.none, UIStyle.Button))
            {
                BuildMenuOpen = false;
                BuildingPlacer.Instance.Begin(def);
            }
            GUI.enabled = true;
            GUI.Label(new Rect(row.x + 10f, row.y + 4f, 200f, 24f), def.displayName, UIStyle.LabelBold);
            GUI.Label(new Rect(row.x + 210f, row.y + 4f, row.width - 220f, 24f), def.CostText(), affordable ? UIStyle.Label : UIStyle.LabelSmall);
            GUI.Label(new Rect(row.x + 10f, row.y + 27f, row.width - 20f, 36f), def.description, UIStyle.LabelSmall);
            y += rowH + 6f;
        }
        GUI.EndScrollView();
    }
}
