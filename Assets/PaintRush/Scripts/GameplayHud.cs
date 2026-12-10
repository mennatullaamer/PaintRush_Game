using UnityEngine;
using UnityEngine.UI;
using TMPro;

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
        private Canvas objectiveCanvas;
        private RectTransform objectiveFrame;
        private TextMeshProUGUI objectiveTitle, objectiveHint;
        private string feedback;
        private float feedbackExpires;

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
            if (factoryObjectives != null && factoryObjectives.Console != null)
                factoryObjectives.Console.Feedback += ShowFeedback;
        }

        private void OnDisable()
        {
            if (paintGun != null)
                paintGun.OnFeedbackMessage -= ShowFeedback;
            if (factoryObjectives != null && factoryObjectives.Console != null)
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
            bool visible = game != null && game.state == GameState.Playing && !game.IsPaused
                && !game.CinematicActive && !PaintRushNavigation.IsLoading;
            if (!visible)
            {
                if (objectiveCanvas != null) objectiveCanvas.enabled = false;
                return;
            }

            bool endgame = restoration != null && (restoration.ChallengeActive || restoration.ChallengeComplete);
            bool showZone = !endgame && zoneObjectives != null && zoneObjectives.IsInZone
                && (restoration == null || restoration.RegularCompleted > 0);
            if (factoryObjectives == null && !showZone) return;

            if (objectiveCanvas == null) CreateObjectivePanel();
            objectiveCanvas.enabled = true;
            var objective = showZone ? zoneObjectives.Current : factoryObjectives.Current;
            LayoutObjective(objective.title, objective.hint);
        }

        private void CreateObjectivePanel()
        {
            var root = new GameObject("Gameplay objective overlay", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(transform, false);
            objectiveCanvas = root.GetComponent<Canvas>();
            objectiveCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            objectiveCanvas.sortingOrder = 1;

            var panel = new GameObject("Objective panel", typeof(RectTransform), typeof(Image), typeof(Outline));
            panel.transform.SetParent(root.transform, false);
            objectiveFrame = panel.GetComponent<RectTransform>();
            objectiveFrame.anchorMin = objectiveFrame.anchorMax = objectiveFrame.pivot = new Vector2(0f, 1f);
            var background = panel.GetComponent<Image>();
            background.color = Panel;
            background.raycastTarget = false;
            var outline = panel.GetComponent<Outline>();
            outline.effectColor = Border;
            outline.effectDistance = new Vector2(1f, -1f);

            objectiveTitle = CreateObjectiveText("Title", Ink, FontStyles.Bold);
            objectiveHint = CreateObjectiveText("Hint", Muted, FontStyles.Normal);
        }

        private TextMeshProUGUI CreateObjectiveText(string objectName, Color color, FontStyles style)
        {
            var child = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
            child.transform.SetParent(objectiveFrame, false);
            var text = child.GetComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.color = color;
            text.fontStyle = style;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.richText = false;
            text.lineSpacing = 3;
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = new Vector2(0f, 1f);
            return text;
        }

        private void LayoutObjective(string title, string hint)
        {
            Rect safe = Screen.safeArea;
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 800f, Screen.height / 440f), .5f, 2f);
            bool stacked = safe.width < 540f * scale;
            float width = Mathf.Min(400f * scale, safe.width - (stacked ? 28f : 280f) * scale);
            float padding = 11f * scale;
            float contentWidth = Mathf.Max(1f, width - 2f * padding);
            objectiveFrame.anchoredPosition = new Vector2(safe.xMin + 14f * scale,
                -(Screen.height - safe.yMax + (stacked ? 239f : 14f) * scale));

            float titleHeight = LayoutText(objectiveTitle, title, Mathf.Max(14f, 16f * scale), padding, padding, contentWidth);
            float gap = string.IsNullOrEmpty(hint) ? 0f : 5f * scale;
            float hintHeight = LayoutText(objectiveHint, hint, Mathf.Max(12f, 13f * scale), padding,
                padding + titleHeight + gap, contentWidth);
            objectiveFrame.sizeDelta = new Vector2(width, 2f * padding + titleHeight + gap + hintHeight);
        }

        private static float LayoutText(TextMeshProUGUI text, string value, float size, float x, float y, float width)
        {
            if (text.text != value) text.text = value;
            text.fontSize = size;
            float height = string.IsNullOrEmpty(value) ? 0f : Mathf.Ceil(text.GetPreferredValues(value, width, 0f).y);
            text.rectTransform.anchoredPosition = new Vector2(x, -y);
            text.rectTransform.sizeDelta = new Vector2(width, height);
            return height;
        }

        private void ShowFeedback(string message)
        {
            feedback = message;
            feedbackExpires = Time.unscaledTime + 1.8f;
        }

        private void OnGUI()
        {
            if (game == null || game.IsPaused || game.CinematicActive || PaintRushNavigation.IsLoading) return;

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
                string energy = $"{game.EnergyCellCount} / {FactoryCoreConsole.RequiredEnergy}";

                DrawStatus(right - 254f, top + 14f, energy);

                DrawRestoration(right - 254f, top + 87f);

                DrawCharges(safeCenter, bottom - 66f);
                DrawReticle(center);

                if (nearbyRefill != null)
{
    int currentAmmo = paintGun.GetAmmo(nearbyRefill.color);
    int maxAmmo = paintGun.MaxAmmoPerColor;

    if (currentAmmo >= maxAmmo)
    {
        DrawHint(center + Vector2.up * 56f,
            $"Ammo Full - {currentAmmo}/{maxAmmo}", Green);
    }
    else
    {
        DrawHint(center + Vector2.up * 56f,
            $"[E] Refill {nearbyRefill.color} paint", Ink);
    }
}
                if (Time.unscaledTime < feedbackExpires)
                    DrawHint(new Vector2(safeCenter, bottom - 90f), feedback, Ink);
            }
            finally
            {
                GUI.matrix = previousMatrix;
            }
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
                $"{total - completed} objectives remaining", 12, Ink);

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
