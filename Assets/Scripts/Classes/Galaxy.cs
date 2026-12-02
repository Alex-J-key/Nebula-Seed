using System.Collections.Generic;

public class Galaxy
{
    private string GalaxyName;
    public int GalaxySeed { get; private set; }
    public bool IsGenerated;

    private List<StarSystem> StarSystems = new List<StarSystem>();
    public IReadOnlyList<StarSystem> Systems => StarSystems;

    public Galaxy()
    {
        GalaxySeed = 87056308;

        for (int i = 0; i < (GalaxySeed / 100000); i++)
        {
            AddSystem(new StarSystem(GalaxySeed, i));
        }
    }

    public void AddSystem(StarSystem system)
    {
        StarSystems.Add(system);
    }

    public void RemoveSystem(StarSystem system)
    {
        StarSystems.Remove(system);
    }

    public string GetGalaxyName()
    {
        return GalaxyName;
    }
}