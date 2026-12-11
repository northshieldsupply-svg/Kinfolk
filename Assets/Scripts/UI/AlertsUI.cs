// AlertsUI.cs
// ------------------------------------------------------------
// Messages stacked on the left side of the screen (agreed design:
// red = urgent, yellow = needs attention, blue = news).
//   * tap a message to jump the camera to where it happened (and dismiss it)
//   * the BELL button opens the log of the last 150 messages
//   * blue and yellow messages can be muted in Settings (they still go in the log)
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class AlertsUI : MonoBehaviour
{
    public static AlertsUI Instance { get; private set; }

    public class Alert
    {
        public string text;
        public Color color;
        public float shownAt;
        public Vector3? where;
        public string date;
    }

    public int maxShown = 5;
    public float secondsVisible = 12f;

    readonly List<Alert> alerts = new List<Alert>();
    public readonly List<Alert> Log = new List<Alert>();
    bool logOpen;
    Vector2 logScroll;

    void Awake()
    {
        Instance = this;
        GameEvents.NotifyAt += OnNotify;
    }

    void OnDestroy() => GameEvents.NotifyAt -= OnNotify;

    void OnNotify(string text, Color color, Vector3? where)
    {
        var a = new Alert { text = text, color = color, shownAt = Time.unscaledTime, where = where,
                            date = GameClock.Instance != null ? GameClock.Instance.DateText : "" };
        Log.Insert(0, a);
        if (Log.Count > 150) Log.RemoveAt(Log.Count - 1);
        if (where.HasValue && MinimapUI.Instance != null) MinimapUI.Instance.Ping(where.Value, color);

        if (color == GameEvents.News && Settings.MuteNews) return;
        if (color == GameEvents.Attention && Settings.MuteAttention) return;
        alerts.Insert(0, a);
        if (alerts.Count > maxShown) alerts.RemoveAt(alerts.Count - 1);
    }

    static void JumpTo(Vector3 where)
    {
        var cam = Camera.main != null ? Camera.main.GetComponent<BirdsEyeCamera>() : null;
        if (cam != null) cam.LookAt(where);
    }

    void OnGUI()
    {
        UIStyle.Begin();
        alerts.RemoveAll(a => Time.unscaledTime - a.shownAt > secondsVisible);

        // Bell / log button
        Rect bell = new Rect(8f, 52f, 90f, 30f);
        if (GUI.Button(bell, logOpen ? "Close log" : "Log (" + Log.Count + ")", logOpen ? UIStyle.ButtonSelected : UIStyle.Button)) logOpen = !logOpen;
        UIBlocker.Block(bell);

        if (logOpen) { DrawLog(); return; }

        float y = 88f;
        for (int i = 0; i < alerts.Count; i++)
        {
            Alert a = alerts[i];
            Rect r = new Rect(8f, y, 300f, 46f);
            UIStyle.DrawPanel(r);

            Color old = GUI.color;
            GUI.color = a.color;
            GUI.DrawTexture(new Rect(r.x, r.y, 6f, r.height), Texture2D.whiteTexture);
            GUI.color = old;

            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                if (a.where.HasValue) JumpTo(a.where.Value);
                alerts.RemoveAt(i);
                break;
            }
            GUI.Label(new Rect(r.x + 14f, r.y + 4f, r.width - 20f, r.height - 6f), a.text + (a.where.HasValue ? "  >" : ""), UIStyle.LabelSmall);
            y += r.height + 6f;
        }
    }

    void DrawLog()
    {
        Rect panel = new Rect(8f, 88f, 420f, UIStyle.Height - 88f - BottomBarUI.BarHeight - 16f);
        UIStyle.DrawPanel(panel);
        GUILayout.BeginArea(new Rect(panel.x + 8f, panel.y + 6f, panel.width - 16f, panel.height - 12f));
        logScroll = GUILayout.BeginScrollView(logScroll);
        foreach (var a in Log)
        {
            Color old = GUI.contentColor;
            GUI.contentColor = Color.Lerp(a.color, Color.white, 0.4f);
            if (GUILayout.Button(a.date + ": " + a.text, UIStyle.LabelSmall) && a.where.HasValue) JumpTo(a.where.Value);
            GUI.contentColor = old;
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}
