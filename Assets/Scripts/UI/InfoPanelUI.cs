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
        GUILayout.Label(b.DisplayName, UIStyle.Title, GUILayout.Width(PanelWidth - 80f));
        GUILayout.Label("Level " + b.Level + " of " + def.maxLevel, UIStyle.LabelSmall);
        GUILayout.Label(b.StatusText, UIStyle.Label);
        if (!b.IsComplete) BarRow(b.BuildProgress, new Color(0.9f, 0.7f, 0.3f));
        GUILayout.Label(def.description, UIStyle.LabelSmall);

        // What goes in and comes out
        if (def.amountPerCycle > 0)
        {
            string io = "Makes " + ResourceInfo.Name(b.Produces);
            if (def.consumeAmount > 0) io += " from " + def.consumeAmount + " " + ResourceInfo.Name(def.consumes);
            if (def.consumeAmount2 > 0) io += " + " + def.consumeAmount2 + " " + ResourceInfo.Name(def.consumes2);
            GUILayout.Label(io + "   (speed x" + (b.LevelSpeed * TechManager.OutputMultiplier(b)).ToString("0.00") + ")", UIStyle.LabelSmall);
        }
        GUILayout.Space(6f);

        // Upgrade
        if (b.CanUpgrade)
        {
            float m = b.UpgradeCostMultiplier;
            bool afford = ResourceBank.Instance.CanAfford(def, m);
            GUI.enabled = afford;
            if (GUILayout.Button("Upgrade to " + def.NameAtLevel(b.Level + 1) + "  (" + def.CostText(m) + ")", UIStyle.Button))
                TabWindowUI.Later(() => BuildingManager.Instance.TryUpgrade(b));
            GUI.enabled = true;
            GUILayout.Label("Upgrades add worker places, beds and speed.", UIStyle.LabelSmall);
        }

        // Farm crop choice
        if (def.type == BuildingType.Farm)
        {
            GUILayout.Label("Crop:", UIStyle.LabelBold);
            GUILayout.BeginHorizontal();
            CropButton(b, ResourceType.Food, "Vegetables");
            CropButton(b, ResourceType.Wheat, "Wheat (bread)");
            CropButton(b, ResourceType.Barley, "Barley (ale)");
            GUILayout.EndHorizontal();
        }

        if (def.isRoyalSeat)
        {
            var pol = PoliticsManager.Instance;
            GUILayout.Label("Storehouse, home of the royal family, and the Hall of Records (Records tab).", UIStyle.LabelSmall);
            GUILayout.Label("Gold every season: " + KingdomManager.Instance.GoldIncomePerSeason() + " (Kingdom tab for details).", UIStyle.LabelSmall);
            GUILayout.Label(pol.Seats > 0 ? "Council seats: " + pol.Seats + " (Kingdom tab)." : "Upgrade to a Longhouse to form a council of 3.", UIStyle.LabelSmall);
        }
        if (def.type == BuildingType.Granary)
            GUILayout.Label("All granaries together stop " + Mathf.RoundToInt(FoodSystem.GranaryProtection() * 100f) + "% of spoilage.", UIStyle.LabelSmall);
        if (def.type == BuildingType.Market) DrawMarket(b);

        if (def.housing > 0)
        {
            GUILayout.Label("Residents (" + b.Residents.Count + (def.isRoyalSeat ? "" : " / " + b.Housing) + ")", UIStyle.LabelBold);
            foreach (var r in b.Residents.ToArray())
            {
                Villager target = r;
                if (GUILayout.Button(r.Data.DisplayName + "  -  " + r.JobName, UIStyle.Button)) TabWindowUI.Later(() => SelectionManager.Instance.Select(target));
            }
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
                    TabWindowUI.Later(() => { SelectionManager.Instance.ClearSelection(); BuildingManager.Instance.Demolish(b); });
            }
        }
    }

    void CropButton(Building b, ResourceType crop, string label)
    {
        if (GUILayout.Button(label, b.Crop == crop ? UIStyle.ButtonSelected : UIStyle.Button)) b.Crop = crop;
    }

    void DrawMarket(Building b)
    {
        var trade = TradeManager.Instance;
        GUILayout.Label("Trade this season: " + Mathf.FloorToInt(trade.Left) + " / " + Mathf.FloorToInt(trade.Capacity()) +
                        " goods (" + TradeManager.TransportName(b.Level) + "). Gold: " + ResourceBank.Instance.GetDisplay(ResourceType.Gold), UIStyle.LabelBold);
        GUILayout.Label("Buy 5 / sell 5. Selling gets half price. Trade pacts add capacity.", UIStyle.LabelSmall);
        foreach (var t in TradeManager.Goods)
        {
            ResourceType good = t;
            GUILayout.BeginHorizontal();
            GUILayout.Label(ResourceInfo.Name(t) + " (" + ResourceBank.Instance.GetDisplay(t) + ")", UIStyle.LabelSmall, GUILayout.Width(150f));
            if (GUILayout.Button("Buy " + (5 * ResourceInfo.Price(t)) + "g", UIStyle.Button, GUILayout.Width(90f))) TabWindowUI.Later(() => trade.Buy(good, 5));
            if (GUILayout.Button("Sell", UIStyle.Button, GUILayout.Width(60f))) TabWindowUI.Later(() => trade.Sell(good, 5));
            GUILayout.EndHorizontal();
        }
    }

    void DrawWorkers(Building b)
    {
        BuildingDef def = b.Def;
        GUILayout.Space(6f);
        GUILayout.Label("Workers (" + b.Workers.Count + " / " + b.MaxWorkers + ")   Job skill: " +
                        def.jobSkill + " + " + def.jobAttribute, UIStyle.LabelBold);

        foreach (var w in b.Workers.ToArray())
        {
            Villager target = w;
            GUILayout.BeginHorizontal();
            SkillValue s = w.Data.GetSkill(def.jobSkill);
            if (GUILayout.Button(w.Data.FullName + "  (" + s.LevelInt + "/" + s.potential + ")", UIStyle.Button, GUILayout.Width(250f)))
                TabWindowUI.Later(() => SelectionManager.Instance.Select(target));
            if (GUILayout.Button("Remove", UIStyle.Button)) TabWindowUI.Later(() => target.Unassign());
            GUILayout.EndHorizontal();
        }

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

        int shown = 0;
        foreach (var v in candidates)
        {
            if (shown++ >= 25) break;
            Villager target = v;
            SkillValue s = v.Data.GetSkill(def.jobSkill);
            string job = v.Workplace == null ? "idle" : v.Workplace.DisplayName;
            GUILayout.BeginHorizontal();
            GUILayout.Label(v.Data.FullName + "  " + s.LevelInt + "/" + s.potential + "  (" + job + ")",
                            v.Workplace == null ? UIStyle.Label : UIStyle.LabelSmall, GUILayout.Width(250f));
            if (GUILayout.Button("Assign", UIStyle.Button)) TabWindowUI.Later(() => target.AssignTo(b));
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
        GUILayout.Label(d.DisplayName + (d.IsRoyal ? " " + d.surname : ""), UIStyle.Title, GUILayout.Width(PanelWidth - 80f));
        GUILayout.Label((d.isMale ? "Man" : "Woman") + ", age " + d.age + "   -   family " + d.surname +
                        (string.IsNullOrEmpty(d.origin) ? "" : "   -   from " + d.origin), UIStyle.LabelSmall);

        GUILayout.Label("Job: " + v.JobName, UIStyle.Label);
        GUILayout.Label(v.Brain.StatusText, UIStyle.LabelSmall);
        if (!d.IsRoyal) GUILayout.Label("Home: " + (v.Home != null ? v.Home.DisplayName : "HOMELESS"), UIStyle.Label);

        GUILayout.Label("Health " + Mathf.RoundToInt(d.health) + (d.sick ? "  (SICK)" : ""), UIStyle.Label);
        BarRow(d.health / 100f, d.health > 50f ? new Color(0.4f, 0.85f, 0.4f) : new Color(0.95f, 0.35f, 0.3f));

        // Happiness and why
        Color old = GUI.contentColor;
        GUI.contentColor = HappinessManager.FaceColor(d.happiness);
        GUILayout.Label("Happiness " + Mathf.RoundToInt(d.happiness) + " " + HappinessManager.Face(d.happiness), UIStyle.LabelBold);
        GUI.contentColor = old;
        if (!string.IsNullOrEmpty(d.happinessReasons)) GUILayout.Label(d.happinessReasons, UIStyle.LabelSmall);

        GUILayout.BeginHorizontal();
        if (v.Workplace != null && GUILayout.Button("Go to workplace", UIStyle.Button))
        {
            var wp = v.Workplace;
            TabWindowUI.Later(() => SelectionManager.Instance.Select(wp));
        }
        if (v.Workplace != null && GUILayout.Button("Quit job", UIStyle.Button)) TabWindowUI.Later(() => v.Unassign());
        GUILayout.EndHorizontal();
        if (GUILayout.Button(followVillager ? "Stop following" : "Follow with camera",
                             followVillager ? UIStyle.ButtonSelected : UIStyle.Button))
            followVillager = !followVillager;
        if (v.IsSoldier)
            GUILayout.Label("Soldier. Fighting power " + MilitaryManager.FighterPower(d).ToString("0.0") + ". Release them in the Military tab.", UIStyle.LabelSmall);
        if (d.isCouncillor) GUILayout.Label("Sits on the council.", UIStyle.LabelSmall);
        if (d.plotDiscovered) GUILayout.Label("PLOTTING against the crown! (about " + Mathf.RoundToInt(d.coupMeter / 10f) * 10 + "% ready)", UIStyle.LabelBold);

        // Family
        GUILayout.Space(6f);
        GUILayout.Label("Family", UIStyle.LabelBold);
        FamilyRow("Spouse", d.spouseId);
        FamilyRow("Father", d.fatherId);
        FamilyRow("Mother", d.motherId);
        foreach (int id in d.childrenIds) FamilyRow("Child", id);
        if (d.spouseId == 0 && d.fatherId == 0 && d.motherId == 0 && d.childrenIds.Count == 0)
            GUILayout.Label("No family recorded yet.", UIStyle.LabelSmall);
        if (GUILayout.Button(showTree ? "Hide family tree" : "Family tree (grandparents)", UIStyle.Button)) showTree = !showTree;
        if (showTree) DrawTree(d);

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

        if (d.ruler != null && d.IsRoyal)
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

    bool showTree;

    void FamilyRow(string relation, int id)
    {
        if (id == 0) return;
        var alive = VillagerManager.Instance.FindById(id);
        if (alive != null)
        {
            if (GUILayout.Button(relation + ": " + alive.Data.DisplayName + " (" + alive.Data.age + ")", UIStyle.Button))
                TabWindowUI.Later(() => SelectionManager.Instance.Select(alive));
            return;
        }
        var rec = HallOfRecords.Instance != null ? HallOfRecords.Instance.GetRecordById(id) : null;
        GUILayout.Label(relation + ": " + (rec != null ? rec.FullName + (rec.IsAlive ? "" : " (died " + rec.diedYear + ")") : "unknown"), UIStyle.LabelSmall);
    }

    string NameOf(int id)
    {
        if (id == 0) return "?";
        var rec = HallOfRecords.Instance != null ? HallOfRecords.Instance.GetRecordById(id) : null;
        return rec != null ? rec.firstName + " " + rec.surname + (rec.IsAlive ? "" : " +") : "?";
    }

    void DrawTree(VillagerData d)
    {
        var hall = HallOfRecords.Instance;
        int ff = 0, fm = 0, mf = 0, mm = 0;
        var fr = hall.GetRecordById(d.fatherId);
        var mr = hall.GetRecordById(d.motherId);
        if (fr != null) { ff = fr.fatherId; fm = fr.motherId; }
        if (mr != null) { mf = mr.fatherId; mm = mr.motherId; }
        GUILayout.Label("Grandparents: " + NameOf(ff) + " & " + NameOf(fm) + "  |  " + NameOf(mf) + " & " + NameOf(mm), UIStyle.LabelSmall);
        GUILayout.Label("Parents: " + NameOf(d.fatherId) + " & " + NameOf(d.motherId), UIStyle.LabelSmall);
        GUILayout.Label("Self: " + d.FullName + (d.spouseId != 0 ? "  married to " + NameOf(d.spouseId) : ""), UIStyle.LabelSmall);
        if (d.childrenIds.Count > 0)
        {
            var names = new List<string>();
            foreach (int c in d.childrenIds) names.Add(NameOf(c));
            GUILayout.Label("Children: " + string.Join(", ", names), UIStyle.LabelSmall);
        }
        GUILayout.Label("(+ = died)", UIStyle.LabelSmall);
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
