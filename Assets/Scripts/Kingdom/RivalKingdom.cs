// RivalKingdom.cs
// ------------------------------------------------------------
// One other kingdom in the world. Distant kingdoms are simulated as plain
// numbers (no walking villagers) so the phone stays fast: population,
// soldiers, their ruler, and how much they like you.
// ------------------------------------------------------------
using UnityEngine;

[System.Serializable]
public class RivalKingdom
{
    public int id;
    public string name;
    public Color color;           // clan colour
    public string direction;      // "north", "south-east"... (flavour for now)
    public int distance;          // days of travel (flavour for now)

    [Header("Ruler")]
    public string rulerName;
    public string dynasty;
    public int rulerAge;
    public RulerStats ruler;
    public string[] rulerTraits;
    public bool[] traitKnown = new bool[3];  // you learn their traits through envoys and spies

    [Header("Size")]
    public int population;
    public int soldiers;
    public float soldierQuality;  // how good one of their soldiers is (yours are about 3-6)

    [Header("Relations")]
    [Tooltip("-100 (hatred) to +100 (devoted).")]
    public float opinion;
    public TreatyStatus treaty = TreatyStatus.None;
    public bool atWar;
    public bool marriageTie;
    public KingdomFate fate = KingdomFate.Independent;
    public int envoyCooldown;     // seasons until you can send another envoy
    public int seasonsAtWar;

    [Header("What your spies think (may be wrong)")]
    public int estimatedSoldiers = -1;   // -1 = no spy report yet
    public float intelConfidence;        // 0..1
    public float roughGuessNoise;        // fixed error in your rough guess without spies

    [Header("Champion (for duels)")]
    public string championName = "";
    public float championPower;

    [Header("On the map")]
    public bool discovered;
    public Vector3 villagePosition;
    public float borderRadius = 8f;
    public string[] knownTechs = new string[0];

    public bool IsIndependent => fate == KingdomFate.Independent;
    public bool IsYours => fate == KingdomFate.United || fate == KingdomFate.Conquered;

    // Military strength used in battle.
    public float Strength => soldiers * soldierQuality + population * 0.15f;

    public string RulerTitle => "King " + rulerName + " " + dynasty;

    public string KnownTraitsText
    {
        get
        {
            var parts = new System.Collections.Generic.List<string>();
            for (int i = 0; i < rulerTraits.Length; i++) parts.Add(traitKnown[i] ? rulerTraits[i] : "?");
            return string.Join(", ", parts);
        }
    }

    public bool HasTrait(string trait)
    {
        foreach (var t in rulerTraits) if (t == trait) return true;
        return false;
    }

    // Reveals one unknown trait. Returns the trait, or null if all were known.
    public string RevealTrait()
    {
        for (int i = 0; i < rulerTraits.Length; i++)
        {
            if (!traitKnown[i]) { traitKnown[i] = true; return rulerTraits[i]; }
        }
        return null;
    }

    public string OpinionText
    {
        get
        {
            if (opinion >= 70f) return "Devoted";
            if (opinion >= 40f) return "Friendly";
            if (opinion >= 10f) return "Warm";
            if (opinion > -10f) return "Neutral";
            if (opinion > -40f) return "Cold";
            if (opinion > -70f) return "Hostile";
            return "Hateful";
        }
    }

    public string StatusText
    {
        get
        {
            switch (fate)
            {
                case KingdomFate.Vassal: return "Your vassal";
                case KingdomFate.United: return "United with you";
                case KingdomFate.Conquered: return "Conquered";
                case KingdomFate.Collapsed: return "Collapsed";
            }
            if (atWar) return "AT WAR";
            if (treaty == TreatyStatus.Alliance) return "Allied";
            if (treaty == TreatyStatus.TradePact) return "Trade pact";
            return "No treaty";
        }
    }

    public void ChangeOpinion(float amount)
    {
        opinion = Mathf.Clamp(opinion + amount, -100f, 100f);
    }
}
