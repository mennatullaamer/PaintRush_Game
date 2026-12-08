using UnityEngine;

namespace PaintRush
{
    public sealed class PaintTankDisplay : MonoBehaviour
    {
        [SerializeField] private ColorBarrel refill;
        [SerializeField] private GameObject fullGauge;
        [SerializeField] private GameObject emptyGauge;

        private bool wasAvailable;

        private void OnEnable()
        {
            ApplyState();
        }

        private void LateUpdate()
        {
            if (wasAvailable != refill.IsAvailable)
                ApplyState();
        }

        private void ApplyState()
        {
            wasAvailable = refill.IsAvailable;
            fullGauge.SetActive(wasAvailable);
            emptyGauge.SetActive(!wasAvailable);
        }
    }
}
