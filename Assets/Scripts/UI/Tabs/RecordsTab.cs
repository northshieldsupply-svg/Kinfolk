// RecordsTab.cs
// ------------------------------------------------------------
// The Hall of Records (open from the very start of the game):
//   Chronicle  - the big moments, newest first
//   Rulers     - every king's reign record and the epithet it earned
//   Families   - family names: how many alive, how many gone
//   People     - everyone who ever lived here, with a short life story
// ------------------------------------------------------------
using UnityEngine;

public static class RecordsTab
{
    static int section;
    static readonly string[] Sections = { "Chronicle", "Rulers", "Families", "People", "Achievements" };
    static int peopleFilter;  // 0 living, 1 the dead, 2 notable
    static readonly string[] PeopleFilters = { "Living", "The dead", "Notable" };
    static int openStoryId = -1;
    static string openFamily = "";

    public static void Draw(float width)
    {
        if (HallOfRecords.Instance == null) return;
        TabWindowUI.Choice(ref section, Sections, 130f);
        switch (section)
        {
            case 0: DrawChronicle(); break;
            case 1: DrawRulers(); break;
            case 2: DrawFamilies(width); break;
            case 3: DrawPeople(width); break;
            case 4: DrawAchievements(); break;
        }
    }

    static void DrawChronicle()
    {
        var hall = HallOfRecords.Instance;
        if (hall.Chronicle.Count == 0) GUILayout.Label("Nothing has been written yet.", UIStyle.Label);
        int shown = 0;
        foreach (var line in hall.Chronicle)
        {
            GUILayout.Label(line, UIStyle.Label);
            if (++shown >= 200) break;
        }
    }

    static void DrawRulers()
    {
        var hall = HallOfRecords.Instance;
        GUILayout.Label("Each king's deeds are recorded. His epithet is chosen by what he did most, and great combinations " +
                        "earn rare titles (a conqueror who is also a peacemaker becomes \"the Unifier\").", UIStyle.LabelSmall);
        for (int i = hall.Reigns.Count - 1; i >= 0; i--)
        {
            var r = hall.Reigns[i];
            string epithet = r.Epithet(out string runnerUp);
            TabWindowUI.Header(r.kingName + " " + epithet);
            GUILayout.Label("Reign: year " + r.startYear + (r.endYear < 0 ? " to today" : " to " + r.endYear) +
                            (string.IsNullOrEmpty(runnerUp) ? "" : "     Also called: " + runnerUp), UIStyle.LabelSmall);
            GUILayout.Label("Battles won " + r.battlesWon + ", lost " + r.battlesLost + ".   Soldiers drafted " + r.soldiersDrafted + ".", UIStyle.Label);
            GUILayout.Label("Kingdoms united " + r.kingdomsUnited + ", conquered " + r.kingdomsConquered + ", made vassals " + r.vassalsMade + ".", UIStyle.Label);
            GUILayout.Label("Treaties " + r.treatiesSigned + ", royal marriages " + r.marriagesArranged + ", gifts " + r.giftsGiven + ".", UIStyle.Label);
            GUILayout.Label("Buildings raised " + r.buildingsCompleted + ".   Food gathered " + Mathf.RoundToInt(r.foodGathered) +
                            ", gold gathered " + Mathf.RoundToInt(r.goldGathered) + ".   People lost " + r.peopleLost + ".", UIStyle.Label);
        }
        GUILayout.Space(8f);
        GUILayout.Label("Greatest and worst king rankings will appear here once there's more than one king (families update).", UIStyle.LabelSmall);
    }

    static void DrawFamilies(float width)
    {
        var hall = HallOfRecords.Instance;
        GUILayout.Label("Family names pass down the generations. Watch lines grow, merge with newcomers, or die out.", UIStyle.LabelSmall);
        GUILayout.BeginHorizontal();
        GUILayout.Label("Family", UIStyle.LabelBold, GUILayout.Width(200f));
        GUILayout.Label("Living", UIStyle.LabelBold, GUILayout.Width(80f));
        GUILayout.Label("Gone", UIStyle.LabelBold, GUILayout.Width(80f));
        GUILayout.EndHorizontal();

        foreach (var kv in hall.SurnameCounts())
        {
            string family = kv.Key;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(family, family == openFamily ? UIStyle.ButtonSelected : UIStyle.Button, GUILayout.Width(200f)))
                { openFamily = openFamily == family ? "" : family; TabWindowUI.Redraw(); }
            GUILayout.Label(kv.Value.x.ToString(), UIStyle.Label, GUILayout.Width(80f));
            GUILayout.Label(kv.Value.y.ToString(), UIStyle.Label, GUILayout.Width(80f));
            if (kv.Value.x == 0) GUILayout.Label("(this line has died out)", UIStyle.LabelSmall);
            GUILayout.EndHorizontal();

            if (family == openFamily)
            {
                foreach (var r in hall.People)
                {
                    if (r.surname != family) continue;
                    string life = r.IsAlive ? "born ~" + r.bornYear + ", alive" : r.bornYear + " - " + r.diedYear + ", " + r.causeOfDeath;
                    GUILayout.Label("      " + r.FullName + "  (" + life + ")" +
                                    (string.IsNullOrEmpty(r.origin) ? "" : "  from " + r.origin), UIStyle.LabelSmall);
                }
            }
        }
    }

    static void DrawPeople(float width)
    {
        var hall = HallOfRecords.Instance;
        TabWindowUI.Choice(ref peopleFilter, PeopleFilters, 120f);
        GUILayout.Label("Tap a name to read their story.", UIStyle.LabelSmall);

        int shown = 0;
        for (int i = hall.People.Count - 1; i >= 0; i--)
        {
            var r = hall.People[i];
            if (peopleFilter == 0 && !r.IsAlive) continue;
            if (peopleFilter == 1 && r.IsAlive) continue;
            if (peopleFilter == 2 && !r.IsNotable) continue;
            if (++shown > 300) break;

            int id = r.villagerId;
            string label = r.FullName + (r.IsAlive ? "" : "  (" + r.bornYear + " - " + r.diedYear + ")");
            if (GUILayout.Button(label, id == openStoryId ? UIStyle.ButtonSelected : UIStyle.Button, GUILayout.Width(Mathf.Min(width, 520f))))
                { openStoryId = openStoryId == id ? -1 : id; TabWindowUI.Redraw(); }

            if (id == openStoryId)
            {
                GUILayout.Label(hall.LifeStory(r), UIStyle.Label, GUILayout.Width(width));
                foreach (var e in r.events) GUILayout.Label("  - " + e, UIStyle.LabelSmall, GUILayout.Width(width));
                GUILayout.Space(6f);
            }
        }
        if (shown == 0) GUILayout.Label("No one yet.", UIStyle.LabelSmall);
    }

    static void DrawAchievements()
    {
        var am = AchievementManager.Instance;
        if (am == null) return;
        GUILayout.Label("Unlocked: " + am.UnlockedCount() + " / " + am.All.Count + "   (kept across every game you play)", UIStyle.LabelBold);
        foreach (AchievementManager.Tier tier in System.Enum.GetValues(typeof(AchievementManager.Tier)))
        {
            TabWindowUI.Header(char.ToUpper(AchievementManager.TierName(tier)[0]) + AchievementManager.TierName(tier).Substring(1));
            foreach (var a in am.All)
            {
                if (a.tier != tier) continue;
                GUILayout.BeginHorizontal();
                GUILayout.Label((a.Unlocked ? "[X] " : "[  ] ") + a.name, a.Unlocked ? UIStyle.LabelBold : UIStyle.Label, GUILayout.Width(260f));
                GUILayout.Label(a.description, UIStyle.LabelSmall);
                GUILayout.EndHorizontal();
            }
        }
        TabWindowUI.Header("Epithet board (titles your rulers have earned, all games)");
        var eps = AchievementManager.EarnedEpithets();
        GUILayout.Label(eps.Length == 0 ? "None yet. A ruler's title goes here when their reign ends." : string.Join(",  ", eps), UIStyle.Label);
    }
}
