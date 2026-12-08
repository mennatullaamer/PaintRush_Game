#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PaintRush.Editor
{
    /// <summary>
    /// Phase 5 Editor Tool: Tools/PaintRush/Make Scene Gray
    /// - Verifies URP render pipeline.
    /// - Converts factory renderers to shared PaintRush/URP Colorable Lit materials
    ///   under Assets/PaintRush/Materials/Colorable/ without modifying original material assets.
    /// - Attaches Colorable to eligible factory objects while strictly excluding Robo (Player),
    ///   UI, projectile effects, Enemies, ColorBarrel refill stations, ColorCore Energy Cells,
    ///   and essential puzzle indicators.
    /// - Cleans up any previously mis-assigned Colorable/gray materials on excluded objects,
    ///   wires PaintableTarget onto Zone A/B/C interactive mechanisms & platforms, and clears
    ///   BatchingStatic on interactive Colorable targets so MaterialPropertyBlock reveals work.
    /// </summary>
    public static class MakeSceneGrayEditor
    {
        public const string ColorableMaterialsDir = "Assets/PaintRush/Materials/Colorable";
        public const string ColorableShaderName = "PaintRush/URP Colorable Lit";

        private static readonly int SaturationId = Shader.PropertyToID("_Saturation");
        private static readonly int RevealRadiusId = Shader.PropertyToID("_RevealRadius");
        private static readonly int RevealSoftnessId = Shader.PropertyToID("_RevealSoftness");

        [MenuItem("Tools/PaintRush/Make Scene Gray")]
        public static void MakeSceneGray()
        {
            if (!VerifyRenderPipeline()) return;

            Shader colorableShader = Shader.Find(ColorableShaderName);
            if (colorableShader == null)
            {
                Debug.LogError("[PaintRush] Could not find shader '" + ColorableShaderName + "'. Wait for shader compilation to finish.");
                return;
            }

            FactoryPrefabLibraryBuilder.EnsureFolder(ColorableMaterialsDir);
            FactoryColorManager.ClearGlobalWaveUniforms();

            RestoreExcludedObjects();
            WireInteractiveMachinesAndPlatforms();

            Dictionary<Material, Material> matCache = new Dictionary<Material, Material>();
            Renderer[] allRenderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            int processedRenderers = 0;
            int addedColorables = 0;
            int skippedRenderers = 0;

            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer r = allRenderers[i];
                if (ShouldSkip(r))
                {
                    skippedRenderers++;
                    continue;
                }

                Material[] shared = r.sharedMaterials;
                if (shared == null || shared.Length == 0) continue;

                bool matChanged = false;
                Material[] updated = new Material[shared.Length];
                for (int m = 0; m < shared.Length; m++)
                {
                    Material orig = shared[m];
                    if (orig == null)
                    {
                        updated[m] = null;
                        continue;
                    }

                    if (orig.shader == colorableShader)
                    {
                        updated[m] = orig;
                        continue;
                    }

                    Material converted = GetOrCreateColorableMaterial(orig, colorableShader, matCache);
                    updated[m] = converted;
                    if (converted != orig) matChanged = true;
                }

                if (matChanged)
                {
                    Undo.RecordObject(r, "Assign Colorable Material");
                    r.sharedMaterials = updated;
                    EditorUtility.SetDirty(r);
                }

                GameObject targetHost = ResolveColorableHost(r.gameObject);
                if (targetHost != null && !HostIsExcluded(targetHost))
                {
                    if (targetHost.GetComponent<Colorable>() == null && targetHost.GetComponentInParent<Colorable>() == null)
                    {
                        Undo.AddComponent<Colorable>(targetHost);
                        addedColorables++;
                    }

                    // Ensure per-object MaterialPropertyBlock reveal is never blocked by Static Batching on interactive targets.
                    if (targetHost.GetComponent<IPaintable>() != null || targetHost.GetComponentInChildren<IPaintable>(true) != null)
                        ClearBatchingStaticRecursive(targetHost);
                }

                processedRenderers++;
            }

            if (Object.FindFirstObjectByType<FactoryColorManager>() == null)
            {
                GameObject mgr = new GameObject("FactoryColorManager");
                mgr.AddComponent<FactoryColorManager>();
                Undo.RegisterCreatedObjectUndo(mgr, "Create FactoryColorManager");
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[PaintRush] Make Scene Gray complete: {processedRenderers} renderers processed, {addedColorables} Colorable added, {skippedRenderers} excluded, {matCache.Count} shared Colorable materials.");
        }

        [MenuItem("Tools/PaintRush/Preview Full Color (Global Wave)")]
        public static void PreviewFullColor()
        {
            Shader.SetGlobalVector("_PR_GlobalRevealCenter", Vector4.zero);
            Shader.SetGlobalFloat("_PR_GlobalRevealRadius", 999f);
            Shader.SetGlobalFloat("_PR_GlobalRevealSoftness", 1f);
            SceneView.RepaintAll();
        }

        [MenuItem("Tools/PaintRush/Reset Gray Preview (Global Wave)")]
        public static void ResetGrayPreview()
        {
            FactoryColorManager.ClearGlobalWaveUniforms();
            SceneView.RepaintAll();
        }

        [MenuItem("Tools/PaintRush/Test Phase 5 Wave (Play Mode Only)")]
        public static void TestPhase5WavePlayMode()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[PaintRush] Enter Play Mode first to test the live color reveal wave.");
                return;
            }

            GameObject transformer = GameObject.Find("MainTransformer_Assembly");
            Vector3 origin = transformer != null ? transformer.transform.position : Vector3.zero;
            FactoryColorManager.ResetAllToGray();
            FactoryColorManager.RevealAll(origin);
            Debug.Log("[PaintRush] Triggered FactoryColorManager.RevealAll from " + origin);
        }

        private static void RestoreExcludedObjects()
        {
            // Restore original materials on any excluded objects (ColorCore, ColorBarrel, Enemy, ColorBeacon)
            // and remove Colorable from them if an earlier pass added it.
            Colorable[] existing = Object.FindObjectsByType<Colorable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null && HostIsExcluded(existing[i].gameObject))
                    Undo.DestroyObjectImmediate(existing[i]);
            }

            Renderer[] all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                Renderer r = all[i];
                if (!ShouldSkip(r)) continue;

                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null || !mat.name.EndsWith("_Colorable")) continue;

                    string origName = mat.name.Substring(0, mat.name.Length - "_Colorable".Length);
                    Material restored = FindOriginalMaterialByName(origName);
                    if (restored != null)
                    {
                        mats[m] = restored;
                        changed = true;
                    }
                }
                if (changed)
                {
                    Undo.RecordObject(r, "Restore Excluded Original Material");
                    r.sharedMaterials = mats;
                    EditorUtility.SetDirty(r);
                }
            }
        }

        private static Material FindOriginalMaterialByName(string matName)
        {
            string[] searchPaths =
            {
                "Assets/Materials/" + matName + ".mat",
                "Assets/PaintRush/Materials/" + matName + ".mat"
            };
            foreach (string p in searchPaths)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m != null) return m;
            }
            return null;
        }

        private static void WireInteractiveMachinesAndPlatforms()
        {
            // Ensure tagged gameplay objects have PaintableTarget
            string[] tagged = { "WoodenBox", "RedBarrier", "BouncePad", "HiddenPlatform", "MovingPlatform", "Enemy" };
            foreach (string tag in tagged)
            {
                foreach (GameObject go in GameObject.FindGameObjectsWithTag(tag))
                {
                    if (go.GetComponent<PaintableTarget>() == null)
                        Undo.AddComponent<PaintableTarget>(go);
                    ClearBatchingStaticRecursive(go);
                }
            }

            // Wire designated permanent Repair (Red), Cool (Blue), Power (Yellow) machines in Zones B & C
            EnsureMachineMode("Machine_ZoneB_ConveyorCtrl", PaintableTarget.TargetMode.PermanentRepairRed);
            EnsureMachineMode("Machine_ZoneB_Cooler", PaintableTarget.TargetMode.PermanentCoolBlue);
            EnsureMachineMode("Machine_L", PaintableTarget.TargetMode.PermanentRepairRed);
            EnsureMachineMode("Machine_Window_L", PaintableTarget.TargetMode.PermanentCoolBlue);
            EnsureMachineMode("Machine_Fortified_R", PaintableTarget.TargetMode.PermanentPowerYellow);
            EnsureMachineMode("PuzzleNode_C_Red", PaintableTarget.TargetMode.PermanentRepairRed);
            EnsureMachineMode("PuzzleNode_C_Blue", PaintableTarget.TargetMode.PermanentCoolBlue);
            EnsureMachineMode("PuzzleNode_C_Yellow", PaintableTarget.TargetMode.PermanentPowerYellow);
        }

        private static void EnsureMachineMode(string objectName, PaintableTarget.TargetMode mode)
        {
            GameObject go = GameObject.Find(objectName);
            if (go == null) return;

            PaintableTarget pt = go.GetComponent<PaintableTarget>();
            if (pt == null) pt = Undo.AddComponent<PaintableTarget>(go);
            pt.SetMode(mode);
            SerializedObject so = new SerializedObject(pt);
            so.FindProperty("mode").enumValueIndex = (int)mode;
            so.ApplyModifiedProperties();

            ClearBatchingStaticRecursive(go);
            EditorUtility.SetDirty(go);
        }

        private static void ClearBatchingStaticRecursive(GameObject go)
        {
            StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go);
            if ((flags & StaticEditorFlags.BatchingStatic) != 0)
            {
                Undo.RecordObject(go, "Clear BatchingStatic for Colorable Target");
                GameObjectUtility.SetStaticEditorFlags(go, flags & ~StaticEditorFlags.BatchingStatic);
            }
            for (int i = 0; i < go.transform.childCount; i++)
                ClearBatchingStaticRecursive(go.transform.GetChild(i).gameObject);
        }

        private static bool VerifyRenderPipeline()
        {
            RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null)
            {
                Debug.LogWarning("[PaintRush] Built-in Render Pipeline detected (GraphicsSettings.currentRenderPipeline is null). PaintRushColorableLit requires URP.");
                return false;
            }

            Debug.Log($"[PaintRush] Active Render Pipeline verified: {rp.GetType().Name} ({rp.name}).");
            return true;
        }

        private static GameObject ResolveColorableHost(GameObject rendererGo)
        {
            GameObject prefabRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(rendererGo);
            return prefabRoot != null ? prefabRoot : rendererGo;
        }

        private static bool HostIsExcluded(GameObject host)
        {
            if (host == null) return true;
            if (host.CompareTag("Player") || host.GetComponentInParent<StarterAssets.ThirdPersonController>() != null) return true;
            if (host.GetComponentInParent<PaintGun>() != null) return true;
            if (host.GetComponentInParent<PaintShotEffectsPool>() != null) return true;
            if (host.CompareTag("Enemy") || host.GetComponentInParent<EnemyHit>() != null || host.GetComponentInChildren<EnemyHit>(true) != null) return true;
            if (host.GetComponentInParent<ColorBarrel>() != null || host.GetComponentInChildren<ColorBarrel>(true) != null) return true;
            if (host.GetComponentInParent<ColorCore>() != null || host.GetComponentInChildren<ColorCore>(true) != null) return true;
            if (host.GetComponentInParent<Canvas>() != null) return true;
            return false;
        }

        private static bool ShouldSkip(Renderer r)
        {
            if (r == null) return true;
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) return true;

            GameObject go = r.gameObject;
            int uiLayer = LayerMask.NameToLayer("UI");
            int playerLayer = LayerMask.NameToLayer("Player");

            if (uiLayer >= 0 && go.layer == uiLayer) return true;
            if (playerLayer >= 0 && go.layer == playerLayer) return true;
            if (go.GetComponentInParent<Canvas>() != null) return true;

            // Skip Robo, PaintGun, and Shot Effects
            if (go.CompareTag("Player") || go.transform.root.CompareTag("Player")) return true;
            if (go.GetComponentInParent<StarterAssets.ThirdPersonController>() != null) return true;
            if (go.GetComponentInParent<PaintGun>() != null) return true;
            if (go.GetComponentInParent<PaintShotEffectsPool>() != null) return true;

            // Skip Enemies, ColorBarrel Refill Stations, Energy Cells (ColorCore), and essential Puzzle Indicators
            if (go.CompareTag("Enemy") || go.GetComponentInParent<EnemyHit>() != null) return true;
            if (go.GetComponentInParent<ColorBarrel>() != null) return true;
            if (go.GetComponentInParent<ColorCore>() != null) return true;
            if (go.name.Contains("ColorBeacon") || go.name.Contains("GhostOutline") || go.name.Contains("TargetIndicator")) return true;

            return false;
        }

        private static Material GetOrCreateColorableMaterial(
            Material source,
            Shader colorableShader,
            Dictionary<Material, Material> cache)
        {
            if (cache.TryGetValue(source, out Material cached))
                return cached;

            string safeName = MakeSafeFileName(source.name);
            string matPath = $"{ColorableMaterialsDir}/{safeName}_Colorable.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);

            if (mat == null)
            {
                mat = new Material(colorableShader);
                mat.CopyPropertiesFromMaterial(source);
                mat.shader = colorableShader;
                CopyKeywords(source, mat);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                if (mat.shader != colorableShader) mat.shader = colorableShader;
                mat.CopyPropertiesFromMaterial(source);
                CopyKeywords(source, mat);
            }

            mat.SetFloat(SaturationId, 0f);
            mat.SetFloat(RevealRadiusId, 0f);
            mat.SetFloat(RevealSoftnessId, 0.8f);
            mat.enableInstancing = source.enableInstancing;

            EditorUtility.SetDirty(mat);
            cache[source] = mat;
            return mat;
        }

        private static void CopyKeywords(Material src, Material dst)
        {
            string[] possibleKeywords =
            {
                "_NORMALMAP", "_PARALLAXMAP", "_RECEIVE_SHADOWS_OFF",
                "_DETAIL_MULX2", "_DETAIL_SCALED", "_SURFACE_TYPE_TRANSPARENT",
                "_ALPHATEST_ON", "_ALPHAPREMULTIPLY_ON", "_ALPHAMODULATE_ON",
                "_EMISSION", "_METALLICSPECGLOSSMAP", "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A",
                "_OCCLUSIONMAP", "_SPECULARHIGHLIGHTS_OFF", "_ENVIRONMENTREFLECTIONS_OFF",
                "_SPECULAR_SETUP"
            };

            foreach (string kw in possibleKeywords)
            {
                if (src.IsKeywordEnabled(kw)) dst.EnableKeyword(kw);
                else dst.DisableKeyword(kw);
            }
        }

        private static string MakeSafeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name.Replace(" ", "_");
        }
    }
}
#endif
