using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    public sealed class FactoryObjectives : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private FactoryCoreConsole console;

        public FactoryCoreConsole Console => console;

        public (string title, string hint) Current
        {
            get
            {
                if (console.IsStarting) return ("Factory restoration reveal", "The exit opens as the Factory Core comes online.");
                if (console.IsOnline) return ("Walk through the open exit", "Follow the arrows into the exit chamber.");
                return console.Restoration.CurrentObjective(player.position, GameManager.Instance.EnergyCellCount);
            }
        }
    }
}
