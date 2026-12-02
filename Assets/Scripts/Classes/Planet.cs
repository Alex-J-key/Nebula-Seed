using System;
using System.Collections.Generic;
/// <summary>
/// Represents a planet within a star system
/// </summary>
public class Planet
{
    public string PlanetName { get; private set; }
    public PlanetType TypeOfPlanet;
    
    List<Faction> ControllingFactions;
    private int OrbitingIndex;
    public float PlanetSize { get; private set; }
    public int PlanetSeed { get; private set; }
    public bool IsGenerated;

    public enum PlanetType
    { 
        Rocky,
        GasGiant,
        Water
    }

    public Planet()
    { 
        
    }

    public Planet(int systemseed, int orbitingindex)
    {
        if (IsGenerated)
            return;
        OrbitingIndex = orbitingindex;
        GeneratePlanetSeed(systemseed);

        Random rng = new Random(PlanetSeed);
        PlanetSize = rng.Next(2,20);

        if (PlanetSize > 15)
        {
            TypeOfPlanet = PlanetType.GasGiant;
        }
        else
        {
            TypeOfPlanet = PlanetType.Rocky;
        }

        //GeneratePlanet();
    }

    /// <summary>
    /// Generates unique Planet if it has not already been generated
    /// </summary>
    public void GeneratePlanet()
    {
        GenerateTerrain();
    }

    private void GenerateTerrain()
    { 
        
    }
    private void GeneratePlanetSeed(int SystemSeed)
    {
        PlanetSeed = unchecked(SystemSeed * 486187739 + (OrbitingIndex + 1) * 16777619);
    }

    /// <summary>
    /// Returns the orbiting index of the planet.
    /// Orbit Index represents how close to the sun.
    /// E.g. index 1 is the closet orbit to the sun,
    /// </summary>
    /// <returns></returns>
    public int GetOrbitingIndex()
    { 
        return OrbitingIndex;
    }

}
