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
        GUI.Label(new Rect(20, 20, 300, 30), "Color: " + currentColor);
    }
}