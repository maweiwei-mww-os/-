using System.Collections.Generic;
using UnityEngine;

namespace ShaderToyCases.EndfieldCharacter.Editor
{
    public static partial class CharacterStudyBuilder
    {
        private static readonly float[] HeadY = { 1.57f, 1.59f, 1.63f, 1.67f, 1.73f, 1.79f, 1.86f, 1.93f, 1.985f, 2.0f };
        private static readonly float[] HeadX = { 0.003f, 0.038f, 0.078f, 0.118f, 0.151f, 0.163f, 0.164f, 0.145f, 0.07f, 0.002f };
        private static readonly float[] HeadZ = { 0.035f, 0.08f, 0.107f, 0.13f, 0.146f, 0.142f, 0.125f, 0.095f, 0.043f, 0.002f };

        private static float Curve(float y, float[] values)
        {
            int i = 0;
            while (i < HeadY.Length - 2 && y > HeadY[i + 1]) i++;
            float f = Mathf.InverseLerp(HeadY[i], HeadY[i + 1], y);
            float a = values[Mathf.Max(0, i - 1)], b = values[i];
            float c = values[i + 1], d = values[Mathf.Min(i + 2, values.Length - 1)];
            return Mathf.Max(0.001f, 0.5f * ((2 * b) + (-a + c) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (-a + 3 * b - 3 * c + d) * f * f * f));
        }

        private static float Bell(float x, float center, float width) => Mathf.Exp(-Mathf.Pow((x - center) / width, 2));

        private static float FaceZ(float x, float y)
        {
            float radius = Curve(y, HeadX);
            float surface = Curve(y, HeadZ) * Mathf.Pow(Mathf.Clamp01(1 - x * x / (radius * radius)), 0.22f);
            float bridge = 0.014f * Bell(x, 0, 0.012f) * Bell(y, 1.726f, 0.035f);
            float tip = 0.013f * Bell(x, 0, 0.015f) * Bell(y, 1.699f, 0.01f);
            float lip = 0.004f * Bell(x, 0, 0.026f) * Bell(y, 1.652f, 0.014f);
            return surface + bridge + tip + lip;
        }

        private static Color PaintFace(float u, float v)
        {
            float x = (u - 0.5f) * 0.39f, y = 1.54f + v * 0.48f;
            Color c = new Color(0.995f, 0.918f, 0.887f);
            float blush = (Bell(x, -0.103f, 0.044f) + Bell(x, 0.103f, 0.044f)) * Bell(y, 1.715f, 0.022f);
            c = Color.Lerp(c, new Color(0.95f, 0.63f, 0.65f), blush * 0.23f);
            float lid = (Bell(x, -0.08f, 0.05f) + Bell(x, 0.08f, 0.05f)) * Bell(y, 1.79f, 0.012f);
            c = Color.Lerp(c, new Color(0.6f, 0.38f, 0.44f), lid * 0.15f);
            float lipY = 1.652f + 0.0025f * Mathf.Pow(x / 0.027f, 2);
            float lip = Bell(x, 0, 0.025f) * Bell(y, lipY, 0.0035f);
            c = Color.Lerp(c, new Color(0.79f, 0.38f, 0.43f), lip * 0.58f);
            float seam = Bell(x, 0, 0.025f) * Bell(y, lipY + 0.0008f, 0.0009f);
            c = Color.Lerp(c, new Color(0.38f, 0.19f, 0.24f), seam * 0.65f);
            float highlight = Bell(x, -0.003f, 0.015f) * Bell(y, lipY - 0.0028f, 0.001f);
            c = Color.Lerp(c, Color.white, highlight * 0.27f);
            float nose = Bell(x, 0.006f, 0.006f) * Bell(y, 1.69f, 0.003f);
            return Color.Lerp(c, new Color(0.66f, 0.39f, 0.4f), nose * 0.24f);
        }

        private static void CreateSculptedHead()
        {
            const int rings = 100, sides = 128;
            var p = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
            for (int j = 0; j <= rings; j++) for (int i = 0; i <= sides; i++)
            {
                float y = Mathf.Lerp(HeadY[0], HeadY[HeadY.Length - 1], j / (float)rings);
                float a = i * Mathf.PI * 2 / sides;
                float x = Mathf.Sin(a) * Curve(y, HeadX);
                float z = Mathf.Cos(a) >= 0 ? FaceZ(x, y) : Mathf.Cos(a) * Curve(y, HeadZ);
                p.Add(new Vector3(x, y, z));
                uv.Add(new Vector2(x / 0.39f + 0.5f, (y - 1.54f) / 0.48f));
                if (j < rings && i < sides) Quad(triangles, j * (sides + 1) + i, sides + 1, false);
            }
            MeshObject("Sculpted face with integrated nose and lips", MakeMesh(p, uv, triangles), face);
            Ellipsoid("Neck", new Vector3(0, 1.53f, -0.014f), new Vector3(0.052f, 0.105f, 0.057f), skin);
            eyeWhite = Material("Eye - Painted jade", Color.white, 5);
            eyeWhite.SetTexture("_BaseMap", Texture("EyeAlbedo", 1024, 512, PaintEye, false));
            var brow = Material("Brow - Ash", new Color(0.3f, 0.25f, 0.3f), 5);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Ellipsoid("Ear", new Vector3(sign * 0.16f, 1.744f, 0), new Vector3(0.022f, 0.047f, 0.025f), skin);
                EyeOnSurface(sign);
                var line = new Vector3[24]; var widths = new float[24];
                for (int i = 0; i < line.Length; i++)
                {
                    float t = i / (float)(line.Length - 1);
                    float x = sign * Mathf.Lerp(0.036f, 0.123f, t);
                    float y = 1.817f + Mathf.Sin(t * Mathf.PI) * 0.005f - t * 0.003f;
                    line[i] = new Vector3(x, y, FaceZ(x, y) + 0.001f);
                    widths[i] = Mathf.Lerp(0.002f, 0.0003f, t);
                }
                Tube("Tapered brow", line, widths, brow, 0.22f, false);
                Ellipsoid("Titanium earring", new Vector3(sign * 0.174f, 1.71f, 0.012f), new Vector3(0.004f, 0.019f, 0.004f), orange, false);
            }
            HairCap();
            // Overlapping narrow ribbons produce an asymmetric swept fringe.
            for (int i = 0; i < 14; i++)
            {
                float f = i / 13f;
                float x = Mathf.Lerp(-0.173f, 0.173f, f);
                float y = 1.8f + 0.024f * Mathf.Sin(f * 7) - 0.04f * Mathf.Abs(f - 0.6f);
                float z = 0.155f - Mathf.Abs(x) * 0.16f;
                Strand("Swept fringe " + i,
                    new Vector3(-0.051f + f * 0.047f, 2.002f, 0.018f),
                    new Vector3(x * 0.6f - 0.015f, 1.999f, 0.149f),
                    new Vector3(x + 0.026f, 1.89f, z + 0.03f),
                    new Vector3(x + 0.012f, y, z + 0.009f), 0.028f, hair);
            }
            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int i = 0; i < 8; i++)
                {
                    float z = 0.072f - i * 0.032f;
                    float x = 0.171f + Mathf.Sin(i * 0.6f) * 0.024f;
                    Strand("Layered side ribbon", new Vector3(sign * 0.12f, 1.978f, z * 0.7f),
                        new Vector3(sign * 0.209f, 1.864f, z),
                        new Vector3(sign * x, 1.66f, z + 0.035f),
                        new Vector3(sign * (x - 0.025f), 1.515f + i % 3 * 0.024f, z + 0.069f), 0.027f, i == 3 || i == 6 ? hairDark : hair);
                }
            }
            for (int i = 0; i < 13; i++)
            {
                float x = (i - 6) * 0.025f;
                Strand("Layered back ribbon", new Vector3(x * 0.6f, 1.99f, -0.05f),
                    new Vector3(x * 1.15f, 1.88f, -0.169f), new Vector3(x * 1.15f, 1.67f, -0.173f),
                    new Vector3(x, 1.52f + 0.018f * Mathf.Sin(i * 2), -0.12f), 0.029f, hair);
            }
            Box("Hairpin upper", new Vector3(-0.16f, 1.865f, 0.106f), new Vector3(0.049f, 0.004f, 0.008f), orange, new Vector3(0, -25, 23));
            Box("Hairpin lower", new Vector3(-0.164f, 1.851f, 0.108f), new Vector3(0.047f, 0.004f, 0.008f), orange, new Vector3(0, -25, 23));
        }

        private static Color PaintEye(float u, float v)
        {
            float x = (u - 0.5f) * 0.104f, y = (v - 0.5f) * 0.046f;
            float dx = (x + 0.002f) / 0.021f, dy = (y - 0.004f) / 0.026f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            Color whiteColor = Color.Lerp(new Color(0.94f, 0.9f, 0.9f), new Color(1, 0.99f, 0.975f), Mathf.Clamp01(0.65f - y * 18));
            if (r > 1) return whiteColor;
            float fibers = 0.05f * Mathf.Sin(Mathf.Atan2(dy, dx) * 67 + r * 9);
            float gradient = Mathf.Clamp01(0.48f - dy * 0.5f + fibers);
            Color c = Color.Lerp(new Color(0.025f, 0.09f, 0.115f), new Color(0.34f, 0.69f, 0.58f), gradient);
            c = Color.Lerp(c, new Color(0.015f, 0.045f, 0.068f), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.78f, 1, r)));
            float pupil = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.28f, 0.38f, r));
            c = Color.Lerp(c, new Color(0.015f, 0.032f, 0.052f), pupil);
            float glint = Bell(dx, -0.32f, 0.17f) * Bell(dy, 0.38f, 0.16f);
            c = Color.Lerp(c, Color.white, Mathf.SmoothStep(0, 1, glint));
            c = Color.Lerp(c, new Color(0.87f, 0.98f, 0.9f), Bell(dx, 0.32f, 0.09f) * Bell(dy, -0.45f, 0.06f) * 0.75f);
            return c;
        }

        private static void EyeOnSurface(int sign)
        {
            const int count = 64;
            float cx = sign * 0.077f, cy = 1.767f;
            var p = new List<Vector3> { new Vector3(cx, cy, FaceZ(cx, cy) + 0.0015f) };
            var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) }; var t = new List<int>();
            var upper = new Vector3[33]; var lower = new Vector3[33]; var width = new float[33];
            for (int i = 0; i <= count; i++)
            {
                float a = i * Mathf.PI * 2 / count;
                float dx = Mathf.Cos(a) * 0.052f;
                float dy = Mathf.Sin(a) * (Mathf.Sin(a) > 0 ? 0.019f : 0.014f) + sign * dx * 0.10f;
                float x = cx + dx, y = cy + dy;
                p.Add(new Vector3(x, y, FaceZ(x, y) + 0.002f));
                uv.Add(new Vector2(dx / 0.104f + 0.5f, dy / 0.046f + 0.5f));
                if (i < count) { t.Add(0); t.Add(i + 1); t.Add(i + 2); }
                if (i <= 32)
                {
                    float lowerY = cy - Mathf.Sin(a) * 0.014f + sign * dx * 0.10f;
                    upper[i] = new Vector3(x, y, FaceZ(x, y) + 0.003f);
                    lower[i] = new Vector3(x, lowerY, FaceZ(x, lowerY) + 0.0025f);
                    float outward = Mathf.InverseLerp(-0.052f, 0.052f, dx * sign);
                    width[i] = Mathf.Lerp(0.0008f, 0.0023f, outward) * (0.6f + 0.4f * Mathf.Sin(a));
                }
            }
            // Subdivide across the eye so its interior follows the convex facial surface.
            p.Clear(); uv.Clear(); t.Clear();
            for (int ring = 0; ring <= 12; ring++) for (int i = 0; i <= count; i++)
            {
                float a = i * Mathf.PI * 2 / count, radius = ring / 12f;
                float dx = Mathf.Cos(a) * 0.052f * radius;
                float dy = Mathf.Sin(a) * (Mathf.Sin(a) > 0 ? 0.019f : 0.014f) * radius + sign * dx * 0.10f;
                float x = cx + dx, y = cy + dy;
                p.Add(new Vector3(x, y, FaceZ(x, y) + 0.0015f));
                uv.Add(new Vector2(dx / 0.104f + 0.5f, dy / 0.046f + 0.5f));
                if (ring < 12 && i < count) Quad(t, ring * (count + 1) + i, count + 1, true);
            }
            MeshObject("Curved eye surface", MakeMesh(p, uv, t), eyeWhite, false);
            Tube("Upper lid", upper, width, ink, 0.22f, false);
            for (int i = 0; i < width.Length; i++) width[i] = 0.0005f;
            Tube("Lower lid", lower, width, ink, 0.2f, false);
            var wing = new Vector3[8]; var wingWidth = new float[8];
            for (int i = 0; i < 8; i++)
            {
                float f = i / 7f, x = cx + sign * (0.048f + f * 0.014f), y = cy + 0.006f + f * 0.004f;
                wing[i] = new Vector3(x, y, FaceZ(x, y) + 0.003f);
                wingWidth[i] = Mathf.Lerp(0.0021f, 0.0001f, f);
            }
            Tube("Outer lashes", wing, wingWidth, ink, 0.2f, false);
        }
    }
}
