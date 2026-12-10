using StarterAssets;
using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ThirdPersonController))]
    [DefaultExecutionOrder(100)]
    public sealed class RobotHeadLook : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private Transform neck;
        [SerializeField, Range(0f, 60f)] private float lookUpLimit = 35f;
        [SerializeField, Range(0f, 60f)] private float lookDownLimit = 29f;
        [SerializeField, Range(0f, 45f)] private float yawLimit = 16f;
        [SerializeField, Min(.01f)] private float trackingSmoothTime = .11f;
        [SerializeField, Range(0f, 1f)] private float neckShare = .28f;

        private ThirdPersonController locomotion;
        private float pitch, yaw, pitchVelocity, yawVelocity;
        private BoneOverlay headPose, neckPose;

        private struct BoneOverlay
        {
            private Quaternion animated;
            private Quaternion applied;
            private bool active;

            public void Restore(Transform bone)
            {
                // A fresh Animator pose takes precedence over the pose saved last frame.
                if (active && bone != null && bone.localRotation == applied)
                    bone.localRotation = animated;
                active = false;
            }

            public void Apply(Transform bone, Quaternion worldOffset)
            {
                animated = bone.localRotation;
                Quaternion basis = bone.parent.rotation;
                applied = Quaternion.Inverse(basis) * worldOffset * basis * animated;
                bone.localRotation = applied;
                active = true;
            }
        }

        private void Awake()
        {
            locomotion = GetComponent<ThirdPersonController>();
            if (TryGetComponent(out Animator animator) && animator.isHuman && animator.avatar != null && animator.avatar.isValid)
            {
                if (head == null) head = animator.GetBoneTransform(HumanBodyBones.Head);
                if (neck == null) neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            }
        }

        private void Update() => RestorePose();
        private void OnDisable() => RestorePose();

        private void LateUpdate()
        {
            if (head == null || !locomotion.UseRearCamera) return;
            if (Time.deltaTime > 0f)
            {
                bool neutral = locomotion.MovementLocked;
                float desiredPitch = neutral ? 0f : Mathf.Clamp(
                    locomotion.ViewPitch - locomotion.StartingPitch, -lookUpLimit, lookDownLimit);
                float desiredYaw = neutral ? 0f : Mathf.Clamp(locomotion.LookYawOffset * .45f, -yawLimit, yawLimit);
                pitch = Mathf.SmoothDamp(pitch, desiredPitch, ref pitchVelocity, trackingSmoothTime);
                yaw = Mathf.SmoothDamp(yaw, desiredYaw, ref yawVelocity, trackingSmoothTime);
            }

            float neckWeight = neck != null ? neckShare : 0f;
            if (neck != null) neckPose.Apply(neck, Offset(neckWeight));
            headPose.Apply(head, Offset(1f - neckWeight));
        }

        private Quaternion Offset(float weight) =>
            Quaternion.AngleAxis(yaw * weight, transform.up) *
            Quaternion.AngleAxis(pitch * weight, transform.right);

        private void RestorePose()
        {
            headPose.Restore(head);
            neckPose.Restore(neck);
        }
    }
}
