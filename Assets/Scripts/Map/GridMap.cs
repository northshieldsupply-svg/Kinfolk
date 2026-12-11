// GridMap.cs
// ------------------------------------------------------------
// The tile grid the village is built on.
//
//  * Each tile ("cell") is 1 x 1 metre.
//  * The map is centred on (0,0,0). Cell (0,0) is the bottom-left corner.
//  * Keeps track of which cells have a building on them.
//  * Creates the ground, trees and rocks at the start.
//
// Later this becomes the chunked 1000 x 1000 map with fog of war.
// ------------------------------------------------------------
using UnityEngine;

public class GridMap : MonoBehaviour
{
    public static GridMap Instance { get; private set; }

    public int Size { get; private set; }
    public float HalfSize => Size / 2f;

    Building[,] occupied;   // which building sits on each cell (null = free)
    bool[,] blocked;        // land you can't build on (other kingdoms' villages and borders)
    public Texture2D GroundTexture { get; private set; }
    public int Seed { get; private set; }

    // Loading a saved game sets this before the map is made, so the same map comes back.
    public static int PendingSeed;
    Renderer groundRenderer;

    public Renderer GroundRenderer => groundRenderer;

    void Awake()
    {
        Instance = this;
        Size = Game.Settings.mapSize;
        occupied = new Building[Size, Size];
        blocked = new bool[Size, Size];

        // The map is made from a "seed" number: same seed = same map (used by saving).
        Seed = PendingSeed != 0 ? PendingSeed : Random.Range(1, int.MaxValue);
        PendingSeed = 0;
        Random.InitState(Seed);

        CreateGround();
        CreateNature();
        Random.InitState(System.Environment.TickCount); // everything after the map is random again
    }

    // ---------- Converting between world positions and cells ----------

    public Vector2Int WorldToCell(Vector3 world)
    {
        return new Vector2Int(Mathf.FloorToInt(world.x + HalfSize), Mathf.FloorToInt(world.z + HalfSize));
    }

    // World position of the bottom-left corner of a cell.
    public Vector3 CellToWorld(Vector2Int cell)
    {
        return new Vector3(cell.x - HalfSize, 0f, cell.y - HalfSize);
    }

    // World centre of a square footprint that starts at "cell" and is "size" tiles wide.
    public Vector3 FootprintCenter(Vector2Int cell, int size)
    {
        return CellToWorld(cell) + new Vector3(size / 2f, 0f, size / 2f);
    }

    // For placing: given where the player tapped, which cell should the
    // footprint start at so the building is centred under the finger?
    public Vector2Int FootprintOriginFromPoint(Vector3 world, int size)
    {
        Vector3 corner = world - new Vector3(size / 2f, 0f, size / 2f);
        return WorldToCell(corner + new Vector3(0.5f, 0f, 0.5f));
    }

    // ---------- Occupancy ----------

    public bool IsInside(Vector2Int cell) => cell.x >= 0 && cell.y >= 0 && cell.x < Size && cell.y < Size;

    public bool IsAreaFree(Vector2Int origin, int size)
    {
        for (int x = 0; x < size; x++)
            for (int y = 0; y < size; y++)
            {
                var c = new Vector2Int(origin.x + x, origin.y + y);
                if (!IsInside(c) || occupied[c.x, c.y] != null || blocked[c.x, c.y]) return false;
            }
        return true;
    }

    public void SetArea(Vector2Int origin, int size, Building building)
    {
        for (int x = 0; x < size; x++)
            for (int y = 0; y < size; y++)
                occupied[origin.x + x, origin.y + y] = building;
    }

    public Building GetBuildingAt(Vector2Int cell) => IsInside(cell) ? occupied[cell.x, cell.y] : null;

    // Marks a circle of land as not buildable (or buildable again).
    public void SetBlockedCircle(Vector3 centre, float radius, bool isBlocked)
    {
        Vector2Int c = WorldToCell(centre);
        int r = Mathf.CeilToInt(radius);
        for (int x = c.x - r; x <= c.x + r; x++)
            for (int y = c.y - r; y <= c.y + r; y++)
            {
                if (!IsInside(new Vector2Int(x, y))) continue;
                if ((x - c.x) * (x - c.x) + (y - c.y) * (y - c.y) <= r * r) blocked[x, y] = isBlocked;
            }
    }

    // Removes trees and rocks in a circle (to make room for a rival village).
    public void ClearNatureCircle(Vector3 centre, float radius)
    {
        for (int i = NatureNode.All.Count - 1; i >= 0; i--)
        {
            Vector3 d = NatureNode.All[i].transform.position - centre;
            d.y = 0f;
            if (d.magnitude <= radius) DestroyImmediate(NatureNode.All[i].gameObject);
        }
    }

    // Is this cell on a road? (people walk faster)
    public bool IsRoad(Vector3 world)
    {
        var b = GetBuildingAt(WorldToCell(world));
        return b != null && b.Def.type == BuildingType.Road && b.IsComplete;
    }

    // Removes trees and rocks standing where a building is placed.
    public void ClearNature(Vector2Int origin, int size)
    {
        Vector3 min = CellToWorld(origin);
        Vector3 max = min + new Vector3(size, 0f, size);
        for (int i = NatureNode.All.Count - 1; i >= 0; i--)
        {
            Vector3 p = NatureNode.All[i].transform.position;
            if (p.x >= min.x - 0.3f && p.x <= max.x + 0.3f && p.z >= min.z - 0.3f && p.z <= max.z + 0.3f)
                Destroy(NatureNode.All[i].gameObject); // OnDisable removes it from the list
        }
    }

    // ---------- Creating the world ----------

    void CreateGround()
    {
        // Unity's Plane is 10 x 10 metres, so scale it to the map size.
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.SetParent(transform);
        ground.transform.localScale = new Vector3(Size / 10f, 1f, Size / 10f);

        // A tiny checkerboard texture, one pixel per tile, so you can see the grid.
        // It's light grey so SeasonVisuals can tint it green in summer, white in winter.
        var tex = new Texture2D(Size, Size);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color a = new Color(1f, 1f, 1f);
        Color b = new Color(0.92f, 0.92f, 0.92f);
        for (int x = 0; x < Size; x++)
            for (int y = 0; y < Size; y++)
                tex.SetPixel(x, y, (x + y) % 2 == 0 ? a : b);
        tex.Apply();
        GroundTexture = tex;

        groundRenderer = ground.GetComponent<Renderer>();
        groundRenderer.material.mainTexture = tex;
        groundRenderer.material.color = new Color(0.36f, 0.62f, 0.3f);
    }

    void CreateNature()
    {
        Transform parent = new GameObject("Nature").transform;
        parent.SetParent(transform);
        float edge = HalfSize - 2f;
        float keepClear = 9f; // leave the village centre empty

        // Trees grow in a few clumps (forests) plus some loners.
        Vector3[] forests = new Vector3[5];
        for (int i = 0; i < forests.Length; i++)
            forests[i] = RandomPointAwayFromCentre(edge, keepClear + 6f);

        for (int i = 0; i < Game.Settings.treeCount; i++)
        {
            Vector3 p;
            if (i % 4 == 0) p = RandomPointAwayFromCentre(edge, keepClear);
            else
            {
                Vector2 o = Random.insideUnitCircle * 9f;
                p = forests[i % forests.Length] + new Vector3(o.x, 0f, o.y);
            }
            if (Mathf.Abs(p.x) > edge || Mathf.Abs(p.z) > edge || p.magnitude < keepClear) continue;
            CreateTree(parent, p);
        }

        // Rocks sit in two rocky areas.
        Vector3 rockyA = RandomPointAwayFromCentre(edge, keepClear + 4f);
        Vector3 rockyB = RandomPointAwayFromCentre(edge, keepClear + 4f);
        for (int i = 0; i < Game.Settings.rockCount; i++)
        {
            Vector2 o = Random.insideUnitCircle * 7f;
            Vector3 p = (i % 2 == 0 ? rockyA : rockyB) + new Vector3(o.x, 0f, o.y);
            if (Mathf.Abs(p.x) > edge || Mathf.Abs(p.z) > edge || p.magnitude < keepClear) continue;
            CreateRock(parent, p);
        }
    }

    Vector3 RandomPointAwayFromCentre(float edge, float minDistance)
    {
        for (int tries = 0; tries < 50; tries++)
        {
            Vector3 p = new Vector3(Random.Range(-edge, edge), 0f, Random.Range(-edge, edge));
            if (p.magnitude >= minDistance) return p;
        }
        return new Vector3(edge, 0f, edge);
    }

    void CreateTree(Transform parent, Vector3 pos)
    {
        GameObject tree = new GameObject("Tree");
        tree.transform.SetParent(parent);
        tree.transform.position = pos;
        tree.AddComponent<NatureNode>().kind = NatureKind.Tree;

        Shapes.Make(PrimitiveType.Cylinder, tree.transform, new Vector3(0f, 0.75f, 0f),
                    new Vector3(0.3f, 0.75f, 0.3f), new Color(0.45f, 0.3f, 0.18f));
        GameObject leaves = Shapes.Make(PrimitiveType.Sphere, tree.transform, new Vector3(0f, 2f, 0f),
                                        Vector3.one * Random.Range(1.4f, 2f), new Color(0.18f, 0.42f, 0.2f));
        leaves.name = "Leaves";
    }

    void CreateRock(Transform parent, Vector3 pos)
    {
        float s = Random.Range(0.6f, 1.4f);
        GameObject rock = Shapes.Make(PrimitiveType.Cube, parent, pos + Vector3.up * s * 0.3f,
                                      new Vector3(s, s * 0.6f, s * 0.8f), new Color(0.5f, 0.5f, 0.52f));
        rock.name = "Rock";
        rock.transform.rotation = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
        rock.AddComponent<NatureNode>().kind = NatureKind.Rock;
    }
}
