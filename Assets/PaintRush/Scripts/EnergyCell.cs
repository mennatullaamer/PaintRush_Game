using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SphereCollider))]
    public sealed class EnergyCell : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        private bool collected;
        public Transform Visual => visual;

        private void Update()
        {
            if (visual != null)
                visual.Rotate(0f, 75f * Time.deltaTime, 0f, Space.World);
        }

        private void OnTriggerEnter(Collider other)
        {
            GameManager game = GameManager.Instance;
            if (collected || !other.CompareTag("Player") || game == null || game.state != GameState.Playing)
                return;

            collected = true;
            game.CollectEnergyCell();
            Destroy(gameObject);
        }
    }
}
