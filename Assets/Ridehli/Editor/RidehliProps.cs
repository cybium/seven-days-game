using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ridehli.EditorTools
{
    /// <summary>
    /// Places the imported household prop kit in the Flat scene. Every prop keeps its authored
    /// 1 m scale and slot materials; the helpers remap slots to the shared M_* library, snap the
    /// measured bounds to the floor / wall / ceiling (the FBX pivots are not all at the base), add
    /// one simple box collider and mark the whole hierarchy static for lightmapping and batching.
    /// </summary>
    public static class RidehliProps
    {
        public const string Folder = FlatSpikeAssets.ArtFolder + "/Props/";

        const StaticEditorFlags Flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;

        static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();

        public static GameObject Model(string name)
        {
            GameObject model;
            if (models.TryGetValue(name, out model) && model != null) return model;
            model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".fbx");
            if (model == null) Debug.LogError("[RIDEHLI] prop model missing: " + Folder + name + ".fbx");
            models[name] = model;
            return model;
        }

        /// <summary>Floor prop: bounds sit on floorY and the footprint centres on target.xz.</summary>
        public static GameObject Place(Transform parent, string model, Vector3 target, float yaw,
            float floorY = 0f, bool collider = true, string name = null)
        {
            GameObject root = Spawn(parent, model, name);
            if (root == null) return null;
            Quaternion baseRotation = root.transform.localRotation;
            Bounds local = Measure(root, baseRotation, Vector3.zero);
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            root.transform.localRotation = rotation * baseRotation;
            Vector3 centre = rotation * local.center;
            root.transform.position = new Vector3(target.x - centre.x, floorY - local.min.y, target.z - centre.z);
            Finish(root, local, collider);
            return root;
        }

        /// <summary>With an extra local scale applied about the measured bounds centre (props that
        /// are too deep for the hallway get squashed along one axis rather than clipping walls).</summary>
        public static GameObject PlaceScaled(Transform parent, string model, Vector3 target, float yaw,
            Vector3 scale, float floorY = 0f, bool collider = true, string name = null)
        {
            GameObject root = Spawn(parent, model, name);
            if (root == null) return null;
            Quaternion baseRotation = root.transform.localRotation;
            Bounds local = Measure(root, baseRotation, Vector3.zero);
            root.transform.localScale = scale;
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            root.transform.localRotation = rotation * baseRotation;
            Vector3 centre = rotation * Vector3.Scale(local.center, scale);
            root.transform.position = new Vector3(target.x - centre.x, floorY - local.min.y * scale.y, target.z - centre.z);
            Finish(root, local, collider, scale);
            return root;
        }

        /// <summary>Wall prop: the back of the measured bounds sits on wallPoint and the prop rises
        /// so its centre is at centreY. intoRoom is the direction from the wall into the room.</summary>
        public static GameObject OnWall(Transform parent, string model, Vector3 wallPoint, Vector3 intoRoom,
            float centreY, float yaw, string name = null, bool collider = false)
        {
            GameObject root = Spawn(parent, model, name);
            if (root == null) return null;
            Quaternion baseRotation = root.transform.localRotation;
            Bounds local = Measure(root, baseRotation, Vector3.zero);
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * baseRotation;
            root.transform.position = wallPoint;
            Bounds world = LocalBounds(root);
            Vector3 n = intoRoom.normalized;
            float back = Vector3.Dot(world.center, n) - Vector3.Dot(world.extents, Abs(n));
            root.transform.position += n * (Vector3.Dot(wallPoint, n) + 0.004f - back);
            world = LocalBounds(root);
            root.transform.position += Vector3.up * (centreY - world.center.y);
            Finish(root, local, collider);
            return root;
        }

        /// <summary>Ceiling prop: measured bounds top touches ceilingY (fan, tube light batten).</summary>
        public static GameObject OnCeiling(Transform parent, string model, Vector3 target, float yaw,
            float ceilingY, bool collider = false, string name = null)
        {
            GameObject root = Spawn(parent, model, name);
            if (root == null) return null;
            Quaternion baseRotation = root.transform.localRotation;
            Bounds local = Measure(root, baseRotation, Vector3.zero);
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            root.transform.localRotation = rotation * baseRotation;
            Bounds world = LocalBounds(root);
            root.transform.position = new Vector3(target.x - world.center.x, ceilingY - world.max.y, target.z - world.center.z);
            Finish(root, local, collider);
            return root;
        }

        /// <summary>Child transform found by name fragment (fan rotor, almirah doors, ...).</summary>
        public static Transform FindDeep(GameObject root, string fragment)
        {
            if (root == null) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.Contains(fragment)) return t;
            return null;
        }

        public static void SetStatic(GameObject root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, Flags);
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.receiveGI = ReceiveGI.Lightmaps;
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
        }

        static GameObject Spawn(Transform parent, string model, string name)
        {
            GameObject asset = Model(model);
            if (asset == null) return null;
            var root = Object.Instantiate(asset);
            root.name = string.IsNullOrEmpty(name) ? model : name;
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.zero;
            Remap(root);
            return root;
        }

        static Bounds Measure(GameObject root, Quaternion rotation, Vector3 position)
        {
            root.transform.localRotation = rotation;
            root.transform.position = position;
            return LocalBounds(root);
        }

        static Bounds LocalBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = new Bounds(root.transform.position, Vector3.zero);
            bool first = true;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (first) { bounds = renderers[i].bounds; first = false; }
                else bounds.Encapsulate(renderers[i].bounds);
            }
            return bounds;
        }

        static void Finish(GameObject root, Bounds localBounds, bool collider, Vector3 scale = default(Vector3))
        {
            if (scale == default(Vector3)) scale = Vector3.one;
            if (collider)
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = Vector3.Scale(localBounds.center, scale);
                box.size = Vector3.Scale(localBounds.size, scale);
            }
            SetStatic(root);
        }

        static Vector3 Abs(Vector3 v)
        {
            return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        }

        static void Remap(GameObject root)
        {
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] slots = r.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == null) continue;
                    Material shared = RidehliPropMaterials.Get(slots[i].name);
                    if (shared != null) slots[i] = shared;
                    else Debug.LogWarning("[RIDEHLI] unmapped prop slot '" + slots[i].name + "' on " + root.name);
                }
                r.sharedMaterials = slots;
            }
        }

        /// <summary>Copy the kit into Assets/Art/Props once (idempotent, keeps timestamps).</summary>
        public static void StageFromAssetStaging()
        {
            const string source = "AssetStaging/Props/fbx";
            string destination = Path.Combine(Directory.GetCurrentDirectory(), Folder);
            Directory.CreateDirectory(destination);
            if (!Directory.Exists(Path.Combine(Directory.GetCurrentDirectory(), source))) return;
            foreach (string file in Directory.GetFiles(Path.Combine(Directory.GetCurrentDirectory(), source), "*.fbx"))
            {
                string target = Path.Combine(destination, Path.GetFileName(file));
                if (!File.Exists(target)) File.Copy(file, target);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
