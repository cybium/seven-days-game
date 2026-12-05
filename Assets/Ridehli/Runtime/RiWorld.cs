using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Ridehli
{
    /// <summary>Anything the Interact button can target. Prompts are Hinglish-primary.</summary>
    public interface IInteractable
    {
        string Prompt(RiGame game);
        void Activate(RiGame game);
    }

    public static class RiInteractables
    {
        static readonly List<IInteractable> all = new List<IInteractable>();

        public static void Add(IInteractable item)
        {
            if (!all.Contains(item)) all.Add(item);
        }

        public static void Remove(IInteractable item)
        {
            all.Remove(item);
        }

        public static IInteractable Nearest(Vector3 eye, Vector3 forward, float maxDistance, float minDot)
        {
            IInteractable best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < all.Count; i++)
            {
                var component = all[i] as Component;
                if (component == null || !component.gameObject.activeInHierarchy) continue;
                Vector3 to = component.transform.position - eye;
                float distance = to.magnitude;
                if (distance > maxDistance) continue;
                if (distance > 0.08f && Vector3.Dot(forward, to / distance) < minDot) continue;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = all[i];
                }
            }
            return best;
        }
    }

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

    /// <summary>Hinged interior door. Closing it adds attenuation in the Core and carves the navmesh.</summary>
    public sealed class DoorInteract : MonoBehaviour, IInteractable
    {
        public int zoneA;
        public int zoneB;
        public Transform leaf;
        public float openAngle = 92f;
        public bool startsClosed = true;
        public bool locked;

        Quaternion closedRotation;
        Quaternion openRotation;
        bool closed;
        NavMeshObstacle obstacle;

        public bool Closed
        {
            get { return closed; }
        }

        void Awake()
        {
            if (leaf == null) leaf = transform;
            closedRotation = leaf.localRotation;
            openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
            obstacle = leaf.GetComponent<NavMeshObstacle>();
            Apply(startsClosed);
        }

        void OnEnable()
        {
            RiInteractables.Add(this);
        }

        void OnDisable()
        {
            RiInteractables.Remove(this);
        }

        public string Prompt(RiGame game)
        {
            if (locked) return "Main door locked / Band hai";
            return closed ? "Open / Kholo" : "Close / Band karo";
        }

        public void Activate(RiGame game)
        {
            if (locked)
            {
                game.Hud.Flash("Main door locked hai.", "The main door is locked.");
                return;
            }
            Apply(!closed);
            game.OnDoorChanged(this);
        }

        public void Apply(bool nowClosed)
        {
            closed = nowClosed;
            if (leaf != null)
                leaf.localRotation = nowClosed ? closedRotation : openRotation;
            if (obstacle != null)
                obstacle.carving = nowClosed;
        }
    }

    /// <summary>Almirah, under-bed or curtain hide spot. Hidden survivors cannot be caught.</summary>
    public sealed class HideSpot : MonoBehaviour, IInteractable
    {
        public int zoneId;
        public string kindHinglish = "Almirah";
        public string kindEnglish = "Cupboard";
        public Transform cameraAnchor;

        void OnEnable()
        {
            RiInteractables.Add(this);
        }

        void OnDisable()
        {
            RiInteractables.Remove(this);
        }

        public string Prompt(RiGame game)
        {
            if (game.IsHiding) return "Come out / Bahar aao";
            return "Hide / Chhupo: " + kindHinglish;
        }

        public void Activate(RiGame game)
        {
            if (game.IsHiding) game.LeaveHide();
            else game.TryHide(this);
        }

        public Vector3 Anchor
        {
            get { return cameraAnchor != null ? cameraAnchor.position : transform.position; }
        }
    }

    /// <summary>The night's evidence item anchor. Only the current night's zone is enabled.</summary>
    public sealed class EvidenceSpot : MonoBehaviour, IInteractable
    {
        public int zoneId;
        public string itemId = "evidence";
        public GameObject prop;
        public bool available;

        void OnEnable()
        {
            RiInteractables.Add(this);
        }

        void OnDisable()
        {
            RiInteractables.Remove(this);
        }

        public void SetAvailable(bool value, string id)
        {
            available = value;
            itemId = id;
            if (prop != null) prop.SetActive(value);
        }

        public string Prompt(RiGame game)
        {
            return available ? "Pick up / Uthao" : null;
        }

        public void Activate(RiGame game)
        {
            if (available) game.PickUpEvidence(this);
        }
    }

    /// <summary>The CRT computer: tonight's paheli, and where evidence is delivered.</summary>
    public sealed class ComputerInteract : MonoBehaviour, IInteractable
    {
        public Renderer screen;

        void OnEnable()
        {
            RiInteractables.Add(this);
        }

        void OnDisable()
        {
            RiInteractables.Remove(this);
        }

        public string Prompt(RiGame game)
        {
            return game.ComputerPrompt();
        }

        public void Activate(RiGame game)
        {
            game.UseComputer();
        }
    }

    /// <summary>Marker for the kitchen cooker (whistle source).</summary>
    public sealed class CookerMarker : MonoBehaviour
    {
    }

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

    /// <summary>Small indicator light: inverter LED / standby lights that stay lit in a cut.</summary>
    public sealed class Blinker : MonoBehaviour
    {
        public float period = 2.2f;
        public float duty = 0.18f;
        Light target;
        Renderer glow;

        void Awake()
        {
            target = GetComponent<Light>();
            glow = GetComponent<Renderer>();
        }

        void Update()
        {
            float phase = Mathf.Repeat(Time.time, period) / period;
            bool on = phase < duty;
            if (target != null) target.enabled = on;
            if (glow != null)
            {
                var material = glow.material;
                material.color = on ? new Color(0.3f, 1f, 0.5f, 1f) : new Color(0.12f, 0.32f, 0.18f, 1f);
            }
        }
    }
}
