using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PaintRush
{
    public sealed class PaintRushNavigation : MonoBehaviour
    {
        public const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
        public const string GameplayPath = "Assets/Scenes/SampleScene.unity";
        private static PaintRushNavigation current;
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
                current = new GameObject("PaintRush Scene Transition").AddComponent<PaintRushNavigation>();

            current.loading = true;
            onAccepted?.Invoke();
            MenuAudio.Play(MenuCue.Start);
            current.StartCoroutine(current.Transition(path, index));
            return true;
        }

        private void Awake() => DontDestroyOnLoad(gameObject);

        private IEnumerator Transition(string path, int index)
        {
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

            loading = false;
            if (GameManager.Instance != null)
                GameManager.Instance.RefreshPresentation();
        }
    }
}
