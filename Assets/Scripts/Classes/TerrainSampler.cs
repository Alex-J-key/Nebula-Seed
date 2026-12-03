using System;

public class TerrainSampler
{
    readonly int[] p = new int[512];
    readonly float ox, oy, oz;

    public float SeaLevel { get; private set; }
    public float SandWidth = 0.035f;
    public float LandRange = 0.35f;   // height above sea level that counts as "peak"

    public TerrainSampler(int seed)
    {
        var rng = new Random(seed);

        int[] perm = new int[256];
        for (int i = 0; i < 256; i++) perm[i] = i;
        for (int i = 255; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            int tmp = perm[i]; perm[i] = perm[j]; perm[j] = tmp;
        }
        for (int i = 0; i < 512; i++) p[i] = perm[i & 255];

        ox = (float)rng.NextDouble() * 500f;
        oy = (float)rng.NextDouble() * 500f;
        oz = (float)rng.NextDouble() * 500f;

        SeaLevel = -0.05f + (float)rng.NextDouble() * 0.2f;
    }

    /// <summary>fBm height at a point on the unit sphere, roughly -1..1</summary>
    public float Height(float x, float y, float z)
    {
        float sum = 0f, amp = 1f, freq = 1.6f, norm = 0f;
        for (int o = 0; o < 5; o++)
        {
            sum += amp * Perlin(x * freq + ox, y * freq + oy, z * freq + oz);
            norm += amp;
            amp *= 0.5f;
            freq *= 2.05f;
        }
        return sum / norm;
    }

    /// <summary>0 at or below sea level, up to 1 on the highest peaks</summary>
    public float Elevation(float x, float y, float z)
    {
        float d = Height(x, y, z) - SeaLevel;
        if (d <= 0f) return 0f;
        return (float)Math.Pow(Clamp01(d / LandRange), 1.4);
    }

    public void Colour(float x, float y, float z, out float r, out float g, out float b)
    {
        float d = Height(x, y, z) - SeaLevel;

        if (d < 0f)
        {
            float w = Clamp01(-d / 0.25f);
            r = Lerp(0.10f, 0.03f, w);
            g = Lerp(0.50f, 0.12f, w);
            b = Lerp(0.75f, 0.40f, w);
            return;
        }

        float t = Clamp01(d / LandRange);
        float v = Perlin(x * 9f + ox, y * 9f + oy, z * 9f + oz) * 0.5f + 0.5f;

        // Grass, with sand near the shore
        float gr = Lerp(0.12f, 0.30f, v), gg = Lerp(0.36f, 0.56f, v), gb = Lerp(0.08f, 0.16f, v);
        float sand = 1f - Smooth(SandWidth * 0.6f, SandWidth, d);
        r = Lerp(gr, 0.85f, sand);
        g = Lerp(gg, 0.78f, sand);
        b = Lerp(gb, 0.52f, sand);

        // Rock on high ground
        float rock = Smooth(0.45f, 0.65f, t);
        r = Lerp(r, Lerp(0.38f, 0.50f, v), rock);
        g = Lerp(g, Lerp(0.36f, 0.46f, v), rock);
        b = Lerp(b, Lerp(0.34f, 0.42f, v), rock);

        // Snow on the peaks
        float snow = Smooth(0.78f, 0.92f, t);
        r = Lerp(r, 0.95f, snow);
        g = Lerp(g, 0.96f, snow);
        b = Lerp(b, 0.98f, snow);
    }

    // ---- improved Perlin noise (3D) ----
    float Perlin(float x, float y, float z)
    {
        float fx = (float)Math.Floor(x), fy = (float)Math.Floor(y), fz = (float)Math.Floor(z);
        int X = (int)fx & 255, Y = (int)fy & 255, Z = (int)fz & 255;
        x -= fx; y -= fy; z -= fz;
        float u = Fade(x), v = Fade(y), w = Fade(z);

        int A = p[X] + Y, AA = p[A] + Z, AB = p[A + 1] + Z;
        int B = p[X + 1] + Y, BA = p[B] + Z, BB = p[B + 1] + Z;

        return Lerp(
            Lerp(Lerp(Grad(p[AA], x, y, z), Grad(p[BA], x - 1, y, z), u),
                 Lerp(Grad(p[AB], x, y - 1, z), Grad(p[BB], x - 1, y - 1, z), u), v),
            Lerp(Lerp(Grad(p[AA + 1], x, y, z - 1), Grad(p[BA + 1], x - 1, y, z - 1), u),
                 Lerp(Grad(p[AB + 1], x, y - 1, z - 1), Grad(p[BB + 1], x - 1, y - 1, z - 1), u), v),
            w);
    }

    static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);
    static float Lerp(float a, float b, float t) => a + t * (b - a);
    static float Clamp01(float t) => t < 0f ? 0f : (t > 1f ? 1f : t);
    static float Smooth(float e0, float e1, float x)
    {
        float t = Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }
    static float Grad(int hash, float x, float y, float z)
    {
        int h = hash & 15;
        float u = h < 8 ? x : y;
        float v = h < 4 ? y : (h == 12 || h == 14 ? x : z);
        return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v);
    }
}