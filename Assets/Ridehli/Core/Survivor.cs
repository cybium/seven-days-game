using System;

namespace Ridehli.Core
{
    /// <summary>A living or permanently dead survivor. Death never reverses inside a run.</summary>
    public sealed class Survivor
    {
        public Survivor(int id, string name)
        {
            if (id < 0)
                throw new ArgumentOutOfRangeException("id");
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("A survivor needs a name.", "name");
            Id = id;
            Name = name;
            Alive = true;
            Zone = -1;
        }

        public int Id { get; private set; }
        public string Name { get; private set; }
        public bool Alive { get; private set; }

        /// <summary>Room the survivor is in, reported by Unity. -1 before the first placement.</summary>
        public int Zone { get; private set; }

        public float X { get; private set; }
        public float Z { get; private set; }

        /// <summary>Inside a hiding spot; the entity cannot catch a hidden survivor.</summary>
        public bool Hidden { get; private set; }

        public void Place(int zone, float x, float z)
        {
            if (zone < 0)
                throw new ArgumentOutOfRangeException("zone");
            Zone = zone;
            X = x;
            Z = z;
        }

        public void SetHidden(bool hidden)
        {
            Hidden = hidden;
        }

        /// <summary>Permanent for the rest of the run.</summary>
        public void Kill()
        {
            Alive = false;
            Hidden = false;
        }

        /// <summary>Stable network-safe id used as the source id of this survivor's noises.</summary>
        public string SourceId
        {
            get { return "player:" + Id; }
        }
    }
}
