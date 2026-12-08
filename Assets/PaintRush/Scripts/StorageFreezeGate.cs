using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    public sealed class StorageFreezeGate : MonoBehaviour
    {
        [SerializeField] private PatrolMover transferPlatform;
        [SerializeField] private BoxCollider barrier;
        [SerializeField] private Transform shutter;

        private Vector3 closedPosition;
        private int playerMask;

        private void Awake()
        {
            closedPosition = shutter.localPosition;
            playerMask = LayerMask.GetMask("Player");
        }

        private void Update()
        {
            // Keep the route open if Robo is in the doorway when the freeze expires.
            Vector3 center = barrier.transform.TransformPoint(barrier.center);
            Vector3 halfSize = Vector3.Scale(barrier.size * 0.5f, barrier.transform.lossyScale);
            bool keepOpen = transferPlatform.IsFrozen
                || (!barrier.enabled && Physics.CheckBox(center, halfSize, barrier.transform.rotation,
                    playerMask, QueryTriggerInteraction.Ignore));

            barrier.enabled = !keepOpen;
            Vector3 destination = closedPosition + (keepOpen ? Vector3.up * 3.1f : Vector3.zero);
            shutter.localPosition = Vector3.MoveTowards(shutter.localPosition, destination, 12f * Time.deltaTime);
        }
    }
}
