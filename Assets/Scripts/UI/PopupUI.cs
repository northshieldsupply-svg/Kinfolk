// PopupUI.cs
// ------------------------------------------------------------
// Big centred pop-up windows for important moments: choosing an heir,
// game over, victory, a plot uncovered, a duel challenge...
//
// Any script can show one:
//     PopupUI.Show("Title", "Text", new PopupUI.Choice("OK", () => {...}));
// The game pauses while a pop-up is open and resumes when it closes.
// ------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

public class PopupUI : MonoBehaviour
{
    public static PopupUI Instance { get; private set; }

    public class Choice
    {
        public string label;
        public Action action;
        public Choice(string label, Action action) { this.label = label; this.action = action; }
    }

    class Popup
    {
        public string title, body;
        public Choice[] choices;
        public bool keepPaused;
    }

    readonly List<Popup> queue = new List<Popup>();
    GameSpeed speedBefore = GameSpeed.Normal;
    Vector2 scroll;

    public static bool IsOpen => Instance != null && Instance.queue.Count > 0;

    void Awake() => Instance = this;

    public static void Show(string title, string body, params Choice[] choices)
    {
        if (Instance == null) return;
        if (choices == null || choices.Length == 0) choices = new[] { new Choice("OK", null) };
        if (Instance.queue.Count == 0)
        {
            Instance.speedBefore = GameClock.Instance.Speed;
            GameClock.Instance.SetSpeed(GameSpeed.Paused);
        }
        Instance.queue.Add(new Popup { title = title, body = body, choices = choices });
    }

    // Like Show, but the game stays paused afterwards (game over screen).
    public static void ShowFinal(string title, string body, params Choice[] choices)
    {
        Show(title, body, choices);
        if (Instance != null && Instance.queue.Count > 0) Instance.queue[Instance.queue.Count - 1].keepPaused = true;
    }

    void OnGUI()
    {
        if (queue.Count == 0) return;
        if (MilitaryManager.Instance != null && MilitaryManager.Instance.BattleRunning) return; // battle window first
        Popup p = queue[0];

        GUI.depth = -90;
        UIStyle.Begin();
        float w = UIStyle.Width, h = UIStyle.Height;

        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.5f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
        GUI.color = old;
        UIBlocker.Block(new Rect(0f, 0f, w, h));

        float pw = Mathf.Min(640f, w - 40f);
        int rows = Mathf.CeilToInt(p.choices.Length / 2f);
        float ph = Mathf.Min(h - 60f, 230f + rows * 52f);
        Rect panel = new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
        UIStyle.DrawPanel(panel);

        GUI.Label(new Rect(panel.x + 20f, panel.y + 12f, pw - 40f, 32f), p.title, UIStyle.Title);
        float bodyH = ph - 70f - rows * 52f;
        GUILayout.BeginArea(new Rect(panel.x + 20f, panel.y + 52f, pw - 40f, bodyH));
        scroll = GUILayout.BeginScrollView(scroll);
        GUILayout.Label(p.body, UIStyle.Label);
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        float bw = (pw - 60f) / 2f;
        for (int i = 0; i < p.choices.Length; i++)
        {
            int row = i / 2, col = i % 2;
            bool alone = p.choices.Length == 1 || (i == p.choices.Length - 1 && p.choices.Length % 2 == 1);
            float x = alone ? panel.x + (pw - bw) / 2f : panel.x + 20f + col * (bw + 20f);
            Rect r = new Rect(x, panel.y + ph - rows * 52f - 8f + row * 52f, bw, 44f);
            if (GUI.Button(r, p.choices[i].label, UIStyle.Button))
            {
                queue.RemoveAt(0);
                scroll = Vector2.zero;
                var action = p.choices[i].action;
                if (queue.Count == 0 && !p.keepPaused)
                    GameClock.Instance.SetSpeed(speedBefore == GameSpeed.Paused ? GameSpeed.Normal : speedBefore);
                if (action != null) action();
                break;
            }
        }

        // Swallow other clicks.
        GUI.Button(new Rect(0f, 0f, w, h), GUIContent.none, GUIStyle.none);
    }
}
