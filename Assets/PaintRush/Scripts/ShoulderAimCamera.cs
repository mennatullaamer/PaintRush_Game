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
        [SerializeField, Min(0.1f)] private float aimDistance = 2.7f;
        [SerializeField, Range(1f, 179f)] private float aimFieldOfView = 33f;
        [SerializeField, Min(0.01f)] private float blendTime = 0.18f;

        private readonly List<Renderer> hiddenRenderers = new();
        private CinemachineThirdPersonFollow follow;
        private Renderer[] bodyRenderers;
        private float normalDistance;
        private float normalSide;
        private float blend;
        private float blendVelocity;
        private bool playerHidden;
        private Vector3 fallbackOffset;
        private Vector3 fallbackVelocity;

        protected override void Awake()
        {
            base.Awake();
            follow = GetComponent<CinemachineThirdPersonFollow>();
            normalDistance = follow.CameraDistance;
            normalSide = follow.CameraSide;
            if (playerCapsule != null)
                bodyRenderers = playerCapsule.GetComponentsInChildren<Renderer>();
        }

        public override void PrePipelineMutateCameraStateCallback(
            CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime)
        {
            if (!Application.isPlaying || follow == null || paintGun == null)
                return;

            float target = paintGun.IsAiming ? 1f : 0f;
            if (deltaTime < 0f)
            {
                blend = target;
                blendVelocity = 0f;
            }
            else
            {
                blend = Mathf.SmoothDamp(blend, target, ref blendVelocity, blendTime,
                    Mathf.Infinity, deltaTime);
            }

            follow.CameraDistance = Mathf.Lerp(normalDistance, aimDistance, blend);
            follow.CameraSide = Mathf.Lerp(normalSide, 1f, blend);
            state.Lens.FieldOfView = Mathf.Lerp(state.Lens.FieldOfView, aimFieldOfView, blend);
        }

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize || !Application.isPlaying || bodyRenderers == null)
                return;

            Vector3 position = state.GetFinalPosition();
            Bounds body = playerCapsule.bounds;
            Vector3 anchor = body.center + Vector3.up * .33f;
            Vector3 desiredOffset = Vector3.zero;
            if (Vector3.Distance(position, anchor) < 1.05f)
            {
                Vector3 right = state.GetFinalOrientation() * Vector3.right;
                Vector3 facing = Vector3.ProjectOnPlane(state.GetFinalOrientation() * Vector3.forward, Vector3.up).normalized;
                Vector3 alternate = anchor - facing * .96f + right * .52f + Vector3.up * .32f;
                if (Clear(anchor, alternate))
                    desiredOffset = alternate - position;
            }

            fallbackOffset = deltaTime > 0f
                ? Vector3.SmoothDamp(fallbackOffset, desiredOffset, ref fallbackVelocity, .15f, Mathf.Infinity, deltaTime)
                : desiredOffset;
            if (fallbackOffset.sqrMagnitude > .0001f && Clear(anchor, position + fallbackOffset))
            {
                state.PositionCorrection += fallbackOffset;
                position += fallbackOffset;
            }
            float clearance = playerHidden ? 0.20f : 0.11f;
            bool tooClose = body.SqrDistance(position) < clearance * clearance;
            var aimRay = new Ray(position, state.GetFinalOrientation() * Vector3.forward);
            bool blocksAim = blend > 0.5f && body.IntersectRay(aimRay, out float distance)
                && distance < 1.75f;

            if (tooClose || blocksAim)
            {
                if (!playerHidden)
                {
                    foreach (Renderer renderer in bodyRenderers)
                    {
                        Transform muzzle = paintGun != null ? paintGun.MuzzleTransform : null;
                        if (renderer == null || !renderer.enabled || renderer.forceRenderingOff
                            || (muzzle != null && renderer.transform.IsChildOf(muzzle.parent)))
                            continue;

                        renderer.forceRenderingOff = true;
                        hiddenRenderers.Add(renderer);
                    }
                    playerHidden = true;
                }
            }
            else
            {
                RestoreRenderers();
            }
        }

        private bool Clear(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            int mask = follow.AvoidObstacles.CollisionFilter.value & ~(1 << playerCapsule.gameObject.layer);
            return !Physics.SphereCast(from, .21f, delta.normalized, out _, delta.magnitude, mask,
                QueryTriggerInteraction.Ignore)
                && !Physics.CheckSphere(to, .21f, mask, QueryTriggerInteraction.Ignore);
        }

        private void RestoreRenderers()
        {
            foreach (Renderer renderer in hiddenRenderers)
            {
                if (renderer != null)
                    renderer.forceRenderingOff = false;
            }

            hiddenRenderers.Clear();
            playerHidden = false;
        }

        private void OnDisable()
        {
            RestoreRenderers();
            if (follow != null)
            {
                follow.CameraDistance = normalDistance;
                follow.CameraSide = normalSide;
            }
            blend = 0f;
            blendVelocity = 0f;
        }
    }
}