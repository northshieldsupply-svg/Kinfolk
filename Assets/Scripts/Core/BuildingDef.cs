// BuildingDef.cs
// ------------------------------------------------------------
// The "recipe card" for one type of building: what it costs, how big it is,
// how many people work there and what they make.
//
// The actual list of buildings lives in GameSettings.cs, so you can change
// numbers in the Unity Inspector without touching code.
// ------------------------------------------------------------
using UnityEngine;

[System.Serializable]
public class BuildingDef
{
    public BuildingType type;
    public string displayName = "Building";
    [TextArea] public string description = "";

    [Header("Look and size")]
    [Tooltip("Size in tiles (square). 2 = 2x2 tiles.")]
    public int size = 2;
    public Color color = Color.gray;
    public float height = 1.5f;

    [Header("Cost and construction")]
    public int costWood = 20;
    public int costStone = 0;
    [Tooltip("Seconds (at 1x speed) to finish building it.")]
    public float buildSeconds = 10f;
    [Tooltip("Can the player build this from the Build menu?")]
    public bool buildable = true;

    [Header("Work")]
    public int maxWorkers = 0;
    [Tooltip("The skill used for this job. Better skill = faster work.")]
    public Skill jobSkill = Skill.Gathering;
    [Tooltip("Attribute that also helps with this job.")]
    public AttributeType jobAttribute = AttributeType.Strength;
    public ResourceType produces = ResourceType.Wood;
    [Tooltip("How much one worker makes per work cycle (then carries it to storage).")]
    public int amountPerCycle = 0;
    [Tooltip("Seconds of work (at 1x, average skill) for one cycle.")]
    public float workSeconds = 15f;
    [Tooltip("If true, this building can't produce in winter (frozen fields).")]
    public bool stopsInWinter = false;

    [Header("Nearby nature bonus (Woodcutter needs trees, Quarry needs rocks)")]
    [Tooltip("Nature that makes this building work better. None = not needed.")]
    public NatureKind needsNearby = NatureKind.None;
    public float nearbyRadius = 10f;
    [Tooltip("This many nearby objects = 100% speed. Fewer = slower.")]
    public int nearbyForFullSpeed = 6;

    [Header("Other roles")]
    [Tooltip("Villagers can drop off resources here.")]
    public bool isStorage = false;
    [Tooltip("How many villagers can live here.")]
    public int housing = 0;
    [Tooltip("The royal seat (later holds the Hall of Records and council).")]
    public bool isRoyalSeat = false;
}
