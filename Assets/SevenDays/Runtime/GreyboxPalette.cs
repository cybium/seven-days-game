using UnityEngine;
namespace SevenDays
{
    internal static class GreyboxPalette
    {
        static readonly int Tint = Shader.PropertyToID("_Color");
        static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
        static Material shared;
        public static void Apply(Renderer renderer, Color color)
        {
            if (shared == null) {
                var shader = Resources.Load<Shader>("SevenDaysGreybox");
                if (shader == null || !shader.isSupported) {
                    Debug.LogError("[SEVEN DAYS] Required greybox shader missing or unsupported: " + SystemInfo.graphicsDeviceType);
                    return;
                }
                shared = new Material(shader) { name = "Seven Days shared greybox" };
                Debug.Log("[SEVEN DAYS] Greybox shader supported on " + SystemInfo.graphicsDeviceType);
            }
            renderer.sharedMaterial = shared;
            Recolor(renderer, color);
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
