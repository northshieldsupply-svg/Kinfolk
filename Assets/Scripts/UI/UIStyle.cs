// UIStyle.cs
// ------------------------------------------------------------
// Shared look and sizing for the placeholder UI.
//
// The UI is drawn with Unity's simple "OnGUI" system so it works with zero
// setup (no Canvas, no prefabs). It's meant as a TEMPORARY UI to test the
// game; the final phone UI will be rebuilt properly later.
//
// Everything is laid out on a virtual screen 720 units tall and scaled to
// the real screen, so it's readable on both a PC and a phone.
// ------------------------------------------------------------
using UnityEngine;

public static class UIStyle
{
    public const float VirtualHeight = 720f;

    public static float Scale => Screen.height / VirtualHeight;
    public static float Width => Screen.width / Scale;   // virtual width
    public static float Height => VirtualHeight;

    public static GUIStyle Panel, Label, LabelSmall, LabelBold, Title, Button, ButtonBig, ButtonSelected;
    static Texture2D panelTex, selectedTex;

    // Call at the top of every OnGUI.
    public static void Begin()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
        if (Panel == null) CreateStyles();
    }

    static void CreateStyles()
    {
        panelTex = MakeTex(new Color(0.08f, 0.07f, 0.06f, 0.82f));
        selectedTex = MakeTex(new Color(0.85f, 0.65f, 0.2f, 0.95f));

        Panel = new GUIStyle(GUI.skin.box);
        Panel.normal.background = panelTex;
        Panel.padding = new RectOffset(10, 10, 8, 8);

        Label = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
        Label.normal.textColor = new Color(0.95f, 0.92f, 0.85f);

        LabelSmall = new GUIStyle(Label) { fontSize = 13 };
        LabelBold = new GUIStyle(Label) { fontStyle = FontStyle.Bold };
        Title = new GUIStyle(Label) { fontSize = 22, fontStyle = FontStyle.Bold };

        Button = new GUIStyle(GUI.skin.button) { fontSize = 16 };
        ButtonBig = new GUIStyle(Button) { fontSize = 20, fontStyle = FontStyle.Bold };
        ButtonSelected = new GUIStyle(Button);
        ButtonSelected.normal.background = selectedTex;
        ButtonSelected.normal.textColor = Color.black;
    }

    static Texture2D MakeTex(Color c)
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    // Draws a dark panel and tells the UIBlocker that taps here belong to the UI.
    public static void DrawPanel(Rect r)
    {
        GUI.Box(r, GUIContent.none, Panel);
        UIBlocker.Block(r);
    }

    // A simple horizontal bar (for progress, health...).
    public static void Bar(Rect r, float fraction, Color fill)
    {
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = fill;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fraction), r.height), Texture2D.whiteTexture);
        GUI.color = old;
    }
}
