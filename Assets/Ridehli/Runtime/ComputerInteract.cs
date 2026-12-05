using UnityEngine;

namespace Ridehli
{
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
}
