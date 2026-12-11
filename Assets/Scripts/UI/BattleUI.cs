// BattleUI.cs
// ------------------------------------------------------------
// The battle window. The game pauses and you watch the tug-of-war
// MOMENTUM bar swing between your army (left, your colour) and the enemy
// (right, their colour). No odds are shown beforehand.
// When it's over you see the result, and if their army is destroyed you
// choose: conquer them (their people join you) or make them a vassal.
// ------------------------------------------------------------
using UnityEngine;

public class BattleUI : MonoBehaviour
{
    void OnGUI()
    {
        var mm = MilitaryManager.Instance;
        if (mm == null || mm.CurrentBattle == null) return;
        Battle b = mm.CurrentBattle;

        GUI.depth = -100; // draw on top of every other panel
        UIStyle.Begin();
        float w = UIStyle.Width;
        float h = UIStyle.Height;

        // Dim the whole screen and block taps to the world.
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.45f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
        GUI.color = old;
        UIBlocker.Block(new Rect(0f, 0f, w, h));

        DrawPanel(mm, b, w, h);

        // An invisible full-screen button (drawn last, so the window's own
        // buttons get first pick) swallows clicks so the speed buttons and
        // panels behind can't be pressed during the battle.
        GUI.Button(new Rect(0f, 0f, w, h), GUIContent.none, GUIStyle.none);
    }

    void DrawPanel(MilitaryManager mm, Battle b, float w, float h)
    {
        Color old = GUI.color;

        float pw = Mathf.Min(720f, w - 40f);
        float ph = 330f;
        Rect panel = new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
        UIStyle.DrawPanel(panel);

        string title = b.isDuel ? "Champion duel with " + b.enemy.name : b.weAttack ? "Battle at " + b.enemy.name : b.enemy.name + " attacks!";
        GUI.Label(new Rect(panel.x + 20f, panel.y + 12f, pw - 40f, 32f), title, UIStyle.Title);

        string ours = b.militia ? "Your villagers (militia)" : "Your army";
        var rightStyle = new GUIStyle(UIStyle.LabelBold) { alignment = TextAnchor.UpperRight };
        if (b.isDuel)
        {
            // Agreed: once the duel starts, both champions' real strength is revealed.
            GUI.Label(new Rect(panel.x + 20f, panel.y + 56f, pw / 2f - 30f, 26f),
                      b.champion.Data.DisplayName + " (power " + b.ourStrength.ToString("0.0") + ")", UIStyle.LabelBold);
            GUI.Label(new Rect(panel.x + pw / 2f + 10f, panel.y + 56f, pw / 2f - 30f, 26f),
                      b.enemyChampion + " (power " + b.theirStrength.ToString("0.0") + ")", rightStyle);
        }
        else
        {
            GUI.Label(new Rect(panel.x + 20f, panel.y + 56f, pw / 2f - 30f, 26f), ours + ": " + mm.OurRemaining(b) + " / " + b.ourStart, UIStyle.LabelBold);
            GUI.Label(new Rect(panel.x + pw / 2f + 10f, panel.y + 56f, pw / 2f - 30f, 26f),
                      b.enemy.name + ": " + mm.TheirRemaining(b) + " / " + b.theirStart, rightStyle);
        }

        // ---- Momentum bar (tug of war) ----
        Rect bar = new Rect(panel.x + 20f, panel.y + 92f, pw - 40f, 34f);
        GUI.color = b.enemy.color;
        GUI.DrawTexture(bar, Texture2D.whiteTexture);
        GUI.color = KingdomManager.Instance.PlayerColor;
        GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * b.momentum, bar.height), Texture2D.whiteTexture);
        // Centre line and the "rope knot" marker
        GUI.color = new Color(1f, 1f, 1f, 0.6f);
        GUI.DrawTexture(new Rect(bar.x + bar.width / 2f - 1f, bar.y - 4f, 2f, bar.height + 8f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(bar.x + bar.width * b.momentum - 4f, bar.y - 6f, 8f, bar.height + 12f), Texture2D.whiteTexture);
        GUI.color = old;

        string sway;
        if (b.momentum > 0.65f) sway = "Your side is pushing them back!";
        else if (b.momentum < 0.35f) sway = "Your side is being driven back!";
        else sway = "The battle hangs in the balance...";
        if (b.finished) sway = "";
        GUI.Label(new Rect(panel.x + 20f, panel.y + 134f, pw - 40f, 26f), sway, UIStyle.Label);

        if (!b.finished)
        {
            GUI.Label(new Rect(panel.x + 20f, panel.y + ph - 40f, pw - 40f, 26f), "The game is paused while the battle plays out.", UIStyle.LabelSmall);
            return;
        }

        // ---- Result ----
        GUI.Label(new Rect(panel.x + 20f, panel.y + 140f, pw - 40f, 110f), b.result, UIStyle.Label);

        if (b.enemyBroken && !b.isDuel)
        {
            if (GUI.Button(new Rect(panel.x + 20f, panel.y + ph - 62f, pw / 2f - 30f, 46f), "Conquer them (people join you)", UIStyle.Button))
                mm.CloseBattle(1);
            if (GUI.Button(new Rect(panel.x + pw / 2f + 10f, panel.y + ph - 62f, pw / 2f - 30f, 46f), "Make them a vassal (they pay you)", UIStyle.Button))
                mm.CloseBattle(2);
        }
        else
        {
            if (GUI.Button(new Rect(panel.x + pw / 2f - 100f, panel.y + ph - 62f, 200f, 46f), "Continue", UIStyle.ButtonBig))
                mm.CloseBattle(0);
        }
    }
}
