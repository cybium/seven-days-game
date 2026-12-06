using System.Collections.Generic;
using UnityEngine;

namespace Ridehli
{
    /// <summary>One room trigger volume mapped to a Core zone id.</summary>
    public sealed class ZoneVolume : MonoBehaviour
    {
        public int zoneId;
        public string zoneName;

        static readonly List<ZoneVolume> all = new List<ZoneVolume>();
        BoxCollider box;

        void Awake()
        {
            box = GetComponent<BoxCollider>();
        }

        void OnEnable()
        {
            if (!all.Contains(this)) all.Add(this);
        }

        void OnDisable()
        {
            all.Remove(this);
        }

        Bounds Volume
        {
            get { return box != null ? box.bounds : new Bounds(transform.position, Vector3.one); }
        }

        /// <summary>World-space plan of the room, for the Dead Line floor plan.</summary>
        public Bounds WorldBounds
        {
            get { return Volume; }
        }

        /// <summary>Every live room volume, for building the floor plan.</summary>
        public static int Count
        {
            get { return all.Count; }
        }

        public static ZoneVolume Get(int index)
        {
            return index >= 0 && index < all.Count ? all[index] : null;
        }

        public static ZoneVolume At(Vector3 point)
        {
            for (int i = 0; i < all.Count; i++)
            {
                Bounds b = all[i].Volume;
                if (point.x >= b.min.x && point.x <= b.max.x && point.z >= b.min.z && point.z <= b.max.z)
                    return all[i];
            }
            return null;
        }

        public static int IdAt(Vector3 point)
        {
            ZoneVolume zone = At(point);
            return zone != null ? zone.zoneId : -1;
        }

        public static Vector3 Centre(int zoneId, Vector3 fallback)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i].zoneId == zoneId) return all[i].Volume.center;
            return fallback;
        }
    }
}
