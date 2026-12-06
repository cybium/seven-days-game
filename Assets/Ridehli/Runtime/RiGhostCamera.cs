using UnityEngine;

namespace Ridehli
{
    /// <summary>
    /// The dead player's camera: it lets go of the body and drifts slowly above the dark flat,
    /// looking down. No walking, no wall clipping, no free look; the Dead Line is a console game,
    /// this is only the view behind it. On respawn it puts the camera back on the body's head.
    /// </summary>
    public sealed class RiGhostCamera : MonoBehaviour
    {
        Camera view;
        Transform originalParent;
        Vector3 originalLocalPosition;
        Quaternion originalLocalRotation;
        Light glow;
        bool active;

        public bool Active
        {
            get { return active; }
        }

        public void Init(Camera camera)
        {
            view = camera;
            if (view == null) return;
            originalParent = view.transform.parent;
            originalLocalPosition = view.transform.localPosition;
            originalLocalRotation = view.transform.localRotation;
        }

        public void Activate(Vector3 lookCentre)
        {
            if (view == null) return;
            if (!active)
            {
                if (originalParent == null) Init(view);
                view.transform.SetParent(null, true);
                if (glow == null)
                {
                    var lightGo = new GameObject("GhostGlow");
                    lightGo.transform.SetParent(transform, false);
                    glow = lightGo.AddComponent<Light>();
                    glow.type = LightType.Point;
                    glow.color = new Color(0.55f, 0.68f, 0.9f);
                    glow.range = 7.5f;
                    glow.intensity = 0.55f;
                    glow.shadows = LightShadows.None;
                }
                if (glow != null) glow.enabled = true;
                active = true;
            }
            Drift(0f, lookCentre);
        }

        public void Deactivate()
        {
            if (!active || view == null) return;
            active = false;
            if (glow != null) glow.enabled = false;
            if (originalParent != null)
            {
                view.transform.SetParent(originalParent, false);
                view.transform.localPosition = originalLocalPosition;
                view.transform.localRotation = originalLocalRotation;
            }
        }

        void Update()
        {
            if (active) Drift(Time.time, Vector3.zero);
        }

        void Drift(float t, Vector3 centreOverride)
        {
            if (view == null) return;
            // A slow figure-of-eight over the living room and hallway, at head height for a ghost.
            Vector3 position = new Vector3(
                Mathf.Sin(t * 0.085f) * 2.15f,
                2.45f + Mathf.Sin(t * 0.061f) * 0.22f,
                -0.35f + Mathf.Cos(t * 0.072f) * 3.15f);
            Vector3 look = new Vector3(
                Mathf.Sin(t * 0.047f) * 0.7f,
                0.55f,
                Mathf.Cos(t * 0.053f) * 0.6f - 0.4f);
            if (centreOverride != Vector3.zero) look = centreOverride;
            view.transform.position = position;
            Vector3 forward = look - position;
            if (forward.sqrMagnitude > 0.001f)
                view.transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
        }
    }
}
