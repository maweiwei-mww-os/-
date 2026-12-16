using System;
using System.Collections.Generic;
using UnityEngine;

public static class GoldenMeadowProps
{
    public static void Build(Transform parent, Func<float, float, float> height)
    {
        new Builder(parent, height).Build();
    }

    private sealed class Builder
    {
        private readonly Transform root;
        private readonly Func<float, float, float> height;
        private readonly Shader shader;
        private readonly Mesh cube;
        private readonly Mesh post;
        private readonly Mesh crown;
        private readonly Material foundation;
        private readonly Material plaster;
        private readonly Material oak;
        private readonly Material boards;
        private readonly Material slate;
        private readonly Material roofEdge;
        private readonly Material brass;
        private readonly Material bark;
        private readonly Material amber;
        private readonly Material gold;
        private readonly Material olive;

        public Builder(Transform parent, Func<float, float, float> height)
        {
            this.height = height;
            root = Group(parent, "Field shelter and hedgerow", Vector3.zero);
            shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("URP Lit is required for the meadow props.");

            foundation = Paint("Weathered limestone", 0x9F9A79);
            plaster = Paint("Sandy lime plaster", 0xE0BD83);
            oak = Paint("Smoked oak", 0x775039);
            boards = Paint("Sunlit oak", 0xA67649);
            slate = Paint("Blue-green shingles", 0x416E75);
            roofEdge = Paint("Roof ridge", 0x83A19A);
            brass = Paint("Old brass", 0xDAAF5B);
            bark = Paint("Hedgerow bark", 0x71533A);
            amber = Paint("Ochre leaves", 0xBD8047);
            gold = Paint("Honey leaves", 0xD9A450);
            olive = Paint("Olive leaves", 0x8D9252);

            cube = RadialMesh("Square timber", 4, new[] { -0.5f, 0.5f }, new[] { 0.707107f, 0.707107f });
            post = RadialMesh("Tapered wood", 7, new[] { -0.5f, 0.5f }, new[] { 0.5f, 0.36f });
            crown = RadialMesh("Faceted crown", 9,
                new[] { -0.65f, -0.34f, 0.08f, 0.59f, 0.96f },
                new[] { 0.30f, 0.79f, 1.0f, 0.73f, 0.15f }, uneven: true);
        }

        public void Build()
        {
            BuildShelter();
            BuildFence();
            BuildTree(-10.9f, 11.7f, 1.18f, amber, gold);
            BuildTree(-12.8f, 13.8f, 0.9f, olive, amber);
            BuildRocks();
        }

        private void BuildShelter()
        {
            Transform house = Group(root, "Round field granary", OnGround(-6.4f, 8.8f, -0.20f));
            house.localRotation = Quaternion.Euler(0f, -22f, 0f);

            Ring(house, "Limestone footing", foundation, 12,
                new[] { -0.30f, 0.27f, 0.38f }, new[] { 1.71f, 1.68f, 1.61f });
            Ring(house, "Lime-plastered wall", plaster, 12,
                new[] { 0.27f, 0.80f, 2.33f }, new[] { 1.56f, 1.61f, 1.51f });
            Ring(house, "Sill belt", oak, 12, new[] { 0.34f, 0.46f }, new[] { 1.64f, 1.63f });
            Ring(house, "Eaves belt", oak, 12, new[] { 2.13f, 2.35f }, new[] { 1.57f, 1.62f });

            for (int side = 0; side < 12; side++)
            {
                float angle = 15f + 30f * side;
                Quaternion bearing = Quaternion.Euler(0f, angle, 0f);
                Vector3 point = bearing * new Vector3(0f, 1.29f, -1.57f);
                Box(house, "Vertical oak brace", oak, point, new Vector3(0.12f, 1.82f, 0.12f), bearing);
            }

            Ring(house, "Low shadow under the overhang", oak, 12,
                new[] { 2.27f, 2.42f }, new[] { 1.84f, 1.93f });
            Ring(house, "Scalloped roof profile", slate, 12,
                new[] { 2.39f, 2.62f, 3.42f, 3.82f, 3.94f },
                new[] { 1.98f, 1.86f, 0.98f, 0.44f, 0.15f });
            Ring(house, "Weathered drip edge", roofEdge, 12,
                new[] { 2.42f, 2.50f, 2.53f }, new[] { 1.98f, 1.94f, 1.91f });
            Ring(house, "Decorative roof crown", roofEdge, 12,
                new[] { 3.81f, 3.97f }, new[] { 0.47f, 0.14f });
            Ring(house, "Brass roof finial", brass, 7,
                new[] { 3.94f, 4.06f, 4.22f, 4.29f }, new[] { 0.11f, 0.07f, 0.13f, 0.015f });

            Box(house, "Door recess", oak, new Vector3(0f, 1.04f, -1.53f), new Vector3(1.0f, 1.49f, 0.17f));
            for (int plank = -2; plank <= 2; plank++)
            {
                Box(house, "Door plank", boards, new Vector3(plank * 0.145f, 1.02f, -1.63f),
                    new Vector3(0.133f, 1.26f, 0.05f));
            }
            Box(house, "Upper door crossbar", oak, new Vector3(0f, 1.43f, -1.67f), new Vector3(0.79f, 0.09f, 0.06f));
            Box(house, "Lower door crossbar", oak, new Vector3(0f, 0.63f, -1.67f), new Vector3(0.79f, 0.09f, 0.06f));
            Box(house, "Latch", brass, new Vector3(0.23f, 1.01f, -1.68f), new Vector3(0.09f, 0.12f, 0.11f));
            Box(house, "Threshold", foundation, new Vector3(0f, 0.32f, -1.74f), new Vector3(1.12f, 0.24f, 0.56f));

            for (int side = 0; side < 2; side++)
            {
                var cabinTurn = Quaternion.Euler(0f, side == 0 ? 60f : -90f, 0f);
                Vector3 window = cabinTurn * new Vector3(0f, 1.47f, -1.53f);
                Box(house, "Vent frame", boards, window, new Vector3(0.57f, 0.64f, 0.13f), cabinTurn);
                Box(house, "Vent opening", oak, window + cabinTurn * new Vector3(0f, 0f, -0.079f),
                    new Vector3(0.40f, 0.43f, 0.045f), cabinTurn);
                Box(house, "Vent mullion", brass, window + cabinTurn * new Vector3(0f, 0f, -0.112f),
                    new Vector3(0.06f, 0.46f, 0.05f), cabinTurn);
            }

            AddCrate(-4.65f, 7.78f, 0.55f, 18f);
            AddCrate(-4.35f, 8.35f, 0.42f, -23f);
        }

        private void AddCrate(float x, float z, float size, float angle)
        {
            Transform crate = Group(root, "Harvest crate", OnGround(x, z));
            crate.localRotation = Quaternion.Euler(0f, angle, 0f);
            Box(crate, "Crate body", boards, new Vector3(0f, size * 0.5f, 0f), new Vector3(size, size, size));
            float railSize = size * 1.055f;
            Box(crate, "Crate top band", oak, new Vector3(0f, size * 0.82f, 0f), new Vector3(railSize, 0.05f, railSize));
            Box(crate, "Crate bottom band", oak, new Vector3(0f, size * 0.18f, 0f), new Vector3(railSize, 0.05f, railSize));
        }

        private void BuildFence()
        {
            Transform fence = Group(root, "Boundary fence", Vector3.zero);
            Vector3? previous = null;
            for (int index = 0; index < 6; index++)
            {
                float x = -8.1f - 0.80f * index;
                float z = 6.25f - 0.70f * index + Mathf.Sin(index * 0.61f) * 0.35f;
                Vector3 foot = OnGround(x, z, -0.08f);
                Box(fence, "Fence stake", oak, foot + Vector3.up * 0.52f,
                    new Vector3(0.17f, 1.08f, 0.17f), Quaternion.Euler(0f, index * 13f, index % 2 == 0 ? 4f : -3f));
                if (previous.HasValue)
                {
                    Beam(fence, "Top fence rail", cube, boards, previous.Value + Vector3.up * 0.78f,
                        foot + Vector3.up * 0.78f, 0.13f);
                    Beam(fence, "Low fence rail", cube, boards, previous.Value + Vector3.up * 0.4f,
                        foot + Vector3.up * 0.4f, 0.11f);
                }

                previous = foot;
            }
        }

        private void BuildTree(float x, float z, float scale, Material leafColor, Material highlight)
        {
            Transform tree = Group(root, "Autumn hedgerow tree", OnGround(x, z, -0.10f));
            tree.localScale = Vector3.one * scale;
            Beam(tree, "Trunk", post, bark, Vector3.zero, new Vector3(0.14f, 2.65f, -0.12f), 0.57f);
            Beam(tree, "Fork left", post, bark, new Vector3(0.06f, 1.35f, 0f), new Vector3(-0.87f, 2.55f, -0.37f), 0.32f);
            Beam(tree, "Fork right", post, bark, new Vector3(0.1f, 1.67f, -0.05f), new Vector3(1.02f, 2.85f, 0.31f), 0.29f);
            Place(tree, "Main foliage mass", crown, leafColor, new Vector3(0.05f, 3.25f, -0.14f),
                new Vector3(1.53f, 1.63f, 1.42f), Quaternion.Euler(6f, 11f, -5f));
            Place(tree, "Sunlit crown", crown, highlight, new Vector3(-0.36f, 3.77f, 0.03f),
                new Vector3(1.07f, 1.10f, 1.12f), Quaternion.Euler(9f, 33f, 5f));
            Place(tree, "Side foliage mass", crown, leafColor, new Vector3(1.01f, 2.98f, 0.24f),
                new Vector3(0.98f, 1.08f, 0.90f), Quaternion.Euler(0f, 61f, -9f));
            Place(tree, "Low foliage mass", crown, highlight, new Vector3(-0.93f, 2.80f, -0.25f),
                new Vector3(0.88f, 0.96f, 0.82f), Quaternion.Euler(-6f, 17f, 11f));
        }

        private void BuildRocks()
        {
            Place(root, "Limestone boulder", crown, foundation, OnGround(-8.62f, 4.2f, 0.12f),
                new Vector3(0.65f, 0.40f, 0.49f), Quaternion.Euler(11f, 65f, 6f));
            Place(root, "Limestone fragment", crown, foundation, OnGround(-8.08f, 3.93f, 0.055f),
                new Vector3(0.36f, 0.22f, 0.34f), Quaternion.Euler(-14f, 38f, 5f));
            Place(root, "Pathside stone", crown, foundation, OnGround(2.52f, -2.8f, 0.08f),
                new Vector3(0.37f, 0.26f, 0.56f), Quaternion.Euler(9f, 18f, -14f));
        }

        private Material Paint(string name, int hex)
        {
            var material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255));
            material.SetFloat("_Smoothness", 0.11f);
            return material;
        }

        private Vector3 OnGround(float x, float z, float offset = 0f) => new Vector3(x, height(x, z) + offset, z);

        private void Ring(Transform parent, string name, Material material, int sides, float[] levels, float[] radii)
        {
            Place(parent, name, RadialMesh(name, sides, levels, radii), material,
                Vector3.zero, Vector3.one, Quaternion.identity);
        }

        private void Box(Transform parent, string name, Material material, Vector3 center, Vector3 size,
            Quaternion? rotation = null)
        {
            Place(parent, name, cube, material, center, size, rotation ?? Quaternion.identity);
        }

        private static void Beam(Transform parent, string name, Mesh mesh, Material material, Vector3 start, Vector3 end,
            float thickness)
        {
            Vector3 delta = end - start;
            Place(parent, name, mesh, material, (start + end) * 0.5f,
                new Vector3(thickness, delta.magnitude, thickness), Quaternion.FromToRotation(Vector3.up, delta));
        }

        private static Transform Group(Transform parent, string name, Vector3 position)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        private static void Place(Transform parent, string name, Mesh mesh, Material material,
            Vector3 position, Vector3 scale, Quaternion rotation)
        {
            var instance = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            Transform child = instance.transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            child.localScale = scale;
            child.localRotation = rotation;
            instance.GetComponent<MeshFilter>().sharedMesh = mesh;
            instance.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }

    private static Mesh RadialMesh(string name, int sides, float[] levels, float[] radii, bool uneven = false)
    {
        var points = new Vector3[levels.Length, sides];
        for (int ring = 0; ring < levels.Length; ring++)
        for (int side = 0; side < sides; side++)
        {
            float angle = -Mathf.PI * 0.5f + (side - 0.5f) * 2f * Mathf.PI / sides;
            float radius = radii[ring];
            if (uneven)
                radius *= 1f + 0.12f * Mathf.Sin(side * 3.03f + ring * 0.68f);

            points[ring, side] = new Vector3(Mathf.Cos(angle) * radius, levels[ring], Mathf.Sin(angle) * radius);
        }

        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var uv = new List<Vector2>();
        int lastRing = levels.Length - 1;
        for (int side = 0; side < sides; side++)
        {
            int next = (side + 1) % sides;
            for (int ring = 0; ring < lastRing; ring++)
            {
                int start = vertices.Count;
                vertices.Add(points[ring, side]);
                vertices.Add(points[ring + 1, side]);
                vertices.Add(points[ring + 1, next]);
                vertices.Add(points[ring, next]);
                uv.Add(Vector2.zero);
                uv.Add(Vector2.up);
                uv.Add(Vector2.one);
                uv.Add(Vector2.right);
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            Cap(vertices, triangles, uv, new Vector3(0f, levels[0], 0f), points[0, side], points[0, next]);
            Cap(vertices, triangles, uv, new Vector3(0f, levels[lastRing], 0f), points[lastRing, next], points[lastRing, side]);
        }

        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    private static void Cap(List<Vector3> vertices, List<int> triangles, List<Vector2> uv, Vector3 a, Vector3 b, Vector3 c)
    {
        int start = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        uv.Add(new Vector2(0.5f, 0f));
        uv.Add(Vector2.up);
        uv.Add(Vector2.one);
        triangles.Add(start);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
    }
}
