using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PaintRush
{
    [DisallowMultipleComponent]
    public sealed class PaintRushMainMenu : MonoBehaviour
    {
        private const string GameplaySceneName = "ZoneA_SpatialBlockout";

        private static readonly Color Ink = new(0.94f, 0.97f, 1f, 1f);
        private static readonly Color Muted = new(0.57f, 0.66f, 0.75f, 1f);
        private static readonly Color Panel = new(0.025f, 0.043f, 0.064f, 0.94f);
        private static readonly Color Border = new(0.25f, 0.34f, 0.43f, 0.92f);
        private static readonly Color Red = new(0.96f, 0.24f, 0.31f, 1f);
        private static readonly Color Blue = new(0.16f, 0.64f, 1f, 1f);
        private static readonly Color Yellow = new(1f, 0.72f, 0.14f, 1f);

        private readonly float[] hover = new float[2];
        private readonly bool[] hovered = new bool[2];
        private float intro;
        private GUIStyle label;
        private bool startRequested;
        private StarterAssets.StarterAssetsInputs menuInput;
        private StarterAssets.ThirdPersonController menuController;
        private PlayerInput menuPlayerInput;

        private void Awake()
        {
            Time.timeScale = 1f;
            menuInput = FindFirstObjectByType<StarterAssets.StarterAssetsInputs>();
            if (menuInput != null)
                menuInput.cursorLocked = false;

            menuController = FindFirstObjectByType<StarterAssets.ThirdPersonController>();
            if (menuController != null)
                menuController.MovementLocked = true;

            menuPlayerInput = FindFirstObjectByType<PlayerInput>();
            if (menuPlayerInput != null)
            {
                menuPlayerInput.DeactivateInput();
                menuPlayerInput.enabled = false;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Debug.Log($"[PaintRush.MainMenu] Awake scene={SceneManager.GetActiveScene().name}; showcaseInput={(menuPlayerInput == null ? "missing" : "disabled")}; cursorLockedInput={(menuInput == null ? "missing" : menuInput.cursorLocked.ToString())}; cursor={Cursor.lockState}/{Cursor.visible}");
        }

        private void LateUpdate()
        {
            if (startRequested) return;

            if (menuInput == null)
                menuInput = FindFirstObjectByType<StarterAssets.StarterAssetsInputs>();
            if (menuInput != null)
                menuInput.cursorLocked = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus || startRequested) return;

            if (menuInput != null)
                menuInput.cursorLocked = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Debug.Log($"[PaintRush.MainMenu] Focus regained; cursorLockedInput={(menuInput == null ? "missing" : menuInput.cursorLocked.ToString())}; cursor={Cursor.lockState}/{Cursor.visible}");
        }

        private void Update()
        {
            if (startRequested)
            {
                startRequested = false;
                Debug.Log($"[PaintRush.MainMenu] Update consumed Start request; loading {GameplaySceneName}; cursor={Cursor.lockState}/{Cursor.visible}");
                SceneManager.sceneLoaded -= OnSceneLoaded;
                SceneManager.sceneLoaded += OnSceneLoaded;
                try
                {
                    Debug.Log($"[PaintRush.MainMenu] Calling SceneManager.LoadScene(\"{GameplaySceneName}\")");
                    SceneManager.LoadScene(GameplaySceneName);
                    Debug.Log($"[PaintRush.MainMenu] SceneManager.LoadScene returned; activeScene={SceneManager.GetActiveScene().name}");
                }
                catch (System.Exception exception)
                {
                    SceneManager.sceneLoaded -= OnSceneLoaded;
                    Debug.LogError($"[PaintRush.MainMenu] Scene load failed for {GameplaySceneName}: {exception}");
                }
                return;
            }

            float dt = Time.unscaledDeltaTime;
            intro = Mathf.MoveTowards(intro, 1f, dt * 1.15f);
            for (int i = 0; i < hover.Length; i++)
                hover[i] = Mathf.MoveTowards(hover[i], hovered[i] ? 1f : 0f, dt * 8f);
        }

        public void StartGame()
        {
            Debug.Log($"[PaintRush.MainMenu] StartGame callback; queued={startRequested}; cursor={Cursor.lockState}/{Cursor.visible}");
            if (startRequested)
                return;

            startRequested = true;
            Time.timeScale = 1f;
            Debug.Log("[PaintRush.MainMenu] Start request queued for next Update");
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != GameplaySceneName) return;

            Debug.Log($"[PaintRush.MainMenu] sceneLoaded confirmed {scene.name}; mode={mode}; timeScale={Time.timeScale}; cursor={Cursor.lockState}/{Cursor.visible}; GameManager={(GameManager.Instance == null ? "missing" : GameManager.Instance.state.ToString())}");
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            if (Application.isPlaying)
                UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnGUI()
        {
            bool repaint = Event.current.type == EventType.Repaint;
            Rect safe = Screen.safeArea;
            float scale = Mathf.Clamp(Mathf.Min(safe.width / 1600f, safe.height / 900f), 0.48f, 1.2f);
            Vector2 center = new(safe.center.x, Screen.height - safe.center.y);
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;

            try
            {
                GUI.matrix = Matrix4x4.TRS(center, Quaternion.identity, new Vector3(scale, scale, 1f));
                GUI.color = new Color(1f, 1f, 1f, intro);

                if (repaint)
                    DrawBackgroundUI(safe, scale);

                float slide = Mathf.Lerp(-30f, 0f, Mathf.SmoothStep(0f, 1f, intro));
                float cardLeft = -safe.width / (2f * scale) + 40f;
                Rect card = new(cardLeft + slide, -362f, 610f, 724f);
                if (repaint)
                {
                    Fill(card, new Color(Border.r, Border.g, Border.b, Border.a * intro));
                    Fill(new Rect(card.x + 2, card.y + 2, card.width - 4, card.height - 4),
                        new Color(Panel.r, Panel.g, Panel.b, Panel.a * intro));
                    Fill(new Rect(card.x + 2, card.y + 2, card.width - 4, 4), Blue);
                    Fill(new Rect(card.x + 34, card.y + 40, 43, 5), Red);
                    Fill(new Rect(card.x + 81, card.y + 40, 43, 5), Blue);
                    Fill(new Rect(card.x + 128, card.y + 40, 43, 5), Yellow);
                    Fill(new Rect(card.x + 34, card.y + 102, 2, 144), Blue);
                    Fill(new Rect(card.x + 34, card.y + 264, card.width - 68, 1), Border);
                    Fill(new Rect(card.x + 34, card.y + 622, card.width - 68, 1), Border);
                }

                Text(new Rect(card.x + 54, card.y + 77, 470, 28),
                    "PAINT SYSTEMS  /  FACTORY RESTORATION", 11, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
                Text(new Rect(card.x + 54, card.y + 119, 470, 59), "PAINT", 47, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
                Text(new Rect(card.x + 54, card.y + 174, 470, 73), "RUSH", 64, Yellow, FontStyle.Bold, TextAnchor.MiddleLeft);
                Text(new Rect(card.x + 54, card.y + 285, 470, 33), "BRING THE FACTORY BACK TO LIFE.", 17, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
                Text(new Rect(card.x + 54, card.y + 322, 470, 44),
                    "Restore power. Reclaim the color. Find your way\nthrough the factory and bring every system online.",
                    13, Muted, FontStyle.Normal, TextAnchor.UpperLeft);

                Rect start = new(card.x + 48, card.y + 408, 478, 64);
                Rect quit = new(card.x + 48, card.y + 491, 478, 58);
                bool startClicked = MenuButton(start, "START GAME", "ENTER THE FACTORY", Blue, 0, repaint);
                bool quitClicked = MenuButton(quit, "QUIT GAME", "EXIT PAINTRUSH", Red, 1, repaint);

                if (repaint)
                {
                    Fill(new Rect(card.x + 54, card.y + 577, 7, 7), Red);
                    Fill(new Rect(card.x + 65, card.y + 577, 7, 7), Blue);
                    Fill(new Rect(card.x + 76, card.y + 577, 7, 7), Yellow);
                }
                Text(new Rect(card.x + 94, card.y + 568, 390, 24), "THREE PAINTS. ONE FACTORY TO RESTORE.",
                    10, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);
                Text(new Rect(card.x + 44, card.y + 652, 270, 22), "PAINTRUSH  /  v1.0", 10, Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
                Text(new Rect(card.x + 314, card.y + 652, 248, 22), "BUILT FOR RESTORATION", 9, Muted, FontStyle.Normal, TextAnchor.MiddleRight);

                if (startClicked) StartGame();
                else if (quitClicked) QuitGame();
            }
            finally
            {
                GUI.color = previousColor;
                GUI.matrix = previousMatrix;
            }
        }

        private bool MenuButton(Rect rect, string title, string subtitle, Color accent, int index, bool repaint)
        {
            bool isHovered = rect.Contains(Event.current.mousePosition);
            hovered[index] = isHovered;
            float amount = hover[index];

            if (index == 0 && (Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseUp))
                Debug.Log($"[PaintRush.MainMenu] Start button mouse {Event.current.type}; pos={Event.current.mousePosition}; rect={rect}; inside={rect.Contains(Event.current.mousePosition)}; cursor={Cursor.lockState}/{Cursor.visible}");

            if (repaint)
            {
                Fill(rect, Color.Lerp(Border, accent, amount * 0.65f));
                Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2),
                    Color.Lerp(new Color(0.045f, 0.072f, 0.099f, 0.98f), new Color(0.075f, 0.14f, 0.19f, 0.98f), amount));
                Fill(new Rect(rect.x + 16, rect.y + 12, 4, rect.height - 24), accent);
                Fill(new Rect(rect.x + rect.width - 31, rect.y + rect.height * 0.5f - 4, 8, 8),
                    new Color(accent.r, accent.g, accent.b, 0.55f + amount * 0.45f));
                Text(new Rect(rect.x + 36, rect.y + 5, rect.width - 80, 28), title, 16, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
                Text(new Rect(rect.x + 36, rect.y + 32, rect.width - 80, 18), subtitle, 9, Muted, FontStyle.Normal, TextAnchor.MiddleLeft);
            }

            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (index == 0 && clicked)
                Debug.Log($"[PaintRush.MainMenu] Start button GUI.Button returned true; event={Event.current.type}");
            return clicked;
        }

        private void DrawBackgroundUI(Rect safe, float scale)
        {
            float width = safe.width / scale;
            float height = safe.height / scale;
            Fill(new Rect(-width * 0.5f, -height * 0.5f, width, height), new Color(0.012f, 0.025f, 0.04f, 0.28f));

            float pulse = 0.45f + 0.25f * Mathf.Sin(Time.unscaledTime * 1.2f);
            Fill(new Rect(105f, -322f, 250f, 2f), new Color(Blue.r, Blue.g, Blue.b, pulse));
            Fill(new Rect(105f, -317f, 106f, 1f), new Color(Red.r, Red.g, Red.b, pulse * 0.75f));
            Fill(new Rect(215f, -317f, 106f, 1f), new Color(Yellow.r, Yellow.g, Yellow.b, pulse * 0.75f));
            Text(new Rect(105f, -352f, 335f, 20f), "SECTOR 01  /  FACTORY OPERATIONS", 9, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);

            float right = safe.width / (2f * scale) - 24f;
            Fill(new Rect(right - 245f, 326f, 245f, 1f), new Color(Border.r, Border.g, Border.b, 0.6f));
            Text(new Rect(right - 245f, 337f, 245f, 18f), "SYSTEMS READY  /  03 PAINT CHANNELS", 8, Muted, FontStyle.Normal, TextAnchor.MiddleRight);
        }

        private void Text(Rect rect, string value, int size, Color color, FontStyle style, TextAnchor alignment)
        {
            label ??= new GUIStyle(GUI.skin.label) { clipping = TextClipping.Clip, wordWrap = false };
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = alignment;
            label.normal.textColor = new Color(color.r, color.g, color.b, color.a * intro);
            GUI.Label(rect, value, label);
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

