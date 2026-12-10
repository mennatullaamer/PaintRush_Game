using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PaintRush
{
    [DisallowMultipleComponent]
    public sealed class PaintRushMainMenu : MonoBehaviour
    {
        [SerializeField] private Transform showcase;
        [SerializeField] private Light accentLight;
        private Quaternion showcaseRotation;
        private float accentIntensity;
        private PaintRushMenus menus;

        private void Awake()
        {
            // The existing title diorama uses a copy of the player prefab for its model.
            if (showcase != null)
            {
                showcaseRotation = showcase.localRotation;
                foreach (var input in showcase.GetComponentsInChildren<PlayerInput>(true))
                    input.enabled = false;
                foreach (var input in showcase.GetComponentsInChildren<StarterAssetsInputs>(true))
                    input.enabled = false;
                foreach (var movement in showcase.GetComponentsInChildren<ThirdPersonController>(true))
                    movement.enabled = false;
            }

            if (accentLight != null) accentIntensity = accentLight.intensity;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SetCursor();
            MenuAudio.EnterScene(true);
            menus = PaintRushMenus.Create(transform);
            menus.ShowTitle(this);
        }

        private void Update()
        {
            float time = Time.unscaledTime;
            if (showcase != null)
                showcase.localRotation = showcaseRotation * Quaternion.Euler(0f, Mathf.Sin(time * .37f) * 7f, 0f);
            if (accentLight != null)
                accentLight.intensity = accentIntensity * (.92f + .08f * Mathf.Sin(time * 1.45f));
            if (!PaintRushNavigation.IsLoading && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                menus.TryBack();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused && !PaintRushNavigation.IsLoading) SetCursor();
        }

        private static void SetCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void StartGame() => PaintRushNavigation.Load(PaintRushNavigation.GameplayPath);

        public void QuitGame()
        {
            MenuAudio.SaveSettings();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
