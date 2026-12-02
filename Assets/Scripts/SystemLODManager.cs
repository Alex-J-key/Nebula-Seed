using System.Collections.Generic;
using UnityEngine;

public class SystemLODManager : MonoBehaviour
{
    public GalaxyRenderer galaxyRenderer;
    public float spawnRadius = 800f;
    public float despawnRadius = 1000f;
    public float starSize = 25f;
    public float firstOrbit = 40f;
    public float orbitSpacing = 35f;
    public float orbitBaseSpeed = 6f;     // degrees per second at the first orbit
    public float sunBrightness = 1.4f;
    public KeyCode flyToNearestKey = KeyCode.F;

    readonly Dictionary<int, GameObject> active = new Dictionary<int, GameObject>();
    Camera cam;
    PlayerCamera playerCam;
    int focusedIndex = -1;
    float nextCheck;
    static Texture2D haloTexture;

    void Start()
    {
        cam = Camera.main;
        playerCam = cam.GetComponent<PlayerCamera>();
        if (galaxyRenderer == null)
            galaxyRenderer = FindFirstObjectByType<GalaxyRenderer>();
    }

    void Update()
    {
        if (galaxyRenderer == null) return;
        Galaxy galaxy = galaxyRenderer.Galaxy;
        if (galaxy == null) return;

        if (!playerCam.IsOrbiting) focusedIndex = -1;
        if (Input.GetKeyDown(flyToNearestKey)) FlyToNearest(galaxy);

        if (Time.time < nextCheck) return;
        nextCheck = Time.time + 0.25f;

        Vector3 camPos = cam.transform.position;
        var systems = galaxy.Systems;
        for (int i = 0; i < systems.Count; i++)
        {
            float d = Vector3.Distance(camPos, ToUnity(systems[i].Position));
            bool isActive = active.ContainsKey(i);
            if (!isActive && d < spawnRadius) Spawn(i, systems[i]);
            else if (isActive && d > despawnRadius && i != focusedIndex) Despawn(i);
        }
    }

    void Spawn(int index, StarSystem system)
    {
        var root = new GameObject("System " + index);
        root.transform.position = ToUnity(system.Position);

        // Sun: unlit textured sphere (always bright), slow spin
        var star = NewSphere(root.transform, "Star", starSize);
        star.GetComponent<Renderer>().material = MakeSunMaterial(system);
        star.AddComponent<OrbitBody>().Init(0f, 0f, 0f, 2f);

        var light = star.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = Color.HSVToRGB(system.StarHue, 0.25f, 1f);
        light.range = 1000f;
        light.intensity = 2f;

        // Glow around the sun
        var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(halo.GetComponent<Collider>());
        halo.name = "Halo";
        halo.transform.SetParent(root.transform, false);
        halo.transform.localScale = Vector3.one * starSize * 4f;
        if (haloTexture == null) haloTexture = GalaxyRenderer.MakeGlowTexture(128);
        var hm = new Material(Shader.Find("Sprites/Default"));
        hm.mainTexture = haloTexture;
        Color hc = Color.HSVToRGB(system.StarHue, 0.5f, 1f);
        hc.a = 0.7f;
        hm.color = hc;
        halo.GetComponent<Renderer>().material = hm;
        halo.AddComponent<Billboard>();

        // Planets
        foreach (Planet p in system.Planets)
        {
            var rng = new System.Random(p.PlanetSeed);
            float radius = firstOrbit + (p.GetOrbitingIndex() - 1) * orbitSpacing;
            float startAngle = (float)(rng.NextDouble() * 360.0);
            float orbitSpeed = orbitBaseSpeed / Mathf.Pow(radius / firstOrbit, 1.5f); // outer = slower
            Color col = Color.HSVToRGB((float)rng.NextDouble(), 0.6f, 0.9f);
            float spin = 5f + (float)rng.NextDouble() * 20f;

            var go = NewSphere(root.transform, "Planet " + p.GetOrbitingIndex(), p.PlanetSize);
            go.GetComponent<Renderer>().material.color = col;
            go.AddComponent<OrbitBody>().Init(radius, startAngle, orbitSpeed, spin);
        }

        active[index] = root;
        galaxyRenderer.SetStarVisible(index, false);
    }

    void Despawn(int index)
    {
        Destroy(active[index]);
        active.Remove(index);
        galaxyRenderer.SetStarVisible(index, true);
    }

    void FlyToNearest(Galaxy galaxy)
    {
        var systems = galaxy.Systems;
        int best = 0; float bestD = float.MaxValue;
        for (int i = 0; i < systems.Count; i++)
        {
            float d = (ToUnity(systems[i].Position) - cam.transform.position).sqrMagnitude;
            if (d < bestD) { bestD = d; best = i; }
        }

        if (!active.ContainsKey(best)) Spawn(best, systems[best]);
        focusedIndex = best;
        playerCam.Orbit(active[best].transform.Find("Star"), 300f);
    }

    static GameObject NewSphere(Transform parent, string name, float size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * size;
        return go;
    }

    Material MakeSunMaterial(StarSystem s)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Texture");
        var mat = new Material(sh);
        mat.mainTexture = MakeSunTexture(s.SystemSeed, s.StarHue);
        mat.color = new Color(sunBrightness, sunBrightness, sunBrightness, 1f);
        return mat;
    }

    // Seamless-around noise texture, tinted by the star's hue
    static Texture2D MakeSunTexture(int seed, float hue)
    {
        const int W = 256, H = 128;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;

        var rng = new System.Random(seed);
        float ox = 20f + (float)rng.NextDouble() * 100f;
        float oy = 20f + (float)rng.NextDouble() * 100f;
        float oz = 20f + (float)rng.NextDouble() * 100f;

        Color deep = Color.HSVToRGB(hue, 0.95f, 0.75f);
        Color bright = Color.HSVToRGB(hue, 0.25f, 1f);
        var px = new Color32[W * H];

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float theta = x / (float)W * Mathf.PI * 2f;
                float cx = Mathf.Cos(theta), cy = Mathf.Sin(theta);
                float cz = (y / (float)H) * 2f - 1f;

                float n = 0f, amp = 0.5f, freq = 1.5f;
                for (int o = 0; o < 3; o++)
                {
                    n += amp * Noise3(cx * freq + ox, cy * freq + oy, cz * freq + oz);
                    amp *= 0.5f; freq *= 2f;
                }
                n = Mathf.Clamp01((n / 0.875f - 0.25f) * 2f);
                px[y * W + x] = Color.Lerp(deep, bright, n);
            }

        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    static float Noise3(float x, float y, float z)
    {
        return (Mathf.PerlinNoise(x, y) + Mathf.PerlinNoise(y, z) + Mathf.PerlinNoise(z, x)) / 3f;
    }

    static Vector3 ToUnity(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);
}