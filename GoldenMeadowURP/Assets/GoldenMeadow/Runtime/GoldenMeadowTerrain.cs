using UnityEngine;
using UnityEngine.Rendering;

public static class GoldenMeadowTerrain
{
    private const float RiverLevel = -0.11f;
    private const float MinimumZ = -48f;
    private const float MaximumZ = 53f;

    private static float RiverCenter(float z) => 8.5f + 2.35f * Mathf.Sin(z * 0.147f - 0.36f);
    private static float RiverWidth(float z) => 3.3f + 0.52f * Mathf.Sin(z * 0.19f + 0.31f);
    private static float BankDistance(float x, float z) => Mathf.Abs(x - RiverCenter(z)) / RiverWidth(z);

    private static float PathDistance(float x, float z)
    {
        float center = -3.2f - 0.30f * z + 1.65f * Mathf.Sin(0.23f * z + 0.55f);
        return Mathf.Abs(x - center + 0.21f * Mathf.Sin(z * 1.6f));
    }

    public static float Height(float x, float z)
    {
        float meadow = 0.42f + 0.23f * Mathf.Sin(x * 0.25f + z * 0.075f);
        meadow += 0.22f * Mathf.Sin(z * 0.21f + x * 0.12f);
        meadow += 0.98f * Smooth(2f, 18f, z) * Smooth(0f, 12f, -x);
        return Mathf.Lerp(-0.81f, meadow, Smooth(0.54f, 1.22f, BankDistance(x, z)));
    }

    public static float FieldMask(float x, float z)
    {
        float dryBank = Smooth(0.91f, 1.26f, BankDistance(x, z));
        float path = Smooth(0.81f, 1.62f, PathDistance(x, z));
        float yard = Smooth(0.75f, 1.22f, new Vector2((x + 6f) / 2.7f, (z - 8.5f) / 2.6f).magnitude);
        return dryBank * path * yard;
    }

    public static void Build(Transform parent, Material land, Material water)
    {
        AddSurface(parent, "Painted meadow and dirt path", TerrainMesh(), land);
        AddSurface(parent, "Shallow river", RiverMesh(), water);
    }

    private static Mesh TerrainMesh()
    {
        const int columns = 253;
        const int rows = 253;
        var positions = new Vector3[columns * rows];
        var colors = new Color[positions.Length];
        var triangles = new int[(columns - 1) * (rows - 1) * 6];
        Color olive = Srgb(0x7C923F);
        Color green = Srgb(0x627D42);
        Color ochre = Srgb(0xA9A153);
        Color pathColor = Srgb(0xD6B783);
        Color bankColor = Srgb(0xBCAC72);

        int triangle = 0;
        for (int row = 0; row < rows; row++)
        for (int column = 0; column < columns; column++)
        {
            int index = row * columns + column;
            float x = Mathf.Lerp(-52f, 52f, column / (columns - 1f));
            float z = Mathf.Lerp(MinimumZ, MaximumZ, row / (rows - 1f));
            positions[index] = new Vector3(x, Height(x, z), z);

            float patches = Mathf.PerlinNoise(x * 0.16f + 18f, z * 0.18f + 31f);
            float flecks = Mathf.PerlinNoise(x * 1.19f + 4f, z * 1.24f + 17f);
            Color field = Color.Lerp(green, olive, Smooth(0.15f, 0.72f, patches));
            field = Color.Lerp(field, ochre, Smooth(0.46f, 0.95f, patches) * 0.65f);
            float bank = 1f - Smooth(0.79f, 1.22f, BankDistance(x, z) + (flecks - 0.5f) * 0.10f);
            float path = 1f - Smooth(0.81f, 1.42f, PathDistance(x, z) + (flecks - 0.5f) * 0.25f);
            float yard = 1f - Smooth(0.65f, 1.08f, new Vector2((x + 6f) / 2.7f, (z - 8.5f) / 2.6f).magnitude);
            Color dryLand = Color.Lerp(field, pathColor, Mathf.Max(path, yard * 0.84f));
            colors[index] = Color.Lerp(dryLand, bankColor, bank) * Mathf.Lerp(0.90f, 1.09f, flecks);

            if (row == 0 || column == 0)
                continue;

            triangles[triangle++] = index - columns - 1;
            triangles[triangle++] = index - 1;
            triangles[triangle++] = index;
            triangles[triangle++] = index - columns - 1;
            triangles[triangle++] = index;
            triangles[triangle++] = index - columns;
        }

        var mesh = new Mesh { name = "Painted terrain" };
        mesh.vertices = positions;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        return mesh;
    }

    private static Mesh RiverMesh()
    {
        const int rows = 186;
        var positions = new Vector3[rows * 2];
        var uv = new Vector2[positions.Length];
        var triangles = new int[(rows - 1) * 6];
        int triangle = 0;
        for (int row = 0; row < rows; row++)
        {
            float z = Mathf.Lerp(MinimumZ, MaximumZ, row / (rows - 1f));
            float center = RiverCenter(z);
            float width = RiverWidth(z) * 1.24f;
            int index = row * 2;
            positions[index] = new Vector3(center - width, RiverLevel, z);
            positions[index + 1] = new Vector3(center + width, RiverLevel, z);
            uv[index] = new Vector2(-1.24f, z);
            uv[index + 1] = new Vector2(1.24f, z);
            if (row == 0)
                continue;

            triangles[triangle++] = index - 2;
            triangles[triangle++] = index;
            triangles[triangle++] = index + 1;
            triangles[triangle++] = index - 2;
            triangles[triangle++] = index + 1;
            triangles[triangle++] = index - 1;
        }

        var mesh = new Mesh { name = "Meandering shallows" };
        mesh.vertices = positions;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        return mesh;
    }

    private static void AddSurface(Transform parent, string name, Mesh mesh, Material material)
    {
        var surface = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        surface.transform.SetParent(parent, false);
        surface.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = surface.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static Color Srgb(int rgb)
    {
        var color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        return ((Color)color).linear;
    }

    private static float Smooth(float minimum, float maximum, float value) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(minimum, maximum, value));
}
