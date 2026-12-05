using UnityEngine;

namespace Ridehli
{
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
}
