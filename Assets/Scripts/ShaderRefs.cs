using UnityEngine;

public class ShaderRefs : MonoBehaviour
{
    public Material litMaterial;
    public Material unlitMaterial;
    public Material spriteMaterial;

    static ShaderRefs instance;

    void Awake()
    {
        instance = this;
        if (litMaterial == null || unlitMaterial == null || spriteMaterial == null)
            Debug.LogError("ShaderRefs: assign all three materials in the Inspector, or the build will fail.");
    }

    static Shader Get(Material m, string fallbackName)
    {
        if (m != null && m.shader != null) return m.shader;
        Shader s = Shader.Find(fallbackName);   // works in the editor, NOT in a build
        if (s == null) Debug.LogError("Missing shader: " + fallbackName);
        return s;
    }

    public static Shader Lit => Get(instance != null ? instance.litMaterial : null, "Universal Render Pipeline/Lit");
    public static Shader Unlit => Get(instance != null ? instance.unlitMaterial : null, "Universal Render Pipeline/Unlit");
    public static Shader Sprite => Get(instance != null ? instance.spriteMaterial : null, "Sprites/Default");
}