#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace PaintRush.Editor
{
    /// <summary>
    /// Ensures required PaintRush tags and layers exist in ProjectSettings/TagManager.asset.
    /// </summary>
    public static class PaintRushTagLayerSetup
    {
        private static readonly string[] RequiredTags =
        {
            "CinemachineTarget",
            "WoodenBox",
            "RedBarrier",
            "MovingPlatform",
            "BouncePad",
            "HiddenPlatform",
            "Enemy",
            "Paintable"
        };

        [MenuItem("Tools/PaintRush/Setup Tags and Layers")]
        public static void EnsureTagsAndLayers()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogWarning("[PaintRush] Could not load TagManager.asset.");
                return;
            }

            SerializedObject tagManager = new SerializedObject(assets[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            SerializedProperty layersProp = tagManager.FindProperty("layers");

            bool changed = false;

            foreach (string tag in RequiredTags)
            {
                if (!TagExists(tagsProp, tag))
                {
                    int idx = tagsProp.arraySize;
                    tagsProp.InsertArrayElementAtIndex(idx);
                    tagsProp.GetArrayElementAtIndex(idx).stringValue = tag;
                    changed = true;
                }
            }

            // Layer 8 is already used by Starter Assets PlayerArmature.prefab.
            changed |= EnsureLayerAt(layersProp, 8, "Player");
            changed |= EnsureLayerAt(layersProp, 9, "Paintable");

            if (changed)
            {
                tagManager.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                Debug.Log("[PaintRush] Tags and layers updated in TagManager.asset.");
            }
        }

        private static bool TagExists(SerializedProperty tagsProp, string tag)
        {
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                    return true;
            }
            return false;
        }

        private static bool EnsureLayerAt(SerializedProperty layersProp, int index, string layerName)
        {
            if (index < 0 || index >= layersProp.arraySize)
                return false;

            SerializedProperty elem = layersProp.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(elem.stringValue))
            {
                elem.stringValue = layerName;
                return true;
            }

            return false;
        }
    }
}
#endif
