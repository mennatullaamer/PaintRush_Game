using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    public sealed class FactoryObjectives : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private PaintGun paintGun;
        [SerializeField] private ZoneAObjectives zoneA;
        [SerializeField] private FactoryCoreConsole console;
        [SerializeField] private PaintableTarget conveyorCooler;
        [SerializeField] private PatrolMover conveyorPatrol;
        [SerializeField] private PaintableTarget machineRepair;
        [SerializeField] private PatrolMover machinePatrol;
        [SerializeField] private PaintableTarget machineBarrier;
        [SerializeField] private PaintableTarget[] compoundSockets;
        [SerializeField] private PaintableTarget bouncePad;
        [SerializeField] private PaintableTarget lowerPlatform;
        [SerializeField] private PaintableTarget upperPlatform;
        [SerializeField] private PatrolMover[] exitGuards;

        public FactoryCoreConsole Console => console;

        public (string title, string hint) Current
        {
            get
            {
                float z = player.position.z;
                if (console.IsStarting) return ("Starting the Factory Core", "Restoring power to the factory");
                if (console.IsOnline) return ("Walk through the open exit", "Follow the arrows into the exit chamber");
                if (console.IsNear && GameManager.Instance.EnergyCellCount < FactoryCoreConsole.RequiredEnergy) return ("The Factory Core needs all five Energy Cells", "Return after collecting all five");

                if (z < -.25f)
                {
                    if (!conveyorCooler.IsCompleted)
                        return Paint("Cool the Zone B conveyor", PaintColor.Blue, "The cooler and refill tank are on the right");
                    return conveyorPatrol.IsFrozen
                        ? ("Cross the conveyor hall", "Move past the frozen patrol on the right")
                        : Paint("Freeze the conveyor patrol", PaintColor.Blue, "Cross the right aisle while frozen");
                }

                if (z < 10.85f && machineBarrier != null)
                {
                    if (!machineRepair.IsCompleted)
                        return Paint("Repair the Zone C machine", PaintColor.Red, "Repair unit on the left");
                    if (z < 9f)
                        return machinePatrol.IsFrozen
                            ? ("Cross the machine hall", "Use the right aisle while frozen")
                            : Paint("Freeze the machine patrol", PaintColor.Blue, "Blue refill on the right");
                    return Paint("Clear the center barrier", PaintColor.Red, "Shoot the red gate");
                }

                int poweredSockets = 0;
                PaintableTarget nextSocket = null;
                foreach (PaintableTarget socket in compoundSockets)
                {
                    if (socket.IsCompleted) poweredSockets++;
                    else if (nextSocket == null) nextSocket = socket;
                }

                if (nextSocket != null)
                    return Paint($"Power the {nextSocket.GetRequiredColor()} socket ({poweredSockets}/3)",
                        nextSocket.GetRequiredColor(), "Aim at the colored port on the right");

                if (GameManager.Instance.EnergyCellCount < FactoryCoreConsole.RequiredEnergy)
                {
                    if (zoneA.CollectedCells < zoneA.TotalCells)
                        return ("Collect the remaining Zone A Energy Cells", "Back through the conveyor hall");
                    if (!bouncePad.IsCompleted) return Paint("Power the west bounce pad", PaintColor.Yellow, "Yellow refill back on the left");
                    if (!lowerPlatform.IsCompleted) return Paint("Reveal the lower west platform", PaintColor.Yellow, "Aim at the yellow platform outline");
                    if (!upperPlatform.IsCompleted)
                        return player.position.y < 3f
                            ? ("Bounce onto the first platform", "Run west after the pad launches you")
                            : Paint("Reveal the upper core platform", PaintColor.Yellow, "Shoot from the first platform");

                    return ("Collect the fifth Energy Cell", "Jump to the upper platform on the west");
                }

                if (z < 19.8f)
                {
                    foreach (PatrolMover guard in exitGuards)
                        if (guard != null && !guard.IsFrozen)
                            return Paint("Freeze the exit guards", PaintColor.Blue, "Refill on the right, then cross");
                }

                return ("Reach the Factory Core controls", "Approach the console left of the exit");
            }
        }

        private (string, string) Paint(string objective, PaintColor color, string location)
        {
            return paintGun.GetAmmo(color) == 0
                ? ($"Refill {color} paint", RefillHint(color))
                : (objective, $"Q  Select {color} paint    /    LMB  Shoot    /    {location}");
        }
        private string RefillHint(PaintColor color)
        {
            if (player.position.z < 0f)
                return color == PaintColor.Red ? "E  Red tank on the left near the hall exit"
                    : "E  Paint service on the right side of the conveyor hall";

            return color switch
            {
                PaintColor.Red => "E  Red tank on the left or by the three sockets",
                PaintColor.Blue => "E  Blue tanks on the right of the main aisle",
                _ => "E  Yellow tank by the sockets or on the west side"
            };
        }
    }
}