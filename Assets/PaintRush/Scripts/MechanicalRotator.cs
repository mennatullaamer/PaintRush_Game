using UnityEngine;

namespace PaintRush
{
    /// <summary>
    /// Animates decorative or machine-mounted mechanical cogs and robot arms.
    /// Supports continuous rotation (cogs/fans) or smooth back-and-forth oscillation (arms).
    /// </summary>
    public class MechanicalRotator : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float speed = 60f;
        public bool oscillate = false;
        public float oscillateAngle = 35f;
        public float phaseOffset = 0f;

        private Quaternion initialLocalRotation;

        private void Awake()
        {
            initialLocalRotation = transform.localRotation;
        }

        private void Update()
        {
            if (axis.sqrMagnitude < 0.0001f) return;

            if (oscillate)
            {
                float t = Time.time * (speed * Mathf.Deg2Rad) + phaseOffset;
                float angle = Mathf.Sin(t) * oscillateAngle;
                transform.localRotation = initialLocalRotation * Quaternion.AngleAxis(angle, axis.normalized);
            }
            else
            {
                transform.Rotate(axis.normalized, speed * Time.deltaTime, Space.Self);
            }
        }
    }
}
