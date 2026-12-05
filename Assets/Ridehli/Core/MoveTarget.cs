namespace Ridehli.Core
{
    /// <summary>
    /// Where the entity wants to walk next. The core decides, Unity moves the body and
    /// reports the new zone/position back with <see cref="EntityBrain.Place"/>.
    /// </summary>
    public struct MoveTarget
    {
        public static readonly MoveTarget None = new MoveTarget();

        public readonly bool HasTarget;
        public readonly int Zone;
        public readonly float X;
        public readonly float Z;

        public MoveTarget(int zone, float x, float z)
        {
            HasTarget = true;
            Zone = zone;
            X = x;
            Z = z;
        }

        public override string ToString()
        {
            if (!HasTarget)
                return "target none";
            return "target zone=" + Zone + " at=" + X + "," + Z;
        }
    }
}
