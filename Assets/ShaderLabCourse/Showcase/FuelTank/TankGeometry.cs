using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace ShaderLabCourse.FuelTank
{
    public static class TankGeometry
    {
        const float Height = 1.18f;
        const float Radius = .03f;
        const float PortY = .79f, PortPitch = .62f;
        const float PortRadiusY = .212f, PortRadiusZ = .176f;

        // One close-packed sheet per rib. Push the innermost row of beads
        // out of the bores so the visible lip agrees with the solid boundary.
        public static Vector4[] BuildBaffles()
        {
            const int rows = 22, intervals = 33;
            var points = new List<Vector4>(2048);
            for (int row = 0; row < rows; ++row)
            for (int col = 0; col <= intervals - (row & 1); ++col)
            {
                float y = Mathf.Lerp(Radius, Height - Radius, row / (rows - 1f));
                float z = Mathf.Lerp(-1 + Radius, 1 - Radius, (col + .5f * (row & 1)) / intervals);
                if (y < .16f + Radius)
                {
                    if (Mathf.Abs(z) < .22f) continue;
                    z = Mathf.Sign(z) * Mathf.Max(Mathf.Abs(z), .22f + Radius);
                }

                float centre = PortPitch * Mathf.Clamp(Mathf.Round(z / PortPitch), -1, 1);
                float dy = y - PortY, dz = z - centre;
                float ny = dy / PortRadiusY, nz = dz / PortRadiusZ;
                float d2 = ny * ny + nz * nz;
                if (d2 < 1) continue;
                if (d2 < 1.4f)
                {
                    float inv = 1 / Mathf.Sqrt(d2);
                    var normal = new Vector2(ny / PortRadiusY, nz / PortRadiusZ).normalized;
                    float clearance = (dy * normal.x + dz * normal.y) * (1 - inv);
                    float shift = Mathf.Max(0, Radius - clearance);
                    y += shift * normal.x;
                    z += shift * normal.y;
                }
                for (int x = -1; x <= 1; ++x)
                    points.Add(new Vector4(x, y, z, Radius));
            }
            return points.ToArray();
        }

        // The opaque particle beds sit inside a transparent triangulated shell.
        // The cover is more finely tessellated than the upright inspection faces.
        public static Mesh BuildWire()
        {
            var lines = new LineBatch();
            Plate(lines, Height, true);
            Plate(lines, 0, false);
            for (int side = -1; side <= 1; side += 2)
            {
                EndFace(lines, 2 * side);
                LongFace(lines, side);
            }
            return lines.Bake();
        }

        static void Plate(LineBatch lines, float y, bool lid)
        {
            float tone = lid ? .95f : .26f;
            int strips = lid ? 31 : 19;
            for (int i = 0; i <= strips; ++i)
            {
                float z = 2f * i / strips - 1;
                bool rim = i == 0 || i == strips;
                bool seam = i % 4 == 0;
                float width = rim ? .86f : seam ? .61f : .42f;
                float alpha = rim ? .82f : seam ? .64f : .50f;
                lines.Add(new V(-2,y,z), new V(2,y,z), tone, width, lid ? alpha : alpha * .68f);
            }

            for (int i = 0; i <= 16; ++i)
            {
                float x = -2 + .25f * i;
                bool edge = i == 0 || i == 16;
                bool seam = i % 4 == 0;
                lines.Add(new V(x,y,-1), new V(x,y,1), tone,
                    edge ? .76f : seam ? .58f : .28f, seam ? .64f : .27f);
            }
            // Triangulate in alternating bays, fanning towards a common
            // attachment point on each cross member of the cover.
            for (int bay = 0; bay < 4; ++bay)
            {
                float x = bay - 2;
                bool reverse = bay % 2 == 1;
                float from = reverse ? x + 1 : x;
                float to = reverse ? x : x + 1;
                for (int i = 0; i < strips; ++i)
                {
                    float z = (2f * i + 1) / strips - 1;
                    float anchor = Mathf.Round(z * 2) * .5f;
                    lines.Add(new V(from,y,z), new V(to,y,anchor), tone, .37f,
                        lid ? .49f : .24f);
                }
            }
        }

        static void EndFace(LineBatch lines, float x)
        {
            V foot = new V(x,0,-1);
            for (int i = -1; i <= 1; i += 2)
                lines.Add(new V(x,0,i), new V(x,Height,i), .73f, .78f, .77f);
            for (int i = 1; i <= 6; ++i)
                lines.Add(foot, new V(x,Height,i / 3f - 1), .57f, .41f, .52f);
            for (int i = 1; i <= 4; ++i)
                lines.Add(foot, new V(x,.065f * i,1), .29f, .36f, .58f);
        }

        static void LongFace(LineBatch lines, float z)
        {
            float alpha = z < 0 ? .43f : .24f;
            for (int side = -1; side <= 1; side += 2)
            {
                V corner = new V(2 * side,0,z);
                lines.Add(corner, new V(0,Height,z), .62f, .56f, alpha);
                lines.Add(corner, new V(.075f * side,Height,z), .84f, .34f, alpha * .75f);
                lines.Add(corner, new V(side,Height,z), .48f, .36f, alpha);
                lines.Add(new V(side,0,z), new V(side,Height,z), .46f, .35f, alpha);
            }
        }

        sealed class LineBatch
        {
            readonly List<V> starts = new List<V>();
            readonly List<V> ends = new List<V>();
            readonly List<Vector2> corners = new List<Vector2>();
            readonly List<Color> inks = new List<Color>();
            readonly List<int> indices = new List<int>();

            // POSITION and TEXCOORD0 carry both endpoints. TEXCOORD1 picks
            // endpoint and side, allowing the shader to expand in pixel space.
            // Color holds grey level, width at 400 px, unused, and opacity.
            public void Add(V a, V b, float grey, float width, float opacity)
            {
                int first = starts.Count;
                for (int i = 0; i < 4; ++i)
                {
                    starts.Add(a);
                    ends.Add(b);
                    corners.Add(new Vector2(i >> 1, (i & 1) == 0 ? -1 : 1));
                    inks.Add(new Color(grey, width, 0, opacity));
                }
                indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
                indices.Add(first + 2); indices.Add(first + 1); indices.Add(first + 3);
            }

            public Mesh Bake()
            {
                var mesh = new Mesh { name = "Tank shell", hideFlags = HideFlags.HideAndDontSave };
                mesh.SetVertices(starts);
                mesh.SetUVs(0, ends);
                mesh.SetUVs(1, corners);
                mesh.SetColors(inks);
                mesh.SetTriangles(indices, 0, false);
                mesh.bounds = new Bounds(V.up * (.5f * Height), new V(4,Height,2));
                return mesh;
            }
        }
    }
}
