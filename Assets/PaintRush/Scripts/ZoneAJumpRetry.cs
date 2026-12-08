using Unity.Cinemachine;
using UnityEngine;

namespace PaintRush
{
    public sealed class ZoneAJumpRetry : MonoBehaviour
    {
        [SerializeField] private Transform takeoff;
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private CinemachineCamera followCamera;

        private CharacterController jumpingPlayer;

        private void OnTriggerStay(Collider other)
        {
            if (!other.CompareTag("Player") || !other.TryGetComponent(out CharacterController player))
                return;

            if (player.transform.position.y >= takeoff.position.y - 0.2f)
            {
                jumpingPlayer = player;
                return;
            }

            if (jumpingPlayer != player || player.transform.position.y > takeoff.position.y - 1.15f)
                return;

            jumpingPlayer = null;
            Vector3 shift = takeoff.position - player.transform.position;
            player.enabled = false;
            player.transform.position = takeoff.position;
            player.enabled = true;
            followCamera.OnTargetObjectWarped(cameraTarget, shift);
            followCamera.PreviousStateIsValid = false;
        }

        private void OnTriggerExit(Collider other)
        {
            if (jumpingPlayer != null && other.gameObject == jumpingPlayer.gameObject)
                jumpingPlayer = null;
        }
    }
}
