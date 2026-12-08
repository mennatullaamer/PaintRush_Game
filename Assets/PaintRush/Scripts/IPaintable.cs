using UnityEngine;

/// <summary>
/// Implemented by all objects in the factory that can be hit and fixed/triggered by the Paint Gun.
/// </summary>
public interface IPaintable
{
    void OnPainted(PaintColor color, Vector3 hitPoint, Vector3 hitNormal);
}
