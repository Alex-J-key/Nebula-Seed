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
    public float orbitBaseSpeed = 1.5f;   // degrees per second at the first orbit
    public float spinScale = 1f;          // multiplier for planet spin speed
    public float sunSpin = 0.5f;          // sun spin, degrees per second
    public float sunBrightness = 1.4f;
    public float clickRadiusPixels = 25f;
    public KeyCode flyToNearestKey = KeyCode.F;
    public KeyCode backKey = KeyCode.X;

    readonly Dictionary<int, GameObject> active = new Dictionary<int, GameObject>();
    readonly Dictionary<int, List<Focusable>> focusables = new Dictionary<int, List<Focusable>>();
    Camera cam;
    PlayerCamera playerCam;
    int focusedIndex = -1;
    int forcedIndex = -1;
    Focusable currentFocus;
    float nextCheck;
    static Texture2D haloTexture;

    void Start()
    {
        cam = Camera.main;
        playerCam = cam.GetComponent<PlayerCamera>();
        if (galaxyRenderer == null)
            galaxyRenderer = FindFirstObjectByType<GalaxyRenderer>();
        if (galaxyRenderer == null)
            Debug.LogError("SystemLODManager: no GalaxyRenderer found in the scene.");
    }

    void Update()
    {
        if (galaxyRenderer == null) return;
        Galaxy galaxy = galaxyRenderer.Galaxy;
        if (galaxy == null) return;

        if (!playerCam.IsOrbiting)
        {
            focusedIndex = -1;
            currentFocus = null;
            if (forcedIndex != -1) ApplyForcedTerrain(-1);
        }

        if (Input.GetKeyDown(flyToNearestKey)) FlyToNearest(galaxy);
        if (Input.GetMouseButtonDown(0)) TryClick();
        if (Input.GetKeyDown(backKey) && playerCam.IsOrbiting) GoBack();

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

    // ---------- Focus / clicking ----------

    void Focus(Focusable f)
    {
        focusedIndex = f.systemIndex;
        if (forcedIndex != f.systemIndex) ApplyForcedTerrain(f.systemIndex);
        currentFocus = f;
        playerCam.Orbit(f.transform, f.startDistance, f.minDistance, f.maxDistance);
    }

    // Turns terrain on for every planet in the selected system (-1 = none)
    void ApplyForcedTerrain(int sysIndex)
    {
        forcedIndex = sysIndex;
        foreach (var kv in focusables)
            foreach (var f in kv.Value)
            {
                if (f.isStar) continue;
                var t = f.GetComponent<PlanetTerrain>();
                if (t != null) t.forceActive = (kv.Key == sysIndex);
            }
    }

    void GoBack()
    {
        // Planet -> back to its sun. Sun -> back to free-fly.
        if (currentFocus != null && !currentFocus.isStar && focusables.ContainsKey(focusedIndex))
            Focus(focusables[focusedIndex][0]);   // index 0 is always the star
        else
            playerCam.ReleaseOrbit();
    }

    void TryClick()
    {
        float pxPerUnit = Screen.height / (2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
        Vector2 mouse = Input.mousePosition;

        Focusable best = null;
        float bestScore = clickRadiusPixels;

        foreach (var list in focusables.Values)
            foreach (var f in list)
            {
                Vector3 sp = cam.WorldToScreenPoint(f.transform.position);
                if (sp.z <= 0f) continue;                       // behind camera
                float radiusPx = f.worldRadius / sp.z * pxPerUnit;
                float score = Vector2.Distance(mouse, sp) - radiusPx;
                if (score < bestScore) { bestScore = score; best = f; }
            }

        if (best != null && best != currentFocus) Focus(best);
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
        Focus(focusables[best][0]);
    }

    // ---------- Spawning ----------

    void Spawn(int index, StarSystem system)
    {
        var root = new GameObject("System " + index);
        root.transform.position = ToUnity(system.Position);
        var list = new List<Focusable>();

        // Sun (always list index 0)
        var star = NewSphere(root.transform, "Star", starSize);
        star.GetComponent<Renderer>().material = MakeSunMaterial(system);
        star.AddComponent<OrbitBody>().Init(0f, 0f, 0f, sunSpin);
        list.Add(MakeFocusable(star, index, true, starSize, 300f, 40f, 700f));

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
        var hm = new Material(ShaderRefs.Sprite);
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
            float orbitSpeed = orbitBaseSpeed / Mathf.Pow(radius / firstOrbit, 1.5f);   // outer = slower
            Color col = Color.HSVToRGB((float)rng.NextDouble(), 0.6f, 0.9f);
            float spin = (1f + (float)rng.NextDouble() * 4f) * spinScale;

            var go = NewSphere(root.transform, "Planet " + p.GetOrbitingIndex(), p.PlanetSize);
            go.GetComponent<Renderer>().material.color = col;
            go.AddComponent<OrbitBody>().Init(radius, startAngle, orbitSpeed, spin);

            // Terrain replaces the plain sphere when near (or when this system is selected)
            var terrain = go.AddComponent<PlanetTerrain>();
            terrain.Init(p.PlanetSeed, go.GetComponent<Renderer>());
            terrain.forceActive = (index == forcedIndex);

            list.Add(MakeFocusable(go, index, false, p.PlanetSize,
                                   p.PlanetSize * 4f, p.PlanetSize * 1.2f, p.PlanetSize * 30f));
        }

        active[index] = root;
        focusables[index] = list;
        galaxyRenderer.SetStarVisible(index, false);
    }

    void Despawn(int index)
    {
        Destroy(active[index]);
        active.Remove(index);
        focusables.Remove(index);
        galaxyRenderer.SetStarVisible(index, true);
    }

    static Focusable MakeFocusable(GameObject go, int sysIndex, bool isStar, float size,
                                   float start, float min, float max)
    {
        var f = go.AddComponent<Focusable>();
        f.systemIndex = sysIndex;
        f.isStar = isStar;
        f.worldRadius = size * 0.5f;
        f.startDistance = start;
        f.minDistance = min;
        f.maxDistance = max;
        return f;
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

    // ---------- Sun look ----------

    Material MakeSunMaterial(StarSystem s)
    {
        var mat = new Material(ShaderRefs.Unlit);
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