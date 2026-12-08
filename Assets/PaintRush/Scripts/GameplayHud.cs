using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameManager))]
    public sealed class GameplayHud : MonoBehaviour
    {
        [SerializeField] private PaintGun paintGun;

        private static readonly PaintColor[] Colors = { PaintColor.Red, PaintColor.Blue, PaintColor.Yellow };
        private static readonly Color Panel = new(0.045f, 0.065f, 0.10f, 0.92f);
        private static readonly Color Border = new(0.30f, 0.38f, 0.49f, 0.75f);
        private static readonly Color Muted = new(0.69f, 0.75f, 0.83f);
        private static readonly Color Ink = new(0.96f, 0.98f, 1f);

        private GameManager game;
        private ZoneAObjectives zoneObjectives;
        private FactoryObjectives factoryObjectives;
        private FactoryDistrictRestoration restoration;

        private static readonly Color Green =
            new Color32(76, 206, 128, 255);

        private static readonly Color WarningRed =
            new Color32(255, 98, 108, 255);
        private ColorBarrel[] refills;
        private ColorBarrel nearbyRefill;
        private GUIStyle label;
        private string feedback;
        private float feedbackExpires;

        private static readonly Color PausePanel = new(0.035f, 0.055f, 0.085f, 0.98f);
        private static readonly Color PauseBorder = new(0.24f, 0.32f, 0.42f, 1f);
        private static readonly Color PauseAccent = new(0.22f, 0.78f, 0.91f, 1f);
        private static readonly Color PauseRed = new(0.95f, 0.25f, 0.31f, 1f);
        private static readonly Color PauseBlue = new(0.18f, 0.61f, 0.96f, 1f);
        private static readonly Color PauseYellow = new(1f, 0.72f, 0.16f, 1f);
        private readonly float[] pauseButtonHover = new float[3];
        private readonly bool[] pauseButtonHovered = new bool[3];
        private float pauseTransition;

        private void Awake()
        {
            game = GetComponent<GameManager>();
            zoneObjectives = GetComponent<ZoneAObjectives>();
            factoryObjectives = GetComponent<FactoryObjectives>();
        }

        private void Start()
        {
            refills = FindObjectsByType<ColorBarrel>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            restoration =
                FindFirstObjectByType<FactoryDistrictRestoration>();
        }

        private void OnEnable()
        {
            if (paintGun != null)
                paintGun.OnFeedbackMessage += ShowFeedback;
            if (factoryObjectives != null)
                factoryObjectives.Console.Feedback += ShowFeedback;
        }

        private void OnDisable()
        {
            if (paintGun != null)
                paintGun.OnFeedbackMessage -= ShowFeedback;
            if (factoryObjectives != null)
                factoryObjectives.Console.Feedback -= ShowFeedback;
        }

        private void LateUpdate()
        {
            nearbyRefill = null;
            if (paintGun == null || refills == null || game.state != GameState.Playing)
                return;

            float closest = float.PositiveInfinity;
            foreach (ColorBarrel refill in refills)
            {
                if (refill != null && refill.TryGetInteractionDistance(paintGun, out float distance)
                    && distance < closest)
                {
                    closest = distance;
                    nearbyRefill = refill;
                }
            }
        }

        private void Update()
        {
            if (game == null) return;

            float target = game.IsPaused ? 1f : 0f;
            pauseTransition = Mathf.MoveTowards(pauseTransition, target, Time.unscaledDeltaTime * 5f);
            for (int i = 0; i < pauseButtonHover.Length; i++)
                pauseButtonHover[i] = Mathf.MoveTowards(pauseButtonHover[i], pauseButtonHovered[i] ? 1f : 0f,
                    Time.unscaledDeltaTime * 8f);
        }

        private void ShowFeedback(string message)
        {
            feedback = message;
            feedbackExpires = Time.unscaledTime + 1.8f;
        }

        private void OnGUI()
        {
            if (game == null)
                return;

            if (game.IsPaused || pauseTransition > 0.001f)
            {
                DrawPauseMenu(game.IsPaused);
                if (game.IsPaused || pauseTransition > 0.01f) return;
            }

            if (Event.current.type != EventType.Repaint || paintGun == null || game.state != GameState.Playing)
                return;

            label ??= new GUIStyle(GUI.skin.label) { clipping = TextClipping.Clip };
            Matrix4x4 previousMatrix = GUI.matrix;
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 800f, Screen.height / 440f), 0.5f, 2f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            Rect safe = Screen.safeArea;
            float top = (Screen.height - safe.yMax) / scale;
            float bottom = (Screen.height - safe.yMin) / scale;
            float right = safe.xMax / scale;
            float left = safe.xMin / scale;
            Vector2 rayCenter = paintGun.AimScreenCenter;
            Vector2 center = new(rayCenter.x / scale, (Screen.height - rayCenter.y) / scale);
            float safeCenter = safe.center.x / scale;

            try
            {
                bool showZone = zoneObjectives != null && zoneObjectives.IsInZone;

                string energy = $"{game.EnergyCellCount} / {FactoryCoreConsole.RequiredEnergy}";

                DrawStatus(right - 254f, top + 14f, energy);

                DrawRestoration(right - 254f, top + 87f);

                if (showZone)
                    DrawObjective(left, right, top, zoneObjectives.Current);
                else if (factoryObjectives != null)
                    DrawObjective(left, right, top, factoryObjectives.Current);

                DrawCharges(safeCenter, bottom - 66f);
                DrawReticle(center);

                if (nearbyRefill != null)
                    DrawHint(center + Vector2.up * 56f,
                        $"[E] Refill {nearbyRefill.color.ToString().ToLowerInvariant()} paint", Ink);

                if (Time.unscaledTime < feedbackExpires)
                    DrawHint(new Vector2(safeCenter, bottom - 90f), feedback, Ink);
            }
            finally
            {
                GUI.matrix = previousMatrix;
            }
        }

        private void DrawPauseMenu(bool interactive)
        {
            label ??= new GUIStyle(GUI.skin.label) { clipping = TextClipping.Clip };
            Rect safe = Screen.safeArea;
            bool repaint = Event.current.type == EventType.Repaint;
            float transition = Mathf.SmoothStep(0f, 1f, pauseTransition);
            if (repaint)
                Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.015f, 0.025f, 0.04f, 0.80f * transition));

            float scale = Mathf.Clamp(Mathf.Min(safe.width / 600f, safe.height / 500f), 0.52f, 1f)
                * Mathf.Lerp(0.96f, 1f, transition);
            Vector2 center = new Vector2(safe.center.x, Screen.height - safe.center.y);
            center.y += Mathf.Lerp(18f, 0f, transition);
            Matrix4x4 previousMatrix = GUI.matrix;
            try
            {
                GUI.matrix = Matrix4x4.TRS(center, Quaternion.identity, new Vector3(scale, scale, 1f));

                if (repaint)
                {
                    Fill(new Rect(-274, -228, 548, 456), new Color(PauseBlue.r, PauseBlue.g, PauseBlue.b, transition * 0.20f));
                    Fill(new Rect(-270, -225, 540, 450), PauseBorder);
                    Fill(new Rect(-268, -223, 536, 446), PausePanel);
                    Fill(new Rect(-268, -223, 536, 3), PauseBlue);
                    Fill(new Rect(-240, -194, 55, 4), PauseRed);
                    Fill(new Rect(-181, -194, 55, 4), PauseBlue);
                    Fill(new Rect(-122, -194, 55, 4), PauseYellow);
                    Fill(new Rect(242, -194, 4, 54), PauseAccent);
                    Fill(new Rect(242, -134, 4, 54), PauseRed);
                    Fill(new Rect(-240, 179, 480, 1), new Color(PauseBorder.r, PauseBorder.g, PauseBorder.b, 0.7f));
                    Text(new Rect(-240, -172, 480, 55), "PAUSED", 36, Ink, TextAnchor.MiddleCenter);
                    Text(new Rect(-240, -119, 480, 25), "FACTORY OPERATIONS ON HOLD", 11, Muted, TextAnchor.MiddleCenter);
                    Text(new Rect(-240, 190, 480, 20), "PAINTRUSH  /  SYSTEM STATUS: STABLE", 9, Muted, TextAnchor.MiddleCenter);
                }

                if (PauseButton(new Rect(-190, -72, 380, 54), "RESUME", "RETURN TO THE FACTORY", PauseBlue, 0, interactive))
                    game.Resume();
                if (PauseButton(new Rect(-190, -4, 380, 54), "RESTART", "RELOAD THIS SCENE", PauseYellow, 1, interactive))
                    game.RestartCurrentScene();
                if (PauseButton(new Rect(-190, 64, 380, 54), "MAIN MENU", "RETURN TO THE MAIN MENU", PauseRed, 2, interactive))
                    game.GoToMainMenu();

                if (repaint)
                    Text(new Rect(-240, 139, 480, 24), "ESC  /  RESUME", 10, Muted, TextAnchor.MiddleCenter);
            }
            finally
            {
                GUI.matrix = previousMatrix;
            }
        }

        private bool PauseButton(Rect rect, string title, string subtitle, Color accent, int index, bool interactive)
        {
            bool hovered = rect.Contains(Event.current.mousePosition);
            pauseButtonHovered[index] = hovered && interactive;
            float hover = pauseButtonHover[index];
            if (Event.current.type == EventType.Repaint)
            {
                Fill(rect, Color.Lerp(PauseBorder, accent, hover));
                Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2),
                    Color.Lerp(new Color(0.055f, 0.085f, 0.12f, 1f), new Color(0.095f, 0.15f, 0.20f, 1f), hover));
                Fill(new Rect(rect.x + 13, rect.y + 10, 3, rect.height - 20), accent);
                Fill(new Rect(rect.x + rect.width - 23, rect.y + 22, 7, 7),
                    new Color(accent.r, accent.g, accent.b, 0.55f + hover * 0.45f));
                Text(new Rect(rect.x + 29, rect.y + 3, rect.width - 50, 25), title, 15, Ink);
                Text(new Rect(rect.x + 29, rect.y + 28, rect.width - 50, 17), subtitle, 9, Muted);
            }
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            return interactive && clicked;
        }

        private void DrawObjective(float left, float right, float top, (string title, string hint) objective)
        {
            float available = right - left;
            bool stack = available < 540f;

            float x = left + 14f;

            float y = top + (stack ? 240f : 14f);

            float width = Mathf.Min(374f,
                available - (stack ? 28f : 275f));
            bool hasHint = objective.hint.Length > 0;
            DrawPanel(new Rect(x, y, width, hasHint ? 55f : 37f));
            Text(new Rect(x + 11f, y + 6f, width - 22f, 25f), objective.title, width < 245f ? 12 : 15, Ink);
            if (hasHint)
                Text(new Rect(x + 11f, y + 30f, width - 22f, 19f), objective.hint, width < 315f ? 10 : 12, Muted);
        }

        private void DrawStatus(float x, float y, string energy)
        {
            DrawPanel(new Rect(x, y, 240, 65));

            Fill(new Rect(x + 120, y + 9, 1, 47), Border);

            Text(new Rect(x + 10, y + 4, 100, 18),
                "ENERGY", 11, Muted);

            Text(new Rect(x + 132, y + 4, 98, 18),
                "TIME", 11, Muted);

            Text(new Rect(x + 10, y + 20, 100, 25),
                energy, 20, Ink);

            int seconds = Mathf.CeilToInt(game.RemainingTime);

            Color timerColor = seconds <= 180
                ? WarningRed : Ink;

            Text(new Rect(x + 132, y + 20, 98, 25),
                $"{seconds / 60:00}:{seconds % 60:00}",
                20, timerColor);

            for (int i = 0; i < FactoryCoreConsole.RequiredEnergy; i++)
            {
                Color color = i < game.EnergyCellCount
                    ? new Color32(83, 183, 237, 255)
                    : new Color32(57, 67, 77, 255);

                Fill(new Rect(x + 10 + i * 20, y + 49, 16, 5),
                    color);
            }
        }

        private void DrawRestoration(float x, float y)
        {
            if (restoration == null)
                return;

            int completed = restoration.CompletedRegions;
            int total = restoration.TotalRegions;

            float progress = total > 0
                ? Mathf.Clamp01((float)completed / total)
                : 0f;

            int percentage = Mathf.RoundToInt(progress * 100);

            int missingEnergy = Mathf.Max(0,
                FactoryCoreConsole.RequiredEnergy - game.EnergyCellCount);

            DrawPanel(new Rect(x, y, 240, 140));

            Text(new Rect(x + 10, y + 5, 170, 20),
                "Factory Restoration", 14, Ink);

            Text(new Rect(x + 180, y + 5, 50, 20),
                $"{completed}/{total}", 13, Ink,
                TextAnchor.MiddleRight);

            Fill(new Rect(x + 10, y + 32, 220, 8),
                new Color32(57, 67, 77, 255));

            Fill(new Rect(x + 10, y + 32, 220 * progress, 8),
                Green);

            Text(new Rect(x + 10, y + 45, 220, 18),
                $"{percentage}% Completed", 12, Muted);

            Fill(new Rect(x + 10, y + 68, 220, 1), Border);

            Text(new Rect(x + 10, y + 73, 220, 18),
                $"{total - completed} regions remaining", 12, Ink);

            Text(new Rect(x + 10, y + 93, 220, 18),
                $"{missingEnergy} energy cells remaining", 12, Ink);

            if (factoryObjectives != null &&
                factoryObjectives.Console.IsStarting)
            {
                Text(new Rect(x + 10, y + 115, 220, 18),
                    "Factory Core starting...", 12, Green);
            }
            else if (factoryObjectives != null && factoryObjectives.Console.IsOnline)
            {
                Text(new Rect(x + 10, y + 115, 220, 18), "Exit Door: Open", 12, Green);
            }
            else if (missingEnergy == 0)
            {
                Text(new Rect(x + 10, y + 115, 220, 18),
                    "Approach the Factory Core", 12, Green);
            }
            else
            {
                Text(new Rect(x + 10, y + 115, 220, 18),
                    "Exit Door: Locked", 12, Accent(PaintColor.Yellow));
            }
        }

        private void DrawCharges(float center, float y)
        {
            const float cellWidth = 91;
            const float gap = 5;
            float x = center - (cellWidth * Colors.Length + gap * (Colors.Length - 1)) / 2f;
            foreach (PaintColor color in Colors)
            {
                bool selected = color == paintGun.ActiveColor;
                Color accent = Accent(color);
                var card = new Rect(x, y, cellWidth, 45);
                DrawPanel(card, selected ? accent : Border);
                Fill(new Rect(x + 9, y + 15, 4, 15), accent);
                Text(new Rect(x + 18, y, 44, 45), color.ToString(), 13, selected ? Ink : Muted);
                Text(new Rect(x + 62, y, 23, 45), paintGun.GetAmmo(color).ToString(), 19,
                    selected ? accent : Ink, TextAnchor.MiddleCenter);
                x += cellWidth + gap;
            }
        }

        private void DrawReticle(Vector2 center)
        {
            Color color = Accent(paintGun.ActiveColor);
            bool target = paintGun.HasValidTarget;
            float arm = target ? 8f : 5f;
            const float gap = 4f;
            float x = center.x;
            float y = center.y;
            Stroke(new Rect(x - gap - arm, y - 1, arm, 2), color);
            Stroke(new Rect(x + gap, y - 1, arm, 2), color);
            Stroke(new Rect(x - 1, y - gap - arm, 2, arm), color);
            Stroke(new Rect(x - 1, y + gap, 2, arm), color);
            Stroke(new Rect(x - 1, y - 1, 2, 2), color);

            if (!target)
                return;

            PaintColor required = paintGun.CurrentTargetRequiredColor;
            bool matches = paintGun.CurrentTargetAcceptsActiveColor;
            string hint = required == PaintColor.None ? "Paintable target"
                : matches ? $"{required} target" : $"Requires {required.ToString().ToLowerInvariant()}";
            DrawHint(center + Vector2.up * 29f, hint, required == PaintColor.None ? Ink : Accent(required));
        }

        private void DrawHint(Vector2 center, string title, Color color)
        {
            label.fontSize = 13;
            float width = Mathf.Min(label.CalcSize(new GUIContent(title)).x + 20f, 245f);
            var bounds = new Rect(center.x - width / 2f, center.y - 11, width, 22);
            Fill(bounds, Panel);
            Text(bounds, title, 13, color, TextAnchor.MiddleCenter);
        }

        private static Color Accent(PaintColor color) => color switch
        {
            PaintColor.Red => new Color32(255, 102, 112, 255),
            PaintColor.Blue => new Color32(100, 197, 255, 255),
            PaintColor.Yellow => new Color32(255, 219, 98, 255),
            _ => Ink
        };

        private void Text(Rect rect, string value, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            label.fontSize = size;
            label.alignment = align;
            label.normal.textColor = color;
            GUI.Label(rect, value, label);
        }

        private static void DrawPanel(Rect rect, Color? outline = null)
        {
            Fill(rect, outline ?? Border);
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), Panel);
        }

        private static void Stroke(Rect rect, Color color)
        {
            Fill(new Rect(rect.x - 1, rect.y - 1, rect.width + 2, rect.height + 2), Color.black);
            Fill(rect, color);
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
