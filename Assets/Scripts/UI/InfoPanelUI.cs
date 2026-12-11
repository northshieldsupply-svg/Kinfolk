// InfoPanelUI.cs
// ------------------------------------------------------------
// The panel on the right that opens when you tap something.
//
// BUILDING: name, status, workers, and the agreed "Workers" flow:
//   tap building > see candidates sorted by how well they fit the job > Assign.
// VILLAGER: bio, job, health, traits, attributes, skills (level / potential),
//   loyalty range, and ruler stats for the king.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class InfoPanelUI : MonoBehaviour
{
    const float PanelWidth = 380f;

    Vector2 scroll;
    Object lastShown;          // to reset the scroll when the selection changes
    bool followVillager;
    int demolishClicks;

    void Update()
    {
        // "Follow" keeps the camera on the selected villager.
        var v = SelectionManager.Instance.SelectedVillager;
        if (followVillager && v != null)
        {
            var cam = Camera.main != null ? Camera.main.GetComponent<BirdsEyeCamera>() : null;
            if (cam != null) cam.LookAt(v.transform.position);
        }
        if (v == null) followVillager = false;
    }

    void OnGUI()
    {
        var sel = SelectionManager.Instance;
        Object shown = sel.SelectedVillager != null ? (Object)sel.SelectedVillager : sel.SelectedBuilding;
        if (shown == null) return;

        if (shown != lastShown)
        {
            scroll = Vector2.zero;
            demolishClicks = 0;
            followVillager = false;
            lastShown = shown;
        }

        UIStyle.Begin();
        float top = 54f;
        float bottom = UIStyle.Height - BottomBarUI.BarHeight - 8f;
        Rect panel = new Rect(UIStyle.Width - PanelWidth - 8f, top, PanelWidth, bottom - top);
        UIStyle.DrawPanel(panel);

        // Close button
        if (GUI.Button(new Rect(panel.xMax - 44f, panel.y + 6f, 36f, 32f), "X", UIStyle.Button))
        {
            sel.ClearSelection();
            return;
        }

        GUILayout.BeginArea(new Rect(panel.x + 10f, panel.y + 8f, panel.width - 20f, panel.height - 16f));
        scroll = GUILayout.BeginScrollView(scroll);

        if (sel.SelectedVillager != null) DrawVillager(sel.SelectedVillager);
        else DrawBuilding(sel.SelectedBuilding);

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    // =====================================================================
    // BUILDING
    // =====================================================================
    void DrawBuilding(Building b)
    {
        BuildingDef def = b.Def;
        GUILayout.Label(def.displayName, UIStyle.Title, GUILayout.Width(PanelWidth - 80f));
        GUILayout.Label("Level " + b.Level + "   (upgrades come later)", UIStyle.LabelSmall);
        GUILayout.Label(b.StatusText, UIStyle.Label);
        if (!b.IsComplete) BarRow(b.BuildProgress, new Color(0.9f, 0.7f, 0.3f));
        GUILayout.Label(def.description, UIStyle.LabelSmall);
        GUILayout.Space(6f);

        if (def.isRoyalSeat)
        {
            GUILayout.Label("Storehouse: villagers bring wood, stone and food here.", UIStyle.LabelSmall);
            GUILayout.Label("The Hall of Records is kept here: open the Records tab at the bottom.", UIStyle.LabelSmall);
            GUILayout.Label("Makes " + Game.Settings.goldPerSeason + " gold every season. The council will meet here later.", UIStyle.LabelSmall);
        }

        if (def.housing > 0)
        {
            GUILayout.Label("Residents (" + b.Residents.Count + " / " + def.housing + ")", UIStyle.LabelBold);
            foreach (var r in b.Residents)
                if (GUILayout.Button(r.Data.DisplayName + "  -  " + r.JobName, UIStyle.Button)) SelectionManager.Instance.Select(r);
        }

        if (b.CanHaveWorkers) DrawWorkers(b);

        if (!def.isRoyalSeat)
        {
            GUILayout.Space(12f);
            string label = demolishClicks == 0 ? "Demolish" : "Tap again to demolish (half refund)";
            if (GUILayout.Button(label, UIStyle.Button))
            {
                demolishClicks++;
                if (demolishClicks >= 2)
                {
                    SelectionManager.Instance.ClearSelection();
                    BuildingManager.Instance.Demolish(b);
                }
            }
        }
    }

    void DrawWorkers(Building b)
    {
        BuildingDef def = b.Def;
        GUILayout.Space(6f);
        GUILayout.Label("Workers (" + b.Workers.Count + " / " + def.maxWorkers + ")   Job skill: " +
                        def.jobSkill + " + " + def.jobAttribute, UIStyle.LabelBold);

        // Current workers
        foreach (var w in b.Workers.ToArray())
        {
            GUILayout.BeginHorizontal();
            SkillValue s = w.Data.GetSkill(def.jobSkill);
            if (GUILayout.Button(w.Data.FullName + "  (" + s.LevelInt + "/" + s.potential + ")", UIStyle.Button, GUILayout.Width(250f)))
                SelectionManager.Instance.Select(w);
            if (GUILayout.Button("Remove", UIStyle.Button)) w.Unassign();
            GUILayout.EndHorizontal();
        }

        // Candidates, best fit first.
        GUILayout.Space(8f);
        if (!b.HasFreeWorkerSlot)
        {
            GUILayout.Label("All worker places are filled.", UIStyle.LabelSmall);
            return;
        }
        GUILayout.Label("Assign a worker (best fit first). Numbers = " + def.jobSkill + " level / potential.", UIStyle.LabelSmall);

        var candidates = new List<Villager>();
        foreach (var v in VillagerManager.Instance.All)
            if (v.CanWork && v.Workplace != b) candidates.Add(v);
        candidates.Sort((x, y) => y.Data.JobFit(def).CompareTo(x.Data.JobFit(def)));

        foreach (var v in candidates)
        {
            SkillValue s = v.Data.GetSkill(def.jobSkill);
            string job = v.Workplace == null ? "idle" : v.Workplace.Def.displayName;
            GUILayout.BeginHorizontal();
            GUILayout.Label(v.Data.FullName + "  " + s.LevelInt + "/" + s.potential + "  (" + job + ")",
                            v.Workplace == null ? UIStyle.Label : UIStyle.LabelSmall, GUILayout.Width(250f));
            if (GUILayout.Button("Assign", UIStyle.Button)) v.AssignTo(b);
            GUILayout.EndHorizontal();
        }
        if (candidates.Count == 0) GUILayout.Label("Nobody available.", UIStyle.LabelSmall);
    }

    // =====================================================================
    // VILLAGER
    // =====================================================================
    void DrawVillager(Villager v)
    {
        VillagerData d = v.Data;
        GUILayout.Label(d.DisplayName, UIStyle.Title, GUILayout.Width(PanelWidth - 80f));
        GUILayout.Label((d.isMale ? "Man" : "Woman") + ", age " + d.age + "   -   family " + d.surname, UIStyle.LabelSmall);

        GUILayout.Label("Job: " + v.JobName, UIStyle.Label);
        GUILayout.Label(v.Brain.StatusText, UIStyle.LabelSmall);
        GUILayout.Label("Home: " + (v.Home != null ? v.Home.Def.displayName : "HOMELESS"), UIStyle.Label);

        GUILayout.Label("Health " + Mathf.RoundToInt(d.health), UIStyle.Label);
        BarRow(d.health / 100f, d.health > 50f ? new Color(0.4f, 0.85f, 0.4f) : new Color(0.95f, 0.35f, 0.3f));

        GUILayout.BeginHorizontal();
        if (v.Workplace != null && GUILayout.Button("Go to workplace", UIStyle.Button))
            SelectionManager.Instance.Select(v.Workplace);
        if (v.Workplace != null && GUILayout.Button("Quit job", UIStyle.Button)) v.Unassign();
        GUILayout.EndHorizontal();
        if (v.IsSoldier)
            GUILayout.Label("Soldier. Fighting power " + MilitaryManager.FighterPower(d).ToString("0.0") + ". Release them in the Military tab.", UIStyle.LabelSmall);
        if (!string.IsNullOrEmpty(d.origin))
            GUILayout.Label("Came from " + d.origin + ".", UIStyle.LabelSmall);
        if (GUILayout.Button(followVillager ? "Stop following" : "Follow with camera",
                             followVillager ? UIStyle.ButtonSelected : UIStyle.Button))
            followVillager = !followVillager;

        GUILayout.Space(6f);
        GUILayout.Label("Traits: " + string.Join(", ", d.traits), UIStyle.Label);
        GUILayout.Label("Loyalty: " + d.LoyaltyRangeText + "  (range narrows as you get to know them)", UIStyle.LabelSmall);

        GUILayout.Space(6f);
        GUILayout.Label("Attributes", UIStyle.LabelBold);
        foreach (AttributeType a in System.Enum.GetValues(typeof(AttributeType)))
            StatRow(a.ToString(), d.GetAttribute(a), 10, 10, false);

        GUILayout.Space(6f);
        GUILayout.Label("Skills (level / potential)", UIStyle.LabelBold);
        foreach (Skill s in System.Enum.GetValues(typeof(Skill)))
        {
            SkillValue sv = d.GetSkill(s);
            StatRow(s.ToString(), sv.level, sv.potential, 10, true);
        }

        if (d.ruler != null)
        {
            GUILayout.Space(6f);
            GUILayout.Label("Ruler stats", UIStyle.LabelBold);
            StatRow("Leadership", d.ruler.leadership, 10, 10);
            StatRow("Diplomacy", d.ruler.diplomacy, 10, 10);
            StatRow("Stewardship", d.ruler.stewardship, 10, 10);
            StatRow("Martial", d.ruler.martial, 10, 10);
            StatRow("Intrigue", d.ruler.intrigue, 10, 10);
            StatRow("Health", d.ruler.health, 10, 10);
        }
    }

    // ---------- Small drawing helpers ----------

    void BarRow(float fraction, Color color)
    {
        Rect r = GUILayoutUtility.GetRect(PanelWidth - 60f, 10f);
        UIStyle.Bar(r, fraction, color);
        GUILayout.Space(4f);
    }

    // A row like:  Farming  3 / 8  [███░░░░░  ]
    // The bright part is the current level, the dim part shows the potential.
    void StatRow(string name, float value, float potential, float max, bool showPotential = false)
    {
        GUILayout.BeginHorizontal();
        string numbers = showPotential ? Mathf.FloorToInt(value) + " / " + potential : Mathf.FloorToInt(value).ToString();
        GUILayout.Label(name, UIStyle.LabelSmall, GUILayout.Width(115f));
        GUILayout.Label(numbers, UIStyle.LabelSmall, GUILayout.Width(55f));
        Rect r = GUILayoutUtility.GetRect(150f, 12f, GUILayout.Width(150f));
        r.y += 5f;
        UIStyle.Bar(r, potential / max, new Color(0.45f, 0.45f, 0.3f));      // potential (dim)
        Color old = GUI.color;
        GUI.color = new Color(0.95f, 0.8f, 0.3f);
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value / max), r.height), Texture2D.whiteTexture);
        GUI.color = old;
        GUILayout.EndHorizontal();
    }
}
