using System;
using System.Collections.Generic;

namespace Ridehli.Core
{
    /// <summary>
    /// The flat as a small graph. Each edge costs attenuation; a closed door adds more.
    /// The shortest (cheapest) path is what a sound travels along.
    /// </summary>
    public sealed class Flat
    {
        /// <summary>
        /// Attenuation of one open doorway / partition between two rooms. Deliberately a whole
        /// wall: only a sprint or a loud relay clears it, and a soft knock dies at the doorway.
        /// </summary>
        public const float EdgeAttenuation = 0.5f;

        /// <summary>Extra attenuation added on an edge whose door is closed.</summary>
        public const float ClosedDoorExtra = 0.3f;

        private sealed class Edge
        {
            public int A;
            public int B;
            public float Attenuation;
            public bool HasDoor;
            public bool DoorClosed;
        }

        private readonly List<Zone> zones = new List<Zone>();
        private readonly List<Edge> edges = new List<Edge>();
        private readonly Dictionary<string, int> byName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly List<int> hideSpots = new List<int>();

        public int ZoneCount
        {
            get { return zones.Count; }
        }

        public int SafeRoomZone
        {
            get
            {
                for (int i = 0; i < zones.Count; ++i)
                {
                    if (zones[i].IsSafeRoom)
                        return zones[i].Id;
                }
                return -1;
            }
        }

        public int AddZone(string name, bool isSafeRoom)
        {
            if (byName.ContainsKey(name))
                throw new ArgumentException("Duplicate zone name: " + name, "name");
            Zone zone = new Zone(zones.Count, name, isSafeRoom);
            zones.Add(zone);
            hideSpots.Add(0);
            byName.Add(name, zone.Id);
            return zone.Id;
        }

        public Zone GetZone(int id)
        {
            if (id < 0 || id >= zones.Count)
                throw new ArgumentOutOfRangeException("id", "Unknown zone id " + id + ".");
            return zones[id];
        }

        public Zone FindZone(string name)
        {
            int id;
            if (name == null || !byName.TryGetValue(name, out id))
                return null;
            return zones[id];
        }

        public void Connect(int a, int b, float attenuation)
        {
            Connect(a, b, attenuation, false);
        }

        /// <summary>Connect two rooms with a door; the door starts open.</summary>
        public void ConnectDoor(int a, int b, float attenuation)
        {
            Connect(a, b, attenuation, true);
        }

        private void Connect(int a, int b, float attenuation, bool hasDoor)
        {
            GetZone(a);
            GetZone(b);
            if (a == b)
                throw new ArgumentException("A zone cannot connect to itself.");
            if (attenuation < 0f || float.IsNaN(attenuation) || float.IsInfinity(attenuation))
                throw new ArgumentOutOfRangeException("attenuation", "Attenuation must be finite and nonnegative.");
            if (FindEdge(a, b) != null)
                throw new ArgumentException("Zones are already connected.");

            Edge edge = new Edge();
            edge.A = a;
            edge.B = b;
            edge.Attenuation = attenuation;
            edge.HasDoor = hasDoor;
            edge.DoorClosed = false;
            edges.Add(edge);
        }

        /// <summary>Open or close the door on an existing edge. Returns false when the edge has no door.</summary>
        public bool SetDoor(int a, int b, bool closed)
        {
            Edge edge = FindEdge(a, b);
            if (edge == null || !edge.HasDoor)
                return false;
            edge.DoorClosed = closed;
            return true;
        }

        public bool HasDoor(int a, int b)
        {
            Edge edge = FindEdge(a, b);
            return edge != null && edge.HasDoor;
        }

        public bool IsDoorClosed(int a, int b)
        {
            Edge edge = FindEdge(a, b);
            return edge != null && edge.HasDoor && edge.DoorClosed;
        }

        /// <summary>Cheapest attenuation between two zones. Zero for the same zone, infinite if unreachable.</summary>
        public float PathAttenuation(int from, int to)
        {
            GetZone(from);
            GetZone(to);
            if (from == to)
                return 0f;

            int count = zones.Count;
            float[] best = new float[count];
            bool[] done = new bool[count];
            for (int i = 0; i < count; ++i)
                best[i] = float.PositiveInfinity;
            best[from] = 0f;

            for (int step = 0; step < count; ++step)
            {
                int current = -1;
                float currentBest = float.PositiveInfinity;
                for (int i = 0; i < count; ++i)
                {
                    if (!done[i] && best[i] < currentBest)
                    {
                        current = i;
                        currentBest = best[i];
                    }
                }
                if (current < 0)
                    break;
                done[current] = true;
                if (current == to)
                    return currentBest;

                for (int e = 0; e < edges.Count; ++e)
                {
                    Edge edge = edges[e];
                    int next = edge.A == current ? edge.B : (edge.B == current ? edge.A : -1);
                    if (next < 0 || done[next])
                        continue;
                    float candidate = currentBest + EffectiveAttenuation(edge);
                    if (candidate < best[next])
                        best[next] = candidate;
                }
            }

            return best[to];
        }

        public int[] NeighboursOf(int zone)
        {
            GetZone(zone);
            List<int> found = new List<int>();
            for (int e = 0; e < edges.Count; ++e)
            {
                Edge edge = edges[e];
                if (edge.A == zone)
                    found.Add(edge.B);
                else if (edge.B == zone)
                    found.Add(edge.A);
            }
            return found.ToArray();
        }

        public int HideSpotCount(int zone)
        {
            GetZone(zone);
            return hideSpots[zone];
        }

        public void SetHideSpotCount(int zone, int count)
        {
            GetZone(zone);
            if (count < 0)
                throw new ArgumentOutOfRangeException("count", "Hide spot count must be nonnegative.");
            hideSpots[zone] = count;
        }

        private Edge FindEdge(int a, int b)
        {
            for (int e = 0; e < edges.Count; ++e)
            {
                Edge edge = edges[e];
                if ((edge.A == a && edge.B == b) || (edge.A == b && edge.B == a))
                    return edge;
            }
            return null;
        }

        private static float EffectiveAttenuation(Edge edge)
        {
            return edge.HasDoor && edge.DoorClosed ? edge.Attenuation + ClosedDoorExtra : edge.Attenuation;
        }

        /// <summary>
        /// The playable flat used by the night loop: a safe inverter-lit living room, a hallway
        /// spine, kitchen, two bedrooms, bathroom and a balcony reached through Bedroom 1.
        /// </summary>
        public static Flat CreateDefault()
        {
            Flat flat = new Flat();
            int livingRoom = flat.AddZone("LivingRoom", true);
            int hallway = flat.AddZone("Hallway", false);
            int kitchen = flat.AddZone("Kitchen", false);
            int bedroom1 = flat.AddZone("Bedroom1", false);
            int bedroom2 = flat.AddZone("Bedroom2", false);
            int bathroom = flat.AddZone("Bathroom", false);
            int balcony = flat.AddZone("Balcony", false);

            flat.ConnectDoor(livingRoom, hallway, EdgeAttenuation);
            flat.ConnectDoor(hallway, kitchen, EdgeAttenuation);
            flat.ConnectDoor(hallway, bedroom1, EdgeAttenuation);
            flat.ConnectDoor(hallway, bedroom2, EdgeAttenuation);
            flat.ConnectDoor(hallway, bathroom, EdgeAttenuation);
            flat.ConnectDoor(bedroom1, balcony, EdgeAttenuation + 0.05f);
            flat.ConnectDoor(livingRoom, balcony, EdgeAttenuation + 0.05f);

            flat.SetHideSpotCount(livingRoom, 1);
            flat.SetHideSpotCount(kitchen, 1);
            flat.SetHideSpotCount(bedroom1, 2);
            flat.SetHideSpotCount(bedroom2, 2);
            flat.SetHideSpotCount(bathroom, 1);
            return flat;
        }
    }
}
