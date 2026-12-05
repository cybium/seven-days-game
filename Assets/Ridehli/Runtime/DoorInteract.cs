using UnityEngine;
using UnityEngine.AI;

namespace Ridehli
{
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
}
