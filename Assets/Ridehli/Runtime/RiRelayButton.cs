using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ridehli
{
    /// <summary>
    /// One Dead Line relay button: a tap rings it Soft, holding it for 0.6 s rings it Loud. The
    /// core rejects anything during the shared cooldown; this component only turns the gesture
    /// into a mode, so the same rules apply to a phone tap and a gamepad later.
    /// </summary>
    public sealed class RiRelayButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerExitHandler
    {
        public RiGame game;
        public int relayIndex;
        public float loudHoldSeconds = 0.6f;
        public Text label;
        public Image ring;

        float pressedAt = -1f;

        public bool Held
        {
            get { return pressedAt >= 0f; }
        }

        public float HeldSeconds
        {
            get { return pressedAt >= 0f ? Time.unscaledTime - pressedAt : 0f; }
        }

        /// <summary>True once the press has lasted long enough to be a Loud knock.</summary>
        public bool HoldingLoud
        {
            get { return HeldSeconds >= loudHoldSeconds; }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pressedAt = Time.unscaledTime;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (pressedAt < 0f) return;
            float held = Time.unscaledTime - pressedAt;
            pressedAt = -1f;
            if (game != null) game.BroadcastPressed(relayIndex, held >= loudHoldSeconds);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            // Dragging off cancels the press, like lifting a finger off a key.
            pressedAt = -1f;
        }
    }
}
