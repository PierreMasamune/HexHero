using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]   // ★ so it draws in Edit mode (not just Play mode)
public class TerrainRenderer : MonoBehaviour
{
    [SerializeField] private HexGridManager grid;
    [SerializeField] private HexTerrainMap terrainMap;
    [SerializeField] private float yOffset = 0.015f;
    [SerializeField] private float sizeShrink = 0.98f;

    // Shader that maps a terrain's sheet onto the board by world position.
    // Lives in Assets/Resources/Shaders so it is always included in builds.
    private const string SheetShaderName = "HexHero/TerrainSheet";

    private Mesh flatHex;
    private Shader sheetShader;
    private readonly Dictionary<TerrainDefinition, Material> matCache = new();
    private readonly HashSet<TerrainDefinition> updatedThisFrame = new();

    private void OnEnable()
    {
        if (flatHex == null) flatHex = BuildFlatHexMesh();
    }

    private void OnDisable()
    {
        // Clean up the materials this component generated (avoids leaks in Edit mode).
        foreach (var m in matCache.Values) DestroyMaterial(m);
        matCache.Clear();
    }

    private void Update()
    {
        if (grid == null || terrainMap == null) return;
        if (flatHex == null) flatHex = BuildFlatHexMesh();

        float scale = grid.CellSize * sizeShrink;
        updatedThisFrame.Clear();

        foreach (var cell in grid.AllCells())
        {
            var t = terrainMap.GetTerrain(cell);
            if (t == null) continue;

            // The default terrain (Plains) used to be skipped so the grid's own top colour showed.
            // It is now drawn only when it has a sheet; without one, nothing changes.
            if (t == terrainMap.DefaultTerrain && t.sheet == null) continue;

            var mat = GetMaterial(t);
            if (mat == null) continue;

            var trs = Matrix4x4.TRS(grid.CellToWorld(cell) + Vector3.up * yOffset,
                                    Quaternion.identity, Vector3.one * scale);
            Graphics.DrawMesh(flatHex, trs, mat, 0);
        }
    }

    private Material GetMaterial(TerrainDefinition t)
    {
        if (t.material != null) return t.material;

        bool wantSheet = t.sheet != null && GetSheetShader() != null;

        if (matCache.TryGetValue(t, out var m) && m != null)
        {
            bool isSheet = m.shader == sheetShader && sheetShader != null;
            if (isSheet == wantSheet)
            {
                if (wantSheet) ApplySheetSettings(m, t);
                return m;
            }

            // The sheet was added or removed in the Inspector: rebuild this material.
            DestroyMaterial(m);
            matCache.Remove(t);
        }

        m = wantSheet ? CreateSheetMaterial(t) : CreateColorMaterial(t);
        if (m != null) matCache[t] = m;
        return m;
    }

    // ------------------------------------------------------------------
    //  Sheet material (painted texture, picked by world position)
    // ------------------------------------------------------------------

    private Shader GetSheetShader()
    {
        if (sheetShader == null) sheetShader = Shader.Find(SheetShaderName);
        return sheetShader;
    }

    private Material CreateSheetMaterial(TerrainDefinition t)
    {
        var m = new Material(sheetShader) { name = $"TerrainSheet_{t.terrainName}", hideFlags = HideFlags.DontSave };
        ApplySheetSettings(m, t);
        return m;
    }

    private void ApplySheetSettings(Material m, TerrainDefinition t)
    {
        // Settings can change in the Inspector at any time, so refresh once per frame per terrain.
        if (!updatedThisFrame.Add(t)) return;

        // Flat-top hexes sit 1.5 × cellSize apart horizontally, so "N hexes across" = N × 1.5 × cellSize.
        float hexStep = grid.CellSize * 1.5f;

        m.SetTexture("_BaseMap", t.sheet);
        m.SetColor("_BaseColor", t.sheetTint);
        m.SetFloat("_SheetWorldSize", Mathf.Max(0.1f, t.sheetSizeInHexes) * hexStep);
        m.SetVector("_SheetOffset", new Vector4(t.sheetOffset.x * hexStep, t.sheetOffset.y * hexStep, 0f, 0f));
        m.SetFloat("_RandomPick", t.randomPick ? 1f : 0f);
        m.SetFloat("_RandomSeed", t.randomSeed);
    }

    // ------------------------------------------------------------------
    //  Colour material (old behaviour, used when a terrain has no sheet)
    // ------------------------------------------------------------------

    private static Material CreateColorMaterial(TerrainDefinition t)
    {
        var shader = Shader.Find("Sprites/Default")
                     ?? Shader.Find("Unlit/Transparent")
                     ?? Shader.Find("Unlit/Color");
        if (shader == null) return null;

        var m = new Material(shader) { name = $"Terrain_{t.terrainName}", hideFlags = HideFlags.DontSave };
        if (m.HasProperty("_Color")) m.SetColor("_Color", t.color);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", t.color);
        return m;
    }

    private static void DestroyMaterial(Material m)
    {
        if (m == null) return;
        if (Application.isPlaying) Destroy(m);
        else DestroyImmediate(m);
    }

    private static Mesh BuildFlatHexMesh()
    {
        var m = new Mesh { name = "TerrainFlatHex", hideFlags = HideFlags.DontSave };
        var v = new Vector3[7];
        v[0] = Vector3.zero;
        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.Deg2Rad * 60f * i;
            v[i + 1] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        }
        var t = new int[18];
        for (int i = 0; i < 6; i++)
        {
            t[i * 3 + 0] = 0;
            t[i * 3 + 1] = 1 + ((i + 1) % 6);
            t[i * 3 + 2] = 1 + i;
        }
        m.vertices = v;
        m.triangles = t;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}
