using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ridehli.EditorTools
{
    /// <summary>
    /// Editor-side screenshots of the generated Flat, so lighting and prop placement can be judged
    /// without spending a device build. Opens the saved scene, stages the power state and the
    /// camera, renders each shot into a RenderTexture and writes PNGs under Logs/m1/round3.
    /// Best-effort: any failure is logged and ignored so the scene build still succeeds.
    /// </summary>
    public static class RidehliPreview
    {
        public const string Folder = "Logs/m1/round3";
        const float EyeHeight = 1.62f;

        struct Shot
        {
            public string Name;
            public Vector3 Position;
            public float Yaw;
            public float Pitch;
            public bool LightsOn;
            public bool Torch;
            public bool Lamp;
            public bool Entity;
            public float Distance;
        }

        /// <summary>Build-time preview pass (-ridehliPreview).</summary>
        public static void RenderAll()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                EditorSceneManager.OpenScene(FlatBuilder.ScenePath, OpenSceneMode.Single);
                Render(StageShots(), "preview");
                Render(AuditShots(), "audit");
            }
            catch (Exception failure)
            {
                Debug.LogWarning("[RIDEHLI] preview render failed: " + failure);
            }
        }

        /// <summary>Placement audit: headlamp-lit shots plus a navmesh/settings report.</summary>
        public static void Inspect()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                EditorSceneManager.OpenScene(FlatBuilder.ScenePath, OpenSceneMode.Single);
                ReportNavMesh();
                Render(StageShots(), "preview");
                Render(AuditShots(), "audit");
            }
            catch (Exception failure)
            {
                Debug.LogWarning("[RIDEHLI] audit failed: " + failure);
            }
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static List<Shot> StageShots()
        {
            return new List<Shot>
            {
                new Shot { Name = "living", Position = new Vector3(0.35f, 0f, -4.85f), Yaw = 6f, Pitch = 2f, LightsOn = true },
                new Shot { Name = "livingcut", Position = new Vector3(0.35f, 0f, -4.85f), Yaw = 6f, Pitch = 2f, LightsOn = false },
                new Shot { Name = "halloff", Position = new Vector3(0f, 0f, 3.2f), Yaw = 0f, Pitch = 0f, LightsOn = false },
                new Shot { Name = "hall", Position = new Vector3(0f, 0f, 3.2f), Yaw = 0f, Pitch = 0f, LightsOn = false, Torch = true },
                new Shot { Name = "kitchen", Position = new Vector3(1.75f, 0f, 3.5f), Yaw = 0f, Pitch = -6f, LightsOn = false, Torch = true },
                new Shot { Name = "bedroom", Position = new Vector3(-1.75f, 0f, -0.55f), Yaw = 25f, Pitch = -8f, LightsOn = false, Torch = true },
                new Shot { Name = "entity", Position = new Vector3(0.35f, 0f, -4.6f), Yaw = 350f, Pitch = 0f, LightsOn = false, Torch = true, Entity = true, Distance = 3.0f },
                new Shot { Name = "almirah", Position = new Vector3(0.1f, 0f, 3.5f), Yaw = 0f, Pitch = 0f, LightsOn = false, Torch = true },
            };
        }

        static List<Shot> AuditShots()
        {
            return new List<Shot>
            {
                new Shot { Name = "living", Position = new Vector3(0.3f, 0f, -4.6f), Yaw = 10f, Pitch = -4f, LightsOn = true, Lamp = true },
                new Shot { Name = "living2", Position = new Vector3(-0.2f, 0f, -1.5f), Yaw = 200f, Pitch = -6f, LightsOn = true, Lamp = true },
                new Shot { Name = "hall", Position = new Vector3(0f, 0f, -0.6f), Yaw = 0f, Pitch = -4f, LightsOn = true, Lamp = true },
                new Shot { Name = "hall2", Position = new Vector3(0f, 0f, 3.7f), Yaw = 20f, Pitch = -4f, LightsOn = true, Lamp = true },
                new Shot { Name = "kitchen", Position = new Vector3(1.2f, 0f, 3.3f), Yaw = 15f, Pitch = -10f, LightsOn = true, Lamp = true },
                new Shot { Name = "bed1", Position = new Vector3(-1.5f, 0f, -0.4f), Yaw = 25f, Pitch = -10f, LightsOn = true, Lamp = true },
                new Shot { Name = "bed1b", Position = new Vector3(-2.9f, 0f, 1.9f), Yaw = 150f, Pitch = -8f, LightsOn = true, Lamp = true },
                new Shot { Name = "bed2", Position = new Vector3(2.0f, 0f, 0.1f), Yaw = 170f, Pitch = -6f, LightsOn = true, Lamp = true },
                new Shot { Name = "bath", Position = new Vector3(-0.75f, 0f, 3.6f), Yaw = 250f, Pitch = -12f, LightsOn = true, Lamp = true },
                new Shot { Name = "balcony", Position = new Vector3(-0.6f, 0f, -5.9f), Yaw = 300f, Pitch = -10f, LightsOn = true, Lamp = true },
                new Shot { Name = "entity", Position = new Vector3(0.35f, 0f, -4.6f), Yaw = 350f, Pitch = 0f, LightsOn = true, Lamp = true, Entity = true, Distance = 3.0f },
            };
        }

        static void Render(List<Shot> shots, string prefix)
        {
            var camera = Camera.main;
            if (camera == null) { Debug.LogWarning("[RIDEHLI] preview: no MainCamera"); return; }
            var lightsOn = GameObject.Find("LightsOn");
            var livingWarm = GameObject.Find("LivingWarm");
            var torch = camera.transform.Find("Torch") != null ? camera.transform.Find("Torch").GetComponent<Light>() : null;
            var entityComponent = UnityEngine.Object.FindFirstObjectByType<RiEntity>();
            var entity = entityComponent != null ? entityComponent.gameObject : null;

            var lampGo = new GameObject("PreviewLamp");
            var lamp = lampGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = 22f;
            lamp.color = new Color(1f, 0.97f, 0.92f);
            lamp.shadows = LightShadows.None;
            lamp.enabled = false;

            var render = new RenderTexture(1600, 740, 24, RenderTextureFormat.ARGB32);
            render.Create();
            camera.targetTexture = render;
            var texture = new Texture2D(render.width, render.height, TextureFormat.RGB24, false);
            Vector3 entityHome = entity != null ? entity.transform.position : Vector3.zero;
            Quaternion entityHomeRotation = entity != null ? entity.transform.rotation : Quaternion.identity;

            try
            {
                foreach (Shot shot in shots)
                {
                    if (lightsOn != null) lightsOn.SetActive(shot.LightsOn);
                    if (livingWarm != null) livingWarm.SetActive(!shot.LightsOn);
                    if (torch != null) { torch.enabled = shot.Torch; torch.intensity = shot.Torch ? 7.5f : 0f; }

                    camera.transform.rotation = Quaternion.Euler(shot.Pitch, shot.Yaw, 0f);
                    camera.transform.position = shot.Position + Vector3.up * EyeHeight;

                    if (entity != null)
                    {
                        if (shot.Entity)
                        {
                            float distance = shot.Distance > 0.1f ? shot.Distance : 3.1f;
                            Vector3 forward = Quaternion.Euler(0f, shot.Yaw, 0f) * Vector3.forward;
                            entity.transform.position = shot.Position + forward * distance;
                            entity.transform.rotation = Quaternion.Euler(0f, shot.Yaw + 180f, 0f);
                        }
                        else
                        {
                            entity.transform.position = entityHome;
                            entity.transform.rotation = entityHomeRotation;
                        }
                    }

                    lamp.enabled = shot.Lamp;
                    lampGo.transform.position = camera.transform.position + Vector3.up * 0.3f;

                    camera.Render();
                    RenderTexture.active = render;
                    texture.ReadPixels(new Rect(0f, 0f, render.width, render.height), 0, 0);
                    texture.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(Folder, prefix + "-" + shot.Name + ".png"), texture.EncodeToPNG());
                    Debug.Log("[RIDEHLI] " + prefix + " written: " + shot.Name + " camera=" + camera.transform.position +
                        " lightsOn=" + shot.LightsOn + " torch=" + shot.Torch + " lamp=" + shot.Lamp +
                        (entity != null ? " entity=" + entity.transform.position : ""));
                }
            }
            finally
            {
                camera.targetTexture = null;
                render.Release();
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(lampGo);
            }
        }

        static void ReportNavMesh()
        {
            NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
            Debug.Log("[RIDEHLI] navmesh vertices=" + tri.vertices.Length + " triangles=" + (tri.indices.Length / 3) +
                " agents=" + tri.areas.Length);
            if (tri.vertices.Length > 0)
            {
                Bounds bounds = new Bounds(tri.vertices[0], Vector3.zero);
                for (int i = 1; i < tri.vertices.Length; i++) bounds.Encapsulate(tri.vertices[i]);
                Debug.Log("[RIDEHLI] navmesh bounds=" + bounds);
            }
            var probe = new[] { "living", "hall", "hallend", "kitchen", "bed1", "bed2", "bath", "balcony" };
            var points = new[]
            {
                new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, 1.5f), new Vector3(-0.2f, 0f, 4.9f),
                new Vector3(2f, 0f, 4f), new Vector3(-2.2f, 0f, 0.6f), new Vector3(1.4f, 0f, 0.4f),
                new Vector3(-1.5f, 0f, 3.4f), new Vector3(0f, 0f, -6.2f)
            };
            for (int i = 0; i < points.Length; i++)
            {
                NavMeshHit hit;
                bool found = NavMesh.SamplePosition(points[i], out hit, 2.5f, NavMesh.AllAreas);
                Debug.Log("[RIDEHLI] navmesh sample " + probe[i] + " found=" + found + " at=" + (found ? hit.position.ToString() : "-"));
            }
            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            Debug.Log("[RIDEHLI] navmesh agent radius=" + settings.agentRadius + " height=" + settings.agentHeight +
                " climb=" + settings.agentClimb + " slope=" + settings.agentSlope);
            foreach (string name in new[] { "LivingFloor", "HallFloor", "KitchenFloor", "Bed1Floor" })
            {
                var go = GameObject.Find(name);
                Debug.Log("[RIDEHLI] " + name + " found=" + (go != null) +
                    (go != null ? " static=" + GameObjectUtility.GetStaticEditorFlags(go).ToString() : ""));
            }
        }
    }
}
