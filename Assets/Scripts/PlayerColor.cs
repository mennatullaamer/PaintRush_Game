using UnityEngine;

public enum PaintColor { None, Red, Blue, Yellow }

public class PlayerColor : MonoBehaviour
{
    public PaintColor currentColor = PaintColor.None;

    public void SetColor(PaintColor newColor)
    {
        currentColor = newColor;
    }

    void OnGUI()
    {
        if (GameManager.Instance != null && GameManager.Instance.TryGetComponent<PaintRush.GameplayHud>(out var hud) && hud.isActiveAndEnabled)
            return;

        GUI.Label(new Rect(20, 20, 300, 30), "Color: " + currentColor);
    }
}