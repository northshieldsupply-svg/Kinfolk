// KingdomTab.cs
// ------------------------------------------------------------
// An overview of your realm: the royal family, the king's ruler stats,
// income, the army, how many kingdoms you've brought under your crown,
// and how long until the asteroid.
// ------------------------------------------------------------
using UnityEngine;

public static class KingdomTab
{
    const int AsteroidYear = 600;   // agreed design: the asteroid strikes in year 600

    public static void Draw(float width)
    {
        var vm = VillagerManager.Instance;
        var km = KingdomManager.Instance;
        var mm = MilitaryManager.Instance;
        var king = vm.King;

        // ---- Royal family ----
        TabWindowUI.Header("The royal family");
        if (king != null)
        {
            var d = king.Data;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("King " + d.firstName + " " + d.surname + ", age " + d.age, UIStyle.Button, GUILayout.Width(320f)))
                TabWindowUI.Later(() => TabWindowUI.Instance.ShowVillager(king));
            var reign = HallOfRecords.Instance != null ? HallOfRecords.Instance.CurrentReign : null;
            if (reign != null)
            {
                string epithet = reign.Epithet(out _);
                GUILayout.Label("Known so far as \"" + epithet + "\"", UIStyle.Label);
            }
            GUILayout.EndHorizontal();

            if (d.ruler != null)
            {
                RulerRow("Leadership", d.ruler.leadership, "people follow him: helps the army");
                RulerRow("Diplomacy", d.ruler.diplomacy, "envoys, gifts, easier treaties");
                RulerRow("Stewardship", d.ruler.stewardship, "running the economy (coming soon)");
                RulerRow("Martial", d.ruler.martial, "makes your army stronger");
                RulerRow("Intrigue", d.ruler.intrigue, "spies and plots (coming soon)");
                RulerRow("Health", d.ruler.health, "how long he may live");
            }
        }
        else
        {
            GUILayout.Label("There is no king!", UIStyle.Label);
        }
        if (vm.Queen != null && vm.Queen.IsAlive)
            GUILayout.Label("Queen " + vm.Queen.Data.firstName + ", age " + vm.Queen.Data.age, UIStyle.Label);
        foreach (var v in vm.All)
            if (v.Data.IsRoyal && v != king && v != vm.Queen)
                GUILayout.Label(v.Data.DisplayName + " " + v.Data.surname + "  (from " + v.Data.origin + ")", UIStyle.LabelSmall);
        GUILayout.Label("Heirs: children and succession come with the families update.", UIStyle.LabelSmall);

        // ---- Realm ----
        TabWindowUI.Header("The realm");
        GUILayout.Label("People: " + vm.Population + "   Soldiers: " + mm.Soldiers().Count + "   Spies abroad: " + mm.Spies.Count, UIStyle.Label);
        GUILayout.Label("Buildings: " + BuildingManager.Instance.All.Count + "   Homeless: " + vm.HomelessCount, UIStyle.Label);
        GUILayout.Label("Gold: " + ResourceBank.Instance.GetDisplay(ResourceType.Gold) + "   (+" + km.GoldIncomePerSeason() +
                        " every season from the royal seat, trade pacts and vassals)", UIStyle.Label);
        GUILayout.Label("Army strength: " + Mathf.RoundToInt(mm.ArmyStrength()) + "   Defence if attacked: " + Mathf.RoundToInt(mm.DefenseStrength()), UIStyle.Label);

        // ---- The world ----
        TabWindowUI.Header("The world");
        int total = km.Kingdoms.Count;
        int yours = km.CountWithFate(KingdomFate.United) + km.CountWithFate(KingdomFate.Conquered);
        GUILayout.Label("Kingdoms: " + total + "   Independent: " + km.CountIndependent() + "   Collapsed: " + km.CountWithFate(KingdomFate.Collapsed), UIStyle.Label);
        GUILayout.Label("Under your crown: " + yours + " joined, " + km.CountWithFate(KingdomFate.Vassal) + " vassals", UIStyle.Label);
        GUILayout.Label("Trade pacts: " + km.CountTreaty(TreatyStatus.TradePact) + "   Alliances: " + km.CountTreaty(TreatyStatus.Alliance), UIStyle.Label);
        int ruled = yours + km.CountWithFate(KingdomFate.Vassal);
        int needed = total - km.CountWithFate(KingdomFate.Collapsed);
        GUILayout.Label("Goal: rule every kingdom before the asteroid  (" + ruled + " / " + needed + ")", UIStyle.LabelBold);
        TabWindowUI.Bar(needed > 0 ? (float)ruled / needed : 1f, new Color(0.95f, 0.8f, 0.3f), width * 0.6f);

        // ---- The asteroid ----
        TabWindowUI.Header("The sky-stone");
        int year = GameClock.Instance.Year;
        int left = Mathf.Max(0, AsteroidYear - year);
        GUILayout.Label("The asteroid will strike in year " + AsteroidYear + ".  " + left + " years remain.", UIStyle.Label);
        TabWindowUI.Bar(Mathf.Clamp01((float)year / AsteroidYear), new Color(0.9f, 0.35f, 0.25f), width * 0.6f);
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
}
