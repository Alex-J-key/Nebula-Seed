using UnityEngine;

public class GameManager : MonoBehaviour
{
    public int systemSeed;
    public float firstOrbit = 40f;     // distance of orbit index 1
    public float orbitSpacing = 35f;   // extra distance per index
    public float starSize = 25f;

    public StarSystem system;
    void Start()
    {
        systemSeed = Random.Range(1111, 9999);
        system = = new StarSystem(systemSeed, 0);

        // Star at the origin
        GameObject star = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        star.name = "Star";
        star.transform.position = Vector3.zero;
        star.transform.localScale = Vector3.one * starSize;
        star.GetComponent<Renderer>().material.color = Color.yellow;

        Light light = star.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 1000f;
        light.intensity = 2f;

        // Planets by orbit index
        foreach (Planet p in system.Planets)
        {
            var rng = new System.Random(p.PlanetSeed);
            float distance = firstOrbit + (p.GetOrbitingIndex() - 1) * orbitSpacing;
            float angle = (float)(rng.NextDouble() * Mathf.PI * 2f);

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Planet " + p.GetOrbitingIndex();
            Debug.Log(go.name + $" has been generated and is a {p.TypeOfPlanet} planet. Size is: " + p.PlanetSize.ToString());
            go.transform.position = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            go.transform.localScale = Vector3.one * p.PlanetSize;
            go.GetComponent<Renderer>().material.color =
                Color.HSVToRGB((float)rng.NextDouble(), 0.6f, 0.9f);
        }
    }

    // Update is called once per frame
    void Update()
    {
       
    }
}
    