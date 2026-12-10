using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    public sealed class ZoneAObjectives : MonoBehaviour
    {
        [SerializeField] private EnergyCell[] cells;
        [SerializeField] private PaintableTarget redBarrier;
        [SerializeField] private PatrolMover blueShuttle;
        [SerializeField] private Collider yellowBridge;
        [SerializeField] private Transform player;
        [SerializeField] private Transform zoneExit;

        public bool IsInZone => Vector3.Dot(player.position - zoneExit.position, zoneExit.forward) < 0f;
        public int TotalCells => cells.Length;

        public int CollectedCells
        {
            get
            {
                int collected = 0;
                foreach (EnergyCell cell in cells)
                    if (cell == null)
                        collected++;

                return collected;
            }
        }

        public (string title, string hint) Current
        {
            get
            {
                if (cells[0] != null)
                    return ("Collect the first Energy Cell", "Space  Jump onto the loading deck");
                if (cells[1] != null)
                    return redBarrier != null
                        ? ("Shoot the barrier with red paint", "Q  Switch paint colors    /    LMB  Shoot")
                        : ("Collect the Inspection Energy Cell", "");
                if (cells[2] != null)
                    return blueShuttle.IsFrozen
                        ? ("Cross before the shuttle thaws", "Space  Jump between platforms")
                        : ("Freeze the shuttle with blue paint", "Q  Switch paint colors    /    LMB  Shoot");
                if (cells[3] != null)
                    return yellowBridge.enabled
                        ? ("Cross and collect the last Zone A Energy Cell", "Space  Jump across the bridge")
                        : ("Activate the bridge with yellow paint", "Q  Switch paint colors    /    LMB  Shoot");

                return ("Proceed to Zone B", "");
            }
        }
    }
}
