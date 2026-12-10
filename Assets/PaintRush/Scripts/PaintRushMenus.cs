using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PaintRush
{
    public sealed class PaintRushMenus : MonoBehaviour
    {
        public static readonly Color32 Steel = new(66, 88, 105, 255);
        private static readonly Color32 Ink = new(240, 247, 252, 255);
        private static readonly Color32 Muted = new(174, 193, 208, 255);
        private static readonly Color32 Metal = new(12, 23, 34, 249);
        private static readonly Color32 Blue = new(73, 180, 255, 255);
        private static readonly Color32 Red = new(255, 102, 111, 255);
        private static readonly Color32 Gold = new(255, 202, 83, 255);

        private CanvasGroup group;
        private Image backdrop;
        private RectTransform card;
        private RectTransform safeArea;
        private Font font;
        private EventSystem eventSystem;
        private InputSystemUIInputModule inputModule;
        private InputAction moveAction;
        private InputAction submitAction;
        private bool focusConfigured;
        private bool previousDeselectOnBackgroundClick;
        private GameObject ownedEvents;
        private Selectable first;
        private Selectable last;
        private Action back;
        private bool animating;
        private bool titleLayout;
        private float cardWidth;
        private Image signal;
        private Color signalColor;

        public static PaintRushMenus Create(Transform owner)
        {
            var root = new GameObject("PaintRush Menus", typeof(RectTransform));
            root.transform.SetParent(owner, false);
            return root.AddComponent<PaintRushMenus>();
        }

        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            gameObject.AddComponent<GraphicRaycaster>();

            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            backdrop = ImageAt("Backdrop", transform, new Color32(5, 10, 17, 191));
            Stretch(backdrop.rectTransform);

            safeArea = NewRect("Safe Area", transform);
            eventSystem = FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                ownedEvents = new GameObject("Menu EventSystem");
                ownedEvents.SetActive(false);
                ownedEvents.transform.SetParent(transform, false);
                eventSystem = ownedEvents.AddComponent<EventSystem>();
                var module = ownedEvents.AddComponent<InputSystemUIInputModule>();
                module.AssignDefaultActions();
            }
            inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        }

        private void ConfigureMenuFocus()
        {
            if (inputModule == null || focusConfigured) return;

            // A missed click has no Selectable to replace the keyboard focus.
            previousDeselectOnBackgroundClick = inputModule.deselectOnBackgroundClick;
            inputModule.deselectOnBackgroundClick = false;
            moveAction = inputModule.move?.action;
            submitAction = inputModule.submit?.action;
            if (moveAction != null) moveAction.performed += RecoverKeyboardFocus;
            if (submitAction != null) submitAction.performed += RecoverKeyboardFocus;
            focusConfigured = true;
        }

        private void ReleaseMenuFocus()
        {
            if (!focusConfigured) return;

            if (moveAction != null) moveAction.performed -= RecoverKeyboardFocus;
            if (submitAction != null) submitAction.performed -= RecoverKeyboardFocus;
            if (inputModule != null)
                inputModule.deselectOnBackgroundClick = previousDeselectOnBackgroundClick;
            moveAction = submitAction = null;
            focusConfigured = false;
        }

        private void RecoverKeyboardFocus(InputAction.CallbackContext context)
        {
            if (context.action == moveAction && context.ReadValue<Vector2>().sqrMagnitude < .01f)
                return;
            if (animating || !group.interactable || PaintRushNavigation.IsLoading || eventSystem == null ||
                eventSystem.currentSelectedGameObject != null || first == null || !first.IsInteractable())
                return;

            eventSystem.SetSelectedGameObject(first.gameObject);
        }

        private void OnDisable() => ReleaseMenuFocus();

        private void Update()
        {
            if (card == null) return;
            Rect safe = Screen.safeArea;
            safeArea.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            float space = safeArea.rect.width;
            card.anchoredPosition = new Vector2(titleLayout ? -Mathf.Max(0f, space - cardWidth) * .36f : 0f, 0f);
            if (signal != null)
            {
                var tint = signalColor;
                tint.a = .72f + .28f * Mathf.Sin(Time.unscaledTime * 3f);
                signal.color = tint;
            }
        }

        public void ShowTitle(PaintRushMainMenu menu) => Open(() => BuildTitle(menu));

        private void BuildTitle(PaintRushMainMenu menu)
        {
            MakeCard("Title", 590f, 620f, Blue, true);
            TextAt("Paint", "PAINT", 72f, 87f, 66, Ink, true);
            TextAt("Rush", "RUSH", 149f, 87f, 76, Gold, true);
            TextAt("Tagline", "Bring the factory back to life.", 267f, 31f, 24, Ink);
            ButtonAt("Start Game", 334f, Blue, menu.StartGame);
            ButtonAt("How to Play", 397f, Gold, () => Help(() => BuildTitle(menu)));
            ButtonAt("Settings", 460f, Blue, () => Settings(() => BuildTitle(menu)));
            ButtonAt("Quit Game", 523f, Red, () => Confirm("Quit PaintRush?", "Exit the game.", "Quit Game", menu.QuitGame, () => BuildTitle(menu)));
        }

        public void ShowPause(GameManager game) => Open(() => BuildPause(game));

        private void BuildPause(GameManager game)
        {
            MakeCard("Pause", 600f, 586f, Blue);
            Header("Paused", "Factory operations are on hold.", Blue);
            back = game.Resume;
            ButtonAt("Resume Game", 176f, Blue, game.Resume);
            ButtonAt("Restart", 239f, Gold, () => Confirm("Restart this run?", "Your current progress will be lost.", "Restart",
                game.RestartCurrentScene, () => BuildPause(game)));
            ButtonAt("How to Play", 302f, Blue, () => Help(() => BuildPause(game)));
            ButtonAt("Settings", 365f, Blue, () => Settings(() => BuildPause(game)));
            ButtonAt("Main Menu", 428f, Red, () => Confirm("Return to Main Menu?", "Your current progress will be lost.", "Main Menu",
                game.GoToMainMenu, () => BuildPause(game)));
            TextAt("Pause shortcut", "Esc  Resume Game", 513f, 29f, 17, Muted);
        }

        public void ShowResult(GameManager game, FactoryDistrictRestoration restoration)
        {
            Open(() =>
            {
                bool won = game.state == GameState.Won;
                Color accent = won ? Gold : Red;
                MakeCard(won ? "Victory" : "Defeat", 650f, 527f, accent);
                Header(won ? "Mission Complete" : "Mission Failed",
                    game.EndMessage, accent);
                int seconds = Mathf.Max(0, Mathf.CeilToInt(game.RemainingTime));
                Stat("Energy Cells", $"{game.EnergyCellCount} / {game.TotalEnergyCells}", 0, accent);
                Stat("Time Remaining", $"{seconds / 60:00}:{seconds % 60:00}", 1, Blue);
                if (restoration != null)
                    Stat("Sectors Restored", $"{restoration.CompletedRegions} / {restoration.TotalRegions}", 2, Gold);
                ButtonAt(won ? "Play Again" : "Try Again", 326f, accent, game.RestartCurrentScene);
                ButtonAt("Main Menu", 395f, Blue, game.GoToMainMenu);
                TextAt("Restart shortcut", "R  Restart", 466f, 28f, 17, Muted);
            });
        }

        private void Settings(Action parent)
        {
            Navigate(() =>
            {
                MakeCard("Settings", 610f, 524f, Blue);
                Header("Settings", "Audio", Blue);
                back = () => { MenuAudio.SaveSettings(); Navigate(parent, MenuCue.Back); };
                Volume("Master Volume", "Master", MenuAudio.Master, 158f);
                Volume("Music Volume", "Music", MenuAudio.Music, 238f);
                Volume("Sound Effects Volume", "Sfx", MenuAudio.Sfx, 318f);
                ButtonAt("Back", 421f, Blue, () => TryBack(), false);
            });
        }

        private void Help(Action parent)
        {
            Navigate(() =>
            {
                MakeCard("How to Play", 930f, 690f, Gold);
                Header("How to Play", "Restore the Factory Core and reach the exit.", Gold);
                back = () => Navigate(parent, MenuCue.Back);
                HelpRow("WASD / Mouse", "Move / Look", 161f);
                HelpRow("Left Shift / Space", "Sprint / Jump", 203f);
                HelpRow("RMB / LMB", "Aim / Shoot paint", 245f);
                HelpRow("Q / Mouse wheel", "Switch paint colors", 287f);
                HelpRow("E near a refill tank", "Refill paint. Walking into the tank's trigger also works.", 329f);
                PaintCard("Red", "Clear barriers and repair machinery.", Red, 0);
                PaintCard("Blue", "Cool machinery and temporarily freeze patrols or moving platforms.", Blue, 1);
                PaintCard("Yellow", "Power equipment and reveal routes.", Gold, 2);
                TextAt("Mission objective", "Collect all five Energy Cells within 10 minutes. Avoid active patrols. Approach the Factory Core, then enter the open exit.", 536f, 69f, 19, Ink);
                ButtonAt("Back", 610f, Gold, () => TryBack(), false);
            });
        }

        private void Confirm(string title, string description, string action, Action accept, Action parent)
        {
            Navigate(() =>
            {
                MakeCard("Confirmation", 630f, 358f, Red);
                Header(title, description, Red);
                back = () => Navigate(parent, MenuCue.Back);
                ButtonAt("Cancel", 174f, Blue, () => TryBack(), false);
                ButtonAt(action, 239f, Red, accept);
            });
        }

        public bool TryBack()
        {
            if (back == null || PaintRushNavigation.IsLoading) return false;
            if (!animating) back();
            return true;
        }

        private void Open(Action build)
        {
            StopAllCoroutines();
            if (ownedEvents != null) ownedEvents.SetActive(true);
            ConfigureMenuFocus();
            StartCoroutine(Swap(build, card != null));
        }

        private void Navigate(Action build, MenuCue cue = MenuCue.Open)
        {
            if (animating || PaintRushNavigation.IsLoading) return;
            MenuAudio.Play(cue);
            StartCoroutine(Swap(build, true));
        }

        public void Hide()
        {
            StopAllCoroutines();
            if (card != null) StartCoroutine(Swap(null, true));
        }

        private IEnumerator Swap(Action build, bool fadeOut)
        {
            animating = true;
            group.interactable = false;
            if (eventSystem != null && eventSystem.currentSelectedGameObject != null &&
                eventSystem.currentSelectedGameObject.transform.IsChildOf(transform))
                eventSystem.SetSelectedGameObject(null);

            if (fadeOut) yield return Animate(group.alpha, 0f, .11f);
            if (card != null)
            {
                card.gameObject.SetActive(false);
                Destroy(card.gameObject);
                card = null;
            }

            back = null;
            if (build == null)
            {
                group.blocksRaycasts = false;
                ReleaseMenuFocus();
                if (ownedEvents != null) ownedEvents.SetActive(false);
            }
            else
            {
                first = last = null;
                build();
                group.blocksRaycasts = true;
                yield return Animate(0f, 1f, .22f);
                group.interactable = true;
                if (eventSystem != null && first != null)
                    eventSystem.SetSelectedGameObject(first.gameObject);
            }
            animating = false;
        }

        private IEnumerator Animate(float from, float to, float duration)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.SmoothStep(from, to, elapsed / duration);
                if (card != null) card.localScale = Vector3.one * Mathf.Lerp(.965f, 1f, group.alpha);
                yield return null;
            }
            group.alpha = to;
            if (card != null) card.localScale = Vector3.one * Mathf.Lerp(.965f, 1f, to);
        }

        private void MakeCard(string title, float width, float height, Color accent, bool left = false)
        {
            titleLayout = left;
            cardWidth = width;
            backdrop.color = left ? new Color32(5, 10, 17, 65) : new Color32(5, 10, 17, 201);
            card = ImageAt(title, safeArea, Steel).rectTransform;
            card.sizeDelta = new Vector2(width, height);
            var surface = ImageAt("Metal panel", card, Metal);
            Stretch(surface.rectTransform, 2f);
            signal = ImageAt("Energy strip", card, accent);
            signalColor = accent;
            Place(signal.rectTransform, 2f, 2f, width - 4f, 4f);
            Color[] paints = { Red, Blue, Gold };
            for (int i = 0; i < paints.Length; i++)
                Place(ImageAt("Paint swatch " + (i + 1), card, paints[i]).rectTransform, 36f + i * 39f, 32f, 31f, 4f);
            Place(ImageAt("Lower rail", card, Steel).rectTransform, 36f, height - 22f, width - 72f, 1f);
        }

        private void Header(string title, string description, Color accent)
        {
            TextAt("Heading", title, 54f, 58f, 40, Ink, true);
            TextAt("Description", description, 116f, 34f, 21, accent);
        }

        private void HelpRow(string keys, string description, float top)
        {
            MakeText(card, keys, keys, 36f, top, 305f, 35f, 19, Ink, true);
            MakeText(card, description, description, 354f, top, 540f, 35f, 18, Muted);
        }

        private void PaintCard(string title, string description, Color tint, int column)
        {
            float left = 36f + column * 292f;
            Place(ImageAt(title + " panel", card, new Color32(21, 37, 51, 255)).rectTransform, left, 398f, 274f, 125f);
            Place(ImageAt(title + " rail", card, tint).rectTransform, left, 398f, 3f, 125f);
            MakeText(card, title, title + " paint", left + 14f, 408f, 244f, 29f, 23, tint, true);
            MakeText(card, title + " instructions", description, left + 14f, 440f, 244f, 70f, 18, Ink);
        }

        private void Stat(string title, string value, int column, Color tint)
        {
            float left = 36f + column * 196f;
            Place(ImageAt(title + " panel", card, new Color32(21, 37, 51, 255)).rectTransform, left, 191f, 184f, 100f);
            MakeText(card, title, title, left + 12f, 200f, 159f, 28f, 16, Muted, true);
            MakeText(card, title + " value", value, left + 12f, 228f, 159f, 42f, 31, tint, true);
        }

        private void ButtonAt(string title, float top, Color accent, Action action, bool click = true)
        {
            float width = cardWidth - 72f;
            var shell = ImageAt(title, card, Steel, true);
            Place(shell.rectTransform, 36f, top, width, 51f);
            var surface = ImageAt("Button surface", shell.transform, new Color32(20, 35, 49, 255));
            Stretch(surface.rectTransform, 2f);
            Place(ImageAt("Button paint rail", shell.transform, accent).rectTransform, 11f, 11f, 4f, 29f);
            MakeText(shell.transform, "Label", title, 29f, 3f, width - 63f, 45f, 22, Ink, true);
            MakeText(shell.transform, "Arrow", ">", width - 35f, 3f, 26f, 45f, 23, accent);

            var button = shell.gameObject.AddComponent<PaintRushMenuButton>();
            button.targetGraphic = surface;
            button.Style(shell, accent);
            button.onClick.AddListener(() =>
            {
                if (animating || PaintRushNavigation.IsLoading) return;
                if (click) MenuAudio.Play(MenuCue.Click);
                action();
            });
            Register(button);
        }

        private void Volume(string title, string channel, float value, float top)
        {
            MakeText(card, title, title, 36f, top, 390f, 31f, 20, Ink, true);
            var number = MakeText(card, title + " value", $"{Mathf.RoundToInt(value * 100)}%", cardWidth - 110f, top, 73f, 31f, 18, Blue);
            number.alignment = TextAnchor.MiddleRight;
            var area = NewRect(title + " slider", card);
            Place(area, 36f, top + 34f, cardWidth - 72f, 29f);
            var rail = ImageAt("Track", area, Steel, true);
            Stretch(rail.rectTransform);
            var inset = NewRect("Handle travel", area);
            Stretch(inset, 10f);
            var fill = ImageAt("Level", inset, new Color32(42, 112, 159, 255));
            Stretch(fill.rectTransform);
            var handle = ImageAt("Handle", inset, Blue, true);
            handle.rectTransform.sizeDelta = new Vector2(20f, 24f);
            var slider = area.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(next =>
            {
                MenuAudio.SetVolume(channel, next);
                number.text = $"{Mathf.RoundToInt(next * 100)}%";
            });
            var events = area.gameObject.AddComponent<EventTrigger>();
            var preview = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            preview.callback.AddListener(_ => MenuAudio.Play(MenuCue.Click));
            events.triggers.Add(preview);
            Register(slider);
        }

        private void Register(Selectable control)
        {
            control.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = last };
            if (last != null)
            {
                Navigation nav = last.navigation;
                nav.selectOnDown = control;
                last.navigation = nav;
            }
            if (first == null) first = control;
            last = control;
        }

        private void TextAt(string name, string value, float top, float height, int size, Color color, bool bold = false)
            => MakeText(card, name, value, 36f, top, cardWidth - 72f, height, size, color, bold);

        private Text MakeText(Transform parent, string name, string value, float x, float y, float width, float height,
            int size, Color tint, bool bold = false)
        {
            var rect = NewRect(name, parent);
            Place(rect, x, y, width, height);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = TextAnchor.MiddleLeft;
            text.text = value;
            text.color = tint;
            text.raycastTarget = false;
            return text;
        }

        private static Image ImageAt(string name, Transform parent, Color tint, bool raycast = false)
        {
            var image = NewRect(name, parent).gameObject.AddComponent<Image>();
            image.color = tint;
            image.raycastTarget = raycast;
            return image;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Place(RectTransform rect, float x, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
        }
    }
}
