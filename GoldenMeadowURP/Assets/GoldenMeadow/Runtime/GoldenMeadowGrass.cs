using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

public static class GoldenMeadowGrass
{
    private const float CellSize = 0.50f;
    private const float MinX = -24f;
    private const float MinZ = -22f;
    private const int Columns = 96;
    private const int Rows = 96;
    private const int ChunkSize = 16;

    public static void Build(
        Transform parent,
        Material material,
        Func<float, float, float> height,
        Func<float, float, float> fieldMask)
    {
        for (int startRow = 0; startRow < Rows; startRow += ChunkSize)
        for (int startColumn = 0; startColumn < Columns; startColumn += ChunkSize)
        {
            var data = new BladeMesh();
            var random = new Random(17473 + startRow * 139 + startColumn * 47);
            int endRow = Mathf.Min(Rows, startRow + ChunkSize);
            int endColumn = Mathf.Min(Columns, startColumn + ChunkSize);
            for (int row = startRow; row < endRow; row++)
            for (int column = startColumn; column < endColumn; column++)
            {
                float x = MinX + (column + Next(random)) * CellSize;
                float z = MinZ + (row + Next(random)) * CellSize;
                float mask = Mathf.Clamp01(fieldMask(x, z));
                float patch = Mathf.PerlinNoise(x * 0.28f + 29.2f, z * 0.30f + 67.1f);
                float density = mask * Mathf.Lerp(0.54f, 1.0f, patch);
                if (Next(random) < density)
                    AddTuft(data, random, height, fieldMask, new Vector2(x, z), patch);
            }

            if (data.VertexCount == 0)
                continue;

            string name = $"Grass patch {startColumn / ChunkSize + 1}-{startRow / ChunkSize + 1}";
            var patchObject = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            patchObject.transform.SetParent(parent, false);
            patchObject.GetComponent<MeshFilter>().sharedMesh = data.ToMesh(name);
            var renderer = patchObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
        }
    }

    private static void AddTuft(
        BladeMesh data,
        Random random,
        Func<float, float, float> groundHeight,
        Func<float, float, float> fieldMask,
        Vector2 center,
        float patch)
    {
        int bladeCount = random.Next(5, 9);
        float clusterHeight = Mathf.Lerp(0.43f, 0.86f, patch * 0.59f + Next(random) * 0.41f);
        float rotation = Next(random) * 2f * Mathf.PI;
        float patchColor = Mathf.Lerp(0.24f, 0.94f, patch);
        bool tallSeedHead = Next(random) < 0.20f;

        for (int blade = 0; blade < bladeCount; blade++)
        {
            float angle = rotation + blade * Mathf.PI * 2f / bladeCount + (Next(random) - 0.5f) * 0.65f;
            var heading = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            Vector3 root = new Vector3(center.x, 0, center.y) + heading * Mathf.Lerp(0.02f, 0.16f, Next(random));
            if (fieldMask(root.x, root.z) < 0.08f)
                continue;

            root.y = groundHeight(root.x, root.z) - 0.012f;
            float height = clusterHeight * Mathf.Lerp(0.65f, 1.18f, Next(random));
            float width = Mathf.Lerp(0.024f, 0.072f, Next(random));
            var palette = new Color(Mathf.Clamp01(patchColor + (Next(random) - 0.5f) * 0.58f), Next(random), 0);
            float phase = Next(random);

            if (tallSeedHead && blade == 0)
            {
                AddSeedStalk(data, root, heading, center, height * 1.26f, palette, phase);
                continue;
            }

            AddBlade(data, root, heading, center, height, width, palette, phase);
        }
    }

    private static void AddBlade(
        BladeMesh data, Vector3 root, Vector3 heading, Vector2 center,
        float height, float width, Color32 palette, float phase)
    {
        Vector3 across = new Vector3(-heading.z, 0, heading.x) * width;
        Vector3 normal = (Vector3.up * 0.86f - heading * 0.48f).normalized;
        Vector3 knee = root + Vector3.up * (height * 0.39f) + heading * (height * 0.09f);
        Vector3 shoulder = root + Vector3.up * (height * 0.73f) + heading * (height * 0.28f);
        Vector3 tip = root + Vector3.up * height + heading * (height * 0.64f);
        int first = data.VertexCount;
        data.Vertex(root - across * 0.43f, normal, 0, phase, center, palette);
        data.Vertex(root + across * 0.43f, normal, 0, phase, center, palette);
        data.Vertex(knee - across, normal, 0.39f, phase, center, palette);
        data.Vertex(knee + across, normal, 0.39f, phase, center, palette);
        data.Vertex(shoulder - across * 0.54f, normal, 0.73f, phase, center, palette);
        data.Vertex(shoulder + across * 0.54f, normal, 0.73f, phase, center, palette);
        data.Vertex(tip, normal, 1, phase, center, palette);
        data.Quad(first, first + 2);
        data.Quad(first + 2, first + 4);
        data.Triangle(first + 4, first + 6, first + 5);
    }

    private static void AddSeedStalk(
        BladeMesh data, Vector3 root, Vector3 heading, Vector2 center,
        float height, Color palette, float phase)
    {
        Vector3 across = new Vector3(-heading.z, 0, heading.x);
        Vector3 normal = (Vector3.up * 0.76f - heading * 0.65f).normalized;
        Vector3 baseOfHead = root + height * (0.73f * Vector3.up + 0.17f * heading);
        Vector3 topOfHead = root + height * (Vector3.up + 0.30f * heading);
        int first = data.VertexCount;
        data.Vertex(root - across * 0.014f, normal, 0, phase, center, palette);
        data.Vertex(root + across * 0.014f, normal, 0, phase, center, palette);
        data.Vertex(baseOfHead - across * 0.012f, normal, 0.73f, phase, center, palette);
        data.Vertex(baseOfHead + across * 0.012f, normal, 0.73f, phase, center, palette);
        data.Quad(first, first + 2);

        palette.b = 1;
        Vector3 middle = Vector3.Lerp(baseOfHead, topOfHead, 0.44f);
        first = data.VertexCount;
        data.Vertex(baseOfHead, normal, 0.73f, phase, center, palette);
        data.Vertex(middle - across * 0.053f, normal, 0.85f, phase, center, palette);
        data.Vertex(topOfHead, normal, 1, phase, center, palette);
        data.Vertex(middle + across * 0.053f, normal, 0.85f, phase, center, palette);
        data.Vertex(middle - heading * 0.044f, normal, 0.85f, phase, center, palette);
        data.Vertex(middle + heading * 0.044f, normal, 0.85f, phase, center, palette);
        data.Triangle(first, first + 1, first + 2);
        data.Triangle(first, first + 2, first + 3);
        data.Triangle(first, first + 4, first + 2);
        data.Triangle(first, first + 2, first + 5);
    }

    private static float Next(Random random) => (float)random.NextDouble();

    private sealed class BladeMesh
    {
        private readonly List<Vector3> positions = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> bladeData = new List<Vector2>();
        private readonly List<Vector2> anchors = new List<Vector2>();
        private readonly List<Color32> palette = new List<Color32>();
        private readonly List<int> indices = new List<int>();

        public int VertexCount => positions.Count;

        public void Vertex(Vector3 position, Vector3 normal, float height, float phase, Vector2 center, Color32 color)
        {
            positions.Add(position);
            normals.Add(normal);
            bladeData.Add(new Vector2(height, phase));
            anchors.Add(center);
            palette.Add(color);
        }

        public void Quad(int low, int high)
        {
            Triangle(low, high, low + 1);
            Triangle(low + 1, high, high + 1);
        }

        public void Triangle(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, bladeData);
            mesh.SetUVs(1, anchors);
            mesh.SetColors(palette);
            mesh.SetTriangles(indices, 0);
            Bounds bounds = mesh.bounds;
            bounds.Expand(new Vector3(1.7f, 0.4f, 1.7f));
            mesh.bounds = bounds;
            return mesh;
        }
    }
}
