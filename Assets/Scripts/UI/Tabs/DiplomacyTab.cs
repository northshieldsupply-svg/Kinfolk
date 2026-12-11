// DiplomacyTab.cs
// ------------------------------------------------------------
// Every known kingdom, how much they like you, and what you can do:
// envoys, gifts, trade pacts, alliances, royal marriages, uniting the
// kingdoms in peace... or war, as a last resort.
// ------------------------------------------------------------
using UnityEngine;

public static class DiplomacyTab
{
    static int selectedId = -1;

    public static void Draw(float width)
    {
        var km = KingdomManager.Instance;
        GUILayout.Label("Diplomacy first: envoys and gifts raise opinion, then trade pact, alliance, and finally uniting your kingdoms. " +
                        "War angers everyone and makes other kingdoms plot against you.", UIStyle.LabelSmall);
        GUILayout.Label("Gold: " + ResourceBank.Instance.GetDisplay(ResourceType.Gold) + "   (+" + km.GoldIncomePerSeason() + " per season)", UIStyle.LabelBold);

        RivalKingdom selected = null;

        // ---- List ----
        GUILayout.Space(6f);
        int hidden = 0;
        foreach (var k in km.Kingdoms)
        {
            if (!k.discovered) { hidden++; continue; }
            if (k.id == selectedId) selected = k;
            GUILayout.BeginHorizontal();

            // Clan colour swatch
            Rect sw = GUILayoutUtility.GetRect(14f, 26f, GUILayout.Width(14f));
            Color old = GUI.color;
            GUI.color = k.fate == KingdomFate.Collapsed ? Color.gray : k.color;
            GUI.DrawTexture(new Rect(sw.x, sw.y + 4f, 12f, 18f), Texture2D.whiteTexture);
            GUI.color = old;

            int id = k.id;
            if (GUILayout.Button(k.name, k.id == selectedId ? UIStyle.ButtonSelected : UIStyle.Button, GUILayout.Width(150f)))
                { selectedId = selectedId == id ? -1 : id; TabWindowUI.Redraw(); }

            GUILayout.Label(k.StatusText, k.atWar ? UIStyle.LabelBold : UIStyle.LabelSmall, GUILayout.Width(120f));
            if (k.IsIndependent || k.fate == KingdomFate.Vassal)
            {
                GUILayout.Label(k.OpinionText + " (" + Mathf.RoundToInt(k.opinion) + ")", UIStyle.LabelSmall, GUILayout.Width(120f));
                TabWindowUI.Bar((k.opinion + 100f) / 200f, OpinionColor(k.opinion), 120f);
                GUILayout.Space(10f);
                GUILayout.Label("Strength: " + StrengthGuess(k), UIStyle.LabelSmall);
            }
            GUILayout.EndHorizontal();
        }

        if (hidden > 0)
            GUILayout.Label(hidden + " more kingdoms are out there, not yet found. Send scouts (Military tab) or build watchtowers.", UIStyle.LabelSmall);
        if (selected != null) DrawDetail(selected, width);
        else GUILayout.Label("Tap a kingdom to see its ruler and what you can do.", UIStyle.LabelSmall);
    }

    static void DrawDetail(RivalKingdom k, float width)
    {
        var km = KingdomManager.Instance;
        TabWindowUI.Header(k.name + "  -  " + k.StatusText);
        GUILayout.Label("Ruler: " + k.RulerTitle + ", age " + k.rulerAge + "    Lies " + k.distance + " days to the " + k.direction + ".", UIStyle.Label);
        GUILayout.Label("Known traits: " + k.KnownTraitsText + "   (envoys and spies learn more)", UIStyle.LabelSmall);
        if (k.marriageTie) GUILayout.Label("Your houses are joined by a royal marriage.", UIStyle.LabelSmall);

        if (k.fate == KingdomFate.Collapsed || k.IsYours)
        {
            GUILayout.Label(k.fate == KingdomFate.Collapsed ? "This kingdom is gone. Its lands lie empty." : "This kingdom is now part of yours.", UIStyle.Label);
            return;
        }

        GUILayout.Label("Opinion of you: " + k.OpinionText + " (" + Mathf.RoundToInt(k.opinion) + ")", UIStyle.Label);
        GUILayout.Label("Their strength: " + StrengthGuess(k) + "    Population about " + RoundGuess(k.population, k.intelConfidence), UIStyle.Label);

        if (k.fate == KingdomFate.Vassal)
        {
            GUILayout.Label("They pay you " + Game.Settings.goldPerVassal + " gold every season. If they grow too unhappy they may rebel. Gifts keep them calm.", UIStyle.LabelSmall);
            GUILayout.BeginHorizontal();
            ActionButton("Gift " + KingdomManager.GiftGold + " gold", true, () => km.SendGift(k, false));
            ActionButton("Gift " + KingdomManager.GiftFood + " food", true, () => km.SendGift(k, true));
            GUILayout.EndHorizontal();
            return;
        }

        TabWindowUI.Header("Actions");
        GUILayout.BeginHorizontal();
        ActionButton(k.envoyCooldown > 0 ? "Envoy (next season)" : "Send envoy (" + KingdomManager.EnvoyCost + " gold)",
                     k.envoyCooldown == 0, () => km.SendEnvoy(k));
        ActionButton("Gift " + KingdomManager.GiftGold + " gold", true, () => km.SendGift(k, false));
        ActionButton("Gift " + KingdomManager.GiftFood + " food", true, () => km.SendGift(k, true));
        GUILayout.EndHorizontal();

        if (!k.atWar)
        {
            GUILayout.BeginHorizontal();
            if (k.treaty == TreatyStatus.None)
                ActionButton("Propose trade pact (needs " + Mathf.RoundToInt(km.TradePactNeeds) + ")", true, () => km.ProposeTradePact(k));
            if (k.treaty == TreatyStatus.TradePact)
                ActionButton("Propose alliance (needs " + Mathf.RoundToInt(km.AllianceNeeds) + ")", true, () => km.ProposeAlliance(k));
            if (!k.marriageTie)
                ActionButton("Royal marriage (needs " + Mathf.RoundToInt(km.MarriageNeeds) + ")", true, () => km.ProposeMarriage(k));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (k.treaty == TreatyStatus.Alliance)
                ActionButton("Unite our kingdoms (needs " + Mathf.RoundToInt(km.UnionNeeds(k)) + ")", true, () => km.ProposeUnion(k));
            ActionButton("Declare war", true, () => km.DeclareWar(k));
            GUILayout.EndHorizontal();
            GUILayout.Label("\"Needs\" is the opinion they must have of you. A king with better Diplomacy needs less.", UIStyle.LabelSmall);
        }
        else
        {
            GUILayout.BeginHorizontal();
            ActionButton("Offer peace (" + KingdomManager.PeaceCost + " gold)", true, () => km.OfferPeace(k));
            ActionButton("Attack! (Military)", true, () => MilitaryManager.Instance.StartBattle(k, weAttack: true));
            GUILayout.EndHorizontal();
            GUILayout.Label("At war for " + k.seasonsAtWar + " seasons. They may attack you each season.", UIStyle.LabelSmall);
        }
    }

    static void ActionButton(string label, bool enabled, System.Action action)
    {
        bool was = GUI.enabled;
        GUI.enabled = enabled;
        if (GUILayout.Button(label, UIStyle.Button, GUILayout.Height(34f)))
            TabWindowUI.Later(action);
        GUI.enabled = was;
    }

    static Color OpinionColor(float o)
    {
        return o >= 0f ? Color.Lerp(new Color(0.8f, 0.8f, 0.5f), new Color(0.4f, 0.9f, 0.4f), o / 100f)
                       : Color.Lerp(new Color(0.8f, 0.8f, 0.5f), new Color(0.95f, 0.3f, 0.25f), -o / 100f);
    }

    // Without a spy you only get a rough (possibly wrong) feeling.
    public static string StrengthGuess(RivalKingdom k)
    {
        if (k.estimatedSoldiers >= 0)
            return "about " + k.estimatedSoldiers + " soldiers (" + Mathf.RoundToInt(k.intelConfidence * 100f) + "% sure)";

        float ours = Mathf.Max(1f, MilitaryManager.Instance.DefenseStrength());
        float ratio = k.Strength * (1f + k.roughGuessNoise) / ours;
        if (ratio < 0.6f) return "seems weaker (guess)";
        if (ratio < 1.4f) return "seems similar (guess)";
        return "seems stronger (guess)";
    }

    static string RoundGuess(int value, float confidence)
    {
        if (confidence > 0.7f) return value.ToString();
        int step = confidence > 0.3f ? 5 : 10;
        return (Mathf.RoundToInt(value / (float)step) * step).ToString();
    }
}
