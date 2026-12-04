using System.Collections.Generic;
using UnityEngine;

public class PlanetTerrain : MonoBehaviour
{
    public int minLevel = 0;
    public int maxLevel = 7;
    public int meshResolution = 33;
    public int textureResolution = 64;
    public float splitFactor = 3f;
    public float activateDistance = 60f;
    public float heightScale = 0.04f;     // tallest peak, in planet diameters (radius is 0.5)
    public bool debugTint = false;
    public bool forceActive;

    TerrainSampler sampler;
    Renderer fallback;
    Camera cam;
    float nextCheck;
    bool built;

    readonly Dictionary<(int, int, int, int), TerrainChunk> chunks = new Dictionary<(int, int, int, int), TerrainChunk>();
    readonly List<(int, int, int, int)> wanted = new List<(int, int, int, int)>();
    readonly HashSet<(int, int, int, int)> wantedSet = new HashSet<(int, int, int, int)>();
    static Shader shader;

    public void Init(int seed, Renderer fallbackRenderer)
    {
        sampler = new TerrainSampler(seed);
        fallback = fallbackRenderer;
        nextCheck = Time.time + Random.value * 0.2f;
    }

    void Update()
    {
        if (sampler == null || Time.time < nextCheck) return;
        nextCheck = Time.time + 0.2f;
        if (cam == null) { cam = Camera.main; if (cam == null) return; }

        Vector3 c = transform.InverseTransformPoint(cam.transform.position);
        float dist = c.magnitude;

        bool want = forceActive || (built ? dist < activateDistance * 1.3f : dist < activateDistance);
        if (!want)
        {
            if (built) ClearAll();
            return;
        }

        if (!built) { built = true; if (fallback) fallback.enabled = false; }
        Refresh(c);
    }

    void Refresh(Vector3 camLocal)
    {
        wanted.Clear();
        wantedSet.Clear();
        for (int f = 0; f < 6; f++) Collect(f, 0, 0, 0, camLocal);
        foreach (var k in wanted) wantedSet.Add(k);

        // Create new chunks first, then remove old ones: no holes
        foreach (var k in wanted)
            if (!chunks.ContainsKey(k))
                chunks[k] = TerrainChunk.Create(transform, sampler, GetShader(), k.Item1, k.Item2, k.Item3, k.Item4,
                                                meshResolution, textureResolution, heightScale, debugTint);

        List<(int, int, int, int)> stale = null;
        foreach (var kv in chunks)
            if (!wantedSet.Contains(kv.Key))
            {
                if (stale == null) stale = new List<(int, int, int, int)>();
                stale.Add(kv.Key);
            }
        if (stale != null)
            foreach (var k in stale) { chunks[k].Dispose(); chunks.Remove(k); }
    }

    void Collect(int face, int level, int x, int y, Vector3 cam)
    {
        bool split = level < minLevel;
        if (!split && level < maxLevel)
        {
            float n = 1 << level;
            Vector3 centre = TerrainChunk.Dir(face, (x + 0.5f) / n, (y + 0.5f) / n) * 0.5f;
            float edge = 0.8f / n;
            float d = Mathf.Max(0f, Vector3.Distance(cam, centre) - edge * 0.5f);
            split = d < edge * splitFactor;
        }

        if (split)
        {
            Collect(face, level + 1, x * 2, y * 2, cam);
            Collect(face, level + 1, x * 2 + 1, y * 2, cam);
            Collect(face, level + 1, x * 2, y * 2 + 1, cam);
            Collect(face, level + 1, x * 2 + 1, y * 2 + 1, cam);
        }
        else wanted.Add((face, level, x, y));
    }

    void ClearAll()
    {
        foreach (var kv in chunks) kv.Value.Dispose();
        chunks.Clear();
        built = false;
        if (fallback) fallback.enabled = true;
    }

    void OnDestroy()
    {
        foreach (var kv in chunks) kv.Value.Dispose();
        chunks.Clear();
    }

    static Shader GetShader()
    {
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
        }
        return shader;
    }
}

public class TerrainChunk
{
    GameObject go;
    Mesh mesh;
    Texture2D tex;
    Material mat;

    static readonly Vector3[] Ups =
        { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };

    /// <summary>Point on the unit sphere for face coords fu,fv in 0..1 across the WHOLE face</summary>
    public static Vector3 Dir(int face, float fu, float fv)
    {
        Vector3 up = Ups[face];
        Vector3 a = new Vector3(up.y, up.z, up.x);
        Vector3 b = Vector3.Cross(up, a);
        Vector3 p = up + (fu - 0.5f) * 2f * a + (fv - 0.5f) * 2f * b;

        float x2 = p.x * p.x, y2 = p.y * p.y, z2 = p.z * p.z;
        return new Vector3(
            p.x * Mathf.Sqrt(1f - y2 * 0.5f - z2 * 0.5f + y2 * z2 / 3f),
            p.y * Mathf.Sqrt(1f - z2 * 0.5f - x2 * 0.5f + z2 * x2 / 3f),
            p.z * Mathf.Sqrt(1f - x2 * 0.5f - y2 * 0.5f + x2 * y2 / 3f));
    }

    static Vector3 Surface(TerrainSampler s, Vector3 d, float heightScale)
    {
        return d * (0.5f + s.Elevation(d.x, d.y, d.z) * heightScale);
    }

    // Index of the k-th vertex along an edge: 0 = bottom, 1 = top, 2 = left, 3 = right
    static int EdgeIndex(int edge, int k, int res)
    {
        if (edge == 0) return k;
        if (edge == 1) return k + (res - 1) * res;
        if (edge == 2) return k * res;
        return (res - 1) + k * res;
    }

    public static TerrainChunk Create(Transform parent, TerrainSampler s, Shader shader,
                                      int face, int level, int cx, int cy,
                                      int res, int texRes, float heightScale, bool debugTint)
    {
        var c = new TerrainChunk();
        float n = 1 << level;
        int baseCount = res * res;

        var dirs = new Vector3[baseCount];
        var verts = new Vector3[baseCount + 4 * res];   // + skirt vertices
        var norms = new Vector3[baseCount + 4 * res];
        var uvs = new Vector2[baseCount + 4 * res];
        var tris = new int[(res - 1) * (res - 1) * 6 + 4 * (res - 1) * 6];
        int t = 0;

        float eps = 0.8f / (n * (res - 1));   // sampling step for normals

        for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
            {
                int idx = i + j * res;
                float pu = i / (float)(res - 1), pv = j / (float)(res - 1);
                Vector3 d = Dir(face, (cx + pu) / n, (cy + pv) / n);

                float e0 = s.Elevation(d.x, d.y, d.z);
                Vector3 p0 = d * (0.5f + e0 * heightScale);

                Vector3 nrm = d;
                if (e0 > 0f)
                {
                    Vector3 t1 = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                    Vector3 t2 = Vector3.Cross(d, t1);
                    Vector3 p1 = Surface(s, (d + t1 * eps).normalized, heightScale);
                    Vector3 p2 = Surface(s, (d + t2 * eps).normalized, heightScale);

                    // Scale the differences back up first, so they never fall below Unity's
                    // "too small to normalise" threshold, however fine the chunk is
                    Vector3 a = (p1 - p0) / eps;
                    Vector3 b = (p2 - p0) / eps;
                    Vector3 cr = Vector3.Cross(a, b);
                    if (cr.sqrMagnitude > 1e-12f)
                    {
                        nrm = cr.normalized;
                        if (Vector3.Dot(nrm, d) < 0f) nrm = -nrm;
                    }
                    // otherwise keep the plain sphere normal (d) as a safe fallback
                }

                dirs[idx] = d;
                verts[idx] = p0;
                norms[idx] = nrm;
                uvs[idx] = new Vector2(pu, pv);

                if (i < res - 1 && j < res - 1)
                {
                    tris[t++] = idx; tris[t++] = idx + res + 1; tris[t++] = idx + res;
                    tris[t++] = idx; tris[t++] = idx + 1; tris[t++] = idx + res + 1;
                }
            }

        // Skirts: a strip hanging inward from each edge to hide cracks between LOD levels
        float depth = 0.1f * 0.8f / n;
        int sv = baseCount;
        for (int e = 0; e < 4; e++)
        {
            int first = sv;
            for (int k = 0; k < res; k++)
            {
                int ei = EdgeIndex(e, k, res);
                verts[sv] = verts[ei] - dirs[ei] * depth;
                norms[sv] = norms[ei];
                uvs[sv] = uvs[ei];
                sv++;
            }
            for (int k = 0; k < res - 1; k++)
            {
                int ea = EdgeIndex(e, k, res), eb = EdgeIndex(e, k + 1, res);
                int sa = first + k, sb = first + k + 1;
                if (e == 0 || e == 3)   // bottom and right edges
                {
                    tris[t++] = ea; tris[t++] = sb; tris[t++] = eb;
                    tris[t++] = ea; tris[t++] = sa; tris[t++] = sb;
                }
                else                    // top and left edges
                {
                    tris[t++] = ea; tris[t++] = eb; tris[t++] = sb;
                    tris[t++] = ea; tris[t++] = sb; tris[t++] = sa;
                }
            }
        }

        c.mesh = new Mesh { name = "TerrainChunk" };
        c.mesh.vertices = verts;
        c.mesh.normals = norms;
        c.mesh.uv = uvs;
        c.mesh.triangles = tris;
        c.mesh.RecalculateBounds();

        // Colour texture
        var px = new Color32[texRes * texRes];
        for (int ty = 0; ty < texRes; ty++)
            for (int tx = 0; tx < texRes; tx++)
            {
                Vector3 d = Dir(face, (cx + (tx + 0.5f) / texRes) / n, (cy + (ty + 0.5f) / texRes) / n);
                s.Colour(d.x, d.y, d.z, out float r, out float g, out float b);
                px[tx + ty * texRes] = new Color32((byte)(r * 255f), (byte)(g * 255f), (byte)(b * 255f), 255);
            }
        c.tex = new Texture2D(texRes, texRes, TextureFormat.RGBA32, true);
        c.tex.wrapMode = TextureWrapMode.Clamp;
        c.tex.SetPixels32(px);
        c.tex.Apply(true, true);

        c.mat = new Material(shader);
        c.mat.mainTexture = c.tex;
        if (c.mat.HasProperty("_BaseMap")) c.mat.SetTexture("_BaseMap", c.tex);
        if (c.mat.HasProperty("_Smoothness")) c.mat.SetFloat("_Smoothness", 0.1f);
        if (c.mat.HasProperty("_Glossiness")) c.mat.SetFloat("_Glossiness", 0.1f);
        if (c.mat.HasProperty("_Metallic")) c.mat.SetFloat("_Metallic", 0f);
        if (debugTint) c.mat.color = Color.Lerp(Color.white, Color.HSVToRGB((level * 0.13f) % 1f, 0.6f, 1f), 0.5f);

        c.go = new GameObject($"Chunk f{face} L{level} {cx},{cy}");
        c.go.transform.SetParent(parent, false);
        c.go.AddComponent<MeshFilter>().sharedMesh = c.mesh;
        c.go.AddComponent<MeshRenderer>().sharedMaterial = c.mat;
        return c;
    }

    public void Dispose()
    {
        Object.Destroy(go);
        Object.Destroy(mesh);
        Object.Destroy(tex);
        Object.Destroy(mat);
    }
}