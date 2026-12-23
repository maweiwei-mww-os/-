using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace KobeStudio
{
    // A single wrap, with a common vertex column at the back and a return under the collar.
    // UV.x follows the wrap (0 lateral, .5 rear, 1 medial). Heel.hlsl uses the same profile.
    internal static class Heel
    {
        static float Ease(float a, float b, float x) => SmoothStep(0, 1, (x - a) / (b - a));
        static float Bead(float x, float width) => Exp(-x * x / (width * width));

        static float Profile(int id, float t, float d, float y, float lip, float v)
        {
            if (id == 4)
            {
                // Blue lacquer turns down at the back, leaving a leather panel for the 24.
                float a = .275f - .543f * d, b = .192f + .80f * d;
                float round = Max(0, .036f - Abs(a - b));
                float edge = Min(a, b) - round * round / .144f - y;
                return .0017f + .0035f * Ease(-.001f, .007f, edge)
                       + .0031f * Bead(edge - .016f, .010f) + .0018f * Sin(PI * v);
            }
            if (id == 5)
                return .0016f + .0047f * Sin(PI * v) + .0015f * Bead(lip - .004f, .004f);

            // Paired concave windows with molded rims and a second ridge along the top rail.
            float q = (t - .190f) / .603f;
            float a0 = 2 * q - 1, b0 = (y - .227f + .121f * q) / (.065f * (1.08f - .45f * Clamp01(q)));
            float edge6 = (Sqrt(a0 * a0 + b0 * b0) - 1) * .067f;
            return .0015f + .0058f * Ease(-.004f, .005f, edge6)
                   + .0028f * Bead(edge6 - .007f, .005f) + .0034f * Bead(lip - .016f, .007f);
        }

        public static void Build(Shoe s)
        {
            int id = s.Model;
            const int around = 320;
            // Register the top of the counter to the actual back seam, including
            // the change in slope above the heel pad. Cache the inverse crown.
            const int divisions = 512;
            var setback = new float[divisions + 1];
            for (int i = 0; i <= divisions; i++)
            {
                float y = i * .35f / divisions;
                float near = .955f, far = 1;
                for (int j = 0; j < 16; ++j)
                {
                    float x = .5f * (near + far);
                    if (s.Crown(x) >= y) near = x;
                    else far = x;
                }
                setback[i] = 1 - near;
            }
            V Counter(float u, float v, float fold)
            {
                float t = Abs(2 * u - 1), side = Sign(2 * u - 1);
                float span = id == 4 ? .38f : id == 5 ? .139f : .358f;
                if (side > 0 && id != 5) span -= id == 4 ? .010f : .016f;
                float d = span * t * t, station = 1 - d;
                float low = s.Rim(station, side) - .002f;
                float high = id == 4 ? .292f - .53f * d :
                             id == 5 ? .298f - 2.12f * d + 8.17f * d * d : .317f - .579f * d;
                high = Max(low + .0002f, high);
                float y = Lerp(low, high, v);
                float rise = Max(0, y - .125f);
                float level = y * (divisions / .35f);
                int k0 = Min((int)level, divisions - 1);
                float bend = Lerp(setback[k0], setback[k0 + 1], level - k0);
                float x = station - Ease(.796f, 1, station) * bend;
                float q = Clamp01((station - .832f) / .168f);
                float back = q * q;
                float width = id == 4 ? .141f : id == 5 ? .138f : .146f;
                float radius = (width - .078f * rise) * Sqrt(Max(0, 1 - Pow(q, 2.55f)));
                // Seat the lower rim on the sole's ledge before the cup flares out.
                radius = Lerp(.968f * s.Width(station), radius, Ease(0, .048f, y - low));
                float substrate = Abs(s.AtHeight(x, y, side).z - s.Center(x));
                float wrap = Ease(.77f, .86f, station);
                float envelope = Lerp(substrate, radius, wrap);
                // Soft maximum avoids a lighting seam where the upper meets the molded shell.
                float k = Max(0, .024f - Abs(envelope - substrate));
                float z = Max(envelope, substrate) + wrap * k * k / .096f * Ease(0, .016f, d);
                float reach = Profile(id, t, d, y, high - y, v);
                reach *= Ease(0, .012f, high - low) * (.25f + .75f * Ease(0, .017f, y - low));
                reach *= .53f + .47f * Ease(0, .006f, high - y);
                float flank = Sqrt(Max(0, 1 - back * back));
                float inset = (.016f + Max(0, z - substrate)) * fold;
                return new V(x + back * (reach - inset), y - .003f * fold,
                    s.Center(x) + side * (z + flank * (reach - inset)));
            }

            s.Grid(around, 98, 30, 0xffffff, (u, v) => Counter(u, v, 0));
            s.Grid(around, 4, 31, 0xffffff, (u, v) => Counter(u, 1, v));
            s.Grid(around, 2, 31, 0xffffff, (u, v) => Counter(u, 0, v));
            // A narrow rolled top avoids a projecting knife edge at the rear seam.
            s.Tube(around, 10, 32, 0xffffff, id == 5 ? .00082f : .00125f, u => Counter(u, 1, 0));
        }
    }
}
