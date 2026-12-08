using UnityEngine;

namespace PaintRush
{
    public sealed class ZoneARestorationPaintTarget : PaintableTarget, IPaintable
    {
        [SerializeField] private ZoneAFactoryPower restoration;
        [SerializeField] private int station;

        void IPaintable.OnPainted(PaintColor color, Vector3 point, Vector3 normal)
        {
            if (AcceptsColor(color))
                restoration.RecordImpact(station, point);

            OnPainted(color, point, normal);
        }
    }
}