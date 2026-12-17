using UnityEngine;

public enum TerrainType { Plains, Forest, Mountain, Water, Vine }

[CreateAssetMenu(fileName = "Terrain_", menuName = "HexHero/Terrain Definition")]
public class TerrainDefinition : ScriptableObject
{
    [Header("Identity")]
    public string terrainName = "Plains";
    public TerrainType terrainType = TerrainType.Plains;
    public Sprite icon;
    [TextArea] public string description;

    [Header("Movement")]
    [Tooltip("Movement points to enter. -1 = impassable (water).")]
    public int movementCost = 1;

    [Header("Combat — applies to units standing ON this terrain")]
    [Range(0, 90)]
    [Tooltip("Percent damage reduction. 20 = incoming damage reduced by 20%.")]
    public int damageReductionPercent = 0;

    [Tooltip("Damage dealt to any unit that ENDS its movement on this cell. " +
             "Fires once per move, not per turn.")]
    public int entryDamage = 0;

    [Header("Visuals")]
    public Color color = Color.white;
    [Tooltip("Optional override material. Leave blank to auto-generate from color (or from the sheet below).")]
    public Material material;

    [Header("Sheet (painted texture)")]
    [Tooltip("Big painted texture for this terrain. Each hex shows the part of the sheet under it, " +
             "so tiles of the same type all look different. Leave empty to use the color above.")]
    public Texture2D sheet;

    [Tooltip("How many hexes across one copy of the sheet covers. Bigger = larger details on the board.")]
    [Min(0.1f)] public float sheetSizeInHexes = 8f;

    [Tooltip("Shifts which part of the sheet lands on the board (in hexes). Use it to move a nice area into view.")]
    public Vector2 sheetOffset = Vector2.zero;

    [Tooltip("Multiplied with the sheet. Leave white to show the art exactly as painted.")]
    public Color sheetTint = Color.white;

    [Tooltip("ON: each hex picks its own random spot on the sheet and a random 60° turn (no visible repeat, " +
             "but tiles don't join up).\nOFF: the sheet is laid across the board like a carpet (tiles join up).")]
    public bool randomPick = false;

    [Tooltip("Change this number to reshuffle which spot each hex picks (only used when Random Pick is on).")]
    public int randomSeed = 0;

    public bool IsPassable => movementCost >= 0;
}