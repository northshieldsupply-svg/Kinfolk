// TutorialUI.cs
// ------------------------------------------------------------
// A guided first ten minutes. Each step says what to do and ticks itself
// off when you've done it (or press Next on the info-only steps).
// Skip it any time; restart it from the Menu.
// ------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public class TutorialUI : MonoBehaviour
{
    public static TutorialUI Instance { get; private set; }

    class Step
    {
        public string text;
        public Func<bool> done;   // null = press Next
    }

    readonly List<Step> steps = new List<Step>();
    int index;
    bool active;
    public static bool PeopleTabOpened;

    void Awake()
    {
        Instance = this;
        Define();
        active = !Settings.TutorialDone;
    }

    public void Restart() { index = 0; active = true; }

    static int Count(BuildingType t) => BuildingManager.Instance.CountOfType(t);

    void Define()
    {
        void S(string text, Func<bool> done = null) => steps.Add(new Step { text = text, done = done });

        S("Welcome to Kinfolk! You rule a small clan. Drag to move the camera, scroll (or pinch) to zoom. The game is running: use the speed buttons top right.");
        S("Food first. Tap BUILD, choose Food > Farm, and place it near your Chieftain's Hut.", () => Count(BuildingType.Farm) > 0);
        S("When the farm is built, tap it. In its Workers list, the best farmers are at the top: tap Assign on a few.", () =>
        {
            foreach (var b in BuildingManager.Instance.All) if (b.Def.type == BuildingType.Farm && b.Workers.Count > 0) return true;
            return false;
        });
        S("Winter is deadly for the homeless. Build a House (Homes tab).", () => Count(BuildingType.House) > 0);
        S("You need wood for building AND firewood in winter. Build a Woodcutter next to a forest.", () => Count(BuildingType.Woodcutter) > 0);
        S("Open the People tab (bottom) and press OPTIMIZE WORKFORCE: it gives every job to the best person.", () => PeopleTabOpened);
        S("Food spoils! A Granary keeps it fresh, and eating different foods (vegetables, meat, bread) makes people happier.", () => Count(BuildingType.Granary) > 0 || Count(BuildingType.HuntingLodge) > 0 || Count(BuildingType.GatherersHut) > 0);
        S("You're not alone. Open Diplomacy and send an envoy to a neighbour. Explore (Military > Scouts) to find more kingdoms.", () =>
        {
            foreach (var k in KingdomManager.Instance.Kingdoms) if (k.envoyCooldown > 0) return true;
            return false;
        });
        S("The red face/number in the top bar is happiness. Tap a villager to see why they feel that way. Tap a building to upgrade it (levels 1-5).");
        S("Everything is recorded in the Hall of Records (Records tab). Your goal: rule the whole world before the asteroid strikes in year 600. Good luck!");
    }

    void OnGUI()
    {
        if (!active || index >= steps.Count) return;
        if (PopupUI.IsOpen || (MilitaryManager.Instance != null && MilitaryManager.Instance.BattleRunning)) return;
        var step = steps[index];
        if (step.done != null && step.done()) { Advance(); return; }

        UIStyle.Begin();
        float w = UIStyle.Width;
        Rect r = new Rect(w / 2f - 260f, 52f, 520f, 92f);
        UIStyle.DrawPanel(r);
        GUI.Label(new Rect(r.x + 12f, r.y + 6f, r.width - 24f, 56f), "Tutorial " + (index + 1) + "/" + steps.Count + ":  " + step.text, UIStyle.LabelSmall);
        if (step.done == null && GUI.Button(new Rect(r.xMax - 210f, r.yMax - 32f, 100f, 26f), "Next", UIStyle.Button)) Advance();
        if (GUI.Button(new Rect(r.xMax - 104f, r.yMax - 32f, 96f, 26f), "Skip", UIStyle.Button)) { active = false; Settings.TutorialDone = true; }
    }

    void Advance()
    {
        index++;
        if (SoundManager.Instance != null) SoundManager.Instance.PlayChime();
        if (index >= steps.Count) { active = false; Settings.TutorialDone = true; }
    }
}
