// SettingsUI.cs
// ------------------------------------------------------------
// The menu (top-left "Menu" button): save, load, new game, and settings:
//   * auto-pause on big events (on/off)
//   * mute blue (news) or yellow (attention) alerts
//   * sound volume / mute
//   * restart the tutorial
// ------------------------------------------------------------
using UnityEngine;

public class SettingsUI : MonoBehaviour
{
    public static SettingsUI Instance { get; private set; }
    public bool IsOpen { get; set; }
    int confirmNew;

    void Awake() => Instance = this;

    void OnGUI()
    {
        if (!IsOpen) return;
        GUI.depth = -50;
        UIStyle.Begin();
        float w = UIStyle.Width, h = UIStyle.Height;
        Rect panel = new Rect(w / 2f - 230f, 60f, 460f, 540f);
        UIStyle.DrawPanel(panel);
        float x = panel.x + 20f, y = panel.y + 12f, bw = panel.width - 40f;

        GUI.Label(new Rect(x, y, 300f, 32f), "Menu", UIStyle.Title);
        if (GUI.Button(new Rect(panel.xMax - 46f, panel.y + 8f, 38f, 32f), "X", UIStyle.Button)) { IsOpen = false; return; }
        y += 44f;

        if (GUI.Button(new Rect(x, y, bw / 2f - 5f, 40f), "Save game", UIStyle.Button)) { SaveSystem.SaveGame(); }
        GUI.enabled = SaveSystem.HasSave;
        if (GUI.Button(new Rect(x + bw / 2f + 5f, y, bw / 2f - 5f, 40f), "Load last save", UIStyle.Button)) { IsOpen = false; SaveSystem.LoadGame(); return; }
        GUI.enabled = true;
        y += 48f;
        if (GUI.Button(new Rect(x, y, bw, 40f), confirmNew == 0 ? "New game" : "Tap again: start a NEW game (unsaved progress is lost)", UIStyle.Button))
        {
            if (++confirmNew >= 2) { confirmNew = 0; IsOpen = false; GameOverManager.NewGame(); return; }
        }
        y += 56f;

        GUI.Label(new Rect(x, y, bw, 26f), "Settings", UIStyle.LabelBold); y += 30f;
        Settings.AutoPauseOnBigEvents = Toggle(ref y, x, bw, Settings.AutoPauseOnBigEvents, "Auto-pause on big events (plots, disasters, deaths)");
        Settings.MuteNews = Toggle(ref y, x, bw, Settings.MuteNews, "Mute blue news alerts (still in the log)");
        Settings.MuteAttention = Toggle(ref y, x, bw, Settings.MuteAttention, "Mute yellow attention alerts (still in the log)");
        Settings.SoundMuted = Toggle(ref y, x, bw, Settings.SoundMuted, "Mute all sound");

        GUI.Label(new Rect(x, y, 120f, 26f), "Volume", UIStyle.Label);
        float vol = GUI.HorizontalSlider(new Rect(x + 120f, y + 8f, bw - 130f, 20f), Settings.Volume, 0f, 1f);
        if (Mathf.Abs(vol - Settings.Volume) > 0.001f) Settings.Volume = vol;
        y += 36f;

        if (GUI.Button(new Rect(x, y, bw, 38f), "Restart the tutorial", UIStyle.Button)) { Settings.TutorialDone = false; if (TutorialUI.Instance != null) TutorialUI.Instance.Restart(); IsOpen = false; }
        y += 48f;

        GUI.Label(new Rect(x, y, bw, 60f), "Saves are kept in:\n" + Application.persistentDataPath, UIStyle.LabelSmall);
    }

    static bool Toggle(ref float y, float x, float w, bool value, string label)
    {
        bool v = GUI.Toggle(new Rect(x, y, w, 28f), value, "  " + label, UIStyle.Label);
        y += 32f;
        return v;
    }
}
