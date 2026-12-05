using System;
using System.IO;
using Ridehli;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ridehli.EditorTools
{
    /// <summary>
    /// Editor preview renders of the FlatSpike scene so lighting/geometry can be inspected
    /// before spending an APK build. Writes PNGs to Logs/look-spike/preview.
    /// </summary>
    public static class SpikePreview
    {
        const string OutputFolder = "Logs/look-spike/preview";

        public static void Capture()
        {
            try
            {
                CaptureInternal();
            }
            catch (Exception failure)
            {
                Debug.LogException(failure);
                if (Application.isBatchMode) { EditorApplication.Exit(1); return; }
                throw;
            }
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static void CaptureInternal()
        {
            Directory.CreateDirectory(OutputFolder);
            EditorSceneManager.OpenScene(FlatSpikeBuilder.ScenePath, OpenSceneMode.Single);

            var player = UnityEngine.Object.FindFirstObjectByType<FlatSpikePlayer>();
            var power = UnityEngine.Object.FindFirstObjectByType<FlatSpikePower>();
            var camera = player != null ? player.GetComponentInChildren<Camera>(true) : UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (camera == null || player == null)
                throw new InvalidOperationException("FlatSpike scene has no player camera.");

            power.SetInstant(true);
            Shot(player, camera, "01_lights_on", new Vector3(0f, 0.05f, 2.1f), 198f, -3f, false);
            power.SetInstant(false);
            Shot(player, camera, "02_powercut_torch_off", new Vector3(0f, 0.05f, 2.1f), 198f, -3f, false);
            Shot(player, camera, "03_powercut_torch_sofa", new Vector3(-0.45f, 0.05f, 1.5f), 103f, 8f, true);
            Shot(player, camera, "04_powercut_hall", new Vector3(0.9f, 0.05f, 2.6f), 8f, -2f, true);
            Shot(player, camera, "05_lights_on_sofa", new Vector3(-0.45f, 0.05f, 1.5f), 103f, 8f, false);
            Shot(player, camera, "06_powercut_north_wall", new Vector3(0f, 0.05f, -0.8f), 2f, 2f, false);
            DumpLightmaps();
            Debug.Log("SpikePreview: wrote previews to " + OutputFolder);
        }

        static void Shot(FlatSpikePlayer player, Camera camera, string name, Vector3 position, float yaw, float pitch, bool torch)
        {
            player.transform.position = position;
            player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (player.torch != null) player.torch.enabled = torch;
            camera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            Debug.Log("SpikePreview: " + name + " camera at " + camera.transform.position.ToString("0.00") +
                " forward " + camera.transform.forward.ToString("0.00") + " torch " + torch);

            const int width = 1600;
            const int height = 900;
            var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            try
            {
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(OutputFolder, name + ".png"), texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                Debug.Log("SpikePreview: " + name + " written");
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        /// <summary>Writes the baked lightmaps as viewable PNGs for seam/blotch inspection.</summary>
        static void DumpLightmaps()
        {
            var maps = LightmapSettings.lightmaps;
            for (int i = 0; i < maps.Length; i++)
            {
                var source = maps[i].lightmapColor;
                if (source == null) continue;
                int width = source.width, height = source.height;
                var rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                var previousActive = RenderTexture.active;
                try
                {
                    Graphics.Blit(source, rt);
                    RenderTexture.active = rt;
                    var readable = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
                    readable.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    readable.Apply();
                    var pixels = readable.GetPixels();
                    for (int p = 0; p < pixels.Length; p++)
                    {
                        Color c = pixels[p];
                        pixels[p] = new Color(Mathf.Pow(c.r, 1f / 2.2f) * 2f, Mathf.Pow(c.g, 1f / 2.2f) * 2f, Mathf.Pow(c.b, 1f / 2.2f) * 2f, 1f);
                    }
                    readable.SetPixels(pixels);
                    readable.Apply();
                    File.WriteAllBytes(Path.Combine(OutputFolder, "lightmap_" + i + ".png"), readable.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(readable);
                }
                finally
                {
                    RenderTexture.active = previousActive;
                    RenderTexture.ReleaseTemporary(rt);
                }
            }
        }
    }
}
