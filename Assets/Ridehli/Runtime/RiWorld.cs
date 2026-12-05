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
