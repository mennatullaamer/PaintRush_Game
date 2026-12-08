using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    public sealed class VictoryPresentation : MonoBehaviour
    {
        [SerializeField] private FactoryDistrictRestoration restoration;

        private static readonly Color Red = new Color32(242, 67, 82, 255);
        private static readonly Color Blue = new Color32(64, 166, 245, 255);
        private static readonly Color Yellow = new Color32(255, 196, 62, 255);
        private static readonly Color Ink = new Color32(242, 247, 250, 255);
        private static readonly Color Muted = new Color32(163, 179, 193, 255);
        private static readonly Color Panel = new Color32(15, 25, 36, 250);
        private static readonly Color Border = new Color32(67, 91, 110, 255);

        private readonly float[] hover = new float[3];
        private readonly bool[] isHovered = new bool[3];
        private float shownAt = -1f;
        private float lossShownAt = -1f;
        private GUIStyle text;
        private bool actionTaken;
        private bool lossActionTaken;

        private void Update()
        {
            for (int i = 0; i < hover.Length; i++)
                hover[i] = Mathf.MoveTowards(hover[i], isHovered[i] ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        }

        public void Draw(GameManager game)
        {
            if (game == null) return;

            if (shownAt < 0f) shownAt = Time.unscaledTime;
            float time = Time.unscaledTime - shownAt;
            float fade = Mathf.SmoothStep(0f, 1f, time / .55f);
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 820f, Screen.height / 650f), .48f, 1f);
            float entrance = Mathf.Lerp(.94f, 1f, fade);
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            Vector2 center = new Vector2(Screen.safeArea.center.x, Screen.height - Screen.safeArea.center.y);

            try
            {
                Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.012f, .025f, .04f, .79f * fade));
                GUI.matrix = Matrix4x4.TRS(center, Quaternion.identity, new Vector3(scale * entrance, scale * entrance, 1f));

                DrawCelebration(time, fade);
                Fill(new Rect(-293, -246, 586, 492), new Color(Blue.r, Blue.g, Blue.b, .20f * fade));
                Fill(new Rect(-288, -241, 576, 482), Border);
                Fill(new Rect(-285, -238, 570, 476), Panel);
                Fill(new Rect(-285, -238, 570, 4), Blue);
                Fill(new Rect(-257, -205, 62, 4), Red);
                Fill(new Rect(-190, -205, 62, 4), Blue);
                Fill(new Rect(-123, -205, 62, 4), Yellow);
                Fill(new Rect(-257, 199, 514, 1), new Color(Border.r, Border.g, Border.b, .8f));

                // Animated reactor-style victory emblem.
                float pulse = .5f + .5f * Mathf.Sin(time * 3.2f);
                Fill(new Rect(-28, -183, 56, 56), new Color(Blue.r, Blue.g, Blue.b, (.13f + .12f * pulse) * fade));
                DrawCheck(time, fade);
                Text(new Rect(-255, -125, 510, 55), "FACTORY RESTORED!", 32, Ink, TextAnchor.MiddleCenter, true);
                Text(new Rect(-250, -78, 500, 24), "ALL SYSTEMS ONLINE  /  MISSION COMPLETE", 12, Blue, TextAnchor.MiddleCenter, true);
                Text(new Rect(-250, -45, 500, 24), "The factory is alive again.", 16, Muted, TextAnchor.MiddleCenter);

                int count = restoration != null ? restoration.CompletedRegions : 0;
                int total = restoration != null ? restoration.TotalRegions : 0;
                int seconds = Mathf.Max(0, Mathf.CeilToInt(game.RemainingTime));
                DrawStat(new Rect(-250, -8, 242, 62), "ENERGY CELLS", $"{game.EnergyCellCount}/{FactoryCoreConsole.RequiredEnergy}", Blue);
                DrawStat(new Rect(8, -8, 242, 62), "FACTORY SECTORS", total > 0 ? $"{count}/{total}" : "Complete", Yellow);
                Fill(new Rect(-250, 66, 500, 1), new Color(Border.r, Border.g, Border.b, .8f));
                Text(new Rect(-245, 70, 490, 27), $"RESTORATION  { (total > 0 ? Mathf.RoundToInt(100f * count / total) : 100) }%     |     TIME LEFT  {seconds / 60:00}:{seconds % 60:00}",
                    14, Muted, TextAnchor.MiddleCenter);

                isHovered[0] = DrawButton(new Rect(-245, 115, 490, 48), "RESTART", "REPLAY THIS FACTORY RUN", Yellow, 0);
                isHovered[1] = DrawButton(new Rect(-245, 173, 490, 48), "MAIN MENU", "RETURN TO THE TITLE SCREEN", Red, 1);
                isHovered[2] = false;
                Text(new Rect(-250, 224, 500, 18), "PAINTRUSH  /  FACTORY OPERATIONS COMPLETE", 9, Muted, TextAnchor.MiddleCenter);

                if (!actionTaken && GUI.Button(new Rect(-245, 115, 490, 48), GUIContent.none, GUIStyle.none))
                {
                    actionTaken = true;
                    game.RestartCurrentScene();
                }
                else if (!actionTaken && GUI.Button(new Rect(-245, 173, 490, 48), GUIContent.none, GUIStyle.none))
                {
                    actionTaken = true;
                    game.GoToMainMenu();
                }
            }
            finally
            {
                GUI.color = previousColor;
                GUI.matrix = previousMatrix;
            }
        }

        public void DrawLoss(GameManager game, string reason)
        {
            if (game == null) return;

            if (lossShownAt < 0f) lossShownAt = Time.unscaledTime;
            float time = Time.unscaledTime - lossShownAt;
            float fade = Mathf.SmoothStep(0f, 1f, time / .55f);
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 820f, Screen.height / 650f), .48f, 1f);
            float entrance = Mathf.Lerp(.94f, 1f, fade);
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            Vector2 center = new Vector2(Screen.safeArea.center.x, Screen.height - Screen.safeArea.center.y);

            try
            {
                Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.018f, .018f, .025f, .82f * fade));
                GUI.matrix = Matrix4x4.TRS(center, Quaternion.identity, new Vector3(scale * entrance, scale * entrance, 1f));

                DrawWarningAccents(time, fade);
                Fill(new Rect(-293, -246, 586, 492), new Color(Red.r, Red.g, Red.b, .17f * fade));
                Fill(new Rect(-288, -241, 576, 482), new Color32(104, 63, 65, 255));
                Fill(new Rect(-285, -238, 570, 476), Panel);
                Fill(new Rect(-285, -238, 570, 4), Red);
                Fill(new Rect(-257, -205, 62, 4), Red);
                Fill(new Rect(-190, -205, 62, 4), Yellow);
                Fill(new Rect(-123, -205, 62, 4), Blue);
                Fill(new Rect(-257, 199, 514, 1), new Color(Border.r, Border.g, Border.b, .8f));

                float pulse = .5f + .5f * Mathf.Sin(time * 3.6f);
                Fill(new Rect(-27, -182, 54, 54), new Color(Red.r, Red.g, Red.b, (.16f + .13f * pulse) * fade));
                Fill(new Rect(-2, -169, 4, 20), new Color(1f, .78f, .33f, fade));
                Fill(new Rect(-2, -144, 4, 4), new Color(1f, .78f, .33f, fade));
                Text(new Rect(-255, -125, 510, 55), "MISSION FAILED", 32, Ink, TextAnchor.MiddleCenter, true);
                Text(new Rect(-250, -78, 500, 24), "RUN TERMINATED  /  FACTORY SYSTEMS ON HOLD", 12, Red, TextAnchor.MiddleCenter, true);

                string visibleReason = string.IsNullOrWhiteSpace(reason) ? "MISSION FAILED" : reason.ToUpperInvariant();
                Fill(new Rect(-250, -39, 500, 48), new Color(.105f, .067f, .075f, 1f));
                Fill(new Rect(-250, -39, 3, 48), Yellow);
                Text(new Rect(-232, -37, 464, 44), visibleReason, 17, new Color32(255, 222, 172, 255), TextAnchor.MiddleCenter, true);
                Text(new Rect(-250, 22, 500, 24), "Restart the run or return to the title screen.", 14, Muted, TextAnchor.MiddleCenter);

                Fill(new Rect(-250, 63, 500, 1), new Color(Border.r, Border.g, Border.b, .8f));
                isHovered[0] = DrawButton(new Rect(-245, 92, 490, 48), "RESTART", "RELOAD THIS FACTORY RUN", Yellow, 0);
                isHovered[1] = DrawButton(new Rect(-245, 150, 490, 48), "MAIN MENU", "RETURN TO THE TITLE SCREEN", Red, 1);
                isHovered[2] = false;
                Text(new Rect(-250, 211, 500, 18), "PAINTRUSH  /  OPERATIONS SUSPENDED", 9, Muted, TextAnchor.MiddleCenter);

                if (!lossActionTaken && GUI.Button(new Rect(-245, 92, 490, 48), GUIContent.none, GUIStyle.none))
                {
                    lossActionTaken = true;
                    game.RestartCurrentScene();
                }
                else if (!lossActionTaken && GUI.Button(new Rect(-245, 150, 490, 48), GUIContent.none, GUIStyle.none))
                {
                    lossActionTaken = true;
                    game.GoToMainMenu();
                }
            }
            finally
            {
                GUI.color = previousColor;
                GUI.matrix = previousMatrix;
            }
        }

        private void DrawWarningAccents(float time, float alpha)
        {
            for (int i = 0; i < 18; i++)
            {
                float phase = Mathf.Repeat(time * .18f + i * .173f, 1f);
                float x = ((i * 97) % 700) - 350;
                float y = -267f + phase * 534f;
                Color color = i % 2 == 0 ? Red : Yellow;
                color.a = alpha * Mathf.Sin(phase * Mathf.PI) * .72f;
                Fill(new Rect(x, y, i % 3 == 0 ? 6f : 3f, i % 2 == 0 ? 7f : 3f), color);
            }
        }

        private void DrawCelebration(float time, float alpha)
        {
            Color[] colors = { Red, Blue, Yellow };
            for (int i = 0; i < 46; i++)
            {
                float phase = Mathf.Repeat(time * (.24f + .035f * (i % 6)) + i * .173f, 1f);
                float x = ((i * 83) % 700) - 350 + 16f * Mathf.Sin(phase * 6.28f + i);
                float y = -275f + phase * 550f;
                Color color = colors[i % colors.Length];
                color.a = alpha * Mathf.Sin(phase * Mathf.PI) * .9f;
                float w = 4f + (i % 3) * 2f;
                Fill(new Rect(x, y, w, i % 2 == 0 ? 9f : 4f), color);
            }
        }

        private void DrawCheck(float time, float alpha)
        {
            float progress = Mathf.Clamp01((time - .1f) / .65f);
            Color color = new Color(.4f, 1f, .73f, alpha);
            Stroke(new Vector2(-12, -157), new Vector2(-2, -147), progress, color);
            Stroke(new Vector2(-2, -147), new Vector2(15, -166), Mathf.Clamp01(progress * 2f - 1f), color);
        }

        private void DrawStat(Rect rect, string title, string value, Color accent)
        {
            Fill(rect, new Color(.055f, .085f, .12f, 1f));
            Fill(new Rect(rect.x, rect.y, 3, rect.height), accent);
            Text(new Rect(rect.x + 14, rect.y + 7, rect.width - 24, 17), title, 10, Muted, TextAnchor.MiddleLeft, true);
            Text(new Rect(rect.x + 14, rect.y + 26, rect.width - 24, 29), value, 21, Ink, TextAnchor.MiddleLeft, true);
        }

        private bool DrawButton(Rect rect, string title, string subtitle, Color accent, int index)
        {
            bool hovered = rect.Contains(Event.current.mousePosition);
            float amount = hover[index];
            Fill(rect, Color.Lerp(Border, accent, amount));
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2),
                Color.Lerp(new Color(.045f, .075f, .11f, 1f), new Color(.085f, .13f, .18f, 1f), amount));
            Fill(new Rect(rect.x + 13, rect.y + 10, 3, rect.height - 20), accent);
            Text(new Rect(rect.x + 28, rect.y + 2, rect.width - 45, 23), title, 14, Ink, TextAnchor.MiddleLeft, true);
            Text(new Rect(rect.x + 28, rect.y + 25, rect.width - 45, 17), subtitle, 9, Muted, TextAnchor.MiddleLeft);
            return hovered;
        }

        private void Text(Rect rect, string value, int size, Color color, TextAnchor align, bool bold = false)
        {
            text ??= new GUIStyle(GUI.skin.label);
            text.fontSize = size;
            text.alignment = align;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.normal.textColor = color;
            GUI.Label(rect, value, text);
        }

        private static void Stroke(Vector2 start, Vector2 end, float progress, Color color)
        {
            if (progress <= 0f) return;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, end) * progress));
            for (int i = 0; i <= steps; i++)
            {
                Vector2 point = Vector2.Lerp(start, end, progress * i / steps);
                Fill(new Rect(point.x - 2, point.y - 2, 4, 4), color);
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
