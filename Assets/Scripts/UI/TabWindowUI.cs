// TabWindowUI.cs
// ------------------------------------------------------------
// The big window that opens from the bottom bar tabs:
//   Kingdom | People | Diplomacy | Military | Records
//
// Each tab's contents are drawn by its own file in UI/Tabs/.
//
// IMPORTANT for anyone adding buttons: Unity's OnGUI draws each frame
// several times. If a button changes a list WHILE it's being drawn,
// Unity gets confused. So buttons don't act straight away: they call
//     TabWindowUI.Later(() => DoTheThing());
// and the action runs safely in the next Update.
// ------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public enum GameTab
{
    None,
    Kingdom,
    People,
    Diplomacy,
    Military,
    Records,
}

public class TabWindowUI : MonoBehaviour
{
    public static TabWindowUI Instance { get; private set; }

    public GameTab Open { get; private set; } = GameTab.None;
    public bool IsOpen => Open != GameTab.None;

    static readonly List<Action> pending = new List<Action>();
    Vector2 scroll;

    void Awake() => Instance = this;

    // Queue an action to run after drawing (see note at the top).
    public static void Later(Action a) => pending.Add(a);

    void Update()
    {
        if (pending.Count == 0) return;
        var todo = pending.ToArray();
        pending.Clear();
        foreach (var a in todo) a();
    }

    public void Toggle(GameTab tab)
    {
        if (Open == tab) { Close(); return; }
        Open = tab;
        if (tab == GameTab.People) TutorialUI.PeopleTabOpened = true;
        scroll = Vector2.zero;
        SelectionManager.Instance.ClearSelection();
        if (BottomBarUI.Instance != null) BottomBarUI.Instance.BuildMenuOpen = false;
    }

    public void Close() => Open = GameTab.None;

    // Close the window and show a villager in the world.
    public void ShowVillager(Villager v)
    {
        if (v == null || v.IsAway) return;
        Close();
        SelectionManager.Instance.Select(v);
        var cam = Camera.main != null ? Camera.main.GetComponent<BirdsEyeCamera>() : null;
        if (cam != null) cam.LookAt(v.transform.position);
    }

    void OnGUI()
    {
        if (!IsOpen) return;
        if (BuildingPlacer.Instance != null && BuildingPlacer.Instance.IsPlacing) return;
        if (MilitaryManager.Instance != null && MilitaryManager.Instance.BattleRunning) return;

        UIStyle.Begin();
        float w = UIStyle.Width;
        float top = 54f;
        float bottom = UIStyle.Height - BottomBarUI.BarHeight - 8f;
        float width = Mathf.Min(900f, w - 24f);
        Rect panel = new Rect((w - width) / 2f, top, width, bottom - top);
        UIStyle.DrawPanel(panel);

        GUI.Label(new Rect(panel.x + 14f, panel.y + 8f, 400f, 32f), Open.ToString(), UIStyle.Title);
        if (GUI.Button(new Rect(panel.xMax - 46f, panel.y + 6f, 38f, 32f), "X", UIStyle.Button))
        {
            Close();
            return;
        }

        GUILayout.BeginArea(new Rect(panel.x + 12f, panel.y + 44f, panel.width - 24f, panel.height - 52f));
        scroll = GUILayout.BeginScrollView(scroll);
        float inner = panel.width - 60f;

        switch (Open)
        {
            case GameTab.Kingdom: KingdomTab.Draw(inner); break;
            case GameTab.People: PeopleTab.Draw(inner); break;
            case GameTab.Diplomacy: DiplomacyTab.Draw(inner); break;
            case GameTab.Military: MilitaryTab.Draw(inner); break;
            case GameTab.Records: RecordsTab.Draw(inner); break;
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    // ---------- Shared little helpers for the tabs ----------

    public static void Header(string text)
    {
        GUILayout.Space(8f);
        GUILayout.Label(text, UIStyle.LabelBold);
    }

    public static void Bar(float fraction, Color color, float width)
    {
        Rect r = GUILayoutUtility.GetRect(width, 12f, GUILayout.Width(width));
        r.y += 5f;
        UIStyle.Bar(r, fraction, color);
    }

    // A row of buttons where one is selected (used for sub-tabs and sorting).
    public static void Choice(ref int current, string[] labels, float buttonWidth = 120f)
    {
        int picked = current;
        GUILayout.BeginHorizontal();
        for (int i = 0; i < labels.Length; i++)
        {
            if (GUILayout.Button(labels[i], i == current ? UIStyle.ButtonSelected : UIStyle.Button, GUILayout.Width(buttonWidth)))
                picked = i;
        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        if (picked != current) { current = picked; Redraw(); }
    }

    // Call right after changing what the window shows: stops this draw pass
    // so Unity starts fresh next frame with the new contents.
    public static void Redraw() => GUIUtility.ExitGUI();
}
