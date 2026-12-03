using System;
using System.Collections.Generic;
using System.Numerics;

/// <summary>
/// Represents a star with a collection of planets orbiting the star
/// </summary>
[Serializable()]
public class StarSystem
{
    public string StarName { get; private set; }
    public int SystemSeed { get; private set; }
    public List<Planet> Planets { get; private set; }
    public bool IsGenerated;

    public Vector3 Position { get; private set; }
    public float StarHue { get; private set; }
    public float StarSize { get; private set; }

    public StarSystem(int GalaxySeed, int index, float galaxyRadius = 20000f)
    {
        GenerateSystemSeed(GalaxySeed, index);
        GenerateStarProperties(galaxyRadius);
        GenerateSystem();
    }

    /// <summary>
    /// Generates the planets if not already generated. Does not generate terrain.
    /// </summary>
    public void GenerateSystem()
    {
        if (IsGenerated) return;

        Planets = new List<Planet>();
        Random rng = new Random(SystemSeed);
        int count = rng.Next(1, 5);
        for (int i = 1; i <= count; i++)
        {
            Planets.Add(new Planet(SystemSeed, i));
        }
        IsGenerated = true;
    }

    private void GenerateSystemSeed(int seed, int index)
    {
        SystemSeed = unchecked(seed * 486187739 + (index + 1) * 16777619);
    }

    private void GenerateStarProperties(float galaxyRadius)
    {
        Random rng = new Random(SystemSeed ^ 0x5bd1e995);

        double u = rng.NextDouble();
        float r = galaxyRadius * (float)(u * u);
        float angle = (float)(rng.NextDouble() * Math.PI * 2.0);
        float height = (float)(rng.NextDouble() - 0.5) * galaxyRadius * 0.1f * (1f - 0.8f * r / galaxyRadius);

        Position = new Vector3((float)Math.Cos(angle) * r, height, (float)Math.Sin(angle) * r);

        StarHue = rng.NextDouble() < 0.2 ? 0.55f + (float)rng.NextDouble() * 0.1f
                                         : (float)rng.NextDouble() * 0.15f;
        StarSize = 0.5f + (float)Math.Pow(rng.NextDouble(), 3) * 2f;
    }
}   