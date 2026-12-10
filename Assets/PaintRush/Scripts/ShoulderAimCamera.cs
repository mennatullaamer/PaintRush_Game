using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CinemachineThirdPersonFollow))]
    public sealed class ShoulderAimCamera : CinemachineExtension
    {
        [SerializeField] private PaintGun paintGun;
        [SerializeField] private CharacterController playerCapsule;
        [SerializeField, Min(.1f)] private float aimDistance = 2.45f;
        [SerializeField] private Vector3 aimShoulderOffset = new(.57f, .20f, 0f);
        [SerializeField, Range(1f, 179f)] private float aimFieldOfView = 51f;
        [SerializeField, Min(.01f)] private float blendTime = .16f;
        [Tooltip("Below this clearance the camera may intersect the robot. Obstacle clearance takes priority.")]
        [SerializeField, Min(.05f)] private float minimumVisibleDistance = .38f;

        private readonly List<Renderer> hiddenRenderers = new();
        private CinemachineThirdPersonFollow follow;
        private Renderer[] bodyRenderers;
        private Vector3 normalShoulderOffset;
        private float normalDistance;
        private float normalSide;
        private float blend;
        private float blendVelocity;

        protected override void Awake()
        {
            base.Awake();
            follow = GetComponent<CinemachineThirdPersonFollow>();
            normalDistance = follow.CameraDistance;
            normalSide = follow.CameraSide;
            normalShoulderOffset = follow.ShoulderOffset;
            if (playerCapsule != null)
                bodyRenderers = playerCapsule.GetComponentsInChildren<Renderer>();
        }

        public override void PrePipelineMutateCameraStateCallback(
            CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime)
        {
            if (!Application.isPlaying || follow == null || paintGun == null) return;

            float target = paintGun.IsAiming ? 1f : 0f;
            if (deltaTime < 0f)
            {
                blend = target;
                blendVelocity = 0f;
            }
            else if (deltaTime > 0f && Time.timeScale > 0f)
            {
                blend = Mathf.SmoothDamp(blend, target, ref blendVelocity, blendTime,
                    Mathf.Infinity, deltaTime);
            }

            follow.CameraDistance = Mathf.Lerp(normalDistance, aimDistance, blend);
            // Interpolate the actual offset, rather than multiplying two independently blended offsets.
            Vector3 normal = normalShoulderOffset;
            normal.x = Mathf.Lerp(-normal.x, normal.x, normalSide);
            follow.ShoulderOffset = Vector3.Lerp(normal, aimShoulderOffset, blend);
            follow.CameraSide = 1f;
            state.Lens.FieldOfView = Mathf.Lerp(state.Lens.FieldOfView, aimFieldOfView, blend);
        }

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize || !Application.isPlaying || bodyRenderers == null)
                return;

            if (GameManager.Instance != null && GameManager.Instance.CinematicActive)
            {
                RestoreRenderers();
                return;
            }

            // Cinemachine owns obstacle correction. Only hide the avatar at extreme compression.
            Bounds capsule = playerCapsule.bounds;
            Vector3 position = state.GetFinalPosition();
            float threshold = minimumVisibleDistance + (hiddenRenderers.Count > 0 ? .085f : 0f);
            Vector3 anchor = capsule.center + Vector3.up * .40f;
            bool compressed = (position - anchor).sqrMagnitude < threshold * threshold;
            bool inside = capsule.SqrDistance(position) < .075f * .075f;
            bool blocksAim = blend > .5f && capsule.IntersectRay(
                new Ray(position, state.GetFinalOrientation() * Vector3.forward), out float depth)
                && depth < .65f;

            if (!(compressed || inside || blocksAim))
            {
                RestoreRenderers();
                return;
            }

            if (hiddenRenderers.Count != 0) return;
            foreach (Renderer renderer in bodyRenderers)
            {
                Transform muzzle = paintGun != null ? paintGun.MuzzleTransform : null;
                if (renderer == null || !renderer.enabled || renderer.forceRenderingOff ||
                    (muzzle != null && renderer.transform.IsChildOf(muzzle.parent)))
                    continue;

                renderer.forceRenderingOff = true;
                hiddenRenderers.Add(renderer);
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CinematicActive)
                RestoreRenderers();
        }

        private void RestoreRenderers()
        {
            foreach (Renderer renderer in hiddenRenderers)
                if (renderer != null)
                    renderer.forceRenderingOff = false;
            hiddenRenderers.Clear();
        }

        private void OnDisable()
        {
            RestoreRenderers();
            if (follow != null)
            {
                follow.CameraDistance = normalDistance;
                follow.ShoulderOffset = normalShoulderOffset;
                follow.CameraSide = normalSide;
            }
            blend = blendVelocity = 0f;
        }
    }
}
