using UnityEngine;

namespace PaintRush
{
    // Uses the same target recognition and color requirement as the standard Paint Gun.
    public sealed class ReceivingPaintSwitch : PaintableTarget, IPaintable
    {
        public bool Powered { get; private set; }
        public Vector3 Impact { get; private set; }

        void IPaintable.OnPainted(PaintColor color, Vector3 point, Vector3 normal)
        {
            OnPainted(color, point, normal);
            if (Powered || !AcceptsColor(color))
                return;

            Impact = point;
            Powered = true;
        }
    }
}