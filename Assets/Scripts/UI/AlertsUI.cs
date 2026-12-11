// AlertsUI.cs
// ------------------------------------------------------------
// Messages stacked on the left side of the screen (agreed design:
// red = urgent, yellow = needs attention, blue = news).
// Each message fades after a while; tap one to dismiss it.
//
// Later: icons, tap-to-jump-camera, the bell log and muting categories.
// ------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

public class AlertsUI : MonoBehaviour
{
    class Alert
    {
        public string text;
        public Color color;
        public float shownAt;
    }

    public int maxShown = 5;
    public float secondsVisible = 12f;

    readonly List<Alert> alerts = new List<Alert>();

    void Awake() => GameEvents.Notify += OnNotify;
    void OnDestroy() => GameEvents.Notify -= OnNotify;

    void OnNotify(string text, Color color)
    {
        alerts.Insert(0, new Alert { text = text, color = color, shownAt = Time.unscaledTime });
        if (alerts.Count > maxShown) alerts.RemoveAt(alerts.Count - 1);
    }

    void OnGUI()
    {
        // Drop old messages (real time, so they still fade while paused).
        alerts.RemoveAll(a => Time.unscaledTime - a.shownAt > secondsVisible);
        if (alerts.Count == 0) return;

        UIStyle.Begin();
        float y = 56f;
        for (int i = 0; i < alerts.Count; i++)
        {
            Alert a = alerts[i];
            Rect r = new Rect(8f, y, 300f, 46f);
            UIStyle.DrawPanel(r);

            // Coloured stripe on the left edge.
            Color old = GUI.color;
            GUI.color = a.color;
            GUI.DrawTexture(new Rect(r.x, r.y, 6f, r.height), Texture2D.whiteTexture);
            GUI.color = old;

            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { alerts.RemoveAt(i); break; }
            GUI.Label(new Rect(r.x + 14f, r.y + 4f, r.width - 20f, r.height - 6f), a.text, UIStyle.LabelSmall);
            y += r.height + 6f;
        }
    }
}
