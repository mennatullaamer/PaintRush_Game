#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace PaintRush.Editor
{
    /// <summary>
    /// Editor tool: Tools/PaintRush/Scatter Props
    /// Scatters prop clusters across a zone area while respecting min spacing,
    /// keep-clear layer masks, and critical path width.
    /// </summary>
    public class ScatterPropsWindow : EditorWindow
    {
        [SerializeField] private Vector3 areaCenter = new Vector3(0f, 0f, -18f);
        [SerializeField] private Vector3 areaSize = new Vector3(42f, 4f, 11f);
        [SerializeField] private float floorY = 0f;

        [SerializeField] private float densityPer100SqM = 6f;
        [SerializeField] private bool useClusters = true;
        [SerializeField] private int clusterMinProps = 3;
        [SerializeField] private int clusterMaxProps = 6;
        [SerializeField] private float clusterRadius = 2.6f;

        [SerializeField] private int seed = 1337;
        [SerializeField] private float minSpacing = 1.6f;
        [SerializeField] private LayerMask keepClearPathMask = ~0;
        [SerializeField] private float criticalPathHalfWidth = 2.0f; // >= 4 m total center corridor
        [SerializeField] private bool snapRotation90 = true;
        [SerializeField] private Vector2 uniformScaleRange = new Vector2(0.95f, 1.05f);
        [SerializeField] private bool markStatic = true;

        [SerializeField] private Transform targetParent;
        [SerializeField] private string defaultParentName = "Dressing_Zone_Custom";
        [SerializeField] private List<GameObject> prefabs = new List<GameObject>();

        private Vector2 scrollPos;
        private SerializedObject so;
        private SerializedProperty prefabsProp;

        [MenuItem("Tools/PaintRush/Scatter Props")]
        public static void ShowWindow()
        {
            ScatterPropsWindow win = GetWindow<ScatterPropsWindow>("Scatter Props");
            win.minSize = new Vector2(360f, 520f);
            win.Show();
        }

        private void OnEnable()
        {
            so = new SerializedObject(this);
            prefabsProp = so.FindProperty("prefabs");
            SceneView.duringSceneGui += OnSceneGUI;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
        }

        private void OnGUI()
        {
            so.Update();
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            EditorGUILayout.LabelField("Area & Target", EditorStyles.boldLabel);
            areaCenter = EditorGUILayout.Vector3Field("Area Center", areaCenter);
            areaSize = EditorGUILayout.Vector3Field("Area Size", areaSize);
            floorY = EditorGUILayout.FloatField("Floor Y", floorY);
            targetParent = (Transform)EditorGUILayout.ObjectField("Target Parent", targetParent, typeof(Transform), true);
            defaultParentName = EditorGUILayout.TextField("Auto Parent Name", defaultParentName);

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Density & Clustering", EditorStyles.boldLabel);
            densityPer100SqM = EditorGUILayout.Slider("Density (per 100 m^2)", densityPer100SqM, 1f, 30f);
            useClusters = EditorGUILayout.Toggle("Group Into Clusters (3-7)", useClusters);
            if (useClusters)
            {
                EditorGUI.indentLevel++;
                clusterMinProps = EditorGUILayout.IntSlider("Min Props / Cluster", clusterMinProps, 2, 7);
                clusterMaxProps = EditorGUILayout.IntSlider("Max Props / Cluster", Mathf.Max(clusterMinProps, clusterMaxProps), clusterMinProps, 7);
                clusterRadius = EditorGUILayout.Slider("Cluster Radius", clusterRadius, 1.0f, 5.0f);
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Spacing & Keep-Clear Rules", EditorStyles.boldLabel);
            seed = EditorGUILayout.IntField("Seed", seed);
            minSpacing = EditorGUILayout.Slider("Min Spacing (m)", minSpacing, 0.5f, 5f);
            keepClearPathMask = LayerMaskField("Keep-Clear Path Mask", keepClearPathMask);
            criticalPathHalfWidth = EditorGUILayout.Slider("Center Path Keep-Clear Half-W", criticalPathHalfWidth, 0f, 5f);
            snapRotation90 = EditorGUILayout.Toggle("Snap Y Rotation 90 deg", snapRotation90);
            uniformScaleRange = EditorGUILayout.Vector2Field("Scale Jitter Range", uniformScaleRange);
            markStatic = EditorGUILayout.Toggle("Mark Placed Props Static", markStatic);

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Prefab List", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Load Storage Props")) LoadStorageDefaults();
            if (GUILayout.Button("Load Conveyor Props")) LoadConveyorDefaults();
            if (GUILayout.Button("Load Machine Props")) LoadMachineDefaults();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.PropertyField(prefabsProp, new GUIContent("Prefabs"), true);

            EditorGUILayout.Space(10);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Scatter Props", GUILayout.Height(32)))
            {
                ScatterNow();
            }
            if (GUILayout.Button("Clear Target Parent (Undo)", GUILayout.Height(32)))
            {
                ClearTargetParent();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndScrollView();
            so.ApplyModifiedProperties();
        }

        private void OnSceneGUI(SceneView sceneView)
        {
            Handles.color = new Color(0.2f, 0.85f, 1f, 0.8f);
            Vector3 drawCenter = new Vector3(areaCenter.x, floorY + areaSize.y * 0.5f, areaCenter.z);
            Handles.DrawWireCube(drawCenter, areaSize);

            if (criticalPathHalfWidth > 0f)
            {
                Handles.color = new Color(1f, 0.35f, 0.25f, 0.75f);
                Vector3 pathCenter = new Vector3(0f, floorY + 0.25f, areaCenter.z);
                Vector3 pathSize = new Vector3(criticalPathHalfWidth * 2f, 0.5f, areaSize.z);
                Handles.DrawWireCube(pathCenter, pathSize);
            }
        }

        private void ScatterNow()
        {
            List<GameObject> validPrefabs = new List<GameObject>();
            foreach (GameObject p in prefabs)
                if (p != null) validPrefabs.Add(p);

            if (validPrefabs.Count == 0)
            {
                EditorUtility.DisplayDialog("Scatter Props", "Prefab list is empty. Add prefabs or click a Load preset button.", "OK");
                return;
            }

            Transform parent = EnsureTargetParent();
            System.Random rng = new System.Random(seed);

            float areaSqM = Mathf.Max(1f, areaSize.x * areaSize.z);
            int targetCount = Mathf.Max(1, Mathf.RoundToInt(areaSqM / 100f * densityPer100SqM));

            List<Vector3> placedPositions = new List<Vector3>();
            for (int i = 0; i < parent.childCount; i++)
                placedPositions.Add(parent.GetChild(i).position);

            int placed = 0;
            int attempts = 0;
            int maxAttempts = targetCount * 20;

            while (placed < targetCount && attempts < maxAttempts)
            {
                attempts++;
                float cx = areaCenter.x + ((float)rng.NextDouble() - 0.5f) * areaSize.x;
                float cz = areaCenter.z + ((float)rng.NextDouble() - 0.5f) * areaSize.z;
                Vector3 anchor = new Vector3(cx, floorY, cz);

                if (IsBlocked(anchor, placedPositions, minSpacing))
                    continue;

                if (!useClusters)
                {
                    if (SpawnOne(validPrefabs, rng, anchor, parent))
                    {
                        placedPositions.Add(anchor);
                        placed++;
                    }
                }
                else
                {
                    int clusterTarget = rng.Next(clusterMinProps, clusterMaxProps + 1);
                    for (int c = 0; c < clusterTarget && placed < targetCount; c++)
                    {
                        float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                        float dist = (c == 0) ? 0f : (float)(0.65 + rng.NextDouble() * (clusterRadius - 0.65f));
                        Vector3 pos = anchor + new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);

                        if (!InsideArea(pos) || IsBlocked(pos, placedPositions, minSpacing))
                            continue;

                        if (SpawnOne(validPrefabs, rng, pos, parent))
                        {
                            placedPositions.Add(pos);
                            placed++;
                        }
                    }
                }
            }

            Undo.CollapseUndoOperations(Undo.GetCurrentGroup());
            Debug.Log($"[PaintRush] Scatter Props placed {placed} objects under '{parent.name}' (seed={seed}).");
        }

        private bool InsideArea(Vector3 pos)
        {
            float hx = areaSize.x * 0.5f;
            float hz = areaSize.z * 0.5f;
            return pos.x >= areaCenter.x - hx && pos.x <= areaCenter.x + hx &&
                   pos.z >= areaCenter.z - hz && pos.z <= areaCenter.z + hz;
        }

        private bool IsBlocked(Vector3 pos, List<Vector3> existing, float spacing)
        {
            if (criticalPathHalfWidth > 0f && Mathf.Abs(pos.x) < criticalPathHalfWidth)
                return true;

            float sqSpacing = spacing * spacing;
            for (int i = 0; i < existing.Count; i++)
            {
                Vector3 d = existing[i] - pos;
                d.y = 0f;
                if (d.sqrMagnitude < sqSpacing)
                    return true;
            }

            if (keepClearPathMask.value != 0)
            {
                Collider[] hits = Physics.OverlapSphere(pos + Vector3.up * 0.9f, spacing * 0.45f, keepClearPathMask, QueryTriggerInteraction.Collide);
                for (int i = 0; i < hits.Length; i++)
                {
                    // Ignore the floor plane itself.
                    if (hits[i].gameObject.name == "Plane") continue;
                    return true;
                }
            }

            return false;
        }

        private bool SpawnOne(List<GameObject> validPrefabs, System.Random rng, Vector3 pos, Transform parent)
        {
            GameObject prefab = validPrefabs[rng.Next(0, validPrefabs.Count)];
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (instance == null)
                instance = Instantiate(prefab, parent);

            instance.transform.position = pos;
            float rotY = snapRotation90 ? rng.Next(0, 4) * 90f : (float)(rng.NextDouble() * 360.0);
            instance.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            float minS = Mathf.Min(uniformScaleRange.x, uniformScaleRange.y);
            float maxS = Mathf.Max(uniformScaleRange.x, uniformScaleRange.y);
            float s = minS + (float)rng.NextDouble() * (maxS - minS);
            instance.transform.localScale = Vector3.one * s;

            if (markStatic)
                GameObjectUtility.SetStaticEditorFlags(instance, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);

            Undo.RegisterCreatedObjectUndo(instance, "Scatter Prop");
            return true;
        }

        private Transform EnsureTargetParent()
        {
            if (targetParent != null) return targetParent;
            GameObject existing = GameObject.Find(defaultParentName);
            if (existing != null)
            {
                targetParent = existing.transform;
                return targetParent;
            }

            GameObject go = new GameObject(defaultParentName);
            GameObject room = GameObject.Find("Room1_Decor");
            if (room != null) go.transform.SetParent(room.transform, false);
            Undo.RegisterCreatedObjectUndo(go, "Create Dressing Parent");
            targetParent = go.transform;
            return targetParent;
        }

        private void ClearTargetParent()
        {
            if (targetParent == null)
            {
                EditorUtility.DisplayDialog("Scatter Props", "Assign a Target Parent to clear.", "OK");
                return;
            }

            for (int i = targetParent.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(targetParent.GetChild(i).gameObject);
        }

        private void LoadStorageDefaults()
        {
            LoadPrefabsByPaths(new[]
            {
                FactoryPrefabLibraryBuilder.PropsDir + "/PR_BoxLarge.prefab",
                FactoryPrefabLibraryBuilder.PropsDir + "/PR_BoxSmall.prefab",
                FactoryPrefabLibraryBuilder.PropsDir + "/PR_BoxWide.prefab",
                FactoryPrefabLibraryBuilder.PrimitivesDir + "/PR_Barrel_Industrial.prefab",
                FactoryPrefabLibraryBuilder.PrimitivesDir + "/PR_Pallet.prefab",
                FactoryPrefabLibraryBuilder.PropsDir + "/PR_Cone.prefab"
            });
        }

        private void LoadConveyorDefaults()
        {
            LoadPrefabsByPaths(new[]
            {
                FactoryPrefabLibraryBuilder.PropsDir + "/PR_Conveyor_Straight.prefab",
                FactoryPrefabLibraryBuilder.PropsDir + "/PR_Conveyor_Stripe.prefab",
                FactoryPrefabLibraryBuilder.PropsDir + "/PR_RobotArm_A.prefab",
                FactoryPrefabLibraryBuilder.PropsDir + "/PR_BoxSmall.prefab",
                FactoryPrefabLibraryBuilder.PrimitivesDir + "/PR_Railing_Segment.prefab",
                FactoryPrefabLibraryBuilder.PrimitivesDir + "/PR_Cable_Bundle.prefab"
            });
        }

        private void LoadMachineDefaults()
        {
            LoadPrefabsByPaths(new[]
            {
                FactoryPrefabLibraryBuilder.PropsDir + "/PR_Machine_Standard.prefab",
                FactoryPrefabLibraryBuilder.PropsDir + "/PR_Machine_Fortified.prefab",
                FactoryPrefabLibraryBuilder.PrimitivesDir + "/PR_Tank_Vertical.prefab",
                FactoryPrefabLibraryBuilder.PropsDir + "/PR_Pipe_Long.prefab",
                FactoryPrefabLibraryBuilder.PropsDir + "/PR_Pillar_Tall.prefab",
                FactoryPrefabLibraryBuilder.PrimitivesDir + "/PR_Barrel_Industrial.prefab"
            });
        }

        private void LoadPrefabsByPaths(string[] paths)
        {
            prefabs.Clear();
            foreach (string p in paths)
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (asset != null) prefabs.Add(asset);
            }
            so.Update();
        }

        private static LayerMask LayerMaskField(string label, LayerMask selected)
        {
            List<string> layers = new List<string>();
            List<int> layerNumbers = new List<int>();
            for (int i = 0; i < 32; i++)
            {
                string name = LayerMask.LayerToName(i);
                if (!string.IsNullOrEmpty(name))
                {
                    layers.Add(name);
                    layerNumbers.Add(i);
                }
            }

            int maskWithoutEmpty = 0;
            for (int i = 0; i < layerNumbers.Count; i++)
            {
                if (((1 << layerNumbers[i]) & selected.value) != 0)
                    maskWithoutEmpty |= (1 << i);
            }

            maskWithoutEmpty = EditorGUILayout.MaskField(label, maskWithoutEmpty, layers.ToArray());
            int mask = 0;
            for (int i = 0; i < layerNumbers.Count; i++)
            {
                if ((maskWithoutEmpty & (1 << i)) != 0)
                    mask |= (1 << layerNumbers[i]);
            }

            selected.value = mask;
            return selected;
        }
    }
}
#endif
