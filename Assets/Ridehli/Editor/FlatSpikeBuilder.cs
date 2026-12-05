using System;
using System.Collections.Generic;
using System.IO;
using Ridehli;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ridehli.EditorTools
{
    /// <summary>
    /// Generates the FlatSpike feasibility scene: a modern Indian city flat (living room,
    /// doorway, hallway, kitchen glimpse), baked power-cut lighting, torch-ready geometry.
    /// Menu: Ridehli > Build Flat Spike Scene. Batch: Ridehli.EditorTools.FlatSpikeBuilder.BuildAndBake
    /// Add -ridehliNoBake to skip lightmapping (fast compile/scene check).
    /// </summary>
    public static class FlatSpikeBuilder
    {
        public const string ScenePath = FlatSpikeAssets.RidehliRoot + "/Scenes/FlatSpike.unity";

        // Living room interior
        const float LX0 = -2.25f, LX1 = 2.25f, LZ0 = -3f, LZ1 = 3f;
        const float H = 2.85f, T = 0.12f;
        // Hallway interior
        const float HX0 = 0.55f, HX1 = 1.95f, HZ0 = 3.12f, HZ1 = 6f;
        // Kitchen interior
        const float KX0 = -0.35f, KX1 = 2.55f, KZ0 = 6.12f, KZ1 = 8.2f;

        const StaticEditorFlags StaticFlags = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;

        static FlatSpikeAssets.Library mats;      // material library
        static Transform structure, furniture, decor, lightsRoot, lightsOnRoot, dynamics;
        static int meshCounter;

        // ---------------------------------------------------------------- entry

        [MenuItem("Ridehli/Build Flat Spike Scene (bake)")]
        public static void BuildAndBakeMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildAndBakeInternal(true);
        }

        public static void BuildAndBake()
        {
            bool bake = Array.IndexOf(Environment.GetCommandLineArgs(), "-ridehliNoBake") < 0;
            try
            {
                BuildAndBakeInternal(bake);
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

        static void BuildAndBakeInternal(bool bake)
        {
            FlatSpikeAssets.EnsureUrp();
            FlatSpikeAssets.ImportTextures();
            // Generated meshes are rebuilt from scratch so stale, unreferenced assets do not pile up.
            AssetDatabase.DeleteAsset(FlatSpikeAssets.MeshFolder);
            FlatSpikeAssets.EnsureFolders();
            mats = FlatSpikeAssets.EnsureMaterials();
            var profile = FlatSpikeAssets.EnsureVolumeProfile();

            meshCounter = 0;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            var root = new GameObject("FlatSpike").transform;
            structure = Group(root, "Structure");
            furniture = Group(root, "Furniture");
            decor = Group(root, "Decor");
            lightsRoot = Group(root, "LightsBaked");
            lightsOnRoot = Group(root, "LightsOn");
            dynamics = Group(root, "Dynamic");

            BuildStructure();
            BuildLivingRoom();
            BuildHallway();
            BuildKitchen();
            BuildFan();
            BuildPlayerAndUi(profile);
            BuildLights();
            BuildProbes();

            ConfigureEnvironment();
            SaveScene(scene);

            if (bake) BakeLighting(scene);
            else Debug.Log("FlatSpike built without baking (-ridehliNoBake).");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("FlatSpike scene ready: " + ScenePath);
        }

        static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static void SaveScene(Scene scene)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(Directory.GetCurrentDirectory(), ScenePath)));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Could not save " + ScenePath);
            AssetDatabase.Refresh();
        }

        // ---------------------------------------------------------------- meshes

        static Mesh NewMeshAsset(string name)
        {
            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), FlatSpikeAssets.MeshFolder));
            string path = FlatSpikeAssets.MeshFolder + "/" + Sanitize(name) + "_" + (++meshCounter) + ".asset";
            var mesh = new Mesh { name = name };
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static string Sanitize(string value)
        {
            var chars = value.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (!char.IsLetterOrDigit(chars[i])) chars[i] = '_';
            return new string(chars);
        }

        static Mesh BuildBoxMesh(string name, Vector3 size, float uvPerMeter, float uvJitter)
        {
            var mesh = NewMeshAsset(name);
            Vector3 h = size * 0.5f;
            var verts = new List<Vector3>(24);
            var normals = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);

            void Face(Vector3 n, Vector3 u, Vector3 v)
            {
                float eu = Mathf.Abs(u.x) * h.x + Mathf.Abs(u.y) * h.y + Mathf.Abs(u.z) * h.z;
                float ev = Mathf.Abs(v.x) * h.x + Mathf.Abs(v.y) * h.y + Mathf.Abs(v.z) * h.z;
                Vector3 fc = new Vector3(n.x * h.x, n.y * h.y, n.z * h.z);
                Vector3 p0 = fc - u * eu - v * ev;
                Vector3 p1 = fc + u * eu - v * ev;
                Vector3 p2 = fc + u * eu + v * ev;
                Vector3 p3 = fc - u * eu + v * ev;
                int b = verts.Count;
                Vector3[] pts = { p0, p1, p2, p3 };
                for (int i = 0; i < 4; i++)
                {
                    verts.Add(pts[i]);
                    normals.Add(n);
                    float su = Vector3.Dot(pts[i], u) * uvPerMeter + uvJitter;
                    float sv = Vector3.Dot(pts[i], v) * uvPerMeter + uvJitter * 0.37f;
                    uvs.Add(new Vector2(su, sv));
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
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            SetBoxLightmapUV(mesh);
            mesh.UploadMeshData(false);
            return mesh;
        }

        /// <summary>
        /// Explicit, non-overlapping lightmap UVs: one chart per box face in a 3x2 grid with a
        /// margin. Avoids the automatic unwrapper, which can overlap or split large flat faces
        /// and leaves dark blotches (visible on the ceiling with the default unwrap).
        /// </summary>
        static void SetBoxLightmapUV(Mesh mesh)
        {
            var uv2 = new Vector2[24];
            const float margin = 0.05f;
            for (int face = 0; face < 6; face++)
            {
                int cx = face % 3, cy = face / 3;
                float x0 = (cx + margin) / 3f;
                float x1 = (cx + 1f - margin) / 3f;
                float y0 = (cy + margin) / 2f;
                float y1 = (cy + 1f - margin) / 2f;
                int b = face * 4;
                uv2[b + 0] = new Vector2(x0, y0);
                uv2[b + 1] = new Vector2(x1, y0);
                uv2[b + 2] = new Vector2(x1, y1);
                uv2[b + 3] = new Vector2(x0, y1);
            }
            mesh.SetUVs(1, uv2);
        }

        static Mesh BuildCylinderMesh(string name, float radius, float height, int segments, float uvPerMeter)
        {
            var mesh = NewMeshAsset(name);
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float half = height * 0.5f;

            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments;
                float a1 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                int b = verts.Count;
                verts.Add(d0 * radius - Vector3.up * half); normals.Add(d0); uvs.Add(new Vector2(a0 * radius * uvPerMeter, 0f));
                verts.Add(d0 * radius + Vector3.up * half); normals.Add(d0); uvs.Add(new Vector2(a0 * radius * uvPerMeter, height * uvPerMeter));
                verts.Add(d1 * radius + Vector3.up * half); normals.Add(d1); uvs.Add(new Vector2(a1 * radius * uvPerMeter, height * uvPerMeter));
                verts.Add(d1 * radius - Vector3.up * half); normals.Add(d1); uvs.Add(new Vector2(a1 * radius * uvPerMeter, 0f));
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments;
                float a1 = (i + 1) * Mathf.PI * 2f / segments;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                // top cap (+Y)
                int b = verts.Count;
                verts.Add(Vector3.up * half); normals.Add(Vector3.up); uvs.Add(new Vector2(0.5f, 0.5f));
                verts.Add(d1 * radius + Vector3.up * half); normals.Add(Vector3.up); uvs.Add(new Vector2(0.5f + d1.x * radius * uvPerMeter, 0.5f + d1.z * radius * uvPerMeter));
                verts.Add(d0 * radius + Vector3.up * half); normals.Add(Vector3.up); uvs.Add(new Vector2(0.5f + d0.x * radius * uvPerMeter, 0.5f + d0.z * radius * uvPerMeter));
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                // bottom cap (-Y)
                int c = verts.Count;
                verts.Add(Vector3.down * half); normals.Add(Vector3.down); uvs.Add(new Vector2(0.5f, 0.5f));
                verts.Add(d0 * radius - Vector3.up * half); normals.Add(Vector3.down); uvs.Add(new Vector2(0.5f + d0.x * radius * uvPerMeter, 0.5f + d0.z * radius * uvPerMeter));
                verts.Add(d1 * radius - Vector3.up * half); normals.Add(Vector3.down); uvs.Add(new Vector2(0.5f + d1.x * radius * uvPerMeter, 0.5f + d1.z * radius * uvPerMeter));
                tris.Add(c); tris.Add(c + 1); tris.Add(c + 2);
            }

            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            Unwrapping.GenerateSecondaryUVSet(mesh, PackParam(4f));
            mesh.UploadMeshData(false);
            return mesh;
        }

        static UnwrapParam PackParam(float texels)
        {
            UnwrapParam param;
            UnwrapParam.SetDefaults(out param);
            param.packMargin = texels / 1024f;
            return param;
        }

        // ---------------------------------------------------------------- primitives

        static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material material,
            float uvPerMeter = 0.5f, bool collider = true, bool staticObject = true)
        {
            var mesh = BuildBoxMesh(name, size, uvPerMeter, (meshCounter * 0.137f) % 1f);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (collider)
            {
                var box = go.AddComponent<BoxCollider>();
                box.size = size;
            }
            ApplyStatic(go, renderer, staticObject);
            return go;
        }

        static GameObject Cylinder(Transform parent, string name, Vector3 center, Vector3 euler, float radius,
            float height, int segments, Material material, float uvPerMeter = 0.5f, bool collider = false, bool staticObject = true)
        {
            var mesh = BuildCylinderMesh(name, radius, height, segments, uvPerMeter);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (collider)
            {
                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(radius * 2f, height, radius * 2f);
            }
            ApplyStatic(go, renderer, staticObject);
            return go;
        }

        static void ApplyStatic(GameObject go, MeshRenderer renderer, bool staticObject)
        {
            if (staticObject)
            {
                GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
                renderer.receiveGI = ReceiveGI.Lightmaps;
                renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
            }
            else
            {
                renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
            }
        }

        // ---------------------------------------------------------------- structure

        static void BuildStructure()
        {
            // Floors and ceilings
            Box(structure, "FloorLiving", new Vector3((LX0 + LX1) * 0.5f, -0.05f, (LZ0 + LZ1) * 0.5f),
                new Vector3(LX1 - LX0 + 0.24f, 0.1f, LZ1 - LZ0 + 0.24f), mats.Floor, 0.37f);
            Box(structure, "CeilingLiving", new Vector3((LX0 + LX1) * 0.5f, H + 0.04f, (LZ0 + LZ1) * 0.5f),
                new Vector3(LX1 - LX0 + 0.24f, 0.08f, LZ1 - LZ0 + 0.24f), mats.Ceiling, 0.3f);
            Box(structure, "FloorHall", new Vector3((HX0 + HX1) * 0.5f, -0.05f, (HZ0 + HZ1) * 0.5f),
                new Vector3(HX1 - HX0, 0.1f, HZ1 - HZ0), mats.Floor, 0.37f);
            Box(structure, "CeilingHall", new Vector3((HX0 + HX1) * 0.5f, H + 0.04f, (HZ0 + HZ1) * 0.5f),
                new Vector3(HX1 - HX0, 0.08f, HZ1 - HZ0), mats.Ceiling, 0.3f);
            Box(structure, "FloorKitchen", new Vector3((KX0 + KX1) * 0.5f, -0.05f, (KZ0 + KZ1) * 0.5f),
                new Vector3(KX1 - KX0 + 0.24f, 0.1f, KZ1 - KZ0 + 0.24f), mats.FloorKitchen, 0.37f);
            Box(structure, "CeilingKitchen", new Vector3((KX0 + KX1) * 0.5f, H + 0.04f, (KZ0 + KZ1) * 0.5f),
                new Vector3(KX1 - KX0 + 0.24f, 0.08f, KZ1 - KZ0 + 0.24f), mats.Ceiling, 0.3f);

            // Living room walls
            Wall("WallWest", new Vector3(LX0 - T * 0.5f, H * 0.5f, 0f), new Vector3(T, H, LZ1 - LZ0 + 0.24f));
            Wall("WallEast", new Vector3(LX1 + T * 0.5f, H * 0.5f, 0f), new Vector3(T, H, LZ1 - LZ0 + 0.24f));
            // South wall with window opening x[-0.75,0.35] y[1.3,2.35]
            Wall("WallSouthL", new Vector3((-2.37f + -0.75f) * 0.5f, H * 0.5f, LZ0 - T * 0.5f), new Vector3(1.62f, H, T));
            Wall("WallSouthR", new Vector3((0.35f + 2.37f) * 0.5f, H * 0.5f, LZ0 - T * 0.5f), new Vector3(2.02f, H, T));
            Wall("WallSouthBelowWindow", new Vector3(-0.2f, 0.65f, LZ0 - T * 0.5f), new Vector3(1.1f, 1.3f, T));
            Wall("WallSouthAboveWindow", new Vector3(-0.2f, 2.6f, LZ0 - T * 0.5f), new Vector3(1.1f, 0.5f, T));
            // North wall with doorway x[0.55,1.55]
            Wall("WallNorthL", new Vector3((-2.37f + 0.55f) * 0.5f, H * 0.5f, LZ1 + T * 0.5f), new Vector3(2.92f, H, T));
            Wall("WallNorthR", new Vector3((1.55f + 2.37f) * 0.5f, H * 0.5f, LZ1 + T * 0.5f), new Vector3(0.82f, H, T));
            Wall("WallNorthLintel", new Vector3(1.05f, 2.45f, LZ1 + T * 0.5f), new Vector3(1.0f, 0.8f, T));

            // Hallway walls
            Wall("WallHallWest", new Vector3(HX0 - T * 0.5f, H * 0.5f, (HZ0 + HZ1) * 0.5f), new Vector3(T, H, HZ1 - HZ0));
            Wall("WallHallEast", new Vector3(HX1 + T * 0.5f, H * 0.5f, (HZ0 + HZ1) * 0.5f), new Vector3(T, H, HZ1 - HZ0));

            // Kitchen walls
            Wall("WallKitchenNorth", new Vector3((KX0 + KX1) * 0.5f, H * 0.5f, KZ1 + T * 0.5f), new Vector3(KX1 - KX0 + 0.24f, H, T));
            Wall("WallKitchenWest", new Vector3(KX0 - T * 0.5f, H * 0.5f, (KZ0 + KZ1) * 0.5f), new Vector3(T, H, KZ1 - KZ0));
            Wall("WallKitchenEast", new Vector3(KX1 + T * 0.5f, H * 0.5f, (KZ0 + KZ1) * 0.5f), new Vector3(T, H, KZ1 - KZ0));
            Wall("WallKitchenSouthL", new Vector3((-0.47f + 0.75f) * 0.5f, H * 0.5f, KZ0 - T * 0.5f), new Vector3(1.22f, H, T));
            Wall("WallKitchenSouthR", new Vector3((1.75f + 2.67f) * 0.5f, H * 0.5f, KZ0 - T * 0.5f), new Vector3(0.92f, H, T));
            Wall("WallKitchenLintel", new Vector3(1.25f, 2.45f, KZ0 - T * 0.5f), new Vector3(1.0f, 0.8f, T));

            // Dado bands (darker lower band, 1 cm proud of the plaster)
            Dado("DadoWest", new Vector3(LX0 + 0.005f, 0.6f, 0f), new Vector3(0.01f, 1.2f, LZ1 - LZ0), 0.55f);
            Dado("DadoEast", new Vector3(LX1 - 0.005f, 0.6f, 0f), new Vector3(0.01f, 1.2f, LZ1 - LZ0), 0.55f);
            Dado("DadoSouth", new Vector3(0f, 0.6f, LZ0 + 0.005f), new Vector3(LX1 - LX0, 1.2f, 0.01f), 0.55f);
            Dado("DadoNorthL", new Vector3((-2.25f + 0.55f) * 0.5f, 0.6f, LZ1 - 0.005f), new Vector3(2.8f, 1.2f, 0.01f), 0.55f);
            Dado("DadoNorthR", new Vector3((1.55f + 2.25f) * 0.5f, 0.6f, LZ1 - 0.005f), new Vector3(0.7f, 1.2f, 0.01f), 0.55f);
            Dado("DadoHallWest", new Vector3(HX0 + 0.005f, 0.6f, (HZ0 + HZ1) * 0.5f), new Vector3(0.01f, 1.2f, HZ1 - HZ0), 0.55f);
            Dado("DadoHallEast", new Vector3(HX1 - 0.005f, 0.6f, (HZ0 + HZ1) * 0.5f), new Vector3(0.01f, 1.2f, HZ1 - HZ0), 0.55f);

            // Door frames (dark wood)
            Frame("DoorFrameLiving", 0.55f, 1.55f, LZ1 - 0.02f, 2.05f, mats.WoodDark);
            Frame("DoorFrameKitchen", 0.75f, 1.75f, KZ0 - 0.02f, 2.05f, mats.WoodDark);

            // Window frame, grille and curtains
            BuildWindow();
        }

        static void Wall(string name, Vector3 center, Vector3 size)
        {
            Box(structure, name, center, size, mats.WallUpper, 0.55f);
        }

        static void Dado(string name, Vector3 center, Vector3 size, float uv)
        {
            Box(structure, name, center, size, mats.WallDado, uv, false);
        }

        static void Frame(string name, float x0, float x1, float z, float height, Material material)
        {
            float post = 0.07f;
            Box(structure, name + "PostL", new Vector3(x0 - post * 0.5f, height * 0.5f, z), new Vector3(post, height, 0.16f), material, 1f, false);
            Box(structure, name + "PostR", new Vector3(x1 + post * 0.5f, height * 0.5f, z), new Vector3(post, height, 0.16f), material, 1f, false);
            Box(structure, name + "Head", new Vector3((x0 + x1) * 0.5f, height + post * 0.5f, z), new Vector3(x1 - x0 + post * 2f, post, 0.16f), material, 1f, false);
        }

        static void BuildWindow()
        {
            float z = LZ0;                 // wall plane
            float sillY = 1.3f, topY = 2.35f;
            Box(structure, "WindowSill", new Vector3(-0.2f, sillY, z + 0.09f), new Vector3(1.2f, 0.06f, 0.18f), mats.Concrete, 1f, false);
            Box(structure, "WindowHead", new Vector3(-0.2f, topY, z + 0.04f), new Vector3(1.1f, 0.05f, 0.1f), mats.WoodDark, 1f, false);
            Box(structure, "WindowJambL", new Vector3(-0.725f, (sillY + topY) * 0.5f, z + 0.04f), new Vector3(0.05f, topY - sillY, 0.1f), mats.WoodDark, 1f, false);
            Box(structure, "WindowJambR", new Vector3(0.325f, (sillY + topY) * 0.5f, z + 0.04f), new Vector3(0.05f, topY - sillY, 0.1f), mats.WoodDark, 1f, false);
            Box(structure, "WindowMullion", new Vector3(-0.2f, (sillY + topY) * 0.5f, z + 0.04f), new Vector3(0.04f, topY - sillY, 0.08f), mats.WoodDark, 1f, false);

            for (int i = 0; i < 3; i++)
            {
                float x = -0.55f + i * 0.35f;
                Box(structure, "GrilleV" + i, new Vector3(x, (sillY + topY) * 0.5f, z + 0.1f), new Vector3(0.025f, topY - sillY + 0.02f, 0.025f), mats.Grid, 1f, false);
            }
            for (int i = 0; i < 2; i++)
            {
                float y = 1.62f + i * 0.45f;
                Box(structure, "GrilleH" + i, new Vector3(-0.2f, y, z + 0.1f), new Vector3(1.06f, 0.025f, 0.025f), mats.Grid, 1f, false);
            }

            // Curtain rod + two roughly-folded panels
            Cylinder(structure, "CurtainRod", new Vector3(-0.2f, 2.52f, z + 0.2f), new Vector3(0f, 0f, 90f), 0.015f, 1.9f, 8, mats.Grid, 1f);
            CurtainPanel("CurtainL", -0.98f, z + 0.17f);
            CurtainPanel("CurtainR", 0.22f, z + 0.17f);
        }

        static void CurtainPanel(string name, float xStart, float z)
        {
            for (int i = 0; i < 5; i++)
            {
                float x = xStart + 0.04f + i * 0.062f;
                float offset = (i % 2 == 0) ? 0.012f : -0.012f;
                var panel = Box(decor, name + i, new Vector3(x, 1.76f, z + offset), new Vector3(0.082f, 1.5f, 0.018f),
                    mats.Curtain, 1.2f, false);
                panel.transform.localRotation = Quaternion.Euler(0f, (i % 2 == 0 ? 5f : -5f), 0f);
            }
        }

        // ---------------------------------------------------------------- furniture

        static void BuildLivingRoom()
        {
            // TV cabinet + television on the west wall, facing the sofa
            Box(furniture, "TvCabinet", new Vector3(-2.04f, 0.26f, -0.1f), new Vector3(0.42f, 0.52f, 1.9f), mats.WoodDark, 0.8f);
            Box(furniture, "TvCabinetTop", new Vector3(-2.04f, 0.545f, -0.1f), new Vector3(0.46f, 0.05f, 1.94f), mats.Wood, 0.9f, false);
            Box(furniture, "TvStand", new Vector3(-2.1f, 0.62f, -0.1f), new Vector3(0.3f, 0.1f, 0.42f), mats.PlasticDark, 1f, false);
            Box(furniture, "TvBody", new Vector3(-2.19f, 0.99f, -0.1f), new Vector3(0.08f, 0.64f, 1.06f), mats.PlasticDark, 1f, false);
            Box(furniture, "TvScreen", new Vector3(-2.146f, 1.0f, -0.1f), new Vector3(0.012f, 0.56f, 0.98f), mats.Screen, 1f, false);

            // Sofa against the east wall, facing -X
            Box(furniture, "SofaBase", new Vector3(1.795f, 0.28f, 0.3f), new Vector3(0.89f, 0.32f, 2.1f), mats.Fabric, 1.1f);
            Box(furniture, "SofaBack", new Vector3(2.12f, 0.745f, 0.3f), new Vector3(0.24f, 0.61f, 2.1f), mats.Fabric, 1.1f);
            Box(furniture, "SofaArmL", new Vector3(1.795f, 0.56f, -0.8f), new Vector3(0.89f, 0.24f, 0.1f), mats.Fabric, 1.1f);
            Box(furniture, "SofaArmR", new Vector3(1.795f, 0.56f, 1.4f), new Vector3(0.89f, 0.24f, 0.1f), mats.Fabric, 1.1f);
            Box(furniture, "SofaCushionA", new Vector3(1.68f, 0.52f, -0.22f), new Vector3(0.62f, 0.16f, 1.0f), mats.Fabric, 1.3f, false);
            Box(furniture, "SofaCushionB", new Vector3(1.68f, 0.52f, 0.82f), new Vector3(0.62f, 0.16f, 1.0f), mats.Fabric, 1.3f, false);
            Box(furniture, "SofaBackCushionA", new Vector3(1.94f, 0.82f, -0.22f), new Vector3(0.14f, 0.4f, 0.92f), mats.Fabric, 1.3f, false);
            Box(furniture, "SofaBackCushionB", new Vector3(1.94f, 0.82f, 0.82f), new Vector3(0.14f, 0.4f, 0.92f), mats.Fabric, 1.3f, false);
            var throwA = Box(furniture, "ThrowCushionA", new Vector3(1.55f, 0.72f, -0.55f), new Vector3(0.4f, 0.4f, 0.13f), mats.CushionMaroon, 1.6f, false);
            throwA.transform.localRotation = Quaternion.Euler(0f, 28f, 14f);
            var throwB = Box(furniture, "ThrowCushionB", new Vector3(1.55f, 0.72f, 1.05f), new Vector3(0.4f, 0.4f, 0.13f), mats.CushionGreen, 1.6f, false);
            throwB.transform.localRotation = Quaternion.Euler(0f, -22f, -12f);

            // Low centre table
            Box(furniture, "TableTop", new Vector3(0.15f, 0.43f, 0.5f), new Vector3(0.68f, 0.06f, 1.18f), mats.Wood, 0.9f);
            for (int i = 0; i < 4; i++)
            {
                float x = 0.15f + (i < 2 ? -0.27f : 0.27f);
                float z = 0.5f + (i % 2 == 0 ? -0.5f : 0.5f);
                Box(furniture, "TableLeg" + i, new Vector3(x, 0.2f, z), new Vector3(0.05f, 0.4f, 0.05f), mats.Wood, 1f, false);
            }
            Cylinder(furniture, "Tumbler", new Vector3(0.35f, 0.525f, 0.22f), Vector3.zero, 0.045f, 0.13f, 12, mats.Steel, 2f);
            Box(furniture, "Rug", new Vector3(1.35f, 0.008f, 0.4f), new Vector3(1.2f, 0.014f, 1.8f), mats.CushionMaroon, 0.9f, false);
            var paper = Box(furniture, "Newspaper", new Vector3(-0.08f, 0.466f, 0.72f), new Vector3(0.3f, 0.012f, 0.24f), mats.Paper, 2f, false);
            paper.transform.localRotation = Quaternion.Euler(0f, 17f, 0f);

            // Desk + beige CRT computer in the south-west corner
            Box(furniture, "DeskTop", new Vector3(-1.85f, 0.75f, -2.3f), new Vector3(0.8f, 0.05f, 0.9f), mats.Wood, 0.9f);
            for (int i = 0; i < 4; i++)
            {
                float x = -1.85f + (i < 2 ? -0.35f : 0.35f);
                float z = -2.3f + (i % 2 == 0 ? -0.4f : 0.4f);
                Box(furniture, "DeskLeg" + i, new Vector3(x, 0.36f, z), new Vector3(0.05f, 0.72f, 0.05f), mats.Wood, 1f, false);
            }
            // Old beige CRT computer on a desk: greenish standby glow in the glass
            Box(furniture, "CrtBody", new Vector3(-1.98f, 1.0f, -2.3f), new Vector3(0.42f, 0.44f, 0.44f), mats.PlasticBeige, 1.4f);
            Box(furniture, "CrtScreen", new Vector3(-1.762f, 1.02f, -2.3f), new Vector3(0.01f, 0.3f, 0.34f), mats.ScreenGlow, 1f, false);
            Box(furniture, "CrtKeyboard", new Vector3(-1.6f, 0.79f, -2.3f), new Vector3(0.28f, 0.03f, 0.42f), mats.PlasticBeige, 2f, false);
            var sheet = Box(furniture, "DeskPaper", new Vector3(-1.55f, 0.781f, -2.05f), new Vector3(0.2f, 0.008f, 0.26f), mats.Paper, 2f, false);
            sheet.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);

            // Inverter box with green LED (north wall, by the doorway)
            Box(decor, "InverterBox", new Vector3(0.05f, 1.6f, 2.93f), new Vector3(0.52f, 0.34f, 0.14f), mats.PlasticBeige, 1.4f, false);
            Box(decor, "InverterLed", new Vector3(0.27f, 1.68f, 2.855f), new Vector3(0.03f, 0.02f, 0.015f), mats.EmissiveGreen, 1f, false, false);

            // Wall tube light (inverter backed)
            Box(decor, "TubeHousing", new Vector3(-1.0f, 2.32f, 2.93f), new Vector3(1.3f, 0.08f, 0.1f), mats.Ceiling, 1f, false);
            var tubeDim = Box(decor, "TubeDim", new Vector3(-1.0f, 2.3f, 2.88f), new Vector3(1.2f, 0.045f, 0.045f), mats.EmissiveWarm, 1f, false, false);
            var tubeOn = Box(decor, "TubeOn", new Vector3(-1.0f, 2.3f, 2.88f), new Vector3(1.2f, 0.045f, 0.045f), mats.EmissiveCool, 1f, false, false);
            tubeOn.SetActive(false);

            // Calendar and wall clock
            Box(decor, "CalendarPaper", new Vector3(-1.95f, 1.62f, 2.992f), new Vector3(0.34f, 0.48f, 0.012f), mats.Paper, 2f, false);
            Box(decor, "CalendarHeader", new Vector3(-1.95f, 1.82f, 2.984f), new Vector3(0.34f, 0.08f, 0.014f), mats.CushionMaroon, 2f, false);
            Cylinder(decor, "ClockRim", new Vector3(-1.3f, 2.02f, 2.98f), new Vector3(-90f, 0f, 0f), 0.16f, 0.045f, 20, mats.PlasticDark, 2f);
            Cylinder(decor, "ClockFace", new Vector3(-1.3f, 2.02f, 2.955f), new Vector3(-90f, 0f, 0f), 0.14f, 0.02f, 20, mats.Paper, 3f);
            var handH = Box(decor, "ClockHandH", new Vector3(-1.3f, 2.06f, 2.943f), new Vector3(0.012f, 0.075f, 0.004f), mats.PlasticDark, 1f, false);
            handH.transform.localRotation = Quaternion.Euler(0f, 0f, 20f);
            var handM = Box(decor, "ClockHandM", new Vector3(-1.27f, 2.055f, 2.941f), new Vector3(0.008f, 0.11f, 0.004f), mats.PlasticDark, 1f, false);
            handM.transform.localRotation = Quaternion.Euler(0f, 0f, 62f);

            // Framed picture above the sofa
            Box(decor, "PictureFrame", new Vector3(2.235f, 1.85f, -0.25f), new Vector3(0.025f, 0.5f, 0.7f), mats.WoodDark, 1f, false);
            Box(decor, "PictureCanvas", new Vector3(2.218f, 1.85f, -0.25f), new Vector3(0.012f, 0.4f, 0.6f), mats.Paper, 1f, false);

            // Switchboard by the doorway
            Box(decor, "SwitchBoard", new Vector3(0.35f, 1.28f, 2.985f), new Vector3(0.12f, 0.16f, 0.02f), mats.PlasticBeige, 2f, false);
        }

        // ---------------------------------------------------------------- hallway + kitchen

        static void BuildHallway()
        {
            // Steel almirah against the east hallway wall
            Box(furniture, "AlmirahBody", new Vector3(1.675f, 0.975f, 4.4f), new Vector3(0.55f, 1.95f, 0.85f), mats.Steel, 0.9f);
            Box(furniture, "AlmirahDoorL", new Vector3(1.392f, 0.975f, 4.2f), new Vector3(0.02f, 1.84f, 0.38f), mats.Steel, 1.2f, false);
            Box(furniture, "AlmirahDoorR", new Vector3(1.392f, 0.975f, 4.6f), new Vector3(0.02f, 1.84f, 0.38f), mats.Steel, 1.2f, false);
            Cylinder(furniture, "AlmirahHandleL", new Vector3(1.375f, 1.05f, 4.36f), Vector3.zero, 0.012f, 0.13f, 8, mats.PlasticDark, 2f);
            Cylinder(furniture, "AlmirahHandleR", new Vector3(1.375f, 1.05f, 4.44f), Vector3.zero, 0.012f, 0.13f, 8, mats.PlasticDark, 2f);

            // Hallway tube light housing (dark, no power during the cut)
            Box(decor, "HallTubeHousing", new Vector3(1.25f, 2.6f, 4.55f), new Vector3(0.12f, 0.06f, 0.9f), mats.Ceiling, 1f, false);
        }

        static void BuildKitchen()
        {
            Box(furniture, "KitchenCounter", new Vector3(1.1f, 0.425f, 7.95f), new Vector3(2.8f, 0.85f, 0.46f), mats.Concrete, 0.7f);
            Box(furniture, "KitchenCounterTop", new Vector3(1.1f, 0.875f, 7.95f), new Vector3(2.84f, 0.05f, 0.5f), mats.Steel, 1f);
            Box(furniture, "GasStove", new Vector3(0.55f, 0.93f, 7.95f), new Vector3(0.6f, 0.08f, 0.42f), mats.PlasticDark, 1.2f);
            Cylinder(furniture, "BurnerA", new Vector3(0.4f, 0.975f, 7.95f), Vector3.zero, 0.085f, 0.02f, 12, mats.Grid, 2f);
            Cylinder(furniture, "BurnerB", new Vector3(0.7f, 0.975f, 7.95f), Vector3.zero, 0.085f, 0.02f, 12, mats.Grid, 2f);
            Cylinder(furniture, "PressureCooker", new Vector3(1.32f, 1.0f, 7.95f), Vector3.zero, 0.13f, 0.2f, 16, mats.Steel, 1.4f);
            Cylinder(furniture, "CookerLid", new Vector3(1.32f, 1.115f, 7.95f), Vector3.zero, 0.135f, 0.03f, 16, mats.Steel, 1.4f);
            Box(furniture, "CookerHandle", new Vector3(1.32f, 1.15f, 7.95f), new Vector3(0.12f, 0.03f, 0.03f), mats.PlasticDark, 2f, false);
            // Wall tiles above the counter (dado of the kitchen)
            Box(structure, "KitchenDado", new Vector3(1.1f, 1.35f, 8.19f), new Vector3(2.8f, 0.9f, 0.01f), mats.FloorKitchen, 1.2f, false);
        }

        // ---------------------------------------------------------------- fan

        static FlatSpikeFan fan;

        static void BuildFan()
        {
            var mount = new GameObject("CeilingFan");
            mount.transform.SetParent(furniture, false);
            mount.transform.localPosition = new Vector3(0f, 2.56f, 0.15f);

            Cylinder(furniture, "FanRod", new Vector3(0f, 2.71f, 0.15f), Vector3.zero, 0.018f, 0.3f, 8, mats.PlasticDark, 1f);
            Cylinder(furniture, "FanMotor", new Vector3(0f, 2.5f, 0.15f), Vector3.zero, 0.145f, 0.13f, 16, mats.PlasticDark, 1f);

            var hub = new GameObject("FanBlades");
            hub.transform.SetParent(mount.transform, false);
            hub.transform.localPosition = new Vector3(0f, -0.05f, 0f);

            for (int i = 0; i < 3; i++)
            {
                float angle = i * 120f;
                var blade = Box(hub.transform, "Blade" + i, Vector3.zero, new Vector3(0.17f, 0.016f, 0.66f),
                    mats.WoodDark, 0.6f, false, false);
                blade.transform.localRotation = Quaternion.Euler(10f, angle, 0f);
                blade.transform.localPosition = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, 0.42f);
                var renderer = blade.GetComponent<MeshRenderer>();
                renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
            }

            fan = hub.AddComponent<FlatSpikeFan>();
            fan.blades = hub.transform;
            fan.spinDegreesPerSecond = 240f;
            fan.spinDownSeconds = 3f;
        }

        // ---------------------------------------------------------------- player + ui

        static FlatSpikePlayer player;
        static FlatSpikePower power;
        static FlatSpikeTouchUI ui;
        static Camera mainCamera;

        static void BuildPlayerAndUi(VolumeProfile profile)
        {
            var playerGo = new GameObject("Player");
            playerGo.transform.SetParent(dynamics, false);
            playerGo.transform.localPosition = new Vector3(0f, 0.05f, 2.1f);
            playerGo.transform.localRotation = Quaternion.Euler(0f, 198f, 0f);

            var controller = playerGo.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.28f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.3f;
            controller.slopeLimit = 50f;
            controller.skinWidth = 0.02f;

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.SetParent(playerGo.transform, false);
            cameraGo.transform.localPosition = new Vector3(0f, 1.66f, 0f);
            mainCamera = cameraGo.AddComponent<Camera>();
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = new Color(0.004f, 0.006f, 0.012f);
            mainCamera.nearClipPlane = 0.03f;
            mainCamera.farClipPlane = 26f;
            mainCamera.fieldOfView = 64f;
            mainCamera.allowHDR = false;
            mainCamera.allowMSAA = false;
            cameraGo.AddComponent<AudioListener>();
            var cameraData = mainCamera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            cameraData.renderShadows = true;
            cameraData.requiresDepthOption = CameraOverrideOption.Off;

            var torchGo = new GameObject("Torch");
            torchGo.transform.SetParent(cameraGo.transform, false);
            torchGo.transform.localPosition = new Vector3(0.22f, -0.16f, 0f);
            var torch = torchGo.AddComponent<Light>();
            torch.type = LightType.Spot;
            torch.spotAngle = 52f;
            torch.innerSpotAngle = 24f;
            torch.range = 11f;
            torch.intensity = 5.5f;
            torch.color = new Color(1f, 0.88f, 0.70f);
            torch.shadows = LightShadows.Hard;
            torch.shadowStrength = 0.92f;
            torch.shadowBias = 0.03f;
            torch.shadowNormalBias = 0.25f;
            torch.lightmapBakeType = LightmapBakeType.Realtime;
            torch.enabled = false;

            player = playerGo.AddComponent<FlatSpikePlayer>();
            player.cameraTransform = cameraGo.transform;
            player.torch = torch;

            // Global post processing volume
            var volumeGo = new GameObject("Global Volume");
            volumeGo.transform.SetParent(dynamics, false);
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;

            // Power state controller
            var powerGo = new GameObject("Power Cut Logic");
            powerGo.transform.SetParent(dynamics, false);
            power = powerGo.AddComponent<FlatSpikePower>();
            power.fan = fan;

            // Touch UI
            var uiGo = new GameObject("Touch UI");
            uiGo.transform.SetParent(dynamics, false);
            ui = uiGo.AddComponent<FlatSpikeTouchUI>();
            ui.player = player;
            ui.power = power;
            player.ui = ui;
            player.power = power;
        }

        // ---------------------------------------------------------------- lights

        static Light MakeLight(Transform parent, string name, LightType type, Vector3 position, Vector3 euler,
            Color color, float intensity, float range, float spotAngle, LightShadows shadows, LightmapBakeType bake)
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
            light.renderMode = LightRenderMode.Auto;
            return light;
        }

        static void BuildLights()
        {
            // --- baked power-cut state
            // Moon through the south window
            MakeLight(lightsRoot, "MoonWindow", LightType.Directional, new Vector3(0f, 3f, -4f),
                new Vector3(34f, 24f, 0f), new Color(0.58f, 0.70f, 1f), 1.5f, 0f, 0f,
                LightShadows.Soft, LightmapBakeType.Baked);

            // Sodium street lamp outside, warmer and lower
            MakeLight(lightsRoot, "SodiumStreet", LightType.Spot, new Vector3(-0.15f, 1.55f, -4.6f),
                new Vector3(62f, 6f, 0f), new Color(1f, 0.52f, 0.18f), 4.5f, 10f, 62f,
                LightShadows.Soft, LightmapBakeType.Baked);

            // Inverter-driven wall tube, dim warm-white
            MakeLight(lightsRoot, "InverterTube", LightType.Point, new Vector3(-0.95f, 2.2f, 2.55f),
                Vector3.zero, new Color(1f, 0.89f, 0.72f), 7f, 7.5f, 0f,
                LightShadows.Soft, LightmapBakeType.Baked);

            // Faint sodium spill into the kitchen
            MakeLight(lightsRoot, "KitchenSpill", LightType.Point, new Vector3(2.15f, 1.9f, 7.4f),
                Vector3.zero, new Color(1f, 0.55f, 0.25f), 1.8f, 3.6f, 0f,
                LightShadows.None, LightmapBakeType.Baked);

            // --- lights-on state: realtime, unshadowed, toggled at runtime
            var fill = MakeLight(lightsOnRoot, "RoomFill", LightType.Point, new Vector3(0f, 2.02f, 0.2f),
                Vector3.zero, new Color(1f, 0.95f, 0.86f), 6.5f, 10f, 0f,
                LightShadows.None, LightmapBakeType.Realtime);
            var hall = MakeLight(lightsOnRoot, "HallLight", LightType.Point, new Vector3(1.25f, 2.5f, 4.5f),
                Vector3.zero, new Color(1f, 0.94f, 0.84f), 4f, 5.5f, 0f,
                LightShadows.None, LightmapBakeType.Realtime);
            var kitchen = MakeLight(lightsOnRoot, "KitchenLight", LightType.Point, new Vector3(1.1f, 2.5f, 7.2f),
                Vector3.zero, new Color(1f, 0.93f, 0.82f), 3.5f, 4.5f, 0f,
                LightShadows.None, LightmapBakeType.Realtime);
            var tubeOn = MakeLight(lightsOnRoot, "TubeOnLight", LightType.Point, new Vector3(-0.95f, 2.2f, 2.6f),
                Vector3.zero, new Color(1f, 0.97f, 0.9f), 5f, 7f, 0f,
                LightShadows.None, LightmapBakeType.Realtime);
            var fillDown = MakeLight(lightsOnRoot, "AmbientFill", LightType.Directional, new Vector3(0f, 3f, 0f),
                new Vector3(90f, 0f, 0f), new Color(0.95f, 0.93f, 0.88f), 0.5f, 0f, 0f,
                LightShadows.None, LightmapBakeType.Realtime);

            lightsOnRoot.gameObject.SetActive(false);

            // Green inverter LED, always on, does not bake
            MakeLight(decor, "InverterLedLight", LightType.Point, new Vector3(0.27f, 1.68f, 2.79f),
                Vector3.zero, new Color(0.20f, 1f, 0.45f), 0.4f, 1.1f, 0f,
                LightShadows.None, LightmapBakeType.Realtime);

            // Wire up the controller
            power.lightsOn = lightsOnRoot.gameObject;
            power.lightsOnLights = new[] { fill, hall, kitchen, tubeOn, fillDown };
            power.tubeDim = decor.Find("TubeDim").GetComponent<Renderer>();
            power.tubeOn = decor.Find("TubeOn").GetComponent<Renderer>();
            power.ui = ui;
        }

        // ---------------------------------------------------------------- probes

        static void BuildProbes()
        {
            var probeGo = new GameObject("Light Probes");
            probeGo.transform.SetParent(dynamics, false);
            var group = probeGo.AddComponent<LightProbeGroup>();
            var positions = new List<Vector3>();
            for (int ix = 0; ix < 5; ix++)
                for (int iz = 0; iz < 5; iz++)
                    for (int iy = 0; iy < 2; iy++)
                    {
                        float x = -1.9f + ix * 0.95f;
                        float z = -2.5f + iz * 1.25f;
                        float y = 1.05f + iy * 1.15f;
                        positions.Add(new Vector3(x, y, z));
                    }
            positions.Add(new Vector3(1.25f, 1.3f, 4.5f));
            positions.Add(new Vector3(1.25f, 2.2f, 4.5f));
            positions.Add(new Vector3(1.1f, 1.5f, 7.2f));
            group.probePositions = positions.ToArray();

            var probeObject = new GameObject("Reflection Probe");
            probeObject.transform.SetParent(dynamics, false);
            probeObject.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            var probe = probeObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.size = new Vector3(4.4f, 2.75f, 5.9f);
            probe.resolution = 128;
            probe.intensity = 1f;
            probe.importance = 1;
            probe.boxProjection = true;
            probe.nearClipPlane = 0.05f;
            probe.farClipPlane = 20f;
            probe.hdr = false;
            probeObject.AddComponent<ReflectionProbeBoot>();
        }

        // ---------------------------------------------------------------- environment + bake

        static void ConfigureEnvironment()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.060f, 0.072f, 0.110f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;
            RenderSettings.reflectionIntensity = 1f;

            string lsPath = FlatSpikeAssets.SettingsFolder + "/FlatSpikeLighting.lighting";
            AssetDatabase.DeleteAsset(lsPath);
            var settings = new LightingSettings { name = "FlatSpikeLighting" };
            AssetDatabase.CreateAsset(settings, lsPath);
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.lightmapResolution = 14f;
            settings.lightmapMaxSize = 1024;
            settings.lightmapPadding = 4;
            settings.lightmapCompression = LightmapCompression.NormalQuality;
            settings.directionalityMode = LightmapsMode.NonDirectional;
            settings.directSampleCount = 48;
            settings.indirectSampleCount = 192;
            settings.environmentSampleCount = 96;
            settings.maxBounces = 2;
            settings.minBounces = 1;
            settings.ao = false;
            settings.aoMaxDistance = 1f;
            settings.lightProbeSampleCountMultiplier = 2f;
            EditorUtility.SetDirty(settings);
            Lightmapping.lightingSettings = settings;
        }

        static void BakeLighting(Scene scene)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("FlatSpike: starting Progressive CPU lightmap bake...");
            var watch = System.Diagnostics.Stopwatch.StartNew();
            bool ok = Lightmapping.Bake();
            watch.Stop();
            Debug.Log("FlatSpike: bake " + (ok ? "succeeded" : "FAILED") + " in " + watch.Elapsed.TotalSeconds.ToString("0.0") + " s; lightmaps: " +
                LightmapSettings.lightmaps.Length);
            var probe = UnityEngine.Object.FindFirstObjectByType<ReflectionProbe>();
            if (probe != null)
                Debug.Log("FlatSpike: reflection probe baked texture " + (probe.bakedTexture != null ? probe.bakedTexture.name : "MISSING"));
            if (!ok) throw new InvalidOperationException("Lightmapping.Bake() returned false.");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }
    }
}
