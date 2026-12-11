// TopBarUI.cs
// ------------------------------------------------------------
// The bar across the top of the screen (agreed layout, simplified):
//   left:   clan name
//   middle: food (with trend arrow), wood, stone, population
//   right:  date, season progress, and the speed buttons (pause/1x/2x/4x)
//
// Iron, gold, happiness, the asteroid countdown and the extra-resources
// dropdown get added here as those systems are built.
// ------------------------------------------------------------
using UnityEngine;

public class TopBarUI : MonoBehaviour
{
    const float BarHeight = 46f;

    void OnGUI()
    {
        UIStyle.Begin();
        float w = UIStyle.Width;

        Rect bar = new Rect(0f, 0f, w, BarHeight);
        UIStyle.DrawPanel(bar);

        // ---- Clan name ----
        var king = VillagerManager.Instance.King;
        string clan = king != null ? "Clan " + king.Data.surname : "Kinfolk";
        GUI.Label(new Rect(12f, 10f, 156f, 30f), clan, UIStyle.LabelBold);

        // ---- Resources ----
        var bank = ResourceBank.Instance;
        float x = 170f;
        x = DrawFood(x);
        x = DrawValue(x, "Wood", bank.GetDisplay(ResourceType.Wood).ToString());
        x = DrawValue(x, "Stone", bank.GetDisplay(ResourceType.Stone).ToString());
        x = DrawValue(x, "Gold", bank.GetDisplay(ResourceType.Gold).ToString(), 100f);

        string pop = VillagerManager.Instance.Population.ToString();
        int homeless = VillagerManager.Instance.HomelessCount;
        if (homeless > 0) pop += " (" + homeless + " homeless)";
        DrawValue(x, "People", pop, 190f);

        // ---- Date + season bar ----
        var clock = GameClock.Instance;
        float right = w - 250f;
        GUI.Label(new Rect(right - 190f, 4f, 180f, 24f), clock.DateText, UIStyle.LabelBold);
        Color seasonColor = clock.IsWinter ? new Color(0.75f, 0.85f, 1f) : new Color(0.55f, 0.8f, 0.4f);
        UIStyle.Bar(new Rect(right - 190f, 30f, 170f, 7f), clock.SeasonProgress, seasonColor);

        // ---- Speed buttons ----
        DrawSpeedButton(new Rect(w - 244f, 6f, 56f, 34f), "II", GameSpeed.Paused);
        DrawSpeedButton(new Rect(w - 184f, 6f, 56f, 34f), "1x", GameSpeed.Normal);
        DrawSpeedButton(new Rect(w - 124f, 6f, 56f, 34f), "2x", GameSpeed.Fast);
        DrawSpeedButton(new Rect(w - 64f, 6f, 56f, 34f), "4x", GameSpeed.VeryFast);
    }

    float DrawValue(float x, string name, string value, float width = 110f)
    {
        GUI.Label(new Rect(x, 12f, width, 26f), name + ": " + value, UIStyle.Label);
        return x + width;
    }

    // Food shows an arrow: green up if farms are making more than people will
    // eat this season, red down if not.
    float DrawFood(float x)
    {
        var bank = ResourceBank.Instance;
        var clock = GameClock.Instance;
        float progress = Mathf.Max(0.1f, clock.SeasonProgress);
        float producedThisSeason = Mathf.Max(0f, bank.ChangeThisSeason(ResourceType.Food));
        float projected = producedThisSeason / progress;   // guess for the whole season
        float needed = FoodSystem.Instance.FoodNeededThisSeason();

        bool goingUp = projected >= needed;
        string arrow = goingUp ? "(+)" : "(-)"; // plain characters work with every font
        Color old = GUI.contentColor;
        GUI.Label(new Rect(x, 12f, 110f, 26f), "Food: " + bank.GetDisplay(ResourceType.Food), UIStyle.Label);
        GUI.contentColor = goingUp ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.45f, 0.4f);
        GUI.Label(new Rect(x + 92f, 12f, 30f, 26f), arrow, UIStyle.Label);
        GUI.contentColor = old;
        return x + 130f;
    }

    void DrawSpeedButton(Rect r, string text, GameSpeed speed)
    {
        bool active = GameClock.Instance.Speed == speed;
        if (GUI.Button(r, text, active ? UIStyle.ButtonSelected : UIStyle.Button))
            GameClock.Instance.SetSpeed(speed);
    }
}
