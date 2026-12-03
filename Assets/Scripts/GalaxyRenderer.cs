using UnityEngine;

public class GalaxyRenderer : MonoBehaviour
{
    public float pointSize = 250f;
    public float minScreenSize = 0.003f;
    public float maxScreenSize = 0.02f;

    Galaxy galaxy;
    ParticleSystem ps;
    ParticleSystem.Particle[] parts;
    Color32[] baseColors;
    bool dirty;

    public Galaxy Galaxy => galaxy;

    void Start()
    {
        galaxy = new Galaxy();
        BuildPoints();

        Camera cam = Camera.main;
        cam.farClipPlane = 200000f;
        cam.transform.SetPositionAndRotation(new Vector3(0, 12000, -30000), Quaternion.Euler(20, 0, 0));
    }

    public void SetStarVisible(int i, bool visible)
    {
        if (parts == null || baseColors == null) return;
        parts[i].startColor = visible ? baseColors[i] : new Color32(0, 0, 0, 0);
        dirty = true;
    }

    void LateUpdate()
    {
        if (dirty) { ps.SetParticles(parts, parts.Length); dirty = false; }
    }

    void BuildPoints()
    {
        var systems = galaxy.Systems;

        var go = new GameObject("GalaxyPoints");
        ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.maxParticles = systems.Count;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

        var emission = ps.emission; emission.enabled = false;
        var shape = ps.shape; shape.enabled = false;

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.minParticleSize = minScreenSize;
        rend.maxParticleSize = maxScreenSize;

        var mat = new Material(Shader.Find("Sprites/Default"));
        mat.mainTexture = MakeGlowTexture(64);
        rend.material = mat;

        parts = new ParticleSystem.Particle[systems.Count];
        baseColors = new Color32[systems.Count];
        for (int i = 0; i < parts.Length; i++)
        {
            var s = systems[i];
            parts[i].position = new Vector3(s.Position.X, s.Position.Y, s.Position.Z);
            Color c = Color.HSVToRGB(s.StarHue, 0.35f, 1f);
            parts[i].startColor = c;
            baseColors[i] = c;
            parts[i].startSize = pointSize * s.StarSize;
            parts[i].startLifetime = 1e9f;
            parts[i].remainingLifetime = 1e9f;
        }
        
        ps.Play();
        ps.SetParticles(parts, parts.Length);
    }

    public static Texture2D MakeGlowTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float c = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c);
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(1f - d, 2f)));
            }
        tex.Apply();
        return tex;
    }
}