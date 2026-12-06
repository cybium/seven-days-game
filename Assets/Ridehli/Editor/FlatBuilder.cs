using System;
using System.Collections.Generic;
using System.IO;
using Ridehli;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Ridehli.EditorTools
{
    /// <summary>
    /// Generates the Milestone 1 "First Night" flat: seven zones from Core.Flat.CreateDefault,
    /// doors that feed Flat.SetDoor, hiding spots, the evidence anchors, the computer, the
    /// battery inverter lighting, a navmesh for the entity and a baked power-cut lightmap set.
    /// Menu: Ridehli > Build M1 Flat. Batch: Ridehli.EditorTools.FlatBuilder.BuildFlat
    /// (-ridehliNoBake skips the lightmap bake).
    /// </summary>
    public static class FlatBuilder
    {
        public const string ScenePath = FlatSpikeAssets.RidehliRoot + "/Scenes/Flat.unity";
        const string TexFolder = FlatSpikeAssets.TextureFolder;

        // Interior rectangles (x0,x1,z0,z1) and height.
        const float H = 2.85f, T = 0.1f;
        static readonly Rect Living = new Rect(-1.8f, -5.5f, 3.6f, 4.5f);
        static readonly Rect Balcony = new Rect(-1.8f, -6.9f, 3.6f, 1.4f);
        static readonly Rect Hall = new Rect(-0.55f, -1.0f, 1.1f, 6.3f);
        static readonly Rect Bed1 = new Rect(-3.55f, -1.0f, 3.0f, 3.3f);
        static readonly Rect Bed2 = new Rect(0.55f, -1.0f, 3.0f, 3.3f);
        static readonly Rect Kitchen = new Rect(0.55f, 2.3f, 2.4f, 3.0f);
        static readonly Rect Bath = new Rect(-2.05f, 2.3f, 1.5f, 2.1f);

        static FlatSpikeAssets.Library mats;
        static Material wallWarm, wallCool, doorWood, bedSheet, blanket, bucket, cookerSteel, fridgeMat, tvMat;
        static Transform structure, furniture, props, doorsRoot, zonesRoot, lightsBaked, lightsOn, livingWarm, systems, playerRoot, entityRoot;
        static int meshCounter;
        static RiGame game;

        const StaticEditorFlags StaticFlags = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;

        [MenuItem("Ridehli/Build M1 Flat (bake)")]
        public static void BuildFlatMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildInternal(true);
        }

        public static void BuildFlat()
        {
            string[] args = Environment.GetCommandLineArgs();
            bool bake = Array.IndexOf(args, "-ridehliNoBake") < 0;
            try
            {
                BuildInternal(bake);
                if (Array.IndexOf(args, "-ridehliPreview") >= 0) RidehliPreview.RenderAll();
            }
            catch (Exception failure)
            {
                Debug.LogException(failure);
                if (Application.isBatchMode) { EditorApplication.Exit(1); return; }
                throw;
            }
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // ---------------------------------------------------------------- build

        static void BuildInternal(bool bake)
        {
            FlatSpikeAssets.EnsureUrp();
            FlatSpikeAssets.ImportTextures();
            RidehliProps.StageFromAssetStaging();
            RidehliPropMaterials.EnsureAll();
            AssetDatabase.DeleteAsset(FlatSpikeAssets.MeshFolder);
            FlatSpikeAssets.EnsureFolders();
            mats = FlatSpikeAssets.EnsureMaterials();
            var profile = FlatSpikeAssets.EnsureVolumeProfile();
            BuildExtraMaterials();
            EnsureBackdropMaterials();
            neighbourWindows.Clear();

            meshCounter = 0;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.productName = "RIDEHLI First Night";

            var root = new GameObject("Flat").transform;
            structure = Group(root, "Structure");
            doorsRoot = Group(root, "Doors");
            furniture = Group(root, "Furniture");
            props = Group(root, "Props");
            zonesRoot = Group(root, "Zones");
            lightsBaked = Group(root, "LightsBaked");
            lightsOn = Group(root, "LightsOn");
            livingWarm = Group(root, "LivingWarm");
            systems = Group(root, "Systems");
            outside = Group(root, "Outside");
            playerRoot = Group(root, "Player");
            entityRoot = Group(root, "Entity");

            BuildShell();
            BuildLiving();
            BuildHallway();
            BuildKitchen();
            BuildBedroom(Bed1, true);
            BuildBedroom(Bed2, false);
            BuildBathroom();
            BuildBalcony();
            BuildZoneVolumes();
            BuildEvidenceAnchors();
            BuildLights();
            BuildSystems();
            BuildPlayer(profile);
            var worldAudioGo = new GameObject("WorldAudio");
            worldAudioGo.transform.SetParent(systems, false);
            var worldAudio = worldAudioGo.AddComponent<RiWorldAudio>();
            worldAudio.game = game;
            game.worldAudio = worldAudio;
            BuildEntity();
            BuildProbes();
            BuildNavMesh();

            var backdropGo = new GameObject("Backdrop");
            backdropGo.transform.SetParent(systems, false);
            var backdrop = backdropGo.AddComponent<RiBackdrop>();
            backdrop.game = game;
            backdrop.neighbourWindows = neighbourWindows.ToArray();

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            // Darkness floor: never pure black. The bake uses this as the environment colour, and
            // dynamic objects (the entity) read it directly.
            RenderSettings.ambientLight = new Color(0.082f, 0.098f, 0.125f);
            RenderSettings.fog = false;
            RenderSettings.reflectionIntensity = 0.8f;
            Lightmapping.lightingSettings = MakeLightingSettings();

            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(Directory.GetCurrentDirectory(), ScenePath)));
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save " + ScenePath);
            AssetDatabase.Refresh();

            if (bake)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                bool ok = Lightmapping.Bake();
                watch.Stop();
                Debug.Log("Flat: bake " + (ok ? "succeeded" : "FAILED") + " in " + watch.Elapsed.TotalSeconds.ToString("0.0") +
                    " s; lightmaps: " + LightmapSettings.lightmaps.Length);
                if (!ok) throw new InvalidOperationException("Lightmapping.Bake() returned false.");
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Flat scene ready: " + ScenePath);
        }

        static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        // ---------------------------------------------------------------- meshes (same kit as the spike)

        static Mesh NewMesh(string name)
        {
            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), FlatSpikeAssets.MeshFolder));
            var mesh = new Mesh { name = name };
            AssetDatabase.CreateAsset(mesh, FlatSpikeAssets.MeshFolder + "/" + Sanitize(name) + "_" + (++meshCounter) + ".asset");
            return mesh;
        }

        static string Sanitize(string value)
        {
            var chars = value.ToCharArray();
            for (int i = 0; i < chars.Length; i++) if (!char.IsLetterOrDigit(chars[i])) chars[i] = '_';
            return new string(chars);
        }

        static Mesh BoxMesh(string name, Vector3 size, float uvPerMeter, float jitter)
        {
            var mesh = NewMesh(name);
            Vector3 h = size * 0.5f;
            var verts = new List<Vector3>(24);
            var norms = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);

            void Face(Vector3 n, Vector3 u, Vector3 v)
            {
                float eu = Mathf.Abs(u.x) * h.x + Mathf.Abs(u.y) * h.y + Mathf.Abs(u.z) * h.z;
                float ev = Mathf.Abs(v.x) * h.x + Mathf.Abs(v.y) * h.y + Mathf.Abs(v.z) * h.z;
                Vector3 fc = new Vector3(n.x * h.x, n.y * h.y, n.z * h.z);
                Vector3 p0 = fc - u * eu - v * ev, p1 = fc + u * eu - v * ev, p2 = fc + u * eu + v * ev, p3 = fc - u * eu + v * ev;
                int b = verts.Count;
                Vector3[] pts = { p0, p1, p2, p3 };
                for (int i = 0; i < 4; i++)
                {
                    verts.Add(pts[i]);
                    norms.Add(n);
                    uvs.Add(new Vector2(Vector3.Dot(pts[i], u) * uvPerMeter + jitter, Vector3.Dot(pts[i], v) * uvPerMeter + jitter * 0.37f));
                }
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }

            Face(Vector3.right, Vector3.back, Vector3.up);
            Face(Vector3.left, Vector3.forward, Vector3.up);
            Face(Vector3.up, Vector3.right, Vector3.back);
            Face(Vector3.down, Vector3.right, Vector3.forward);
            Face(Vector3.forward, Vector3.right, Vector3.up);
            Face(Vector3.back, Vector3.left, Vector3.up);

            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            var uv2 = new Vector2[24];
            for (int face = 0; face < 6; face++)
            {
                int cx = face % 3, cy = face / 3;
                const float m = 0.05f;
                int b = face * 4;
                uv2[b + 0] = new Vector2((cx + m) / 3f, (cy + m) / 2f);
                uv2[b + 1] = new Vector2((cx + 1 - m) / 3f, (cy + m) / 2f);
                uv2[b + 2] = new Vector2((cx + 1 - m) / 3f, (cy + 1 - m) / 2f);
                uv2[b + 3] = new Vector2((cx + m) / 3f, (cy + 1 - m) / 2f);
            }
            mesh.SetUVs(1, uv2);
            mesh.UploadMeshData(false);
            return mesh;
        }

        static Mesh CylinderMesh(string name, float radius, float height, int segments, float uvPerMeter)
        {
            var mesh = NewMesh(name);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float half = height * 0.5f;
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                int b = verts.Count;
                verts.Add(d0 * radius - Vector3.up * half); norms.Add(d0); uvs.Add(new Vector2(a0 * radius * uvPerMeter, 0f));
                verts.Add(d0 * radius + Vector3.up * half); norms.Add(d0); uvs.Add(new Vector2(a0 * radius * uvPerMeter, height * uvPerMeter));
                verts.Add(d1 * radius + Vector3.up * half); norms.Add(d1); uvs.Add(new Vector2(a1 * radius * uvPerMeter, height * uvPerMeter));
                verts.Add(d1 * radius - Vector3.up * half); norms.Add(d1); uvs.Add(new Vector2(a1 * radius * uvPerMeter, 0f));
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                int b = verts.Count;
                verts.Add(Vector3.up * half); norms.Add(Vector3.up); uvs.Add(new Vector2(0.5f, 0.5f));
                verts.Add(d1 * radius + Vector3.up * half); norms.Add(Vector3.up); uvs.Add(new Vector2(0.5f + d1.x * radius * uvPerMeter, 0.5f + d1.z * radius * uvPerMeter));
                verts.Add(d0 * radius + Vector3.up * half); norms.Add(Vector3.up); uvs.Add(new Vector2(0.5f + d0.x * radius * uvPerMeter, 0.5f + d0.z * radius * uvPerMeter));
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                int c = verts.Count;
                verts.Add(Vector3.down * half); norms.Add(Vector3.down); uvs.Add(new Vector2(0.5f, 0.5f));
                verts.Add(d0 * radius - Vector3.up * half); norms.Add(Vector3.down); uvs.Add(new Vector2(0.5f + d0.x * radius * uvPerMeter, 0.5f + d0.z * radius * uvPerMeter));
                verts.Add(d1 * radius - Vector3.up * half); norms.Add(Vector3.down); uvs.Add(new Vector2(0.5f + d1.x * radius * uvPerMeter, 0.5f + d1.z * radius * uvPerMeter));
                tris.Add(c); tris.Add(c + 1); tris.Add(c + 2);
            }
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            var uv2 = new Vector2[verts.Count];
            for (int i = 0; i < uv2.Length; i++) uv2[i] = new Vector2((i % 64) / 64f, (i / 64) / 64f);
            mesh.SetUVs(1, uv2);
            mesh.UploadMeshData(false);
            return mesh;
        }

        static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material material,
            float uv = 0.5f, bool collider = true, bool staticObject = true, int layer = 0)
        {
            var mesh = BoxMesh(name, size, uv, (meshCounter * 0.137f) % 1f);
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (collider) { var bc = go.AddComponent<BoxCollider>(); bc.size = size; }
            ApplyStatic(go, renderer, staticObject);
            return go;
        }

        static GameObject Cyl(Transform parent, string name, Vector3 center, Vector3 euler, float radius, float height,
            int segments, Material material, float uv = 1f, bool collider = false, bool staticObject = true)
        {
            var mesh = CylinderMesh(name, radius, height, segments, uv);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (collider) { var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(radius * 2f, height, radius * 2f); }
            ApplyStatic(go, renderer, staticObject);
            return go;
        }

        static void ApplyStatic(GameObject go, MeshRenderer renderer, bool staticObject)
        {
            if (staticObject)
            {
                GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
                renderer.receiveGI = ReceiveGI.Lightmaps;
            }
            renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
        }

        static void Obstacle(GameObject go, Vector3 size, Vector3 center)
        {
            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = size;
            obstacle.center = center;
            obstacle.carving = true;
        }

        // ---------------------------------------------------------------- shell

        static void FloorCeil(string name, Rect r, Material floorMaterial, Material ceilMaterial)
        {
            Box(structure, name + "Floor", new Vector3(r.center.x, -0.05f, r.center.y), new Vector3(r.width + 0.2f, 0.1f, r.height + 0.2f), floorMaterial, 0.37f);
            Box(structure, name + "Ceil", new Vector3(r.center.x, H + 0.04f, r.center.y), new Vector3(r.width + 0.2f, 0.08f, r.height + 0.2f), ceilMaterial, 0.3f);
        }

        static void WallX(string name, float z, float x0, float x1, Material material, float doorFrom = 0f, float doorTo = 0f)
        {
            if (doorFrom > doorTo) { float t = doorFrom; doorFrom = doorTo; doorTo = t; }
            bool hasDoor = doorTo - doorFrom > 0.1f;
            if (hasDoor && doorFrom > x0) Segment(name + "A", new Vector3((x0 + doorFrom) * 0.5f, H * 0.5f, z), new Vector3(doorFrom - x0, H, T), material);
            if (hasDoor && doorTo < x1) Segment(name + "B", new Vector3((doorTo + x1) * 0.5f, H * 0.5f, z), new Vector3(x1 - doorTo, H, T), material);
            if (!hasDoor) Segment(name, new Vector3((x0 + x1) * 0.5f, H * 0.5f, z), new Vector3(x1 - x0, H, T), material);
            else Segment(name + "Head", new Vector3((doorFrom + doorTo) * 0.5f, (2.05f + H) * 0.5f, z), new Vector3(doorTo - doorFrom, H - 2.05f, T), material);
        }

        static void WallZ(string name, float x, float z0, float z1, Material material, float doorFrom = 0f, float doorTo = 0f)
        {
            if (doorFrom > doorTo) { float t = doorFrom; doorFrom = doorTo; doorTo = t; }
            bool hasDoor = doorTo - doorFrom > 0.1f;
            if (hasDoor && doorFrom > z0) Segment(name + "A", new Vector3(x, H * 0.5f, (z0 + doorFrom) * 0.5f), new Vector3(T, H, doorFrom - z0), material);
            if (hasDoor && doorTo < z1) Segment(name + "B", new Vector3(x, H * 0.5f, (doorTo + z1) * 0.5f), new Vector3(T, H, z1 - doorTo), material);
            if (!hasDoor) Segment(name, new Vector3(x, H * 0.5f, (z0 + z1) * 0.5f), new Vector3(T, H, z1 - z0), material);
            else Segment(name + "Head", new Vector3(x, (2.05f + H) * 0.5f, (doorFrom + doorTo) * 0.5f), new Vector3(T, H - 2.05f, doorTo - doorFrom), material);
        }

        static void Segment(string name, Vector3 center, Vector3 size, Material material)
        {
            Box(structure, name, center, size, material, 0.55f);
        }

        static void Window(string name, Vector3 center, Vector3 size, bool alongZ)
        {
            // A hole is cut by building the wall around it; this adds frame, grille and sill.
            Material frame = mats.WoodDark;
            Vector3 half = size * 0.5f;
            if (!alongZ)
            {
                Box(structure, name + "Sill", center + new Vector3(0f, -half.y, -0.06f), new Vector3(size.x, 0.05f, 0.2f), mats.Concrete, 1f, false);
                Box(structure, name + "Top", center + new Vector3(0f, half.y, 0f), new Vector3(size.x, 0.05f, 0.08f), frame, 1f, false);
                Box(structure, name + "L", center + new Vector3(-half.x, 0f, 0f), new Vector3(0.05f, size.y, 0.08f), frame, 1f, false);
                Box(structure, name + "R", center + new Vector3(half.x, 0f, 0f), new Vector3(0.05f, size.y, 0.08f), frame, 1f, false);
                Box(structure, name + "Mullion", center, new Vector3(0.04f, size.y, 0.06f), frame, 1f, false);
                for (int i = 0; i < 3; i++)
                    Box(structure, name + "Grille" + i, center + new Vector3(-half.x + size.x * (i + 1) / 4f, 0f, 0.04f), new Vector3(0.022f, size.y, 0.022f), mats.Grid, 1f, false);
            }
            else
            {
                Box(structure, name + "Sill", center + new Vector3(-0.06f, -half.y, 0f), new Vector3(0.2f, 0.05f, size.z), mats.Concrete, 1f, false);
                Box(structure, name + "Top", center + new Vector3(0f, half.y, 0f), new Vector3(0.08f, 0.05f, size.z), frame, 1f, false);
                Box(structure, name + "L", center + new Vector3(0f, 0f, -half.z), new Vector3(0.08f, size.y, 0.05f), frame, 1f, false);
                Box(structure, name + "R", center + new Vector3(0f, 0f, half.z), new Vector3(0.08f, size.y, 0.05f), frame, 1f, false);
                Box(structure, name + "Mullion", center, new Vector3(0.06f, size.y, 0.04f), frame, 1f, false);
                for (int i = 0; i < 3; i++)
                    Box(structure, name + "Grille" + i, center + new Vector3(-0.04f, 0f, -half.z + size.z * (i + 1) / 4f), new Vector3(0.022f, size.y, 0.022f), mats.Grid, 1f, false);
            }
            Backdrop(name, center, size, alongZ);
        }

        // ---------------------------------------------------------------- outside the windows

        static readonly List<Renderer> neighbourWindows = new List<Renderer>();
        static Transform outside;
        static Material skyTop, skyMid, skyHorizon, blockMat, windowWarm, windowInverter;

        static Material UnlitMaterial(string name, Color color)
        {
            string path = FlatSpikeAssets.RidehliRoot + "/Art/Backdrop/" + name + ".mat";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(Directory.GetCurrentDirectory(), path)));
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void EnsureBackdropMaterials()
        {
            skyTop = UnlitMaterial("NightSkyTop", new Color(0.020f, 0.030f, 0.062f));
            skyMid = UnlitMaterial("NightSkyMid", new Color(0.045f, 0.058f, 0.112f));
            skyHorizon = UnlitMaterial("NightSkyHorizon", new Color(0.105f, 0.100f, 0.150f)); // sodium haze
            blockMat = UnlitMaterial("NightBlock", new Color(0.045f, 0.052f, 0.072f));
            windowWarm = UnlitMaterial("NightWindowWarm", new Color(0.95f, 0.6f, 0.24f));
            windowInverter = UnlitMaterial("NightWindowInverter", new Color(0.85f, 0.78f, 0.5f));
        }

        /// <summary>Cheap night backdrop for one window: three sky bands, two blocks, lit windows.</summary>
        static void Backdrop(string name, Vector3 center, Vector3 size, bool alongZ)
        {
            if (outside == null) return;
            Vector3 outDir = alongZ
                ? new Vector3(Mathf.Sign(center.x == 0f ? 1f : center.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(center.z == 0f ? 1f : center.z));
            Vector3 along = alongZ ? Vector3.forward : Vector3.right;
            Vector3 thick = alongZ ? new Vector3(0.02f, 0f, 0f) : new Vector3(0f, 0f, 0.02f);

            // Sky: three horizontal bands, darkest at the top (unlit, so this is the night colour).
            for (int i = 0; i < 3; i++)
            {
                Material band = i == 0 ? skyHorizon : i == 1 ? skyMid : skyTop;
                Vector3 bandCenter = center + outDir * 15f + Vector3.up * (-2.6f + i * 2.6f);
                Vector3 bandSize = thick + Vector3.up * 2.7f + along * 40f;
                Box(outside, name + "Sky" + i, bandCenter, bandSize, band, 1f, false, false);
            }

            // A nearer block straight ahead and a taller one off to the side.
            Vector3 blockCenter = center + outDir * 6.5f + Vector3.up * 1.4f;
            Vector3 blockSize = thick * 20f + Vector3.up * 12f + along * 14f;
            Box(outside, name + "BlockA", blockCenter, blockSize, blockMat, 1f, false, false);
            Vector3 sideBlockCenter = center + outDir * 9f + along * 9f + Vector3.up * 2.2f;
            Vector3 sideBlockSize = thick * 20f + Vector3.up * 16f + along * 10f;
            Box(outside, name + "BlockB", sideBlockCenter, sideBlockSize, blockMat, 1f, false, false);

            // Lit flats on the near block: ten go out with the power cut, two run on inverters.
            for (int i = 0; i < 12; i++)
            {
                bool inverter = i == 9 || i == 11;
                float side = (i % 4 - 1.5f) * 1.7f;
                float height = -1.9f + (i / 4) * 1.7f;
                Vector3 pane = blockCenter - outDir * 0.33f + along * side + Vector3.up * height;
                Vector3 paneSize = thick * 2f + Vector3.up * 0.68f + along * 0.95f;
                GameObject go = Box(outside, name + "Pane" + i, pane, paneSize,
                    inverter ? windowInverter : windowWarm, 1f, false, false);
                if (!inverter)
                {
                    var renderer = go.GetComponent<Renderer>();
                    if (renderer != null) neighbourWindows.Add(renderer);
                }
            }
        }

        static void DoorLeaf(string name, Vector3 hinge, float width, float yaw, int zoneA, int zoneB, bool locked)
        {
            var pivotGo = new GameObject(name + "Pivot");
            pivotGo.layer = 8;
            pivotGo.transform.SetParent(doorsRoot, false);
            pivotGo.transform.localPosition = hinge;
            pivotGo.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Box(pivotGo.transform, name + "Leaf", new Vector3(width * 0.5f, 1.02f, 0f), new Vector3(width, 2.04f, 0.04f), doorWood, 1.2f, true, false);
            Obstacle(pivotGo, new Vector3(width, 2.04f, 0.06f), new Vector3(width * 0.5f, 1.02f, 0f));

            var marker = new GameObject(name);
            marker.transform.SetParent(doorsRoot, false);
            marker.transform.localPosition = hinge + Quaternion.Euler(0f, yaw, 0f) * new Vector3(width * 0.55f, 1.0f, 0f);
            var door = marker.AddComponent<DoorInteract>();
            door.zoneA = zoneA;
            door.zoneB = zoneB;
            door.leaf = pivotGo.transform;
            door.startsClosed = locked;
            door.locked = locked;
        }

        static void BuildShell()
        {
            FloorCeil("Living", Living, mats.Floor, mats.Ceiling);
            FloorCeil("Balcony", Balcony, mats.FloorKitchen, mats.Ceiling);
            FloorCeil("Hall", Hall, mats.Floor, mats.Ceiling);
            FloorCeil("Bed1", Bed1, mats.Wood, mats.Ceiling);
            FloorCeil("Bed2", Bed2, mats.Wood, mats.Ceiling);
            FloorCeil("Kitchen", Kitchen, mats.FloorKitchen, mats.Ceiling);
            FloorCeil("Bath", Bath, mats.FloorKitchen, mats.Ceiling);

            // Living room shell.
            WallLivingSouth();
            WallZ("LivingWest", Living.xMin - T * 0.5f, Living.yMin, Living.yMax, wallWarm);
            WallZ("LivingEast", Living.xMax + T * 0.5f, Living.yMin, Living.yMax, wallWarm);
            WallX("LivingNorth", Living.yMax + T * 0.5f, -3.65f, 3.65f, wallWarm, -0.55f, 0.55f);

            // Balcony parapets (open above, moonlight comes in over the rail).
            Box(structure, "BalconyRailSouth", new Vector3(0f, 0.55f, Balcony.yMin + 0.05f), new Vector3(3.6f, 1.1f, 0.08f), mats.Concrete, 0.8f);
            Box(structure, "BalconyRailWest", new Vector3(Balcony.xMin + 0.04f, 0.55f, Balcony.center.y), new Vector3(0.08f, 1.1f, Balcony.height), mats.Concrete, 0.8f);
            Box(structure, "BalconyRailEast", new Vector3(Balcony.xMax - 0.04f, 0.55f, Balcony.center.y), new Vector3(0.08f, 1.1f, Balcony.height), mats.Concrete, 0.8f);

            // Corridor spine: its side walls double as the bedrooms', kitchen's and bath's walls.
            HallWalls();
            WallX("HallNorth", Hall.yMax + T * 0.5f, -0.65f, 0.65f, wallCool, -0.45f, 0.45f);

            WallZWindow("Bed1West", Bed1.xMin - T * 0.5f, Bed1.yMin, Bed1.yMax, 0.3f, 1.4f, wallCool);
            WallX("Bed1North", Bed1.yMax + T * 0.5f, -3.65f, -0.6f, wallCool);
            WallZWindow("Bed2East", Bed2.xMax + T * 0.5f, Bed2.yMin, Bed2.yMax, 0.3f, 1.4f, wallCool);
            WallX("Bed2North", Bed2.yMax + T * 0.5f, 0.6f, 3.65f, wallCool);
            WallZ("KitchenEast", Kitchen.xMax + T * 0.5f, Kitchen.yMin, Kitchen.yMax, wallCool);
            WallXWindow("KitchenNorth", Kitchen.yMax + T * 0.5f, 0.5f, 3.05f, 1.3f, 2.4f, wallCool);
            WallZ("BathWest", Bath.xMin - T * 0.5f, Bath.yMin, Bath.yMax, wallCool);
            WallX("BathNorth", Bath.yMax + T * 0.5f, -2.15f, -0.45f, wallCool);

            // Window frames + grilles sit in the holes cut above.
            Window("WinBed1", new Vector3(Bed1.xMin, 1.75f, 0.85f), new Vector3(0.12f, 1.1f, 1.1f), true);
            Window("WinBed2", new Vector3(Bed2.xMax, 1.75f, 0.85f), new Vector3(0.12f, 1.1f, 1.1f), true);
            Window("WinKitchen", new Vector3(1.85f, 1.75f, Kitchen.yMax), new Vector3(1.1f, 1.1f, 0.12f), false);
            Window("WinLiving", new Vector3(-0.85f, 1.75f, Living.yMin), new Vector3(1.1f, 1.1f, 0.12f), false);

            // Dado bands (darker lower 1.05 m, an Indian flat staple).
            Dado("DadoLivingW", new Vector3(Living.xMin + 0.006f, 0.525f, Living.center.y), new Vector3(0.012f, 1.05f, Living.height));
            Dado("DadoLivingE", new Vector3(Living.xMax - 0.006f, 0.525f, Living.center.y), new Vector3(0.012f, 1.05f, Living.height));
            Dado("DadoHallW", new Vector3(Hall.xMin + 0.006f, 0.525f, Hall.center.y), new Vector3(0.012f, 1.05f, Hall.height));
            Dado("DadoHallE", new Vector3(Hall.xMax - 0.006f, 0.525f, Hall.center.y), new Vector3(0.012f, 1.05f, Hall.height));

            // Doors: interior ones start open; the main door is locked.
            DoorLeaf("DoorLivingHall", new Vector3(-0.55f, 0f, Living.yMax + T * 0.5f), 1.0f, 0f, 0, 1, false);
            DoorLeaf("DoorBed1", new Vector3(Hall.xMin - T * 0.5f, 0f, 0.2f), 0.82f, -90f, 1, 3, false);
            DoorLeaf("DoorBed2", new Vector3(Hall.xMax + T * 0.5f, 0f, 0.2f), 0.82f, -90f, 1, 4, false);
            DoorLeaf("DoorKitchen", new Vector3(Hall.xMax + T * 0.5f, 0f, 3.0f), 0.82f, -90f, 1, 2, false);
            DoorLeaf("DoorBath", new Vector3(Hall.xMin - T * 0.5f, 0f, 2.75f), 0.82f, -90f, 1, 5, false);
            DoorLeaf("DoorBalcony", new Vector3(0.3f, 0f, Living.yMin - T * 0.5f), 0.86f, 0f, 0, 6, false);
            DoorLeaf("DoorMain", new Vector3(-0.45f, 0f, Hall.yMax + T * 0.5f), 0.9f, 0f, -1, -1, true);
        }

        static void WallLivingSouth()
        {
            float z = Living.yMin - T * 0.5f;
            const float winX0 = -1.4f, winX1 = -0.3f, winSill = 1.2f, winTop = 2.3f;
            Segment("LivSouthA", new Vector3(-1.65f, H * 0.5f, z), new Vector3(0.5f, H, T), wallWarm);
            Segment("LivSouthB", new Vector3(0f, H * 0.5f, z), new Vector3(0.6f, H, T), wallWarm);
            Segment("LivSouthC", new Vector3(1.55f, H * 0.5f, z), new Vector3(0.7f, H, T), wallWarm);
            Segment("LivSouthWinBelow", new Vector3((winX0 + winX1) * 0.5f, winSill * 0.5f, z), new Vector3(winX1 - winX0, winSill, T), wallWarm);
            Segment("LivSouthWinAbove", new Vector3((winX0 + winX1) * 0.5f, (winTop + H) * 0.5f, z), new Vector3(winX1 - winX0, H - winTop, T), wallWarm);
            Segment("LivSouthDoorHead", new Vector3(0.75f, (2.05f + H) * 0.5f, z), new Vector3(0.9f, H - 2.05f, T), wallWarm);
        }

        static void HallWalls()
        {
            float xw = Hall.xMin - T * 0.5f, xe = Hall.xMax + T * 0.5f;
            Material m = wallCool;
            Segment("HallWestA", new Vector3(xw, H * 0.5f, -0.4f), new Vector3(T, H, 1.2f), m);
            Segment("HallWestHead1", new Vector3(xw, (2.05f + H) * 0.5f, 0.65f), new Vector3(T, H - 2.05f, 0.9f), m);
            Segment("HallWestB", new Vector3(xw, H * 0.5f, 1.925f), new Vector3(T, H, 1.65f), m);
            Segment("HallWestHead2", new Vector3(xw, (2.05f + H) * 0.5f, 3.2f), new Vector3(T, H - 2.05f, 0.9f), m);
            Segment("HallWestC", new Vector3(xw, H * 0.5f, 4.475f), new Vector3(T, H, 1.65f), m);
            Segment("HallEastA", new Vector3(xe, H * 0.5f, -0.4f), new Vector3(T, H, 1.2f), m);
            Segment("HallEastHead1", new Vector3(xe, (2.05f + H) * 0.5f, 0.65f), new Vector3(T, H - 2.05f, 0.9f), m);
            Segment("HallEastB", new Vector3(xe, H * 0.5f, 2.05f), new Vector3(T, H, 1.9f), m);
            Segment("HallEastHead2", new Vector3(xe, (2.05f + H) * 0.5f, 3.45f), new Vector3(T, H - 2.05f, 0.9f), m);
            Segment("HallEastC", new Vector3(xe, H * 0.5f, 4.6f), new Vector3(T, H, 1.4f), m);
        }

        static void WallZWindow(string name, float x, float z0, float z1, float wz0, float wz1, Material m)
        {
            Segment(name + "A", new Vector3(x, H * 0.5f, (z0 + wz0) * 0.5f), new Vector3(T, H, wz0 - z0), m);
            Segment(name + "B", new Vector3(x, H * 0.5f, (wz1 + z1) * 0.5f), new Vector3(T, H, z1 - wz1), m);
            Segment(name + "Below", new Vector3(x, 0.6f, (wz0 + wz1) * 0.5f), new Vector3(T, 1.2f, wz1 - wz0), m);
            Segment(name + "Above", new Vector3(x, (2.3f + H) * 0.5f, (wz0 + wz1) * 0.5f), new Vector3(T, H - 2.3f, wz1 - wz0), m);
        }

        static void WallXWindow(string name, float z, float x0, float x1, float wx0, float wx1, Material m)
        {
            Segment(name + "A", new Vector3((x0 + wx0) * 0.5f, H * 0.5f, z), new Vector3(wx0 - x0, H, T), m);
            Segment(name + "B", new Vector3((wx1 + x1) * 0.5f, H * 0.5f, z), new Vector3(x1 - wx1, H, T), m);
            Segment(name + "Below", new Vector3((wx0 + wx1) * 0.5f, 0.6f, z), new Vector3(wx1 - wx0, 1.2f, T), m);
            Segment(name + "Above", new Vector3((wx0 + wx1) * 0.5f, (2.3f + H) * 0.5f, z), new Vector3(wx1 - wx0, H - 2.3f, T), m);
        }
        static void Dado(string name, Vector3 center, Vector3 size)
        {
            Box(structure, name, center, size, mats.WallDado, 0.55f, false);
        }

        // ---------------------------------------------------------------- rooms

        static void BuildLiving()
        {
            // Seating: teak three-seater with maroon cushions, facing the TV wall.
            RidehliProps.Place(furniture, "Sofa", new Vector3(-1.28f, 0f, -3.15f), 90f, 0f, true, "Sofa");

            // Centre table with a tumbler and thali left from dinner.
            RidehliProps.Place(furniture, "Centre_Table", new Vector3(-0.3f, 0f, -3.15f), 90f, 0f, true, "CentreTable");
            RidehliProps.Place(furniture, "Steel_Tumbler", new Vector3(-0.3f, 0f, -2.92f), 16f, 0.42f, false, "Tumbler");
            RidehliProps.Place(furniture, "Steel_Thali", new Vector3(-0.3f, 0f, -3.44f), 28f, 0.42f, false, "Thali");

            // TV cabinet + CRT against the east wall.
            RidehliProps.Place(furniture, "TV_Cabinet", new Vector3(1.56f, 0f, -3.15f), -90f, 0f, true, "TvCabinet");

            // CRT computer desk (the answer console) in the balcony corner.
            RidehliProps.Place(furniture, "Computer_Set", new Vector3(-1.45f, 0f, -4.9f), 90f, 0f, true, "ComputerDesk");
            var computerGo = new GameObject("Computer");
            computerGo.transform.SetParent(props, false);
            computerGo.transform.localPosition = new Vector3(-1.2f, 0.95f, -4.9f);
            var computer = computerGo.AddComponent<ComputerInteract>();
            computer.screen = null;

            // Inverter on the wall by the hall door, battery trolley underneath.
            RidehliProps.OnWall(furniture, "Inverter_Box", new Vector3(0.62f, 0f, Living.yMax), Vector3.back, 1.5f, 180f, "InverterBox");
            RidehliProps.Place(furniture, "Battery_Trolley", new Vector3(0.62f, 0f, -1.38f), 180f, 0f, true, "BatteryTrolley");
            var led = new GameObject("InverterLed");
            led.transform.SetParent(livingWarm, false);
            led.transform.localPosition = new Vector3(0.74f, 1.6f, -1.16f);
            led.AddComponent<Blinker>();
            var ledLight = led.AddComponent<Light>();
            ledLight.type = LightType.Point;
            ledLight.color = new Color(0.25f, 1f, 0.45f);
            ledLight.intensity = 0.5f;
            ledLight.range = 1.4f;
            ledLight.lightmapBakeType = LightmapBakeType.Realtime;
            Box(livingWarm, "LedGlow", new Vector3(0.74f, 1.6f, -1.15f), new Vector3(0.03f, 0.03f, 0.01f), mats.EmissiveGreen, 1f, false, false);
            RidehliProps.OnWall(furniture, "Switchboard", new Vector3(1.2f, 0f, Living.yMax), Vector3.back, 1.35f, 180f, "LivingSwitchboard");

            // Fluorescent batten on the ceiling, and the battery-backed fan.
            RidehliProps.OnCeiling(furniture, "Tube_Light", new Vector3(-0.4f, 0f, -3.0f), 0f, H, false, "LivingTubeLight");
            Box(livingWarm, "TubeGlow", new Vector3(-0.4f, 2.6f, -3.0f), new Vector3(1.25f, 0.045f, 0.045f), mats.EmissiveWarm, 1f, false, false);

            var fanGo = RidehliProps.OnCeiling(furniture, "Ceiling_Fan", new Vector3(0.1f, 0f, -3.3f), 0f, H, false, "LivingFan");
            if (fanGo != null)
            {
                var fan = fanGo.AddComponent<FanSpun>();
                fan.blades = RidehliProps.FindDeep(fanGo, "Fan_Rotor") ?? fanGo.transform;
                fan.batteryBacked = true;
                fan.hum = RiAudio.Source(fanGo, RiAudio.FanHum, true, 0.32f, 7f, true);
                fan.SetHumVolume(0.32f);
            }

            // Wall pieces: the clock over the TV, a garlanded photo on the sofa wall.
            RidehliProps.OnWall(furniture, "Wall_Clock", new Vector3(Living.xMax + T * 0.5f, 0f, -2.35f), Vector3.left, 2.15f, -90f, "WallClock");
            RidehliProps.OnWall(furniture, "Framed_Photo", new Vector3(Living.xMin - T * 0.5f, 0f, -4.35f), Vector3.right, 1.9f, 90f, "FramedPhoto");

            // Monobloc chair against the west wall, and the rug from earlier rounds.
            RidehliProps.Place(furniture, "Plastic_Chair", new Vector3(1.2f, 0f, -4.75f), 165f, 0f, true, "LivingChair");
            Box(props, "Rug", new Vector3(-0.4f, 0.007f, -3.3f), new Vector3(1.5f, 0.012f, 2.4f), mats.CushionMaroon, 0.8f, false);
        }

        static void BuildHallway()
        {
            // Steel almirah by the main door: the hiding spot. Scaled to 0.45 m deep so the
            // corridor keeps a walkable gap for the entity past the open doors.
            RidehliProps.PlaceScaled(furniture, "Steel_Almirah", new Vector3(-0.325f, 0f, 4.55f), 90f,
                new Vector3(1f, 1f, 0.75f), 0f, true, "Almirah");
            var hideGo = new GameObject("HideAlmirah");
            hideGo.transform.SetParent(props, false);
            hideGo.transform.localPosition = new Vector3(-0.2f, 1.42f, 4.55f);
            hideGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var hide = hideGo.AddComponent<HideSpot>();
            hide.zoneId = 1;
            hide.kindHinglish = "Almirah";
            hide.kindEnglish = "Steel almirah";
            hide.cameraAnchor = hideGo.transform;

            // Shoe rack with chappals, wall calendar and the corridor batten.
            RidehliProps.Place(furniture, "Shoe_Rack", new Vector3(0.33f, 0f, 1.75f), -90f, 0f, true, "ShoeRack");
            RidehliProps.OnWall(furniture, "Calendar", new Vector3(Hall.xMax + T * 0.5f, 0f, 2.55f), Vector3.left, 1.7f, -90f, "HallCalendar");
            RidehliProps.OnWall(furniture, "Switchboard", new Vector3(Hall.xMin - T * 0.5f, 0f, 1.55f), Vector3.right, 1.35f, 90f, "HallSwitchboard");
            RidehliProps.OnCeiling(furniture, "Tube_Light", new Vector3(0f, 0f, 2.2f), 90f, H, false, "HallTubeLight");
        }

        static void BuildKitchen()
        {
            Box(furniture, "KitchenCounter", new Vector3(1.85f, 0.45f, 5.05f), new Vector3(2.0f, 0.9f, 0.55f), mats.Concrete, 0.7f);
            var kitchenTop = Box(furniture, "KitchenTop", new Vector3(1.85f, 0.925f, 5.05f), new Vector3(2.04f, 0.05f, 0.6f), mats.Steel, 1f);
            Obstacle(kitchenTop, new Vector3(2.04f, 0.95f, 0.6f), Vector3.zero);

            // Two-burner stove with the cooker on it, cylinder below, utensils on the steel top.
            RidehliProps.Place(furniture, "GasStove", new Vector3(1.35f, 0f, 5.05f), 180f, 0.95f, false, "GasStove");
            RidehliProps.Place(furniture, "PressureCooker", new Vector3(1.5f, 0f, 5.02f), 0f, 1.02f, false, "PressureCooker");
            RidehliProps.Place(furniture, "LPG_Cylinder", new Vector3(0.82f, 0f, 4.95f), 20f, 0f, true, "LpgCylinder");
            RidehliProps.Place(furniture, "Pickle_Jar", new Vector3(2.02f, 0f, 5.12f), 0f, 0.95f, false, "PickleJar");
            RidehliProps.Place(furniture, "Tawa", new Vector3(2.3f, 0f, 5.05f), 90f, 0.95f, false, "Tawa");
            RidehliProps.Place(furniture, "Chimta", new Vector3(2.42f, 0f, 5.18f), 20f, 0.95f, false, "Chimta");
            RidehliProps.Place(furniture, "Steel_Thali", new Vector3(0.92f, 0f, 5.2f), 15f, 0.95f, false, "KitchenThali");
            RidehliProps.Place(furniture, "Steel_Tumbler", new Vector3(1.02f, 0f, 5.08f), 0f, 0.95f, false, "KitchenTumbler");

            var marker = new GameObject("CookerMarker");
            marker.transform.SetParent(props, false);
            marker.transform.localPosition = new Vector3(1.5f, 1.0f, 5.02f);
            marker.AddComponent<CookerMarker>();

            // Fridge in the corner, water purifier and dado on the walls.
            RidehliProps.Place(furniture, "Fridge", new Vector3(2.6f, 0f, 3.2f), -90f, 0f, true, "Fridge");
            RidehliProps.OnWall(furniture, "Water_Purifier", new Vector3(Kitchen.xMax + T * 0.5f, 0f, 4.55f), Vector3.left, 1.5f, -90f, "WaterPurifier");
            // Tiled splashback only under the sill: the old full-height panel blocked the window.
            Box(furniture, "KitchenDado", new Vector3(1.85f, 0.72f, 5.31f), new Vector3(2.2f, 0.5f, 0.012f), mats.FloorKitchen, 1.2f, false);
            RidehliProps.OnCeiling(furniture, "Tube_Light", new Vector3(1.85f, 0f, 4.2f), 90f, H, false, "KitchenTubeLight");
        }

        static void BuildBedroom(Rect room, bool primary)
        {
            string n = primary ? "Bed1" : "Bed2";
            float bedX = room.center.x - 0.25f;
            float bedZ = room.yMax - 0.93f;

            // Double bed with the headboard on the north wall and a floral mattress.
            RidehliProps.Place(furniture, "Double_Bed", new Vector3(bedX, 0f, bedZ), 180f, 0f, true, n + "Bed");
            if (!primary)
                RidehliProps.OnWall(furniture, "Mosquito_Liquidator", new Vector3(room.xMax + T * 0.5f, 0f, 1.9f), Vector3.left, 1.12f, -90f, n + "Liquidator");

            // Dressing table with mirror on the south wall.
            RidehliProps.Place(furniture, "Dressing_Table", new Vector3(room.xMin + 0.9f, 0f, room.yMin + 0.18f), 0f, 0f, true, n + "Dressing");
            RidehliProps.Place(furniture, "Steel_Tumbler", new Vector3(room.xMin + 0.7f, 0f, room.yMin + 0.22f), 0f, 0.8f, false, n + "Tumbler");
            if (primary)
                RidehliProps.OnWall(furniture, "Calendar", new Vector3(-1.0f, 0f, room.yMax + T * 0.5f), Vector3.back, 1.85f, 180f, n + "Calendar");
            else
                RidehliProps.OnWall(furniture, "Framed_Photo", new Vector3(room.xMax + T * 0.5f, 0f, 1.92f), Vector3.left, 1.9f, -90f, n + "Photo");

            // Steel wardrobe against the hallway wall, clear of the door swing.
            if (primary)
                RidehliProps.OnWall(furniture, "Steel_Almirah", new Vector3(room.xMax - T * 0.5f, 0f, 1.82f), Vector3.left, 0.93f, -90f, n + "Wardrobe", true);
            else
                RidehliProps.Place(furniture, "Plastic_Chair", new Vector3(room.xMin + 0.45f, 0f, room.yMax - 0.3f), 150f, 0f, true, n + "Chair");

            // Ceiling fan: stops in the power cut.
            var fanGo = RidehliProps.OnCeiling(furniture, "Ceiling_Fan", new Vector3(room.center.x, 0f, room.center.y), 0f, H, false, n + "Fan");
            if (fanGo != null)
            {
                var fan = fanGo.AddComponent<FanSpun>();
                fan.blades = RidehliProps.FindDeep(fanGo, "Fan_Rotor") ?? fanGo.transform;
                fan.hum = RiAudio.Source(fanGo, RiAudio.FanHum, true, 0.22f, 5f, true);
                fan.SetHumVolume(0.22f);
            }
            if (primary)
                RidehliProps.OnWall(furniture, "Switchboard", new Vector3(room.xMax - T * 0.5f, 0f, 1.35f), Vector3.left, 1.35f, -90f, n + "Switchboard");
            else
                RidehliProps.OnWall(furniture, "Switchboard", new Vector3(room.xMin - T * 0.5f, 0f, 0.9f), Vector3.right, 1.35f, 90f, n + "Switchboard");

            if (primary)
            {
                var hideGo = new GameObject("HideBed");
                hideGo.transform.SetParent(props, false);
                hideGo.transform.localPosition = new Vector3(bedX - 0.55f, 0.26f, room.center.y + 0.35f);
                hideGo.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                var hide = hideGo.AddComponent<HideSpot>();
                hide.zoneId = 3;
                hide.kindHinglish = "Palang ke neeche";
                hide.kindEnglish = "Under the bed";
                hide.cameraAnchor = hideGo.transform;
            }
            else
            {
                // Curtain over the east window: hide behind it.
                Box(furniture, "CurtainRod2", new Vector3(room.xMax - 0.12f, 2.35f, 0.85f), new Vector3(0.05f, 0.05f, 1.4f), mats.Grid, 1f, false);
                for (int i = 0; i < 4; i++)
                {
                    var panel = Box(furniture, "Curtain2_" + i, new Vector3(room.xMax - 0.18f, 1.6f, 0.28f + i * 0.32f),
                        new Vector3(0.07f, 1.45f, 0.34f), mats.Curtain, 1.2f, false);
                    panel.transform.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 3f : -3f);
                }
                var hideGo = new GameObject("HideCurtain");
                hideGo.transform.SetParent(props, false);
                hideGo.transform.localPosition = new Vector3(room.xMax - 0.45f, 1.62f, 0.85f);
                hideGo.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                var hide = hideGo.AddComponent<HideSpot>();
                hide.zoneId = 4;
                hide.kindHinglish = "Parde ke peeche";
                hide.kindEnglish = "Behind the curtain";
                hide.cameraAnchor = hideGo.transform;
            }
        }

        static void BuildBathroom()
        {
            RidehliProps.Place(furniture, "Bucket_Mug", new Vector3(-1.55f, 0f, 3.95f), 25f, 0f, true, "BucketMug");
            Box(furniture, "BathShelf", new Vector3(-1.8f, 1.5f, 2.75f), new Vector3(0.4f, 0.06f, 0.8f), mats.Steel, 1f, false);
            Box(furniture, "BathMirror", new Vector3(-1.85f, 1.7f, 2.7f), new Vector3(0.02f, 0.5f, 0.5f), mats.Steel, 1f, false);
            Box(furniture, "BathTap", new Vector3(-1.6f, 0.95f, 2.45f), new Vector3(0.06f, 0.2f, 0.06f), mats.Steel, 1f, false);
        }

        static void BuildBalcony()
        {
            RidehliProps.Place(furniture, "Newspaper_Bundle", new Vector3(-1.15f, 0f, -6.45f), 12f, 0f, true, "RaddiBundle");
            RidehliProps.Place(furniture, "Broom_Dustpan", new Vector3(0.9f, 0f, -6.4f), 28f, 0f, false, "BroomDustpan");
            RidehliProps.Place(furniture, "Plastic_Chair", new Vector3(1.3f, 0f, -6.0f), 200f, 0f, true, "BalconyChair");
            RidehliProps.Place(furniture, "Steel_Thali", new Vector3(1.15f, 0f, -6.3f), 40f, 0.44f, false, "BalconyThali");
        }

        // ---------------------------------------------------------------- zones + evidence + lights

        static void BuildZoneVolumes()
        {
            Zone("LivingRoom", 0, Living);
            Zone("Hallway", 1, Hall);
            Zone("Kitchen", 2, Kitchen);
            Zone("Bedroom1", 3, Bed1);
            Zone("Bedroom2", 4, Bed2);
            Zone("Bathroom", 5, Bath);
            Zone("Balcony", 6, Balcony);
        }

        static void Zone(string name, int id, Rect r)
        {
            var go = new GameObject("Zone_" + name);
            go.transform.SetParent(zonesRoot, false);
            go.transform.localPosition = new Vector3(r.center.x, H * 0.5f, r.center.y);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(r.width, H, r.height);
            var zone = go.AddComponent<ZoneVolume>();
            zone.zoneId = id;
            zone.zoneName = name;
        }

        static void BuildEvidenceAnchors()
        {
            Evidence("EvidenceHall", 1, new Vector3(0.34f, 0f, 4.25f), "Candle_Plate", 0f);
            Evidence("EvidenceKitchen", 2, new Vector3(0.86f, 0f, 5.08f), "Steel_Tumbler", 0.95f);
            Evidence("EvidenceBed1", 3, new Vector3(Bed1.xMin + 0.7f, 0f, Bed1.yMin + 0.22f), "Steel_Thali", 0.82f);
            Evidence("EvidenceBed2", 4, new Vector3(Bed2.xMin + 0.7f, 0f, Bed2.yMin + 0.22f), "Steel_Thali", 0.82f);
            Evidence("EvidenceBath", 5, new Vector3(-1.8f, 0f, 2.75f), "Candle_Plate", 1.55f);
            Evidence("EvidenceBalcony", 6, new Vector3(-1.55f, 0f, -6.2f), "Newspaper_Bundle", 0f);
        }

        static void Evidence(string name, int zoneId, Vector3 position, string propName, float floorY)
        {
            var go = new GameObject(name);
            go.transform.SetParent(props, false);
            go.transform.localPosition = position;
            var spot = go.AddComponent<EvidenceSpot>();
            spot.zoneId = zoneId;
            GameObject prop = RidehliProps.Place(go.transform, propName, Vector3.zero, 16f, floorY, false, name + "Prop");
            if (prop == null) prop = GenericEvidence(go.transform);
            // A tiny glint so the eye can find it in torchlight: no waypoint, no arrow.
            SphereMeshObject(prop.transform, "Glint", new Vector3(0f, 0.07f, 0f), 0.014f, EvidenceGlintMaterial());
            prop.SetActive(false);
            spot.prop = prop;
        }

        static Material evidenceGlint;

        static Material EvidenceGlintMaterial()
        {
            if (evidenceGlint != null) return evidenceGlint;
            evidenceGlint = Lit("EvidenceGlint", null, new Color(1f, 0.95f, 0.8f), 0.75f, 0f);
            evidenceGlint.EnableKeyword("_EMISSION");
            evidenceGlint.SetColor("_EmissionColor", new Color(1.5f, 1.4f, 1.1f));
            evidenceGlint.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(evidenceGlint);
            return evidenceGlint;
        }

        static GameObject GenericEvidence(Transform parent)
        {
            return Box(parent, "EvidenceBundle", Vector3.zero, new Vector3(0.16f, 0.1f, 0.12f), mats.Paper, 2f, false, false);
        }

        static void BuildLights()
        {
            // --- Baked power-cut: warm inverter living room, blue-black elsewhere.
            BakedPoint("BakedLivingTube", new Vector3(-0.4f, 2.45f, -3.0f), new Color(1f, 0.82f, 0.66f), 7.5f, 7f);
            BakedPoint("BakedLivingFill", new Vector3(0.4f, 1.6f, -1.8f), new Color(1f, 0.78f, 0.62f), 2f, 4f);
            BakedPoint("BakedHallSpill", new Vector3(0f, 1.9f, -0.6f), new Color(1f, 0.84f, 0.72f), 1.1f, 3f);
            // Moon from the balcony into the living room.
            BakedDir("BakedMoon", new Vector3(30f, 10f, 0f), new Color(0.55f, 0.68f, 1f), 1.1f);
            BakedSpot("BakedSodiumBalcony", new Vector3(0.6f, 2.2f, -8.4f), new Vector3(72f, 0f, 0f), new Color(1f, 0.55f, 0.2f), 7f, 10f, 70f);
            // Bedrooms / kitchen: sodium spills through the windows, cold fill.
            BakedSpot("BakedSodiumBed1", new Vector3(-4.6f, 1.9f, 0.85f), new Vector3(70f, 90f, 0f), new Color(1f, 0.55f, 0.2f), 5f, 9f, 62f);
            BakedSpot("BakedMoonBed2", new Vector3(4.6f, 2.1f, 0.85f), new Vector3(66f, -90f, 0f), new Color(0.5f, 0.65f, 1f), 3.5f, 9f, 62f);
            BakedSpot("BakedSodiumKitchen", new Vector3(1.85f, 2.1f, 6.4f), new Vector3(66f, 180f, 0f), new Color(1f, 0.52f, 0.2f), 4.5f, 9f, 62f);
            BakedPoint("BakedBathGlow", new Vector3(-1.6f, 2.2f, 3.4f), new Color(0.5f, 0.65f, 0.9f), 0.6f, 2.5f);
            // Darkness floor: faint cold moonlight down the corridor and through the doorways so
            // silhouettes stay readable within ~3 m even with the torch off. Deliberately weak, and
            // shadowless so the bake stays cheap.
            BakedFill("BakedHallMoonA", new Vector3(0f, 2.35f, 0.35f), new Color(0.44f, 0.52f, 0.74f), 0.70f, 3.4f);
            BakedFill("BakedHallMoonB", new Vector3(0f, 2.35f, 2.6f), new Color(0.42f, 0.50f, 0.72f), 0.66f, 3.4f);
            BakedFill("BakedHallMoonC", new Vector3(-0.15f, 2.3f, 4.8f), new Color(0.40f, 0.48f, 0.70f), 0.58f, 3.2f);
            BakedFill("BakedDoorGlow", new Vector3(0f, 1.4f, 0.75f), new Color(0.55f, 0.62f, 0.82f), 0.40f, 2.2f);
            BakedFill("BakedKitchenMoon", new Vector3(1.9f, 2.3f, 3.4f), new Color(0.46f, 0.54f, 0.76f), 0.60f, 3.4f);
            BakedFill("BakedBed1Moon", new Vector3(-2.4f, 2.25f, 1.2f), new Color(0.44f, 0.52f, 0.74f), 0.72f, 3.4f);
            BakedFill("BakedBed1MoonB", new Vector3(-1.4f, 2.2f, 0.2f), new Color(0.44f, 0.52f, 0.74f), 0.5f, 2.6f);
            BakedFill("BakedBed2Moon", new Vector3(1.2f, 2.25f, 1.4f), new Color(0.44f, 0.52f, 0.74f), 0.72f, 3.4f);
            BakedFill("BakedBed2MoonB", new Vector3(2.6f, 2.2f, 0.3f), new Color(0.44f, 0.52f, 0.74f), 0.5f, 2.6f);
            BakedFill("BakedBathMoon", new Vector3(-1.7f, 2.2f, 3.3f), new Color(0.46f, 0.54f, 0.76f), 0.45f, 2.6f);
            BakedFill("BakedLivingMoonRim", new Vector3(1.3f, 1.9f, -1.6f), new Color(0.5f, 0.58f, 0.8f), 0.4f, 2.6f);

            // --- Lights on: realtime, no shadows, warm white all over.
            RTLight("OnLiving", new Vector3(0f, 2.5f, -3.2f), new Color(1f, 0.94f, 0.84f), 12f, 8f);
            RTLight("OnLiving2", new Vector3(0f, 2.4f, -1.6f), new Color(1f, 0.93f, 0.82f), 7f, 6f);
            RTLight("OnHall", new Vector3(0f, 2.5f, 1.2f), new Color(1f, 0.92f, 0.8f), 6f, 4.5f);
            RTLight("OnHall2", new Vector3(0f, 2.5f, 4.2f), new Color(1f, 0.92f, 0.8f), 6f, 4.5f);
            RTLight("OnKitchen", new Vector3(1.7f, 2.5f, 3.6f), new Color(1f, 0.93f, 0.82f), 6f, 4.5f);
            RTLight("OnBed1", new Vector3(Bed1.center.x, 2.5f, Bed1.center.y), new Color(1f, 0.94f, 0.86f), 6f, 5f);
            RTLight("OnBed2", new Vector3(Bed2.center.x, 2.5f, Bed2.center.y), new Color(1f, 0.94f, 0.86f), 6f, 5f);
            RTLight("OnBath", new Vector3(Bath.center.x, 2.5f, Bath.center.y), new Color(0.95f, 0.96f, 0.9f), 4f, 3.5f);
            var fill = RTLight("OnFill", new Vector3(0f, 2.7f, 0f), new Color(0.95f, 0.93f, 0.88f), 0.5f, 0f);
            fill.type = LightType.Directional;
            fill.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            // --- Living warm group: the 2 realtime inverter lights that die in a penalty hunt.
            RTPoint(livingWarm, "WarmTube", new Vector3(-0.4f, 2.35f, -3.0f), new Color(1f, 0.84f, 0.7f), 2.6f, 6.5f);
            RTPoint(livingWarm, "WarmFill", new Vector3(0f, 1.7f, -1.8f), new Color(1f, 0.82f, 0.68f), 1.1f, 4.5f);
            livingWarm.gameObject.SetActive(false);
        }

        static Light BakedPoint(string name, Vector3 position, Color color, float intensity, float range)
        {
            return LightOf(lightsBaked, name, LightType.Point, position, Vector3.zero, color, intensity, range, 0f, LightmapBakeType.Baked, LightShadows.Soft);
        }

        static Light BakedFill(string name, Vector3 position, Color color, float intensity, float range)
        {
            return LightOf(lightsBaked, name, LightType.Point, position, Vector3.zero, color, intensity, range, 0f, LightmapBakeType.Baked, LightShadows.None);
        }

        static Light BakedSpot(string name, Vector3 position, Vector3 euler, Color color, float intensity, float range, float angle)
        {
            return LightOf(lightsBaked, name, LightType.Spot, position, euler, color, intensity, range, angle, LightmapBakeType.Baked, LightShadows.Soft);
        }

        static Light BakedDir(string name, Vector3 euler, Color color, float intensity)
        {
            return LightOf(lightsBaked, name, LightType.Directional, Vector3.zero, euler, color, intensity, 0f, 0f, LightmapBakeType.Baked, LightShadows.Soft);
        }

        static Light RTLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            return RTPoint(lightsOn, name, position, color, intensity, range);
        }

        static Light RTPoint(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
        {
            return LightOf(parent, name, LightType.Point, position, Vector3.zero, color, intensity, range, 0f, LightmapBakeType.Realtime, LightShadows.None);
        }

        static Light LightOf(Transform parent, string name, LightType type, Vector3 position, Vector3 euler, Color color,
            float intensity, float range, float spotAngle, LightmapBakeType bake, LightShadows shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            var light = go.AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            if (type == LightType.Spot)
            {
                light.spotAngle = spotAngle;
                light.innerSpotAngle = spotAngle * 0.4f;
            }
            light.shadows = shadows;
            light.lightmapBakeType = bake;
            return light;
        }

        // ---------------------------------------------------------------- actors

        static void BuildPlayer(VolumeProfile profile)
        {
            var playerGo = new GameObject("Player");
            playerGo.transform.SetParent(playerRoot, false);
            playerGo.transform.localPosition = new Vector3(0.2f, 0.05f, -2.2f);
            playerGo.transform.localRotation = Quaternion.Euler(0f, 195f, 0f);
            var controller = playerGo.AddComponent<CharacterController>();
            controller.height = 1.78f;
            controller.radius = 0.28f;
            controller.center = new Vector3(0f, 0.89f, 0f);
            controller.stepOffset = 0.3f;
            controller.slopeLimit = 50f;

            var head = new GameObject("Head");
            head.transform.SetParent(playerGo.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            var cameraGo = new GameObject("Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetParent(head.transform, false);
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.004f, 0.006f, 0.012f);
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 24f;
            camera.fieldOfView = 66f;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            cameraGo.AddComponent<AudioListener>();
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.renderShadows = true;
            data.requiresDepthOption = CameraOverrideOption.Off;

            var torchGo = new GameObject("Torch");
            torchGo.transform.SetParent(cameraGo.transform, false);
            torchGo.transform.localPosition = new Vector3(0.2f, -0.15f, 0f);
            var torch = torchGo.AddComponent<Light>();
            torch.type = LightType.Spot;
            torch.spotAngle = 46f;
            torch.innerSpotAngle = 20f;
            torch.range = 18f;
            torch.intensity = 22f;
            torch.color = new Color(1f, 0.9f, 0.74f);
            torch.shadows = LightShadows.Hard;
            torch.shadowStrength = 0.9f;
            torch.lightmapBakeType = LightmapBakeType.Realtime;
            torch.cookie = EnsureCookie();

            var player = playerGo.AddComponent<RiPlayer>();
            player.head = head.transform;
            player.torch = torch;

            var volumeGo = new GameObject("Global Volume");
            volumeGo.transform.SetParent(systems, false);
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            game = systems.gameObject.AddComponent<RiGame>();
            game.player = player;
            game.viewCamera = camera;
            game.lightsOnGroup = lightsOn.gameObject;
            game.livingWarmGroup = livingWarm.gameObject;
            game.computer = computerTransform;
            game.cooker = cookerTransform;
            var spawnGo = new GameObject("LivingSpawn");
            spawnGo.transform.SetParent(systems, false);
            spawnGo.transform.localPosition = new Vector3(0.2f, 0.05f, -2.2f);
            game.livingSpawn = spawnGo.transform;
            game.livingSpawnYaw = 195f;
            game.paheliJson = AssetDatabase.LoadAssetAtPath<TextAsset>(FlatSpikeAssets.RidehliRoot + "/Content/paheli_m1.json");
            player.game = game;

            var hudGo = new GameObject("HUD");
            hudGo.transform.SetParent(systems, false);
            var hud = hudGo.AddComponent<RiHud>();
            game.hud = hud;
            hud.game = game;
        }

        static Transform computerTransform;
        static Transform cookerTransform;

        static Texture2D EnsureCookie()
        {
            const string path = TexFolder + "/TorchCookie.png";
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - size * 0.5f) / (size * 0.5f);
                    float dy = (y - size * 0.5f) / (size * 0.5f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Soft reflector falloff: bright core, no hard rim, faint rings from the bezel.
                    float v = Mathf.Clamp01(1f - r * r * 1.06f);
                    v = v * v * (3f - 2f * v);
                    v *= 0.93f + 0.07f * Mathf.Cos(r * 9f);
                    if (r > 0.985f) v = 0f;
                    texture.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            texture.Apply();
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), path), texture.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Cookie;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void BuildEntity()
        {
            var go = new GameObject("Entity");
            go.layer = 8;
            go.transform.SetParent(entityRoot, false);
            go.transform.localPosition = new Vector3(-1.6f, 0f, 3.4f);
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.28f;
            agent.height = 2.1f;
            agent.baseOffset = 0f;
            agent.speed = 0.95f;
            agent.angularSpeed = 240f;
            agent.acceleration = 8f;
            agent.stoppingDistance = 0.25f;
            agent.autoBraking = true;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var bodyRoot = new GameObject("BodyRoot");
            bodyRoot.transform.SetParent(visual.transform, false);

            // Low albedo, desaturated: it should be a shape in the dark, not a lit mannequin.
            Material skin = Lit("EntitySkin", null, new Color(0.20f, 0.21f, 0.18f), 0.18f, 0f);
            Material skinDeep = Lit("EntitySkinDeep", null, new Color(0.085f, 0.095f, 0.08f), 0.10f, 0f);
            Material hair = Lit("EntityHair", null, new Color(0.012f, 0.012f, 0.014f), 0.45f, 0f);
            Material drape = Lit("EntityDrape", FlatSpikeAssets.LoadTexture("Fabric066"), new Color(0.34f, 0.33f, 0.28f), 0.04f, 0f);

            // Hunched: hips at 1.22 m, the spine leans 22 degrees forward and the head hangs lower.
            Cyl(bodyRoot.transform, "Pelvis", new Vector3(0f, 1.16f, 0.01f), Vector3.zero, 0.10f, 0.14f, 10, skinDeep, 2f, false, false);
            var lean = new GameObject("Lean");
            lean.transform.SetParent(bodyRoot.transform, false);
            lean.transform.localPosition = new Vector3(0f, 1.2f, 0.02f);
            lean.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
            Transform spine = lean.transform;

            Cyl(spine, "Spine", new Vector3(0f, 0.24f, 0f), Vector3.zero, 0.09f, 0.56f, 10, skin, 2f, false, false)
                .transform.localScale = new Vector3(1.1f, 1f, 0.72f);
            Limb(spine, "Collar", new Vector3(-0.155f, 0.5f, 0f), new Vector3(0.155f, 0.5f, 0f), 0.028f, skin);
            Limb(spine, "Neck", new Vector3(0f, 0.5f, 0.02f), new Vector3(0f, 0.7f, 0.14f), 0.028f, skin);

            // The head hangs bowed; long wet hair falls over the whole face.
            var headRoot = new GameObject("HeadRoot");
            headRoot.transform.SetParent(spine, false);
            headRoot.transform.localPosition = new Vector3(0f, 0.68f, 0.13f);
            var skull = Ball(headRoot.transform, "Skull", new Vector3(0f, 0.09f, 0f), 0.095f, skin);
            skull.transform.localScale = new Vector3(0.9f, 1.2f, 1f);
            var cap = Ball(headRoot.transform, "HairCap", new Vector3(0f, 0.09f, -0.008f), 0.112f, hair);
            cap.transform.localScale = new Vector3(1f, 1.02f, 1.06f);
            for (int i = 0; i < 5; i++)
            {
                float x = -0.05f + i * 0.025f;
                var strand = Box(headRoot.transform, "Hair" + i, new Vector3(x, -0.14f + (i % 2) * 0.02f, 0.082f),
                    new Vector3(0.025f, 0.72f + (i % 3) * 0.06f, 0.012f), hair, 4f, false, false);
                strand.transform.localRotation = Quaternion.Euler(2f, 0f, (i - 2f) * 1.4f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var sideHair = Box(headRoot.transform, "HairSide" + (side < 0 ? "L" : "R"),
                    new Vector3(side * 0.094f, -0.1f, 0.012f), new Vector3(0.026f, 0.64f, 0.14f), hair, 4f, false, false);
                sideHair.transform.localRotation = Quaternion.Euler(0f, 0f, side * 3f);
            }

            // The drape covers the body from the shoulders to the shins; only forearms and feet show.
            var skirt = Cyl(bodyRoot.transform, "Skirt", new Vector3(0f, 0.8f, 0.1f), Vector3.zero, 0.155f, 1.4f, 12, drape, 1.6f, false, false);
            skirt.transform.localRotation = Quaternion.Euler(-2f, 0f, 0f);
            skirt.transform.localScale = new Vector3(1f, 1f, 0.85f);
            var shawl = Cyl(bodyRoot.transform, "Shawl", new Vector3(0f, 1.52f, 0.2f), Vector3.zero, 0.16f, 0.24f, 12, drape, 1.6f, false, false);
            shawl.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            shawl.transform.localScale = new Vector3(1f, 1f, 0.85f);
            var pallu = Box(bodyRoot.transform, "Pallu", new Vector3(0.02f, 1.42f, -0.08f), new Vector3(0.24f, 0.58f, 0.012f), drape, 2f, false, false);
            pallu.transform.localRotation = Quaternion.Euler(-8f, 0f, 3f);

            // Very long arms hanging past the knees; thin backward-bent legs.
            for (int side = -1; side <= 1; side += 2)
            {
                string s = side < 0 ? "L" : "R";
                Limb(bodyRoot.transform, "UpperArm" + s, new Vector3(side * 0.16f, 1.62f, 0.24f), new Vector3(side * 0.235f, 1.08f, 0.22f), 0.03f, skin);
                Limb(bodyRoot.transform, "Forearm" + s, new Vector3(side * 0.235f, 1.08f, 0.22f), new Vector3(side * 0.215f, 0.52f, 0.16f), 0.024f, skin);
                Ball(bodyRoot.transform, "Hand" + s, new Vector3(side * 0.215f, 0.47f, 0.16f), 0.036f, skin);
                Limb(bodyRoot.transform, "Thigh" + s, new Vector3(side * 0.075f, 1.12f, 0f), new Vector3(side * 0.09f, 0.56f, -0.07f), 0.042f, skinDeep);
                Limb(bodyRoot.transform, "Shin" + s, new Vector3(side * 0.09f, 0.56f, -0.07f), new Vector3(side * 0.09f, 0.06f, 0.02f), 0.03f, skin);
                Box(bodyRoot.transform, "Foot" + s, new Vector3(side * 0.09f, 0.03f, 0.1f), new Vector3(0.08f, 0.05f, 0.21f), skin, 3f, false, false);
            }

            // A faint cold rim light so the torch finds a shape and not a smear.
            var rim = new GameObject("RimLight");
            rim.transform.SetParent(visual.transform, false);
            rim.transform.localPosition = new Vector3(0f, 1.5f, -0.4f);
            var rimLight = rim.AddComponent<Light>();
            rimLight.type = LightType.Point;
            rimLight.color = new Color(0.48f, 0.6f, 1f);
            rimLight.intensity = 0.16f;
            rimLight.range = 1.4f;
            rimLight.shadows = LightShadows.None;
            rimLight.lightmapBakeType = LightmapBakeType.Realtime;

            var entity = go.AddComponent<RiEntity>();
            entity.agent = agent;
            entity.head = headRoot.transform;
            entity.visualRoot = visual.transform;
            entity.game = game;
            if (game != null) game.entity = entity;
        }

        static GameObject Ball(Transform parent, string name, Vector3 center, float radius, Material material)
        {
            return SphereMeshObject(parent, name, center, radius, material);
        }

        static GameObject Limb(Transform parent, string name, Vector3 from, Vector3 to, float radius, Material material)
        {
            Vector3 dir = to - from;
            var go = Cyl(parent, name, (from + to) * 0.5f, Vector3.zero, radius, Mathf.Max(0.02f, dir.magnitude), 8, material, 2f, false, false);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            return go;
        }

        static GameObject SphereMeshObject(Transform parent, string name, Vector3 center, float radius, Material material)
        {
            var mesh = SphereMesh(name, radius, 12, 8);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
            return go;
        }

        static Mesh SphereMesh(string name, float radius, int segments, int rings)
        {
            var mesh = NewMesh(name);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                for (int s = 0; s <= segments; s++)
                {
                    float u = s / (float)segments;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    verts.Add(n * radius);
                    norms.Add(n);
                    uvs.Add(new Vector2(u, 1f - v));
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int i0 = r * (segments + 1) + s;
                    int i1 = i0 + 1;
                    int i2 = i0 + segments + 1;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            }
            // Pick the winding whose geometric normal agrees with the outward vertex normal.
            Vector3 a = verts[tris[0]], b = verts[tris[1]], c = verts[tris[2]];
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), norms[tris[0]]) < 0f)
            {
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int t = tris[i + 1];
                    tris[i + 1] = tris[i + 2];
                    tris[i + 2] = t;
                }
            }
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            var uv2 = new Vector2[verts.Count];
            for (int i = 0; i < uv2.Length; i++) uv2[i] = new Vector2((i % 64) / 64f, (i / 64) / 64f);
            mesh.SetUVs(1, uv2);
            mesh.UploadMeshData(false);
            return mesh;
        }

        static void BuildSystems()
        {
            // Computer/cooker transforms are found from the props we created.
            var computer = GameObject.Find("Computer");
            if (computer != null) computerTransform = computer.transform;
            var cooker = GameObject.Find("CookerMarker");
            if (cooker != null) cookerTransform = cooker.transform;
        }

        static void BuildProbes()
        {
            var probeGo = new GameObject("Light Probes");
            probeGo.transform.SetParent(systems, false);
            var group = probeGo.AddComponent<LightProbeGroup>();
            var positions = new List<Vector3>();
            void Grid(Rect r, int nx, int nz)
            {
                for (int ix = 0; ix < nx; ix++)
                    for (int iz = 0; iz < nz; iz++)
                        for (int iy = 0; iy < 2; iy++)
                            positions.Add(new Vector3(Mathf.Lerp(r.xMin + 0.3f, r.xMax - 0.3f, nx == 1 ? 0.5f : ix / (float)(nx - 1)),
                                1.0f + iy * 1.2f,
                                Mathf.Lerp(r.yMin + 0.3f, r.yMax - 0.3f, nz == 1 ? 0.5f : iz / (float)(nz - 1))));
            }
            Grid(Living, 3, 4); Grid(Hall, 1, 4); Grid(Bed1, 2, 3); Grid(Bed2, 2, 3); Grid(Kitchen, 2, 3); Grid(Bath, 1, 2);
            group.probePositions = positions.ToArray();

            var probeObject = new GameObject("Reflection Probe");
            probeObject.transform.SetParent(systems, false);
            probeObject.transform.localPosition = new Vector3(0f, 1.4f, -3.0f);
            var probe = probeObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.size = new Vector3(3.5f, 2.7f, 4.4f);
            probe.resolution = 128;
            probe.boxProjection = true;
            probe.hdr = false;
            probeObject.AddComponent<ReflectionProbeBoot>();
        }

        static void BuildNavMesh()
        {
            SetNavMeshAgentSize();
            var go = new GameObject("NavMesh");
            go.transform.SetParent(systems, false);
            var surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;
            surface.layerMask = ~(1 << 8);
            surface.BuildNavMesh();
            Debug.Log("Flat: navmesh baked, polygons=" + (NavMesh.CalculateTriangulation().indices.Length / 3));
            CheckPath("living to main door", new Vector3(0f, 0f, -2.0f), new Vector3(-0.1f, 0f, 4.9f));
            CheckPath("hall to bedroom 1", new Vector3(0f, 0f, 0.6f), new Vector3(-2.2f, 0f, 0.6f));
            CheckPath("hall to kitchen", new Vector3(0f, 0f, 3.4f), new Vector3(2.2f, 0f, 4.2f));
        }

        /// <summary>The corridor is 1.1 m wide; the default 0.5 m bake radius would erase it.</summary>
        static void SetNavMeshAgentSize()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset");
            if (assets == null || assets.Length == 0) { Debug.LogWarning("Flat: NavMeshAreas.asset missing"); return; }
            var so = new SerializedObject(assets[0]);
            var wanted = new Dictionary<string, float>
            {
                { "agentRadius", 0.22f }, { "agentHeight", 1.85f }, { "agentClimb", 0.3f }, { "agentSlope", 45f }
            };
            int changed = 0;
            var iterator = so.GetIterator();
            while (iterator.NextVisible(true))
            {
                float value;
                if (!wanted.TryGetValue(iterator.name, out value)) continue;
                iterator.floatValue = value;
                changed++;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(assets[0]);
            Debug.Log("Flat: navmesh agent settings changed=" + changed + " radius=0.22 height=1.85");
        }

        static void CheckPath(string label, Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            bool found = NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path);
            bool complete = found && path.status == NavMeshPathStatus.PathComplete;
            Debug.Log((complete ? "Flat: navmesh path OK " : "Flat: navmesh path BLOCKED ") + label +
                " status=" + path.status + " corners=" + path.corners.Length);
        }

        static LightingSettings MakeLightingSettings()
        {
            string path = FlatSpikeAssets.SettingsFolder + "/FlatLighting.lighting";
            AssetDatabase.DeleteAsset(path);
            var settings = new LightingSettings { name = "FlatLighting" };
            AssetDatabase.CreateAsset(settings, path);
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.lightmapResolution = 14f;
            settings.lightmapMaxSize = 1024;
            settings.lightmapPadding = 4;
            settings.lightmapCompression = LightmapCompression.NormalQuality;
            settings.directionalityMode = LightmapsMode.NonDirectional;
            settings.directSampleCount = 40;
            settings.indirectSampleCount = 160;
            settings.environmentSampleCount = 64;
            settings.maxBounces = 2;
            settings.minBounces = 1;
            settings.ao = false;
            settings.lightProbeSampleCountMultiplier = 2f;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        static void BuildExtraMaterials()
        {
            wallWarm = Lit("FlatWallLiving", FlatSpikeAssets.LoadTexture("PaintedPlaster017"), new Color(0.86f, 0.76f, 0.62f), 0.08f, 0f);
            wallCool = Lit("FlatWallOther", FlatSpikeAssets.LoadTexture("PaintedPlaster017"), new Color(0.6f, 0.65f, 0.7f), 0.08f, 0f);
            doorWood = Lit("FlatDoor", FlatSpikeAssets.LoadTexture("Wood066"), new Color(0.36f, 0.22f, 0.14f), 0.3f, 0f);
            bedSheet = Lit("FlatBedSheet", FlatSpikeAssets.LoadTexture("Fabric066"), new Color(0.72f, 0.68f, 0.58f), 0.1f, 0f);
            blanket = Lit("FlatBlanket", FlatSpikeAssets.LoadTexture("Fabric066"), new Color(0.44f, 0.18f, 0.22f), 0.1f, 0f);
            bucket = Lit("FlatBucket", FlatSpikeAssets.LoadTexture("Plastic004"), new Color(0.2f, 0.42f, 0.6f), 0.3f, 0f);
            cookerSteel = Lit("FlatCooker", FlatSpikeAssets.LoadTexture("Metal032"), new Color(0.62f, 0.64f, 0.66f), 0.62f, 0.7f);
            fridgeMat = Lit("FlatFridge", FlatSpikeAssets.LoadTexture("Metal032"), new Color(0.78f, 0.78f, 0.76f), 0.5f, 0.2f);
            tvMat = mats.PlasticDark;
        }

        static Material Lit(string name, Texture2D texture, Color tint, float smoothness, float metallic)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            if (texture != null) material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            string path = FlatSpikeAssets.MaterialFolder + "/" + name + ".mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
