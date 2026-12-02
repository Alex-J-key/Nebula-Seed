using System;
using System.Collections.Generic;
/// <summary>
/// Represents a star with a collection of planets orbiting the star
/// </summary>
public class StarSystem
{
    public string StarName { get; private set; }
    public int SystemSeed { get; private set; }
    public List<Planet> Planets { get; private set; }
    public bool IsGenerated;

    public StarSystem()
    {

    }
    public StarSystem(int GalaxySeed, int index)
    {
        if (IsGenerated)
            return;

        GenerateSystemSeed(GalaxySeed, index);
        GenerateSystem();
    }

    /// <summary>
    /// Takes seed from galaxy and generates the system if it has not already been generated
    /// Does not generate the terrain on the planets
    /// </summary>
    /// <param name="seed"></param>
    public void GenerateSystem()
    {
        Planets = new List<Planet>();

        Random rng = new Random(SystemSeed);

        int numberofplanets = rng.Next(1, 5);

        for (int i = 1; i <= numberofplanets; i++)
        {
            Planets.Add(new Planet(SystemSeed, i));
        }
    }

    /// <summary>
    /// The galaxy seed is taken then randomised using rng to create a unique seed for the system/planets
    /// </summary>
    /// <param name="seed"></param>
    private void GenerateSystemSeed(int seed, int index)
    {
        SystemSeed = unchecked(seed * 486187739 + (index + 1) * 16777619);
    }
}