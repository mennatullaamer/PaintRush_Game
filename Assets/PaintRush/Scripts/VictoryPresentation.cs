using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    public sealed class VictoryPresentation : MonoBehaviour
    {
        [SerializeField] private FactoryDistrictRestoration restoration;
        private static readonly Color[] Confetti = { new(.97f,.25f,.33f), new(.25f,.67f,1f), new(1f,.8f,.23f) };
        private float shownAt = -1f;
        private GUIStyle text;

        public void Draw(GameManager game)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (shownAt < 0f) shownAt = Time.unscaledTime;
            float time = Time.unscaledTime - shownAt;
            float fade = Mathf.SmoothStep(0f, 1f, time / .65f);
            float scale = Mathf.Min(Screen.width / 560f, Screen.height / 440f) * Mathf.Lerp(.89f, 1f, fade);
            Matrix4x4 matrix = GUI.matrix;
            Color tint = GUI.color;
            try
            {
                Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.02f,.04f,.07f,.73f * fade));
                GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width * .5f, Screen.height * .5f),
                    Quaternion.identity, new Vector3(scale, scale, 1f));
                for (int i = 0; i < 30; i++)
                {
                    float t = Mathf.Repeat(time * (.38f + .04f * (i % 5)) + i * .271f, 1f);
                    float x = ((i * 113) % 567) - 283 + 24f * Mathf.Sin(t * 6f + i);
                    Color color = Confetti[i % 3];
                    color.a = .8f * fade * Mathf.Sin(t * Mathf.PI);
                    Fill(new Rect(x, -208f + t * 416f, 5f + i % 4, 3f), color);
                }

                Fill(new Rect(-211,-170,422,340), new Color(.22f,.38f,.46f,fade));
                Fill(new Rect(-209,-168,418,336), new Color(.045f,.075f,.12f,fade));
                GUI.color = new Color(1,1,1,fade);
                float check = Mathf.Clamp01((time - .24f) / .47f);
                Stroke(new Vector2(-19,-121),new Vector2(-5,-106),Mathf.Clamp01(check * 2f));
                Stroke(new Vector2(-5,-106),new Vector2(22,-137),Mathf.Clamp01(check * 2f - 1f));
                Write(-92, "MISSION COMPLETE!", 31, true);
                Write(-55, "The factory is alive again.", 17);
                int count = restoration.CompletedRegions;
                int total = restoration.TotalRegions;
                int seconds = Mathf.CeilToInt(game.RemainingTime);
                Write(-15, $"Energy collected: {game.EnergyCellCount}/{FactoryCoreConsole.RequiredEnergy}", 17);
                Write(12, $"Factory restored: {count}/{total}", 17);
                Write(39, $"Restoration: {Mathf.RoundToInt(100f * count / total)}%", 17);
                Write(66, $"Time remaining: {seconds / 60:00}:{seconds % 60:00}", 17);
                Write(115, "Press R to Play Again", 17, true);
            }
            finally
            {
                GUI.color = tint;
                GUI.matrix = matrix;
            }
        }

        private void Write(float y, string value, int size, bool bold = false)
        {
            text ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.normal.textColor = Color.white;
            GUI.Label(new Rect(-200, y, 400, 35), value, text);
        }

        private static void Stroke(Vector2 start, Vector2 end, float progress)
        {
            if (progress <= 0f) return;
            var color = new Color(.35f, .94f, .66f, GUI.color.a);
            int steps = Mathf.CeilToInt(Vector2.Distance(start, end) * progress);
            for (int i = 0; i <= steps; i++)
            {
                Vector2 point = Vector2.Lerp(start, end, progress * i / Mathf.Max(1, steps));
                Fill(new Rect(point.x - 2.5f, point.y - 2.5f, 5f, 5f), color);
            }
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}