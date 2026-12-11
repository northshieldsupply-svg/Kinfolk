// MilitaryTab.cs
// ------------------------------------------------------------
// Your army (draft and release soldiers), wars you're fighting, and your
// spy network with its reports and the collusion meter.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public static class MilitaryTab
{
    static int section;  // 0 army, 1 wars, 2 spies, 3 scouts
    static readonly string[] Sections = { "Army", "Wars", "Spies", "Scouts" };
    static int spyTargetId = -1;

    public static void Draw(float width)
    {
        TabWindowUI.Choice(ref section, Sections, 130f);
        switch (section)
        {
            case 0: DrawArmy(width); break;
            case 1: DrawWars(width); break;
            case 2: DrawSpies(width); break;
            case 3: DrawScouts(width); break;
        }
    }

    // ---------------- ARMY ----------------
    static void DrawArmy(float width)
    {
        var mm = MilitaryManager.Instance;
        var soldiers = mm.Soldiers();
        var commander = mm.Commander();

        GUILayout.Label("Soldiers: " + soldiers.Count + "    Army strength: " + Mathf.RoundToInt(mm.ArmyStrength()), UIStyle.LabelBold);
        GUILayout.Label("Commander: " + (commander != null ? commander.Data.FullName + " (Leadership " + commander.Data.GetSkill(Skill.Leadership).LevelInt + ")" : "none") +
                        ". The soldier with the best Leadership leads. The king's Martial also helps.", UIStyle.LabelSmall);
        GUILayout.Label("Soldiers don't work, but they still eat. They train Combat every season. " +
                        "With no army, your villagers defend as a weak militia.", UIStyle.LabelSmall);

        TabWindowUI.Header("Your soldiers");
        foreach (var v in soldiers)
        {
            GUILayout.BeginHorizontal();
            Villager target = v;
            if (GUILayout.Button(v.Data.FullName, UIStyle.Button, GUILayout.Width(220f)))
                TabWindowUI.Later(() => TabWindowUI.Instance.ShowVillager(target));
            GUILayout.Label(FighterText(v.Data), UIStyle.LabelSmall, GUILayout.Width(380f));
            if (GUILayout.Button("Release", UIStyle.Button, GUILayout.Width(100f)))
                TabWindowUI.Later(() => mm.Release(target));
            GUILayout.EndHorizontal();
        }
        if (soldiers.Count == 0) GUILayout.Label("No soldiers yet.", UIStyle.LabelSmall);

        TabWindowUI.Header("Draft villagers (best fighters first)");
        var candidates = new List<Villager>();
        foreach (var v in VillagerManager.Instance.All)
            if (v.IsAdultCommoner && !v.IsSoldier && !v.IsAway) candidates.Add(v);
        candidates.Sort((a, b) => MilitaryManager.DraftFit(b.Data).CompareTo(MilitaryManager.DraftFit(a.Data)));

        foreach (var v in candidates)
        {
            GUILayout.BeginHorizontal();
            Villager target = v;
            GUILayout.Label(v.Data.FullName + "  (" + v.JobName + ")", UIStyle.Label, GUILayout.Width(260f));
            GUILayout.Label(FighterText(v.Data), UIStyle.LabelSmall, GUILayout.Width(340f));
            if (GUILayout.Button("Draft", UIStyle.Button, GUILayout.Width(100f)))
                TabWindowUI.Later(() => mm.Draft(target));
            GUILayout.EndHorizontal();
        }
        if (candidates.Count == 0) GUILayout.Label("Nobody left to draft.", UIStyle.LabelSmall);
    }

    static string FighterText(VillagerData d)
    {
        SkillValue c = d.GetSkill(Skill.Combat);
        SkillValue l = d.GetSkill(Skill.Leadership);
        return "Power " + MilitaryManager.FighterPower(d).ToString("0.0") + "   Combat " + c.LevelInt + "/" + c.potential +
               "   Leadership " + l.LevelInt + "/" + l.potential + "   Str " + d.GetAttribute(AttributeType.Strength);
    }

    // ---------------- WARS ----------------
    static void DrawWars(float width)
    {
        var mm = MilitaryManager.Instance;
        GUILayout.Label("Battles are decided by strength, with luck. You won't know the odds beforehand: " +
                        "spies give you an estimate of the enemy's soldiers. Winning against an empty army lets you conquer them or make them your vassal.", UIStyle.LabelSmall);
        GUILayout.Label("Your army strength: " + Mathf.RoundToInt(mm.ArmyStrength()), UIStyle.LabelBold);

        bool any = false;
        foreach (var k in KingdomManager.Instance.Kingdoms)
        {
            if (!k.IsIndependent || !k.atWar) continue;
            any = true;
            RivalKingdom target = k;
            GUILayout.BeginHorizontal();
            GUILayout.Label(k.name, UIStyle.LabelBold, GUILayout.Width(140f));
            GUILayout.Label("Enemy: " + DiplomacyTab.StrengthGuess(k) + "   (at war " + k.seasonsAtWar + " seasons)", UIStyle.LabelSmall, GUILayout.Width(420f));
            if (GUILayout.Button("ATTACK", UIStyle.Button, GUILayout.Width(110f)))
                TabWindowUI.Later(() => mm.StartBattle(target, weAttack: true));
            if (GUILayout.Button("Duel", UIStyle.Button, GUILayout.Width(90f)))
                TabWindowUI.Later(() => AskDuel(target));
            GUILayout.EndHorizontal();
            GUILayout.Label("    Their champion: " + mm.ChampionIntel(k), UIStyle.LabelSmall);
        }
        if (!any) GUILayout.Label("You are at peace. Declare war from the Diplomacy tab (last resort!).", UIStyle.Label);
        GUILayout.Label("A champion duel settles a whole war in one fight: win and their kingdom and army are yours; " +
                        "lose and your king surrenders, which ENDS THE GAME.", UIStyle.LabelSmall);
    }

    // Pick a champion in a popup, then start the duel.
    static void AskDuel(RivalKingdom k)
    {
        var mm = MilitaryManager.Instance;
        var picks = mm.ChampionCandidates();
        var choices = new List<PopupUI.Choice>();
        foreach (var v in picks)
        {
            Villager who = v;
            string label = (v == VillagerManager.Instance.King ? "The king himself: " : "") + v.Data.DisplayName + " (power " + MilitaryManager.ChampionPower(v).ToString("0.0") + ")";
            choices.Add(new PopupUI.Choice(label, () => { TabWindowUI.Instance.Close(); mm.StartDuel(k, who); }));
        }
        choices.Add(new PopupUI.Choice("Not now", null));
        PopupUI.Show("Champion duel with " + k.name,
            mm.ChampionIntel(k) + "\n\nNo one knows the true odds until the fight starts, and they may swap champions. " +
            "If your champion loses, your king must surrender and the game is over.", choices.ToArray());
    }

    // ---------------- SPIES ----------------
    static void DrawSpies(float width)
    {
        var mm = MilitaryManager.Instance;
        var km = KingdomManager.Instance;

        GUILayout.Label("A spy lives in another kingdom and sends reports every season. The longer they stay and the better their Intrigue, " +
                        "the more you can trust the reports. Spies can be caught, which angers that kingdom.", UIStyle.LabelSmall);

        // ---- Collusion meter ----
        TabWindowUI.Header("Collusion meter (are kingdoms plotting against you?)");
        if (mm.CollusionReading < 0f)
        {
            GUILayout.Label("Unknown. You need at least one spy abroad.", UIStyle.Label);
        }
        else
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Reading: " + Mathf.RoundToInt(mm.CollusionReading) + " / 100", UIStyle.Label, GUILayout.Width(170f));
            TabWindowUI.Bar(mm.CollusionReading / 100f, Color.Lerp(new Color(0.4f, 0.85f, 0.4f), new Color(0.95f, 0.3f, 0.25f), mm.CollusionReading / 100f), 250f);
            GUILayout.Space(10f);
            GUILayout.Label("Confidence " + Mathf.RoundToInt(mm.CollusionConfidence * 100f) + "%", UIStyle.LabelSmall);
            GUILayout.EndHorizontal();
            GUILayout.Label("Above about 65, kingdoms that dislike you may join your wars against you.", UIStyle.LabelSmall);
        }

        // ---- Active spies ----
        TabWindowUI.Header("Spies abroad");
        foreach (var m in mm.Spies)
        {
            if (m.spy == null) continue;
            SpyMission mission = m;
            GUILayout.BeginHorizontal();
            GUILayout.Label(m.spy.Data.FullName + " in " + m.target.name, UIStyle.Label, GUILayout.Width(280f));
            GUILayout.Label(m.seasons + " seasons, Intrigue " + m.spy.Data.GetSkill(Skill.Intrigue).LevelInt +
                            ", reports " + Mathf.RoundToInt(m.Confidence * 100f) + "% reliable", UIStyle.LabelSmall, GUILayout.Width(320f));
            if (GUILayout.Button("Recall", UIStyle.Button, GUILayout.Width(100f)))
                TabWindowUI.Later(() => mm.RecallSpy(mission));
            GUILayout.EndHorizontal();
            string report = "    Report: " + DiplomacyTab.StrengthGuess(m.target) + ". Ruler traits: " + m.target.KnownTraitsText;
            if (m.seasons == 0) report = "    On the way. First report next season.";
            GUILayout.Label(report, UIStyle.LabelSmall);
        }
        if (mm.Spies.Count == 0) GUILayout.Label("No spies abroad.", UIStyle.LabelSmall);

        // ---- Send a spy ----
        TabWindowUI.Header("Send a spy (" + MilitaryManager.SpyCost + " gold)");
        GUILayout.Label("1. Pick a kingdom:", UIStyle.LabelSmall);
        RivalKingdom target = null;
        GUILayout.BeginHorizontal();
        int perRow = 0;
        foreach (var k in km.Kingdoms)
        {
            if (!k.IsIndependent && k.fate != KingdomFate.Vassal) continue;
            if (!k.discovered || mm.SpyIn(k) != null) continue;
            if (k.id == spyTargetId) target = k;
            int id = k.id;
            if (GUILayout.Button(k.name, k.id == spyTargetId ? UIStyle.ButtonSelected : UIStyle.Button, GUILayout.Width(130f)))
                { spyTargetId = id; TabWindowUI.Redraw(); }
            if (++perRow == 6) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); perRow = 0; }
        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        if (target == null) return;

        GUILayout.Label("2. Pick who goes (best Intrigue first):", UIStyle.LabelSmall);
        var candidates = new List<Villager>();
        foreach (var v in VillagerManager.Instance.All) if (v.CanWork) candidates.Add(v);
        candidates.Sort((a, b) => b.Data.GetSkill(Skill.Intrigue).level.CompareTo(a.Data.GetSkill(Skill.Intrigue).level));
        int shown = 0;
        foreach (var v in candidates)
        {
            if (shown++ >= 8) break;
            Villager who = v;
            RivalKingdom where = target;
            SkillValue s = v.Data.GetSkill(Skill.Intrigue);
            GUILayout.BeginHorizontal();
            GUILayout.Label(v.Data.FullName + "  Intrigue " + s.LevelInt + "/" + s.potential + "  (" + v.JobName + ")", UIStyle.Label, GUILayout.Width(420f));
            if (GUILayout.Button("Send to " + target.name, UIStyle.Button, GUILayout.Width(200f)))
                TabWindowUI.Later(() => { mm.SendSpy(who, where); spyTargetId = -1; });
            GUILayout.EndHorizontal();
        }
        if (candidates.Count == 0) GUILayout.Label("Nobody available (soldiers and royals can't spy).", UIStyle.LabelSmall);
    }

    // ---------------- SCOUTS ----------------
    static readonly string[] Directions = { "North", "North-east", "East", "South-east", "South", "South-west", "West", "North-west" };

    static void DrawScouts(float width)
    {
        var km = KingdomManager.Instance;
        int found = 0, total = 0;
        foreach (var k in km.Kingdoms) { total++; if (k.discovered) found++; }
        GUILayout.Label("Most of the world is hidden. Scouts walk far out and come back, revealing land and kingdoms on the way. " +
                        "Watchtowers reveal land around them too.", UIStyle.LabelSmall);
        GUILayout.Label("Kingdoms found: " + found + " / " + total, UIStyle.LabelBold);

        TabWindowUI.Header("Out scouting");
        bool any = false;
        foreach (var v in VillagerManager.Instance.All)
            if (v.IsScouting) { any = true; GUILayout.Label(v.Data.FullName, UIStyle.Label); }
        if (!any) GUILayout.Label("Nobody is out scouting.", UIStyle.LabelSmall);

        TabWindowUI.Header("Send a scout (fastest walkers are just anyone free)");
        var pool = new List<Villager>();
        foreach (var v in VillagerManager.Instance.All) if (v.CanWork && !v.IsScouting) pool.Add(v);
        pool.Sort((a, b) => b.Data.GetSkill(Skill.Gathering).level.CompareTo(a.Data.GetSkill(Skill.Gathering).level));
        if (pool.Count == 0) { GUILayout.Label("Nobody free to send.", UIStyle.LabelSmall); return; }
        Villager scout = pool[0];
        GUILayout.Label("Next scout: " + scout.Data.FullName + " (" + scout.JobName + "). They leave their job for the trip.", UIStyle.Label);
        GUILayout.BeginHorizontal();
        for (int i = 0; i < Directions.Length; i++)
        {
            int dir = i;
            if (GUILayout.Button(Directions[i], UIStyle.Button, GUILayout.Width(110f)))
                TabWindowUI.Later(() => SendScout(scout, dir));
            if (i == 3) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }

    static void SendScout(Villager v, int dir)
    {
        if (v == null || !v.IsAlive) return;
        var map = GridMap.Instance;
        float angle = (90f - dir * 45f) * Mathf.Deg2Rad;
        float reach = map.HalfSize * 0.85f;
        Vector3 target = new Vector3(Mathf.Cos(angle) * reach, 0f, Mathf.Sin(angle) * reach);
        v.Unassign();
        v.Brain.Scout(target);
        GameEvents.RaiseNotify(v.Data.FullName + " sets out to scout the " + Directions[dir].ToLower() + ".", GameEvents.News);
    }
}
