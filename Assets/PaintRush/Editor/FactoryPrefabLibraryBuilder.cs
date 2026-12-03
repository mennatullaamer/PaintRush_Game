#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PaintRush.Editor
{
    /// <summary>
    /// Builds PaintRush prop prefabs (FactoryKit wrappers + primitive assemblies for missing categories)
    /// under Assets/PaintRush/Prefabs/ without modifying original Kenney assets.
    /// </summary>
    public static class FactoryPrefabLibraryBuilder
    {
        public const string PrefabsRoot = "Assets/PaintRush/Prefabs";
        public const string PropsDir = PrefabsRoot + "/Props";
        public const string PrimitivesDir = PrefabsRoot + "/Primitives";
        public const string GameplayDir = PrefabsRoot + "/Gameplay";
        public const string MaterialsDir = "Assets/PaintRush/Materials";
        public const float KitScale = 4f;

        [MenuItem("Tools/PaintRush/Build Prefab Library")]
        public static void BuildAllPrefabs()
        {
            PaintRushTagLayerSetup.EnsureTagsAndLayers();
            EnsureFolder(PrefabsRoot);
            EnsureFolder(PropsDir);
            EnsureFolder(PrimitivesDir);
            EnsureFolder(GameplayDir);
            EnsureFolder(MaterialsDir);

            // PBR materials for primitive categories (URP/Lit)
            Material darkSteelMat = GetOrCreateUrpLitMaterial("PR_DarkSteel", new Color(0.18f, 0.20f, 0.23f), 0.75f, 0.55f);
            Material midMetalMat = GetOrCreateUrpLitMaterial("PR_PaintedMetal_Gray", new Color(0.38f, 0.41f, 0.45f), 0.25f, 0.48f);
            Material hazardYellowMat = GetOrCreateUrpLitMaterial("PR_HazardYellow", new Color(0.86f, 0.66f, 0.12f), 0.15f, 0.45f);
            Material palletWoodMat = GetOrCreateUrpLitMaterial("PR_WoodPallet", new Color(0.48f, 0.35f, 0.22f), 0.0f, 0.22f);
            Material woodenBoxMat = GetOrCreateUrpLitMaterial("PR_WoodenCrate", new Color(0.62f, 0.42f, 0.20f), 0.0f, 0.25f);
            Material cableRubberMat = GetOrCreateUrpLitMaterial("PR_CableRubber", new Color(0.10f, 0.11f, 0.12f), 0.0f, 0.20f);
            Material tankBlueGrayMat = GetOrCreateUrpLitMaterial("PR_TankBlueGray", new Color(0.24f, 0.34f, 0.42f), 0.30f, 0.52f);
            Material lampBodyMat = GetOrCreateUrpLitMaterial("PR_LampBody", new Color(0.16f, 0.17f, 0.19f), 0.65f, 0.50f);
            Material lampBulbWarmMat = GetOrCreateUrpLitMaterial("PR_LampBulb_Warm", new Color(1.0f, 0.88f, 0.65f), 0.0f, 0.90f, new Color(1.0f, 0.84f, 0.55f) * 2.2f);

            // 1. FactoryKit Crates / Boxes
            BuildFactoryPrefab("box-large.fbx", PropsDir + "/PR_BoxLarge.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("box-small.fbx", PropsDir + "/PR_BoxSmall.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("box-wide.fbx", PropsDir + "/PR_BoxWide.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("box-long.fbx", PropsDir + "/PR_BoxLong.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("box-large.fbx", GameplayDir + "/PR_WoodenBox_Breakable.prefab", ColliderKind.Box, "WoodenBox", woodenBoxMat);

            // 2. FactoryKit Conveyors
            BuildFactoryPrefab("conveyor-long-sides.fbx", PropsDir + "/PR_Conveyor_Straight.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("conveyor-long-stripe-sides.fbx", PropsDir + "/PR_Conveyor_Stripe.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("conveyor-corner.fbx", PropsDir + "/PR_Conveyor_Corner.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("conveyor-bars-stripe-high-slope.fbx", PropsDir + "/PR_Conveyor_Slope.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("conveyor-bars-fence.fbx", PropsDir + "/PR_Conveyor_Bars.prefab", ColliderKind.Box, "Paintable");

            // 3. FactoryKit Machines, Robot Arms, Hoppers, Scanners
            BuildFactoryPrefab("robot-arm-a.fbx", PropsDir + "/PR_RobotArm_A.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("robot-arm-b.fbx", PropsDir + "/PR_RobotArm_B.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("machine.fbx", PropsDir + "/PR_Machine_Standard.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("machine-fortified.fbx", PropsDir + "/PR_Machine_Fortified.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("machine-window.fbx", PropsDir + "/PR_Machine_Window.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("hopper-high-round.fbx", PropsDir + "/PR_Hopper_Round.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("scanner-high.fbx", PropsDir + "/PR_Scanner_High.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("cog-b.fbx", PropsDir + "/PR_Cog_Medium.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("lever-single.fbx", PropsDir + "/PR_Lever_Single.prefab", ColliderKind.Box, "Paintable");

            // 4. FactoryKit Pipes
            BuildFactoryPrefab("pipe-large-long.fbx", PropsDir + "/PR_Pipe_Long.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("pipe-large-bend.fbx", PropsDir + "/PR_Pipe_Bend.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("pipe-large-valve.fbx", PropsDir + "/PR_Pipe_Valve.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("pipe-glass-large-long.fbx", PropsDir + "/PR_Pipe_Glass.prefab", ColliderKind.Box, "Paintable");

            // 5. FactoryKit Catwalks, Pillars, Signs, Cones, Doors
            BuildFactoryPrefab("catwalk-straight.fbx", PropsDir + "/PR_Catwalk_Straight.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("catwalk-corner.fbx", PropsDir + "/PR_Catwalk_Corner.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("catwalk-stairs.fbx", PropsDir + "/PR_Catwalk_Stairs.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("structure-tall.fbx", PropsDir + "/PR_Pillar_Tall.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("structure-yellow-tall.fbx", PropsDir + "/PR_Pillar_Yellow.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("cone.fbx", PropsDir + "/PR_Cone.prefab", ColliderKind.Capsule, "Paintable");
            BuildFactoryPrefab("warning-orange.fbx", PropsDir + "/PR_Warning_Orange.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("warning-traffic.fbx", PropsDir + "/PR_Warning_Traffic.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("screen-panel-wide.fbx", PropsDir + "/PR_Screen_Panel.prefab", ColliderKind.Box, "Paintable");
            BuildFactoryPrefab("screen-hanging-wide.fbx", PropsDir + "/PR_Screen_Hanging.prefab", ColliderKind.None, "Paintable");
            BuildFactoryPrefab("indicator-special-arrow.fbx", PropsDir + "/PR_Arrow_Floor.prefab", ColliderKind.None, "Untagged");

            // 6. Primitive Assemblies for missing FactoryKit categories
            BuildBarrelPrefab(PrimitivesDir + "/PR_Barrel_Industrial.prefab", tankBlueGrayMat, darkSteelMat, hazardYellowMat);
            BuildPalletPrefab(PrimitivesDir + "/PR_Pallet.prefab", palletWoodMat);
            BuildShelfPrefab(PrimitivesDir + "/PR_Shelf_Unit.prefab", darkSteelMat, midMetalMat, palletWoodMat);
            BuildTankPrefab(PrimitivesDir + "/PR_Tank_Vertical.prefab", tankBlueGrayMat, darkSteelMat, hazardYellowMat);
            BuildRailingPrefab(PrimitivesDir + "/PR_Railing_Segment.prefab", hazardYellowMat, darkSteelMat);
            BuildHangingLampPrefab(PrimitivesDir + "/PR_Lamp_Hanging.prefab", lampBodyMat, lampBulbWarmMat);
            BuildCableBundlePrefab(PrimitivesDir + "/PR_Cable_Bundle.prefab", cableRubberMat, hazardYellowMat);

            // 7. Gameplay Prefabs (reusing existing scripts & materials)
            BuildRefillBarrelPrefab(GameplayDir + "/PR_RefillStation_Red.prefab", PaintColor.Red, "Assets/Materials/Mat_Red.mat", darkSteelMat);
            BuildRefillBarrelPrefab(GameplayDir + "/PR_RefillStation_Blue.prefab", PaintColor.Blue, "Assets/Materials/Mat_Blue.mat", darkSteelMat);
            BuildRefillBarrelPrefab(GameplayDir + "/PR_RefillStation_Yellow.prefab", PaintColor.Yellow, "Assets/Materials/Mat_Yellow.mat", darkSteelMat);
            BuildPlatformPrefab(GameplayDir + "/PR_Platform_Hidden.prefab", "HiddenPlatform", "Assets/Materials/Mat_Hidden.mat", false);
            BuildPlatformPrefab(GameplayDir + "/PR_Platform_Moving.prefab", "MovingPlatform", "Assets/Materials/Mat_Platform.mat", true);
            BuildBouncePadPrefab(GameplayDir + "/PR_BouncePad.prefab", "Assets/Materials/Mat_Bounce.mat");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PaintRush] Prefab library built under " + PrefabsRoot);
        }

        private enum ColliderKind { None, Box, Capsule }

        private static GameObject BuildFactoryPrefab(
            string fbxName,
            string prefabPath,
            ColliderKind colliderKind,
            string tag,
            Material overrideMaterial = null)
        {
            string fbxPath = "Assets/FactoryKit/" + fbxName;
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null)
            {
                Debug.LogWarning("[PaintRush] Missing FactoryKit FBX: " + fbxPath);
                return null;
            }

            GameObject root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            root.tag = tag;
            root.layer = 0; // Keep Default layer so PlayerArmature GroundLayers works cleanly.

            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            visual.name = "Visual";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * KitScale;

            // Remove any MeshColliders on small props; replace with simple Box/Capsule collider on root.
            Collider[] importedColliders = visual.GetComponentsInChildren<Collider>(true);
            if (importedColliders.Length > 0)
            {
                if (PrefabUtility.IsPartOfAnyPrefab(visual))
                    PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (Collider col in visual.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(col);
            }

            if (overrideMaterial != null)
            {
                foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = overrideMaterial;
            }

            if (colliderKind != ColliderKind.None)
            {
                Bounds b = CalculateLocalBounds(root, visual);
                if (colliderKind == ColliderKind.Box)
                {
                    BoxCollider box = root.AddComponent<BoxCollider>();
                    box.center = b.center;
                    box.size = Vector3.Max(b.size, new Vector3(0.2f, 0.2f, 0.2f));
                }
                else
                {
                    CapsuleCollider cap = root.AddComponent<CapsuleCollider>();
                    cap.center = b.center;
                    cap.height = Mathf.Max(0.2f, b.size.y);
                    cap.radius = Mathf.Max(0.15f, Mathf.Max(b.size.x, b.size.z) * 0.5f);
                }
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static Bounds CalculateLocalBounds(GameObject root, GameObject visual)
        {
            MeshFilter[] filters = visual.GetComponentsInChildren<MeshFilter>(true);
            bool hasBounds = false;
            Bounds total = new Bounds(Vector3.zero, Vector3.zero);
            Matrix4x4 rootInv = root.transform.worldToLocalMatrix;

            foreach (MeshFilter mf in filters)
            {
                if (mf.sharedMesh == null) continue;
                Bounds meshBounds = mf.sharedMesh.bounds;
                Vector3 c = meshBounds.center;
                Vector3 e = meshBounds.extents;
                Matrix4x4 toRoot = rootInv * mf.transform.localToWorldMatrix;

                for (int ix = -1; ix <= 1; ix += 2)
                for (int iy = -1; iy <= 1; iy += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    Vector3 corner = toRoot.MultiplyPoint3x4(c + Vector3.Scale(e, new Vector3(ix, iy, iz)));
                    if (!hasBounds)
                    {
                        total = new Bounds(corner, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        total.Encapsulate(corner);
                    }
                }
            }

            return hasBounds ? total : new Bounds(new Vector3(0f, 0.5f, 0f), Vector3.one);
        }

        private static void BuildBarrelPrefab(string path, Material bodyMat, Material rimMat, Material stripeMat)
        {
            GameObject root = new GameObject("PR_Barrel_Industrial");
            root.tag = "Paintable";

            CreatePrimitiveChild(root.transform, "Body", PrimitiveType.Cylinder, new Vector3(0f, 0.55f, 0f), new Vector3(0.75f, 0.55f, 0.75f), bodyMat);
            CreatePrimitiveChild(root.transform, "Rim_Top", PrimitiveType.Cylinder, new Vector3(0f, 1.07f, 0f), new Vector3(0.79f, 0.04f, 0.79f), rimMat);
            CreatePrimitiveChild(root.transform, "Rim_Bottom", PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), new Vector3(0.79f, 0.04f, 0.79f), rimMat);
            CreatePrimitiveChild(root.transform, "Band_Mid", PrimitiveType.Cylinder, new Vector3(0f, 0.55f, 0f), new Vector3(0.78f, 0.09f, 0.78f), stripeMat);

            CapsuleCollider cap = root.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 0.55f, 0f);
            cap.radius = 0.40f;
            cap.height = 1.12f;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void BuildPalletPrefab(string path, Material woodMat)
        {
            GameObject root = new GameObject("PR_Pallet");
            root.tag = "Paintable";

            for (int i = -1; i <= 1; i++)
                CreatePrimitiveChild(root.transform, "Runner_" + (i + 1), PrimitiveType.Cube, new Vector3(i * 0.65f, 0.06f, 0f), new Vector3(0.12f, 0.12f, 1.6f), woodMat);

            for (int i = 0; i < 5; i++)
            {
                float z = -0.68f + i * 0.34f;
                CreatePrimitiveChild(root.transform, "Slat_" + i, PrimitiveType.Cube, new Vector3(0f, 0.15f, z), new Vector3(1.6f, 0.06f, 0.22f), woodMat);
            }

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.09f, 0f);
            box.size = new Vector3(1.6f, 0.18f, 1.6f);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void BuildShelfPrefab(string path, Material frameMat, Material shelfMat, Material crateMat)
        {
            GameObject root = new GameObject("PR_Shelf_Unit");
            root.tag = "Paintable";

            float w = 2.6f, d = 1.0f, h = 2.8f;
            float[] xs = { -w * 0.47f, w * 0.47f };
            float[] zs = { -d * 0.44f, d * 0.44f };

            foreach (float x in xs)
            foreach (float z in zs)
                CreatePrimitiveChild(root.transform, "Post", PrimitiveType.Cube, new Vector3(x, h * 0.5f, z), new Vector3(0.10f, h, 0.10f), frameMat);

            float[] levels = { 0.25f, 1.35f, 2.45f };
            foreach (float y in levels)
                CreatePrimitiveChild(root.transform, "Shelf_" + y, PrimitiveType.Cube, new Vector3(0f, y, 0f), new Vector3(w, 0.08f, d), shelfMat);

            // Small decorative cargo blocks on upper shelves
            CreatePrimitiveChild(root.transform, "Cargo_A", PrimitiveType.Cube, new Vector3(-0.6f, 1.65f, 0f), new Vector3(0.6f, 0.5f, 0.6f), crateMat);
            CreatePrimitiveChild(root.transform, "Cargo_B", PrimitiveType.Cube, new Vector3(0.55f, 2.72f, 0.05f), new Vector3(0.75f, 0.45f, 0.55f), frameMat);

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, h * 0.5f, 0f);
            box.size = new Vector3(w, h, d);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void BuildTankPrefab(string path, Material bodyMat, Material frameMat, Material bandMat)
        {
            GameObject root = new GameObject("PR_Tank_Vertical");
            root.tag = "Paintable";

            CreatePrimitiveChild(root.transform, "Vessel", PrimitiveType.Cylinder, new Vector3(0f, 2.1f, 0f), new Vector3(1.8f, 1.5f, 1.8f), bodyMat);
            CreatePrimitiveChild(root.transform, "Cap_Top", PrimitiveType.Sphere, new Vector3(0f, 3.55f, 0f), new Vector3(1.75f, 0.7f, 1.75f), frameMat);
            CreatePrimitiveChild(root.transform, "Ring_Upper", PrimitiveType.Cylinder, new Vector3(0f, 3.0f, 0f), new Vector3(1.88f, 0.08f, 1.88f), bandMat);
            CreatePrimitiveChild(root.transform, "Ring_Lower", PrimitiveType.Cylinder, new Vector3(0f, 1.1f, 0f), new Vector3(1.88f, 0.08f, 1.88f), frameMat);

            for (int i = 0; i < 4; i++)
            {
                float ang = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Vector3 legPos = new Vector3(Mathf.Cos(ang) * 0.68f, 0.4f, Mathf.Sin(ang) * 0.68f);
                CreatePrimitiveChild(root.transform, "Leg_" + i, PrimitiveType.Cube, legPos, new Vector3(0.22f, 0.8f, 0.22f), frameMat);
            }

            CapsuleCollider cap = root.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 1.95f, 0f);
            cap.radius = 0.95f;
            cap.height = 3.9f;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void BuildRailingPrefab(string path, Material railMat, Material postMat)
        {
            GameObject root = new GameObject("PR_Railing_Segment");
            root.tag = "Paintable";

            CreatePrimitiveChild(root.transform, "Post_L", PrimitiveType.Cube, new Vector3(-0.95f, 0.55f, 0f), new Vector3(0.10f, 1.1f, 0.10f), postMat);
            CreatePrimitiveChild(root.transform, "Post_R", PrimitiveType.Cube, new Vector3(0.95f, 0.55f, 0f), new Vector3(0.10f, 1.1f, 0.10f), postMat);
            CreatePrimitiveChild(root.transform, "Rail_Top", PrimitiveType.Cube, new Vector3(0f, 1.05f, 0f), new Vector3(2.0f, 0.08f, 0.08f), railMat);
            CreatePrimitiveChild(root.transform, "Rail_Mid", PrimitiveType.Cube, new Vector3(0f, 0.58f, 0f), new Vector3(2.0f, 0.06f, 0.06f), postMat);

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.55f, 0f);
            box.size = new Vector3(2.0f, 1.1f, 0.16f);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void BuildHangingLampPrefab(string path, Material bodyMat, Material bulbMat)
        {
            GameObject root = new GameObject("PR_Lamp_Hanging");
            root.tag = "Untagged";

            CreatePrimitiveChild(root.transform, "Mount", PrimitiveType.Cylinder, new Vector3(0f, 0.9f, 0f), new Vector3(0.35f, 0.08f, 0.35f), bodyMat);
            CreatePrimitiveChild(root.transform, "Rod", PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.06f, 0.45f, 0.06f), bodyMat);
            CreatePrimitiveChild(root.transform, "Shade", PrimitiveType.Cylinder, new Vector3(0f, -0.05f, 0f), new Vector3(0.85f, 0.16f, 0.85f), bodyMat);
            CreatePrimitiveChild(root.transform, "BulbLens", PrimitiveType.Sphere, new Vector3(0f, -0.18f, 0f), new Vector3(0.45f, 0.20f, 0.45f), bulbMat);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void BuildCableBundlePrefab(string path, Material rubberMat, Material tieMat)
        {
            GameObject root = new GameObject("PR_Cable_Bundle");
            root.tag = "Paintable";

            float[] offsets = { -0.12f, 0f, 0.12f };
            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject seg = CreatePrimitiveChild(root.transform, "Cable_" + i, PrimitiveType.Cylinder, new Vector3(offsets[i], 0.06f, 0f), new Vector3(0.11f, 1.6f, 0.11f), rubberMat);
                seg.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            CreatePrimitiveChild(root.transform, "Tie_A", PrimitiveType.Cube, new Vector3(0f, 0.07f, -0.9f), new Vector3(0.40f, 0.14f, 0.12f), tieMat);
            CreatePrimitiveChild(root.transform, "Tie_B", PrimitiveType.Cube, new Vector3(0f, 0.07f, 0.9f), new Vector3(0.40f, 0.14f, 0.12f), tieMat);

            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.07f, 0f);
            box.size = new Vector3(0.42f, 0.14f, 3.2f);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void BuildRefillBarrelPrefab(string path, PaintColor color, string matPath, Material trimMat)
        {
            Material colorMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            GameObject root = new GameObject("PR_RefillStation_" + color);
            root.tag = "Paintable";

            GameObject barrel = CreatePrimitiveChild(root.transform, "BarrelBody", PrimitiveType.Cylinder, new Vector3(0f, 0.70f, 0f), new Vector3(0.85f, 0.65f, 0.85f), colorMat);
            CapsuleCollider trigger = barrel.AddComponent<CapsuleCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.85f;
            trigger.height = 2.0f;
            ColorBarrel cb = barrel.AddComponent<ColorBarrel>();
            cb.color = color;
            cb.respawnSeconds = 4f;

            CreatePrimitiveChild(root.transform, "BasePad", PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), new Vector3(1.15f, 0.04f, 1.15f), trimMat);
            CreatePrimitiveChild(root.transform, "Rim_Bot", PrimitiveType.Cylinder, new Vector3(0f, 0.10f, 0f), new Vector3(0.92f, 0.05f, 0.92f), trimMat);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void BuildPlatformPrefab(string path, string tag, string matPath, bool isMoving)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            GameObject root = new GameObject(Path.GetFileNameWithoutExtension(path));
            root.tag = tag;

            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.AddComponent<MeshFilter>().sharedMesh = mesh.GetComponent<MeshFilter>().sharedMesh;
            MeshRenderer mr = root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            Object.DestroyImmediate(mesh);

            root.AddComponent<BoxCollider>();
            root.transform.localScale = new Vector3(3.5f, 0.5f, 3.5f);

            if (isMoving)
            {
                PatrolMover pm = root.AddComponent<PatrolMover>();
                pm.moveOffset = new Vector3(0f, 0f, 5f);
                pm.speed = 1.5f;
                pm.carryPlayer = true;
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void BuildBouncePadPrefab(string path, string matPath)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            GameObject root = new GameObject("PR_BouncePad");
            root.tag = "BouncePad";

            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.AddComponent<MeshFilter>().sharedMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            root.AddComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(temp);

            root.AddComponent<BoxCollider>();
            root.transform.localScale = new Vector3(3.5f, 0.15f, 3.5f);
            root.AddComponent<BouncePad>();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static GameObject CreatePrimitiveChild(
            Transform parent,
            string name,
            PrimitiveType type,
            Vector3 localPos,
            Vector3 localScale,
            Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static Material GetOrCreateUrpLitMaterial(
            string matName,
            Color baseColor,
            float metallic,
            float smoothness,
            Color? emission = null)
        {
            string path = MaterialsDir + "/" + matName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) urpLit = Shader.Find("Lit");

            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != urpLit && urpLit != null)
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string folder = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif
