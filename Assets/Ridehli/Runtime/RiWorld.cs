using System.Collections.Generic;
using UnityEngine;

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

        /// <summary>
        /// A stable, scene-independent name for an interactable, so an intent can carry "which
        /// thing" across the host boundary without shipping a component pointer. Booleans and room
        /// ids are enough to rebuild the reference on the host; the presentation resolves it back.
        /// </summary>
        public static string IdOf(IInteractable item)
        {
            if (item == null) return null;
            if (item is ComputerInteract) return "computer";
            var door = item as DoorInteract;
            if (door != null) return "door:" + door.zoneA + ":" + door.zoneB;
            var hide = item as HideSpot;
            if (hide != null) return "hide:" + hide.zoneId + ":" + hide.kindEnglish;
            var evidence = item as EvidenceSpot;
            if (evidence != null) return "evidence:" + evidence.zoneId;
            return null;
        }

        /// <summary>Resolve an intent's target id back to the live interactable, or null.</summary>
        public static IInteractable Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < all.Count; i++)
            {
                if (IdOf(all[i]) == id)
                    return all[i];
            }
            return null;
        }

        /// <summary>The interactable in front of these eyes, for an intent's target id.</summary>
        public static string IdAt(Vector3 eye, Vector3 forward, float maxDistance, float minDot)
        {
            return IdOf(Nearest(eye, forward, maxDistance, minDot));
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
}
