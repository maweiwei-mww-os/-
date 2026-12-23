// Windows .NET Framework. Run from repo root after Test-KobeStudio.ps1.
// New-Item -ItemType Directory -Force tmp/KobeQA | Out-Null
// & "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /r:System.Drawing.dll /optimize+ /out:tmp\KobeQA\MeasureViews.exe Tools\KobeStudio\MeasureViews.cs
// & ./tmp/KobeQA/MeasureViews.exe [directory containing Study4/5/6.png] [--samples]
//
// All distances use 1/1000 nominal shoe length. These compare selected
// photographic silhouettes, not likeness, scan accuracy or material quality.
// The gallery photographs differ slightly in perspective and shoe pose.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

internal static class MeasureViews
{
    const string Reference = "tmp/KobeReferences/views";
    const int RenderScale = 1252; // 800px viewport and 3.13 orthographic magnification
    const double RenderFloor = 400 + .244 * RenderScale;

    sealed class Raster
    {
        readonly int stride;
        readonly byte[] pixels;
        public Raster(string path, int width, int height)
        {
            using (var image = new Bitmap(path))
            {
                if (image.Width != width || image.Height != height)
                    throw new InvalidDataException("Unexpected dimensions in " + path);
                var bits = image.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                stride = bits.Stride;
                pixels = new byte[stride * height];
                Marshal.Copy(bits.Scan0, pixels, 0, pixels.Length);
                image.UnlockBits(bits);
            }
        }

        // Chromatic contrast rejects the soft grey shadows. Above the floor
        // also accept dark neutral materials such as the lining and eyelets.
        bool Ink(int x, int y, int threshold, int darkLimit)
        {
            int k = stride * y + 4 * x;
            int a = pixels[k], b = pixels[k + 1], c = pixels[k + 2];
            int peak = Math.Max(a, Math.Max(b, c));
            return peak - Math.Min(a, Math.Min(b, c)) > threshold || peak < darkLimit;
        }

        // Median of nine adjacent rays removes isolated AA and JPEG fringes.
        public double Edge(double at, int start, int end, bool horizontal, int threshold, int darkLimit)
        {
            int[] values = new int[9];
            int direction = Math.Sign(end - start);
            for (int i = 0; i < values.Length; ++i)
            {
                int axis = (int)Math.Round(at) + i - 4;
                int p = start;
                for (; p != end; p += direction)
                {
                    if (Ink(horizontal ? p : axis, horizontal ? axis : p, threshold, darkLimit)
                        && Ink(horizontal ? p + direction : axis, horizontal ? axis : p + direction, threshold, darkLimit)) break;
                }
                values[i] = p;
            }
            Array.Sort(values);
            if (values[4] == end) throw new InvalidDataException("Missing silhouette at image coordinate " + at);
            return values[4];
        }

        public double Width(double at, int center, int radius, bool horizontal, int threshold, int darkLimit)
        {
            double low = Edge(at, center - radius, center + radius, horizontal, threshold, darkLimit);
            double high = Edge(at, center + radius, center - radius, horizontal, threshold, darkLimit);
            return high - low + 1;
        }
    }

    static bool samples;
    static void Check(int model, string label, int begin, int end, Func<double, double> reference, Func<double, double> capture)
    {
        double total = 0, peak = 0;
        int worst = 0;
        for (int station = begin; station <= end; ++station)
        {
            double x = station / 100.0;
            double expected = 1000 * reference(x), actual = 1000 * capture(x);
            double delta = actual - expected;
            total += Math.Abs(delta);
            if (Math.Abs(delta) > Math.Abs(peak)) { peak = delta; worst = station; }
            if (samples) Console.WriteLine("{0} {1} {2} {3:F2} {4:F2} {5:F2}", model, label, station, expected, actual, delta);
        }
        Console.WriteLine("{0} {1,-16} MAE={2,6:F2}  maxSigned={3,7:F2} at {4,2}%", model, label, total / (end - begin + 1), peak, worst);
    }

    static Raster Photo(int model, int view)
    {
        int size = model == 5 ? 1080 : 1440;
        return new Raster(Path.Combine(Reference, model + "-" + view + ".jpg"), size, size);
    }

    static void Measure(string folder, int model)
    {
        var frame = new Raster(Path.Combine(folder, "Study" + model + ".png"), 3200, 2400);
        bool five = model == 5;
        double length = five ? 880 : 1175;
        int floor = five ? 830 : model == 4 ? 1104 : 1106;
        int chroma = five ? 12 : 25;
        int renderChroma = five ? 9 : 23;
        for (int side = 0; side < 2; ++side)
        {
            bool medial = side == 1;
            string label = medial ? "medial" : "lateral";
            var profile = Photo(model, medial ? 2 : five ? 1 : 0);
            double sourceToe = medial ? (five ? 979 : 1308) : (five ? 100 : 130);
            double targetToe = medial ? 3026 : 174;
            double axis = medial ? -1 : 1;
            Func<double, double> sourceX = t => sourceToe + axis * t * length;
            Func<double, double> targetX = t => targetToe + axis * t * RenderScale;

            // Heights are above the floor. Measure the lower edge only under
            // colored toes, excluding the white midsole and contact shadow.
            Check(model, label + "-upper", 1, 99,
                x => (floor - profile.Edge(sourceX(x), 0, floor, false, chroma, 165)) / length,
                x => (RenderFloor - frame.Edge(targetX(x), 0, 705, false, renderChroma, 165)) / RenderScale);
            Check(model, label + "-roll", 2, 18,
                x => (floor - profile.Edge(sourceX(x), floor, 0, false, chroma, 0)) / length,
                x => (RenderFloor - frame.Edge(targetX(x), 705, 0, false, renderChroma, 0)) / RenderScale);
        }

        // Right-hand shoe in the photo, toe down. Width is insensitive to
        // horizontal translation, with no independent width or height scaling.
        var top = Photo(model, 3);
        int topToe = five ? 980 : 1310;
        double topLength = five ? 882 : 1182;
        Check(model, "top-width", 3, 97,
            x => top.Width(topToe - topLength * x, five ? 720 : 960, five ? 178 : 238, true, chroma, 125) / topLength,
            x => frame.Width(174 + RenderScale * x, 1200, 364, false, renderChroma, 125) / RenderScale);

        // Height stations above the heel sole, excluding the ground shadow.
        // This measures the whole rear projection, including visible forefoot.
        var rear = Photo(model, five ? 5 : 4);
        int center = model == 4 ? 946 : five ? 718 : 501;
        double rearLength = five ? 875 : 1194;
        Check(model, "rear-width", 13, 35,
            y => rear.Width(floor - rearLength * y, center, five ? 162 : 215, true, chroma, 155) / rearLength,
            y => frame.Width(1600 + RenderFloor - y * RenderScale, 2000, 372, true, renderChroma, 155) / RenderScale);
    }

    static void Main(string[] args)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        string folder = "output/KobeStudio";
        foreach (string arg in args)
            if (arg == "--samples") samples = true;
            else folder = arg;
        Console.WriteLine("Outline errors per 1000 units of shoe length. Positive deltas = render higher or wider.");
        if (samples) Console.WriteLine("model region stationPercent reference render delta");
        for (int model = 4; model <= 6; ++model) Measure(folder, model);
    }
}
