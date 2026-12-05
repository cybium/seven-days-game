using UnityEngine;
namespace SevenDays
{
    internal static class GreyboxPalette
    {
        static readonly int Tint = Shader.PropertyToID("_Color");
        static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
        static readonly string[] FallbackShaders = { "Unlit/Color", "Sprites/Default" };
        static Material shared;
        public static void Apply(Renderer renderer, Color color)
        {
            if (renderer == null) return;
            if (shared == null) {
                var shader = Resources.Load<Shader>("SevenDaysGreybox");
                if (shader == null || !shader.isSupported) {
                    shader = Fallback("SevenDaysGreybox", shader);
                } else {
                    Debug.Log("[SEVEN DAYS] Greybox shader supported on " + SystemInfo.graphicsDeviceType);
                }
                if (shader == null) {
                    // Nothing usable: keep whatever the renderer already has instead of going invisible.
                    Debug.LogError("[SEVEN DAYS] No usable greybox shader; keeping default material on " + renderer.name);
                    Recolor(renderer, color);
                    return;
                }
                shared = new Material(shader) { name = "Seven Days shared greybox" };
            }
            renderer.sharedMaterial = shared;
            Recolor(renderer, color);
        }
        static Shader Fallback(string requested, Shader missing)
        {
            string reason = missing == null ? "missing" : "unsupported";
            Debug.LogError("[SEVEN DAYS] Greybox shader '" + requested + "' is " + reason + " on " +
                SystemInfo.graphicsDeviceType + "; using a built-in fallback material.");
            foreach (var name in FallbackShaders) {
                var shader = Shader.Find(name);
                if (shader != null && shader.isSupported) {
                    Debug.Log("[SEVEN DAYS] Greybox fallback shader: " + name);
                    return shader;
                }
            }
            return null;
        }
        public static void Recolor(Renderer renderer, Color color)
        {
            Block.Clear();
            Block.SetColor(Tint,color);
            renderer.SetPropertyBlock(Block);
        }
        public static void Lighting(float ambient, Color tint, Camera camera, float torch)
        {
            Shader.SetGlobalFloat("_SDAmbient",ambient);
            Shader.SetGlobalColor("_SDTint",tint);
            Shader.SetGlobalVector("_SDLightPos",camera.transform.position);
            Shader.SetGlobalVector("_SDLightDir",camera.transform.forward);
            Shader.SetGlobalFloat("_SDTorch",torch);
        }
    }
}
