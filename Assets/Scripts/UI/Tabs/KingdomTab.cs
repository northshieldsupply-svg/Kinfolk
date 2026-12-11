// KingdomTab.cs
// ------------------------------------------------------------
// Your realm, in four pages:
//   Overview  - the ruler, the royal family and heirs, the realm, the goal
//   Council   - elected councillors and elections (feasts, bribes)
//   Plots     - plotters your spies have uncovered (arrest / appease)
//   Knowledge - permanent technologies and live bonuses
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public static class KingdomTab
{
    static int page;
    static readonly string[] Pages = { "Overview", "Council", "Plots", "Knowledge" };

    public static void Draw(float width)
    {
        TabWindowUI.Choice(ref page, Pages, 130f);
        switch (page)
        {
            case 0: Overview(width); break;
            case 1: Council(width); break;
            case 2: Plots(width); break;
            case 3: Knowledge(width); break;
        }
    }

    // ---------------- Overview ----------------

    static void Overview(float width)
    {
        var vm = VillagerManager.Instance;
        var km = KingdomManager.Instance;
        var mm = MilitaryManager.Instance;
        var king = vm.King;

        TabWindowUI.Header("The ruler");
        if (king != null)
        {
            var d = king.Data;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(d.DisplayName + " " + d.surname + ", age " + d.age, UIStyle.Button, GUILayout.Width(340f)))
                TabWindowUI.Later(() => TabWindowUI.Instance.ShowVillager(king));
            var reign = HallOfRecords.Instance != null ? HallOfRecords.Instance.CurrentReign : null;
            if (reign != null) GUILayout.Label("Known so far as \"" + reign.Epithet(out _) + "\"", UIStyle.Label);
            GUILayout.EndHorizontal();

            if (d.ruler != null)
            {
                int council = PoliticsManager.Instance != null ? PoliticsManager.Instance.CouncilDiplomacy() : 0;
                RulerRow("Leadership", d.ruler.leadership, "helps the army and keeps people in line");
                RulerRow("Diplomacy", d.ruler.diplomacy, "treaties and marriages" + (council > 0 ? "  (council adds +" + council + ")" : ""));
                RulerRow("Stewardship", d.ruler.stewardship, "running the economy");
                RulerRow("Martial", d.ruler.martial, "makes your army stronger");
                RulerRow("Intrigue", d.ruler.intrigue, "spotting plots and spying");
                RulerRow("Health", d.ruler.health, "how well the ruler holds up");
            }
        }
        else GUILayout.Label("There is no ruler!", UIStyle.Label);

        TabWindowUI.Header("The royal family");
        bool any = false;
        foreach (var v in vm.All)
        {
            if (!v.Data.IsRoyal || v == king) continue;
            any = true;
            var person = v;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(v.Data.DisplayName + " " + v.Data.surname, UIStyle.Button, GUILayout.Width(300f)))
                TabWindowUI.Later(() => TabWindowUI.Instance.ShowVillager(person));
            string extra = "age " + v.Data.age;
            if (king != null && king.Data.childrenIds.Contains(v.Data.id)) extra += ", child of the ruler";
            if (v.Data.wasPassedOver) extra += ", passed over (resentful)";
            GUILayout.Label(extra, UIStyle.LabelSmall);
            GUILayout.EndHorizontal();
        }
        if (!any) GUILayout.Label("No other royals yet. The ruler needs a spouse and children for an heir!", UIStyle.LabelSmall);

        var heirs = king != null ? SuccessionManager.Candidates(king.Data) : new List<Villager>();
        heirs.Remove(king);
        GUILayout.Label(heirs.Count > 0
            ? "Likely heir: " + heirs[0].Data.DisplayName + " (age " + heirs[0].Data.age + "). You choose when the ruler dies; skipping the eldest angers people."
            : "WARNING: no heir! If the ruler dies, the bloodline ends and the game is over.",
            heirs.Count > 0 ? UIStyle.LabelSmall : UIStyle.LabelBold);

        TabWindowUI.Header("The realm");
        float h = HappinessManager.Instance != null ? HappinessManager.Instance.Average : 60f;
        GUILayout.Label("People: " + vm.Population + "   Soldiers: " + mm.Soldiers().Count + "   Spies abroad: " + mm.Spies.Count + "   Happiness: " + Mathf.RoundToInt(h) + " " + HappinessManager.Face(h), UIStyle.Label);
        GUILayout.Label("Buildings: " + BuildingManager.Instance.All.Count + "   Homeless: " + vm.HomelessCount, UIStyle.Label);
        GUILayout.Label("Gold: " + ResourceBank.Instance.GetDisplay(ResourceType.Gold) + "   (+" + km.GoldIncomePerSeason() + " every season)", UIStyle.Label);
        GUILayout.Label("Army strength: " + Mathf.RoundToInt(mm.ArmyStrength()) + "   Defence if attacked: " + Mathf.RoundToInt(mm.DefenseStrength()), UIStyle.Label);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Hold a royal feast (" + HappinessManager.FeastFood + " food, " + HappinessManager.FeastGold + " gold)", UIStyle.Button, GUILayout.Width(420f)))
            TabWindowUI.Later(() => HappinessManager.Instance.HoldFeast());
        GUILayout.EndHorizontal();

        TabWindowUI.Header("The world");
        int total = km.Kingdoms.Count;
        int yours = km.CountWithFate(KingdomFate.United) + km.CountWithFate(KingdomFate.Conquered);
        int ruled = yours + km.CountWithFate(KingdomFate.Vassal);
        int needed = total - km.CountWithFate(KingdomFate.Collapsed);
        GUILayout.Label("Kingdoms: " + total + "   Independent: " + km.CountIndependent() + "   Collapsed: " + km.CountWithFate(KingdomFate.Collapsed), UIStyle.Label);
        GUILayout.Label("Under your crown: " + yours + " joined, " + km.CountWithFate(KingdomFate.Vassal) + " vassals", UIStyle.Label);
        GUILayout.Label("Goal: rule every kingdom before the asteroid  (" + ruled + " / " + needed + ")", UIStyle.LabelBold);
        TabWindowUI.Bar(needed > 0 ? (float)ruled / needed : 1f, new Color(0.95f, 0.8f, 0.3f), width * 0.6f);

        TabWindowUI.Header("The sky-stone");
        int year = GameClock.Instance.Year;
        int left = Mathf.Max(0, GameOverManager.AsteroidYear - year);
        GUILayout.Label("The asteroid will strike in year " + GameOverManager.AsteroidYear + ".  " + left + " years remain.", UIStyle.Label);
        TabWindowUI.Bar(Mathf.Clamp01((float)year / GameOverManager.AsteroidYear), new Color(0.9f, 0.35f, 0.25f), width * 0.6f);
    }

    static void RulerRow(string name, int value, string meaning)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(name, UIStyle.LabelSmall, GUILayout.Width(110f));
        GUILayout.Label(value.ToString(), UIStyle.LabelSmall, GUILayout.Width(30f));
        TabWindowUI.Bar(value / 10f, new Color(0.95f, 0.8f, 0.3f), 150f);
        GUILayout.Space(10f);
        GUILayout.Label(meaning, UIStyle.LabelSmall);
        GUILayout.EndHorizontal();
    }

    // ---------------- Council ----------------

    static bool showNominees;

    static void Council(float width)
    {
        var pm = PoliticsManager.Instance;
        if (pm == null) return;
        int seats = pm.Seats;
        TabWindowUI.Header("The council");
        if (seats <= 0)
        {
            GUILayout.Label("A Chieftain's Hut has no council. Upgrade the royal seat to a Longhouse (level 2) for 3 seats.", UIStyle.Label);
            return;
        }
        GUILayout.Label(seats + " seats. Councillors don't work jobs; they add to the ruler's diplomacy (now +" + pm.CouncilDiplomacy() + ").", UIStyle.LabelSmall);
        var councillors = pm.Councillors();
        if (councillors.Count == 0) GUILayout.Label("The seats are empty.", UIStyle.Label);
        foreach (var c in councillors)
        {
            var person = c;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(c.Data.FullName, UIStyle.Button, GUILayout.Width(260f)))
                TabWindowUI.Later(() => TabWindowUI.Instance.ShowVillager(person));
            GUILayout.Label("Cha " + c.Data.GetAttribute(AttributeType.Charisma) + "  Int " + c.Data.GetAttribute(AttributeType.Intelligence) + "  Loyalty " + c.Data.LoyaltyRangeText, UIStyle.LabelSmall, GUILayout.Width(300f));
            if (GUILayout.Button("Dismiss", UIStyle.Button, GUILayout.Width(100f)))
                TabWindowUI.Later(() => pm.DismissCouncillor(person));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        TabWindowUI.Header("Election");
        if (!pm.ElectionOpen)
        {
            GUILayout.Label("Next election: year " + Mathf.Max(pm.nextElectionYear, GameClock.Instance.Year) + ".", UIStyle.Label);
            if (GUILayout.Button("Call an election now", UIStyle.Button, GUILayout.Width(260f)))
                TabWindowUI.Later(() => pm.OpenElection());
            return;
        }

        GUILayout.Label("Candidates and their chance of winning a seat. Feasts and bribes improve the odds (bribes may cause a scandal).", UIStyle.LabelSmall);
        foreach (var cand in pm.Candidates)
        {
            var c = cand;
            if (c.person == null) continue;
            GUILayout.BeginHorizontal();
            GUILayout.Label(c.person.Data.FullName + (c.nominated ? " (your nominee)" : ""), UIStyle.Label, GUILayout.Width(280f));
            GUILayout.Label(Mathf.RoundToInt(pm.WinChance(c) * 100f) + "%", UIStyle.LabelBold, GUILayout.Width(60f));
            if (GUILayout.Button("Feast (" + PoliticsManager.FeastFood + " food)", UIStyle.Button, GUILayout.Width(160f)))
                TabWindowUI.Later(() => pm.Feast(c));
            if (GUILayout.Button("Bribe (" + PoliticsManager.BribeGold + " gold)", UIStyle.Button, GUILayout.Width(160f)))
                TabWindowUI.Later(() => pm.Bribe(c));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }
        if (pm.NeedsChallenger)
            GUILayout.Label("Not enough candidates for a real vote. Nominate a challenger below.", UIStyle.LabelBold);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button(showNominees ? "Hide nominees" : "Nominate someone...", UIStyle.Button, GUILayout.Width(220f)))
        { showNominees = !showNominees; TabWindowUI.Redraw(); }
        if (GUILayout.Button("Count the votes", UIStyle.Button, GUILayout.Width(200f)))
            TabWindowUI.Later(() => pm.HoldElection());
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        if (showNominees)
        {
            var pool = new List<Villager>();
            foreach (var v in VillagerManager.Instance.All)
            {
                if (!v.IsAdultCommoner || v.IsAway || v.Data.age < 18) continue;
                bool already = false;
                foreach (var c in pm.Candidates) if (c.person == v) already = true;
                if (!already) pool.Add(v);
            }
            pool.Sort((a, b) => PoliticsManager.Appeal(b).CompareTo(PoliticsManager.Appeal(a)));
            for (int i = 0; i < pool.Count && i < 12; i++)
            {
                var v = pool[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label(v.Data.FullName + "  (appeal " + Mathf.RoundToInt(PoliticsManager.Appeal(v)) + ")", UIStyle.LabelSmall, GUILayout.Width(320f));
                if (GUILayout.Button("Nominate", UIStyle.Button, GUILayout.Width(120f)))
                    TabWindowUI.Later(() => pm.Nominate(v));
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
        }
    }

    // ---------------- Plots ----------------

    static void Plots(float width)
    {
        var pm = PoliticsManager.Instance;
        if (pm == null) return;
        TabWindowUI.Header("Plots against the crown");
        GUILayout.Label("Councillors and royals can secretly plot a coup. A Spy House and a ruler with high Intrigue help uncover them.", UIStyle.LabelSmall);
        bool spyHouse = BuildingManager.Instance.CountComplete(BuildingType.SpyHouse) > 0;
        if (!spyHouse) GUILayout.Label("You have no Spy House, so plots are hard to spot.", UIStyle.Label);

        var known = pm.KnownPlotters();
        if (known.Count == 0) GUILayout.Label("No plots uncovered. That doesn't mean there are none...", UIStyle.Label);
        foreach (var p in known)
        {
            var v = p;
            GUILayout.BeginHorizontal();
            GUILayout.Label(v.Data.DisplayName + " " + v.Data.surname, UIStyle.Label, GUILayout.Width(260f));
            TabWindowUI.Bar(v.Data.coupMeter / 100f, new Color(0.9f, 0.3f, 0.25f), 120f);
            GUILayout.Space(8f);
            if (GUILayout.Button("Arrest", UIStyle.Button, GUILayout.Width(100f)))
                TabWindowUI.Later(() => pm.Arrest(v));
            if (GUILayout.Button("Appease (" + PoliticsManager.AppeaseGold + " gold)", UIStyle.Button, GUILayout.Width(170f)))
                TabWindowUI.Later(() => pm.Appease(v));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        TabWindowUI.Header("People to watch");
        foreach (var v in pm.PossiblePlotters())
        {
            if (v.Data.plotDiscovered) continue;
            GUILayout.Label(v.Data.DisplayName + " " + v.Data.surname + "  loyalty " + v.Data.LoyaltyRangeText + (v.Data.wasPassedOver ? "  (was passed over for the throne)" : ""), UIStyle.LabelSmall);
        }
    }

    // ---------------- Knowledge ----------------

    static void Knowledge(float width)
    {
        var tm = TechManager.Instance;
        if (tm == null) return;
        TabWindowUI.Header("Technologies (" + tm.Known.Count + " / " + tm.Techs.Count + ") - permanent once found");
        foreach (var t in tm.Techs)
        {
            bool has = tm.Has(t.id);
            GUILayout.BeginHorizontal();
            GUILayout.Label((has ? "[X] " : "[  ] ") + t.name, has ? UIStyle.LabelBold : UIStyle.Label, GUILayout.Width(220f));
            GUILayout.Label(has ? t.effect : "How to find: " + t.howToFind, UIStyle.LabelSmall);
            GUILayout.EndHorizontal();
        }

        TabWindowUI.Header("Live bonuses - only while the condition holds");
        foreach (var b in tm.Bonuses)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label((b.active ? "ON  " : "off  ") + b.name, b.active ? UIStyle.LabelBold : UIStyle.Label, GUILayout.Width(220f));
            GUILayout.Label(b.effect + "   (needs: " + b.condition + ")", UIStyle.LabelSmall);
            GUILayout.EndHorizontal();
        }
    }
}
