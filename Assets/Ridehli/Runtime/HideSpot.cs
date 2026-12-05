using UnityEngine;

namespace Ridehli
{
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
}
