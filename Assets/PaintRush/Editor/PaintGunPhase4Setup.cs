#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PaintRush.Editor
{
    /// <summary>
    /// Phase 4 Editor setup:
    /// - Builds PR_PaintGun.prefab (stylized industrial paint gun with glowing emissive tip & barrel ring).
    /// - Attaches RightHand_GunSocket + PR_PaintGun to Robo's Right_Hand bone.
    /// - Adds PaintGun to PlayerArmature, PaintShotEffectsPool to the scene, and PaintableTarget to gameplay objects.
    /// </summary>
    public static class PaintGunPhase4Setup
    {
        public const string GunPrefabPath = FactoryPrefabLibraryBuilder.GameplayDir + "/PR_PaintGun.prefab";

        [MenuItem("Tools/PaintRush/Setup Phase 4 Paint Gun")]
        public static void SetupPhase4()
        {
            PaintRushTagLayerSetup.EnsureTagsAndLayers();
            FactoryPrefabLibraryBuilder.EnsureFolder(FactoryPrefabLibraryBuilder.GameplayDir);
            FactoryPrefabLibraryBuilder.EnsureFolder(FactoryPrefabLibraryBuilder.MaterialsDir);

            GameObject gunPrefab = BuildPaintGunPrefab();
            AttachGunToPlayer(gunPrefab);
            EnsureEffectsPoolInScene();
            WirePaintableGameplayTargets();
            VerifyRefillBarrels();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[PaintRush] Phase 4 Paint Gun setup complete.");
        }

        public static GameObject BuildPaintGunPrefab()
        {
            Material darkSteel = GetOrCreateLit("PR_Gun_DarkSteel", new Color(0.14f, 0.16f, 0.19f), 0.78f, 0.55f);
            Material bodyMetal = GetOrCreateLit("PR_Gun_BodyMetal", new Color(0.36f, 0.39f, 0.44f), 0.55f, 0.50f);
            Material emissiveInit = GetOrCreateLit("PR_Gun_EmissiveAccent", new Color(1.0f, 0.28f, 0.34f), 0.15f, 0.85f, new Color(1.0f, 0.28f, 0.34f) * 2.4f);

            GameObject root = new GameObject("PR_PaintGun");

            // Main receiver body
            Part(root.transform, "Receiver", PrimitiveType.Cube, new Vector3(0f, 0.03f, 0.04f), new Vector3(0.08f, 0.09f, 0.24f), Vector3.zero, bodyMetal);
            // Grip
            Part(root.transform, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.055f, -0.04f), new Vector3(0.055f, 0.11f, 0.06f), new Vector3(-16f, 0f, 0f), darkSteel);
            // Barrel tube (+Z forward)
            Part(root.transform, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, 0.045f, 0.22f), new Vector3(0.055f, 0.11f, 0.055f), new Vector3(90f, 0f, 0f), darkSteel);
            // Barrel shroud rails
            Part(root.transform, "ShroudTop", PrimitiveType.Cube, new Vector3(0f, 0.082f, 0.15f), new Vector3(0.06f, 0.025f, 0.18f), Vector3.zero, bodyMetal);
            // Glowing paint canister on top
            Part(root.transform, "PaintCanister", PrimitiveType.Cylinder, new Vector3(0f, 0.115f, 0.02f), new Vector3(0.075f, 0.055f, 0.075f), new Vector3(90f, 0f, 0f), emissiveInit);
            // Glowing barrel ring
            Part(root.transform, "BarrelRing", PrimitiveType.Cylinder, new Vector3(0f, 0.045f, 0.25f), new Vector3(0.075f, 0.015f, 0.075f), new Vector3(90f, 0f, 0f), emissiveInit);
            // Glowing muzzle tip
            Part(root.transform, "MuzzleTip", PrimitiveType.Cylinder, new Vector3(0f, 0.045f, 0.335f), new Vector3(0.068f, 0.016f, 0.068f), new Vector3(90f, 0f, 0f), emissiveInit);

            GameObject muzzlePoint = new GameObject("MuzzlePoint");
            muzzlePoint.transform.SetParent(root.transform, false);
            muzzlePoint.transform.localPosition = new Vector3(0f, 0.045f, 0.36f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, GunPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void AttachGunToPlayer(GameObject gunPrefab)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) player = GameObject.Find("PlayerArmature");
            if (player == null)
            {
                Debug.LogWarning("[PaintRush] Could not find Player / PlayerArmature in scene.");
                return;
            }

            // Ensure PlayerArmature is on Player layer (8)
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) player.layer = playerLayer;

            PaintGun gun = player.GetComponent<PaintGun>();
            if (gun == null) gun = Undo.AddComponent<PaintGun>(player);

            if (player.GetComponent<AudioSource>() == null)
                Undo.AddComponent<AudioSource>(player);

            Transform rightHand = FindRightHandBone(player);
            Transform socket = null;
            Transform muzzle = null;

            if (rightHand != null)
            {
                Transform existing = rightHand.Find("RightHand_GunSocket");
                if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

                GameObject sockGo = new GameObject("RightHand_GunSocket");
                sockGo.transform.SetParent(rightHand, false);
                sockGo.transform.localPosition = new Vector3(-0.028f, -0.075f, -0.004f);
                sockGo.transform.localRotation = Quaternion.Euler(-8f, 180f, 0f);
                Undo.RegisterCreatedObjectUndo(sockGo, "Create Gun Socket");
                socket = sockGo.transform;

                GameObject gunInst = (GameObject)PrefabUtility.InstantiatePrefab(gunPrefab, socket);
                gunInst.name = "Robo_PaintGun";
                SetLayerRecursive(gunInst, player.layer);
                Undo.RegisterCreatedObjectUndo(gunInst, "Instantiate Paint Gun");

                muzzle = FindChildRecursive(gunInst.transform, "MuzzlePoint");
            }
            else
            {
                Debug.LogWarning("[PaintRush] Could not find Right_Hand bone on PlayerArmature.");
            }

            SerializedObject so = new SerializedObject(gun);
            so.FindProperty("gunPrefab").objectReferenceValue = gunPrefab;
            if (socket != null) so.FindProperty("gunSocket").objectReferenceValue = socket;
            if (muzzle != null) so.FindProperty("muzzlePoint").objectReferenceValue = muzzle;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(player);
        }

        private static void EnsureEffectsPoolInScene()
        {
            PaintShotEffectsPool existing = Object.FindFirstObjectByType<PaintShotEffectsPool>();
            if (existing != null) return;

            GameObject go = new GameObject("PaintShotEffectsPool");
            go.AddComponent<PaintShotEffectsPool>();
            Undo.RegisterCreatedObjectUndo(go, "Create PaintShotEffectsPool");
        }

        private static void WirePaintableGameplayTargets()
        {
            string[] targetTags = { "WoodenBox", "RedBarrier", "BouncePad", "HiddenPlatform", "MovingPlatform", "Enemy" };
            int added = 0;

            foreach (string tag in targetTags)
            {
                GameObject[] objs = GameObject.FindGameObjectsWithTag(tag);
                foreach (GameObject go in objs)
                {
                    if (go.GetComponent<PaintableTarget>() == null)
                    {
                        Undo.AddComponent<PaintableTarget>(go);
                        added++;
                    }
                }
            }

            Debug.Log($"[PaintRush] Wired PaintableTarget on {added} gameplay objects.");
        }

        private static void VerifyRefillBarrels()
        {
            ColorBarrel[] barrels = Object.FindObjectsByType<ColorBarrel>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (ColorBarrel b in barrels)
            {
                Collider col = b.GetComponent<Collider>();
                if (col != null && !col.isTrigger)
                {
                    col.isTrigger = true;
                    EditorUtility.SetDirty(b.gameObject);
                }
            }
            Debug.Log($"[PaintRush] Verified {barrels.Length} ColorBarrel refill stations in scene.");
        }

        private static GameObject Part(
            Transform parent,
            string name,
            PrimitiveType type,
            Vector3 localPos,
            Vector3 localScale,
            Vector3 localEuler,
            Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = Quaternion.Euler(localEuler);

            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);

            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static Material GetOrCreateLit(string matName, Color baseColor, float metallic, float smoothness, Color? emission = null)
        {
            string path = FactoryPrefabLibraryBuilder.MaterialsDir + "/" + matName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) urpLit = Shader.Find("Lit");

            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Transform FindRightHandBone(GameObject player)
        {
            Animator anim = player.GetComponent<Animator>();
            if (anim != null && anim.isHuman)
            {
                Transform t = anim.GetBoneTransform(HumanBodyBones.RightHand);
                if (t != null) return t;
            }
            return FindChildRecursive(player.transform, "Right_Hand");
        }

        private static Transform FindChildRecursive(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == name) return c;
                Transform deep = FindChildRecursive(c, name);
                if (deep != null) return deep;
            }
            return null;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            for (int i = 0; i < go.transform.childCount; i++)
                SetLayerRecursive(go.transform.GetChild(i).gameObject, layer);
        }
    }
}
#endif
