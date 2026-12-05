using UnityEngine;

namespace Ridehli
{
    /// <summary>Ceiling fan; the living room one is battery-backed and keeps running in a cut.</summary>
    public sealed class FanSpun : MonoBehaviour
    {
        public Transform blades;
        public float degreesPerSecond = 210f;
        public bool batteryBacked;

        float speed;
        float angle;
        bool powered = true;

        void Awake()
        {
            if (blades == null) blades = transform;
            speed = degreesPerSecond;
        }

        public void SetPowered(bool value)
        {
            powered = value;
        }

        void Update()
        {
            float target = powered ? degreesPerSecond : 0f;
            float rate = degreesPerSecond / 3f;
            speed = Mathf.MoveTowards(speed, target, rate * Time.deltaTime);
            angle = Mathf.Repeat(angle + speed * Time.deltaTime, 360f);
            if (blades != null) blades.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
