// PeopleTab.cs
// ------------------------------------------------------------
// Everyone in your kingdom in one list. Sort by name, age, job, health
// or best skill, filter to idle people or soldiers, tap a name to find
// them in the world. The OPTIMIZE WORKFORCE button reshuffles jobs so
// everyone does what they're best at.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public static class PeopleTab
{
    static int sort;     // 0 name, 1 age, 2 job, 3 health, 4 best skill, 5 happiness
    static int filter;   // 0 all, 1 working, 2 idle, 3 soldiers, 4 away, 5 royals
    static readonly string[] SortNames = { "Name", "Age", "Job", "Health", "Best skill", "Happiness" };
    static readonly string[] FilterNames = { "All", "Working", "Idle", "Soldiers", "Away", "Royals" };

    public static void Draw(float width)
    {
        var vm = VillagerManager.Instance;
        int idle = vm.GetIdleWorkers().Count;

        GUILayout.Label("Population " + vm.Population + "   -   idle workers " + idle + "   -   homeless " + vm.HomelessCount, UIStyle.Label);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("OPTIMIZE WORKFORCE", UIStyle.ButtonBig, GUILayout.Width(280f), GUILayout.Height(40f)))
            TabWindowUI.Later(() => WorkforceOptimizer.Optimize());
        GUILayout.Label("Gives every job to the best person for it. Farms are filled first. Soldiers, spies and royals are left alone.",
                        UIStyle.LabelSmall, GUILayout.Width(width - 300f));
        GUILayout.EndHorizontal();

        GUILayout.Space(6f);
        GUILayout.BeginHorizontal();
        GUILayout.Label("Show:", UIStyle.LabelSmall, GUILayout.Width(50f));
        TabWindowUI.Choice(ref filter, FilterNames, 100f);
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        GUILayout.Label("Sort:", UIStyle.LabelSmall, GUILayout.Width(50f));
        TabWindowUI.Choice(ref sort, SortNames, 100f);
        GUILayout.EndHorizontal();

        var list = new List<Villager>();
        foreach (var v in vm.All) if (PassesFilter(v)) list.Add(v);
        list.Sort(Compare);

        // Column headings
        GUILayout.Space(6f);
        GUILayout.BeginHorizontal();
        GUILayout.Label("Name", UIStyle.LabelBold, GUILayout.Width(230f));
        GUILayout.Label("Age", UIStyle.LabelBold, GUILayout.Width(45f));
        GUILayout.Label("Job", UIStyle.LabelBold, GUILayout.Width(170f));
        GUILayout.Label("Health", UIStyle.LabelBold, GUILayout.Width(110f));
        GUILayout.Label("Best skill", UIStyle.LabelBold, GUILayout.Width(170f));
        GUILayout.Label("Mood", UIStyle.LabelBold, GUILayout.Width(60f));
        GUILayout.EndHorizontal();

        foreach (var v in list)
        {
            VillagerData d = v.Data;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(d.DisplayName + (d.IsRoyal ? " " + d.surname : ""), UIStyle.Button, GUILayout.Width(230f)))
            {
                Villager target = v;
                TabWindowUI.Later(() => TabWindowUI.Instance.ShowVillager(target));
            }
            GUILayout.Label(d.age.ToString(), UIStyle.LabelSmall, GUILayout.Width(45f));
            GUILayout.Label(v.JobName, UIStyle.LabelSmall, GUILayout.Width(170f));
            TabWindowUI.Bar(d.health / 100f, d.health > 50f ? new Color(0.4f, 0.85f, 0.4f) : new Color(0.95f, 0.35f, 0.3f), 100f);
            GUILayout.Space(10f);
            Skill best = BestSkill(d);
            SkillValue sv = d.GetSkill(best);
            GUILayout.Label(best + " " + sv.LevelInt + "/" + sv.potential, UIStyle.LabelSmall, GUILayout.Width(170f));
            Color oc = GUI.color;
            GUI.color = HappinessManager.FaceColor(d.happiness);
            GUILayout.Label(HappinessManager.Face(d.happiness) + " " + Mathf.RoundToInt(d.happiness), UIStyle.LabelSmall, GUILayout.Width(60f));
            GUI.color = oc;
            GUILayout.EndHorizontal();
        }
        if (list.Count == 0) GUILayout.Label("Nobody here.", UIStyle.LabelSmall);
    }

    static bool PassesFilter(Villager v)
    {
        switch (filter)
        {
            case 1: return v.Workplace != null;
            case 2: return v.CanWork && v.Workplace == null;
            case 3: return v.IsSoldier;
            case 4: return v.IsAway;
            case 5: return v.Data.IsRoyal;
            default: return true;
        }
    }

    static int Compare(Villager a, Villager b)
    {
        switch (sort)
        {
            case 1: return b.Data.age.CompareTo(a.Data.age);
            case 2: return string.Compare(a.JobName, b.JobName, System.StringComparison.Ordinal);
            case 3: return a.Data.health.CompareTo(b.Data.health); // sickest first
            case 5: return a.Data.happiness.CompareTo(b.Data.happiness); // unhappiest first
            case 4: return b.Data.GetSkill(BestSkill(b.Data)).level.CompareTo(a.Data.GetSkill(BestSkill(a.Data)).level);
            default: return string.Compare(a.Data.FullName, b.Data.FullName, System.StringComparison.Ordinal);
        }
    }

    public static Skill BestSkill(VillagerData d)
    {
        Skill best = Skill.Farming;
        float bestLevel = -1f;
        foreach (Skill s in System.Enum.GetValues(typeof(Skill)))
        {
            float l = d.GetSkill(s).level;
            if (l > bestLevel) { bestLevel = l; best = s; }
        }
        return best;
    }
}
