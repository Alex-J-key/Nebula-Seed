using System.Collections.Generic;
public class Galaxy
{
    private string GalaxyName;
    public int GalaxySeed { get; private set; }
    List<StarSystem> StarSystems;
    public bool IsGenerated;
    public Galaxy()
    {
        if (IsGenerated)
            return;
        GalaxySeed = 87056308;

        StarSystems = new List<StarSystem>();

        for (int i = 0; i <= (GalaxySeed / 1000000); i++)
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