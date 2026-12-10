using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PaintRush
{
    public sealed class PaintRushNavigation : MonoBehaviour
    {
        public const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
        public const string GameplayPath = "Assets/Scenes/SampleScene.unity";
        private static PaintRushNavigation current;
        private CanvasGroup curtain;
        private bool loading;

        public static bool IsLoading => current != null && current.loading;

        public static bool Load(string path, Action onAccepted = null)
        {
            if (IsLoading) return false;

            int index = SceneUtility.GetBuildIndexByScenePath(path);
#if UNITY_EDITOR
            bool editorScene = index < 0 && UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path) != null;
#else
            const bool editorScene = false;
#endif
            if (index < 0 && !editorScene)
            {
                Debug.LogError($"PaintRush could not load scene '{path}'. Check the active build scene list.");
                return false;
            }

            if (current == null)
                current = new GameObject("PaintRush Scene Transition", typeof(RectTransform)).AddComponent<PaintRushNavigation>();

            current.loading = true;
            onAccepted?.Invoke();
            MenuAudio.Play(MenuCue.Start);
            current.StartCoroutine(current.Transition(path, index));
            return true;
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            gameObject.AddComponent<GraphicRaycaster>();
            curtain = gameObject.AddComponent<CanvasGroup>();
            var cover = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            cover.transform.SetParent(transform, false);
            var rect = (RectTransform)cover.transform;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            cover.GetComponent<Image>().color = new Color32(7, 13, 21, 255);
        }

        private IEnumerator Transition(string path, int index)
        {
            curtain.blocksRaycasts = true;
            yield return Fade(0f, 1f, .20f);

            AsyncOperation operation = null;
            try
            {
#if UNITY_EDITOR
                if (index < 0)
                    operation = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                        path, new LoadSceneParameters(LoadSceneMode.Single));
                else
#endif
                    operation = SceneManager.LoadSceneAsync(index, LoadSceneMode.Single);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }

            if (operation != null)
                yield return operation;

            yield return Fade(1f, 0f, .28f);
            loading = false;
            curtain.blocksRaycasts = false;
            if (GameManager.Instance != null)
                GameManager.Instance.RefreshPresentation();
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                curtain.alpha = Mathf.SmoothStep(from, to, elapsed / duration);
                yield return null;
            }
            curtain.alpha = to;
        }
    }
}
