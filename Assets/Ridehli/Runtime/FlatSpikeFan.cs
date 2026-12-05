using UnityEngine;

namespace Ridehli
{
    /// <summary>Ceiling fan that keeps spinning after the power cut and slows to a stop over ~3 s.</summary>
    public sealed class FlatSpikeFan : MonoBehaviour
    {
        public Transform blades;
        public float spinDegreesPerSecond = 240f;
        public float spinDownSeconds = 3f;

        float speed;
        float angle;
        bool powered = true;

        void Awake()
        {
            if (blades == null) blades = transform;
            speed = spinDegreesPerSecond;
        }

        public void SetPower(bool on)
        {
            powered = on;
        }

        void Update()
        {
            float target = powered ? spinDegreesPerSecond : 0f;
            float rate = spinDownSeconds > 0.05f ? spinDegreesPerSecond / spinDownSeconds : spinDegreesPerSecond;
            speed = Mathf.MoveTowards(speed, target, rate * Time.deltaTime);
            angle = Mathf.Repeat(angle + speed * Time.deltaTime, 360f);
            if (blades != null) blades.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
