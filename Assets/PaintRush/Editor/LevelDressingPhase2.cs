#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PaintRush.Editor
{
    /// <summary>
    /// Dresses Zone A (Storage) and Zone B (Conveyors) under Dressing_Zone_A and Dressing_Zone_B.
    /// Keeps a >= 4m central path clear, uses Box/Capsule colliders (no MeshColliders), and marks static props Static.
    /// </summary>
    public static class LevelDressingPhase2
    {
        private const StaticEditorFlags StaticPropFlags =
            StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.ContributeGI |
            StaticEditorFlags.OccluderStatic |
            StaticEditorFlags.OccludeeStatic;

        [MenuItem("Tools/PaintRush/Apply Phase 2 Dressing (Zones A & B)")]
        public static void ApplyPhase2Dressing()
        {
            PaintRushTagLayerSetup.EnsureTagsAndLayers();
            FactoryPrefabLibraryBuilder.BuildAllPrefabs();

            GameObject roomDecor = GameObject.Find("Room1_Decor");
            Transform zoneA = FindOrCreateChild(roomDecor != null ? roomDecor.transform : null, "Zone_A_Start");
            Transform zoneB = FindOrCreateChild(roomDecor != null ? roomDecor.transform : null, "Zone_B_Conveyors");

            Transform dressA = RecreateDressingParent(zoneA, "Dressing_Zone_A");
            Transform dressB = RecreateDressingParent(zoneB, "Dressing_Zone_B");

            DressZoneA(dressA);
            DressZoneB(dressB);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[PaintRush] Phase 2 dressing applied: Dressing_Zone_A and Dressing_Zone_B.");
        }

        [MenuItem("Tools/PaintRush/Clear Phase 2 Dressing (Zones A & B)")]
        public static void ClearPhase2Dressing()
        {
            ClearByName("Dressing_Zone_A");
            ClearByName("Dressing_Zone_B");
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[PaintRush] Cleared Dressing_Zone_A and Dressing_Zone_B.");
        }

        private static void DressZoneA(Transform root)
        {
            // Shelves along back & side walls
            PlaceStatic(root, Props("PR_Shelf_Unit"), "Shelf_A_BL1", new Vector3(-15.5f, 0f, -23.6f), 0f);
            PlaceStatic(root, Props("PR_Shelf_Unit"), "Shelf_A_BL2", new Vector3(-19.2f, 0f, -23.6f), 0f);
            PlaceStatic(root, Props("PR_Shelf_Unit"), "Shelf_A_SL1", new Vector3(-23.6f, 0f, -20.2f), 90f);
            PlaceStatic(root, Props("PR_Shelf_Unit"), "Shelf_A_SL2", new Vector3(-23.6f, 0f, -15.6f), 90f);

            PlaceStatic(root, Props("PR_Shelf_Unit"), "Shelf_A_BR1", new Vector3(15.5f, 0f, -23.6f), 0f);
            PlaceStatic(root, Props("PR_Shelf_Unit"), "Shelf_A_BR2", new Vector3(19.2f, 0f, -23.6f), 0f);
            PlaceStatic(root, Props("PR_Shelf_Unit"), "Shelf_A_SR1", new Vector3(23.6f, 0f, -20.2f), -90f);
            PlaceStatic(root, Props("PR_Shelf_Unit"), "Shelf_A_SR2", new Vector3(23.6f, 0f, -15.6f), -90f);

            // Cluster A-L1: Pallets + stacked crates + barrels + cone
            PlaceStatic(root, Prim("PR_Pallet"), "Pallet_A_L1", new Vector3(-13.2f, 0f, -18.2f), 5f);
            PlaceStatic(root, Props("PR_BoxLarge"), "BoxLarge_A_L1", new Vector3(-13.2f, 0.18f, -18.2f), 0f);
            PlaceStatic(root, Props("PR_BoxSmall"), "BoxSmall_A_L1_Top", new Vector3(-13.1f, 1.75f, -18.2f), 18f);
            PlaceStatic(root, Prim("PR_Barrel_Industrial"), "Barrel_A_L1a", new Vector3(-15.1f, 0f, -18.5f), 0f);
            PlaceStatic(root, Prim("PR_Barrel_Industrial"), "Barrel_A_L1b", new Vector3(-15.0f, 0f, -17.3f), 45f);
            PlaceStatic(root, Props("PR_Cone"), "Cone_A_L1", new Vector3(-11.4f, 0f, -17.0f), 0f);

            // Cluster A-L2: Breakable WoodenBox hiding a bonus Red refill station
            PlaceStatic(root, Prim("PR_Pallet"), "Pallet_A_L2", new Vector3(-19.2f, 0f, -18.0f), 0f);
            PlaceStatic(root, Props("PR_BoxWide"), "BoxWide_A_L2", new Vector3(-19.2f, 0.18f, -18.0f), 90f);
            PlaceDynamic(root, Gameplay("PR_WoodenBox_Breakable"), "WoodenBox_ZoneA_Secret", new Vector3(-18.8f, 0f, -15.8f), 0f);
            PlaceDynamic(root, Gameplay("PR_RefillStation_Red"), "Refill_ZoneA_HiddenRed", new Vector3(-21.2f, 0f, -16.0f), 0f);
            PlaceStatic(root, Prim("PR_Barrel_Industrial"), "Barrel_A_L2", new Vector3(-17.4f, 0f, -19.8f), 0f);

            // Cluster A-R1: Right storage pallets, stacked crates, barrels
            PlaceStatic(root, Prim("PR_Pallet"), "Pallet_A_R1", new Vector3(15.2f, 0f, -21.2f), 0f);
            PlaceStatic(root, Props("PR_BoxLarge"), "BoxLarge_A_R1", new Vector3(15.2f, 0.18f, -21.2f), 90f);
            PlaceStatic(root, Props("PR_BoxSmall"), "BoxSmall_A_R1_Top", new Vector3(15.3f, 1.75f, -21.1f), -12f);
            PlaceStatic(root, Prim("PR_Barrel_Industrial"), "Barrel_A_R1a", new Vector3(17.1f, 0f, -21.6f), 0f);
            PlaceStatic(root, Prim("PR_Barrel_Industrial"), "Barrel_A_R1b", new Vector3(18.2f, 0f, -21.0f), 30f);

            // Cluster A-R2: Breakable WoodenBox + warning sign + long crate
            PlaceStatic(root, Props("PR_BoxLong"), "BoxLong_A_R2", new Vector3(12.2f, 0f, -15.2f), 90f);
            PlaceDynamic(root, Gameplay("PR_WoodenBox_Breakable"), "WoodenBox_ZoneA_R", new Vector3(10.0f, 0f, -16.2f), 0f);
            PlaceStatic(root, Props("PR_Warning_Orange"), "Warning_A_R2", new Vector3(9.8f, 0f, -14.2f), 180f);
            PlaceStatic(root, Props("PR_Cone"), "Cone_A_R2", new Vector3(13.8f, 0f, -14.0f), 0f);

            // Zone A Mandatory Refill Stations (1 per colour, clearly accessible)
            PlaceDynamic(root, Gameplay("PR_RefillStation_Red"), "Refill_ZoneA_Red", new Vector3(-4.2f, 0f, -13.8f), 0f);
            PlaceDynamic(root, Gameplay("PR_RefillStation_Blue"), "Refill_ZoneA_Blue", new Vector3(4.2f, 0f, -13.8f), 0f);
            PlaceDynamic(root, Gameplay("PR_RefillStation_Yellow"), "Refill_ZoneA_Yellow", new Vector3(-10.2f, 0f, -15.2f), 0f);

            // Zone A Yellow Inactive (Hidden) Platform + catwalk goal
            PlaceDynamic(root, Gameplay("PR_Platform_Hidden"), "HiddenPlatform_ZoneA", new Vector3(-14.5f, 2.2f, -15.2f), 0f);
            PlaceStatic(root, Props("PR_Catwalk_Straight"), "Catwalk_ZoneA_Goal", new Vector3(-14.5f, 2.6f, -11.5f), 90f);

            // Zone A Blue Slow Moving Platform + landing catwalk
            GameObject movingA = PlaceDynamic(root, Gameplay("PR_Platform_Moving"), "MovingPlatform_ZoneA", new Vector3(18.5f, 1.3f, -18.5f), 0f);
            if (movingA != null)
            {
                PatrolMover pm = movingA.GetComponent<PatrolMover>();
                if (pm != null)
                {
                    pm.moveOffset = new Vector3(0f, 0f, 5.2f);
                    pm.speed = 1.4f;
                    pm.carryPlayer = true;
                }
            }
            PlaceStatic(root, Props("PR_Catwalk_Straight"), "Catwalk_ZoneA_BlueGoal", new Vector3(18.5f, 1.5f, -12.0f), 90f);

            // Structural pillars, wall pipes, cables, lamps, floor arrows
            PlaceStatic(root, Props("PR_Pillar_Yellow"), "Pillar_A_L1", new Vector3(-5.8f, 0f, -23.5f), 0f);
            PlaceStatic(root, Props("PR_Pillar_Yellow"), "Pillar_A_R1", new Vector3(5.8f, 0f, -23.5f), 0f);
            PlaceStatic(root, Props("PR_Pillar_Tall"), "Pillar_A_L2", new Vector3(-5.8f, 0f, -12.2f), 0f);
            PlaceStatic(root, Props("PR_Pillar_Tall"), "Pillar_A_R2", new Vector3(5.8f, 0f, -12.2f), 0f);

            PlacePipeRunZ(root, "Pipe_A_Left", -24.1f, 2.7f, -22.5f, -13.0f, 0.38f);
            PlacePipeRunZ(root, "Pipe_A_Right", 24.1f, 2.7f, -22.5f, -13.0f, 0.38f);
            PlacePipeRunX(root, "Pipe_A_Front", -24.1f, 2.7f, -18.0f, 18.0f, 0.38f);

            PlaceStatic(root, Prim("PR_Cable_Bundle"), "Cable_A_L", new Vector3(-3.6f, 0f, -19.0f), 0f);
            PlaceStatic(root, Prim("PR_Cable_Bundle"), "Cable_A_R", new Vector3(3.6f, 0f, -17.0f), 0f);
            PlaceStatic(root, Props("PR_Arrow_Floor"), "Arrow_A_Entry", new Vector3(0f, 0.03f, -21.0f), 0f);

            PlaceStatic(root, Prim("PR_Lamp_Hanging"), "Lamp_A_Center", new Vector3(0f, 6.2f, -18.0f), 0f);
            PlaceStatic(root, Prim("PR_Lamp_Hanging"), "Lamp_A_Left", new Vector3(-14f, 6.2f, -18.0f), 0f);
            PlaceStatic(root, Prim("PR_Lamp_Hanging"), "Lamp_A_Right", new Vector3(14f, 6.2f, -18.0f), 0f);
        }

        private static void DressZoneB(Transform root)
        {
            // Center corridor side railings (leaves x = -4.2..4.2 completely open)
            for (int i = 0; i < 4; i++)
            {
                float z = -10.5f + i * 3.0f;
                PlaceStatic(root, Prim("PR_Railing_Segment"), "Rail_B_L_" + i, new Vector3(-4.4f, 0f, z), 90f);
                PlaceStatic(root, Prim("PR_Railing_Segment"), "Rail_B_R_" + i, new Vector3(4.4f, 0f, z), 90f);
            }
            PlaceStatic(root, Props("PR_Arrow_Floor"), "Arrow_B_Mid", new Vector3(0f, 0.03f, -6.5f), 0f);

            // Multi-directional Conveyor Networks (Left wing; PR_Conveyor_Stripe is 8m along X at rotY=0)
            PlaceStatic(root, Props("PR_Conveyor_Stripe"), "Conv_B_L_Cross1", new Vector3(-15.0f, 0f, -10.0f), 0f);
            PlaceStatic(root, Props("PR_Conveyor_Corner"), "Conv_B_L_Corner", new Vector3(-20.2f, 0f, -10.0f), 90f);
            PlaceStatic(root, Props("PR_Conveyor_Slope"), "Conv_B_L_Slope", new Vector3(-15.5f, 0f, -4.8f), 90f);
            PlaceStatic(root, Props("PR_RobotArm_B"), "RobotArm_B_L1", new Vector3(-17.8f, 0f, -7.2f), 90f);
            PlaceStatic(root, Props("PR_BoxSmall"), "Box_Belt_B_L1", new Vector3(-15.0f, 0.8f, -10.0f), 15f);

            // Multi-directional Conveyor Networks (Right wing)
            PlaceStatic(root, Props("PR_Conveyor_Stripe"), "Conv_B_R_Cross1", new Vector3(14.5f, 0f, -10.0f), 180f);
            PlaceStatic(root, Props("PR_Conveyor_Bars"), "Conv_B_R_Bars", new Vector3(14.5f, 0f, -4.6f), 90f);
            PlaceStatic(root, Props("PR_RobotArm_A"), "RobotArm_B_R1", new Vector3(11.8f, 0f, -11.4f), -45f);
            PlaceStatic(root, Props("PR_RobotArm_B"), "RobotArm_B_R2", new Vector3(15.2f, 0f, -7.2f), 180f);
            PlaceStatic(root, Props("PR_BoxWide"), "Box_Belt_B_R1", new Vector3(14.5f, 0.8f, -10.0f), 0f);

            // Elevated Catwalks + Stairs along both outer flanks (rotY=90 aligns walkable deck along Z)
            PlaceStatic(root, Props("PR_Catwalk_Stairs"), "Stairs_B_L", new Vector3(-21.2f, 0f, -11.8f), -90f);
            PlaceStatic(root, Props("PR_Catwalk_Straight"), "Catwalk_B_L1", new Vector3(-21.2f, 2.5f, -7.8f), 90f);
            PlaceStatic(root, Props("PR_Catwalk_Straight"), "Catwalk_B_L2", new Vector3(-21.2f, 2.5f, -3.8f), 90f);

            PlaceStatic(root, Props("PR_Catwalk_Stairs"), "Stairs_B_R", new Vector3(21.4f, 0f, -11.8f), -90f);
            PlaceStatic(root, Props("PR_Catwalk_Straight"), "Catwalk_B_R1", new Vector3(21.4f, 2.5f, -7.8f), 90f);
            PlaceStatic(root, Props("PR_Catwalk_Straight"), "Catwalk_B_R2", new Vector3(21.4f, 2.5f, -3.8f), 90f);

            // BouncePad Shortcut in Zone B + Yellow/Red/Blue Refill Stations
            PlaceDynamic(root, Gameplay("PR_BouncePad"), "BouncePad_ZoneB", new Vector3(11.5f, 0.05f, -1.5f), 0f);
            PlaceDynamic(root, Gameplay("PR_RefillStation_Red"), "Refill_ZoneB_Red", new Vector3(-3.8f, 0f, -1.6f), 0f);
            PlaceDynamic(root, Gameplay("PR_RefillStation_Blue"), "Refill_ZoneB_Blue", new Vector3(3.8f, 0f, -6.5f), 0f);
            PlaceDynamic(root, Gameplay("PR_RefillStation_Yellow"), "Refill_ZoneB_Yellow", new Vector3(9.0f, 0f, -1.5f), 0f);

            // 2 Broken Machine housings in Zone B (Machine components added in Phase 6)
            PlaceStatic(root, Props("PR_Machine_Fortified"), "Machine_ZoneB_ConveyorCtrl", new Vector3(-11.8f, 0f, -2.0f), 90f);
            PlaceStatic(root, Props("PR_Screen_Panel"), "Screen_ZoneB_M1", new Vector3(-11.5f, 0f, -0.2f), 135f);
            PlaceStatic(root, Props("PR_Machine_Window"), "Machine_ZoneB_Cooler", new Vector3(11.8f, 0f, -9.0f), -90f);
            PlaceStatic(root, Props("PR_Pipe_Valve"), "Valve_ZoneB_M2", new Vector3(11.8f, 0f, -11.0f), 0f);
            GameObject valve = root.Find("Valve_ZoneB_M2")?.gameObject;
            if (valve != null) valve.transform.localScale = Vector3.one * 0.45f;

            // 1 Basic Patrol Enemy in Zone B (visual upgraded in Phase 7)
            CreateZoneBPatrolEnemy(root, new Vector3(-3.0f, 1.0f, -5.5f));

            // Tanks, crate clusters, warning signs, cables
            PlaceStatic(root, Prim("PR_Tank_Vertical"), "Tank_B_L", new Vector3(-22.2f, 0f, -0.8f), 0f);
            PlaceStatic(root, Prim("PR_Tank_Vertical"), "Tank_B_R", new Vector3(22.2f, 0f, -0.8f), 0f);
            PlaceStatic(root, Prim("PR_Barrel_Industrial"), "Barrel_B_L1", new Vector3(-18.5f, 0f, -1.2f), 0f);
            PlaceStatic(root, Prim("PR_Barrel_Industrial"), "Barrel_B_R1", new Vector3(19.0f, 0f, -1.2f), 30f);
            PlaceStatic(root, Props("PR_Warning_Traffic"), "Warning_B_CenterL", new Vector3(-4.5f, 0f, -11.5f), 0f);
            PlaceStatic(root, Props("PR_Warning_Traffic"), "Warning_B_CenterR", new Vector3(4.5f, 0f, -11.5f), 0f);
            PlaceStatic(root, Prim("PR_Cable_Bundle"), "Cable_B_L", new Vector3(-5.2f, 0f, -6.5f), 0f);
            PlaceStatic(root, Prim("PR_Cable_Bundle"), "Cable_B_R", new Vector3(5.2f, 0f, -5.0f), 0f);

            // Overhead pipe bridges, pillars, hanging screens & lamps
            PlaceStatic(root, Props("PR_Pillar_Tall"), "Pillar_B_L1", new Vector3(-5.8f, 0f, -0.5f), 0f);
            PlaceStatic(root, Props("PR_Pillar_Tall"), "Pillar_B_R1", new Vector3(5.8f, 0f, -0.5f), 0f);
            PlaceStatic(root, Props("PR_Pillar_Yellow"), "Pillar_B_L2", new Vector3(-23.4f, 0f, -6.0f), 0f);
            PlaceStatic(root, Props("PR_Pillar_Yellow"), "Pillar_B_R2", new Vector3(23.4f, 0f, -6.0f), 0f);

            PlacePipeRunX(root, "OverheadPipe_B_1", -9.5f, 5.8f, -20.5f, 20.5f, 0.38f);
            PlacePipeRunX(root, "OverheadPipe_B_2", -3.0f, 5.8f, -20.5f, 20.5f, 0.38f);
            PlacePipeRunZ(root, "Pipe_B_Left", -24.1f, 2.7f, -11.2f, -1.0f, 0.38f);
            PlacePipeRunZ(root, "Pipe_B_Right", 24.1f, 2.7f, -11.2f, -1.0f, 0.38f);

            PlaceStatic(root, Props("PR_Screen_Hanging"), "Screen_Hanging_B", new Vector3(0f, 5.4f, -11.5f), 0f);
            PlaceStatic(root, Prim("PR_Lamp_Hanging"), "Lamp_B_Center", new Vector3(0f, 6.2f, -6.0f), 0f);
            PlaceStatic(root, Prim("PR_Lamp_Hanging"), "Lamp_B_Left", new Vector3(-13f, 6.2f, -6.0f), 0f);
            PlaceStatic(root, Prim("PR_Lamp_Hanging"), "Lamp_B_Right", new Vector3(13f, 6.2f, -6.0f), 0f);
        }

        private static void CreateZoneBPatrolEnemy(Transform parent, Vector3 startPos)
        {
            GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = "Enemy_ZoneB_Patrol";
            enemy.tag = "Enemy";
            enemy.transform.SetParent(parent, false);
            enemy.transform.position = startPos;

            Material enemyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Enemy.mat");
            if (enemyMat != null)
                enemy.GetComponent<Renderer>().sharedMaterial = enemyMat;

            PatrolMover pm = enemy.AddComponent<PatrolMover>();
            pm.moveOffset = new Vector3(6f, 0f, 0f);
            pm.speed = 2.0f;
            pm.carryPlayer = false;

            EnemyHit eh = enemy.AddComponent<EnemyHit>();
            eh.hitRadius = 1.25f;

            Undo.RegisterCreatedObjectUndo(enemy, "Create Zone B Enemy");
        }

        private static void PlacePipeRunZ(Transform root, string prefix, float x, float y, float zMin, float zMax, float pipeScale)
        {
            float step = 8.0f * pipeScale; // PR_Pipe_Long is 8m along local X -> exact tiling along Z when rotY=90.
            int idx = 0;
            for (float z = zMin; z <= zMax + 0.01f; z += step)
            {
                string prefab = (idx % 3 == 1) ? Props("PR_Pipe_Glass") : Props("PR_Pipe_Long");
                GameObject p = PlaceStatic(root, prefab, $"{prefix}_{idx}", new Vector3(x, y, z), 90f);
                if (p != null) p.transform.localScale = Vector3.one * pipeScale;
                idx++;
            }
        }

        private static void PlacePipeRunX(Transform root, string prefix, float z, float y, float xMin, float xMax, float pipeScale)
        {
            float step = 8.0f * pipeScale; // Exact end-to-end tiling with zero overlap.
            int idx = 0;
            for (float x = xMin; x <= xMax + 0.01f; x += step)
            {
                string prefab = (idx % 3 == 1) ? Props("PR_Pipe_Glass") : Props("PR_Pipe_Long");
                GameObject p = PlaceStatic(root, prefab, $"{prefix}_{idx}", new Vector3(x, y, z), 0f);
                if (p != null) p.transform.localScale = Vector3.one * pipeScale;
                idx++;
            }
        }

        private static GameObject PlaceStatic(Transform parent, string prefabPath, string name, Vector3 pos, float rotY)
        {
            GameObject go = PlaceDynamic(parent, prefabPath, name, pos, rotY);
            if (go != null)
                SetStaticRecursive(go, StaticPropFlags);
            return go;
        }

        private static GameObject PlaceDynamic(Transform parent, string prefabPath, string name, Vector3 pos, float rotY)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[PaintRush] Missing prefab: " + prefabPath);
                return null;
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            Undo.RegisterCreatedObjectUndo(inst, "Place Dressing Prop");
            return inst;
        }

        private static void SetStaticRecursive(GameObject go, StaticEditorFlags flags)
        {
            GameObjectUtility.SetStaticEditorFlags(go, flags);
            for (int i = 0; i < go.transform.childCount; i++)
                SetStaticRecursive(go.transform.GetChild(i).gameObject, flags);
        }

        private static Transform FindOrCreateChild(Transform parent, string name)
        {
            if (parent != null)
            {
                Transform t = parent.Find(name);
                if (t != null) return t;
            }
            GameObject existing = GameObject.Find(name);
            if (existing != null) return existing.transform;

            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, "Create Zone Parent");
            return go.transform;
        }

        private static Transform RecreateDressingParent(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
                Undo.DestroyObjectImmediate(existing.gameObject);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, "Create Dressing Parent");
            return go.transform;
        }

        private static void ClearByName(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go != null) Undo.DestroyObjectImmediate(go);
        }

        private static string Props(string name) => FactoryPrefabLibraryBuilder.PropsDir + "/" + name + ".prefab";
        private static string Prim(string name) => FactoryPrefabLibraryBuilder.PrimitivesDir + "/" + name + ".prefab";
        private static string Gameplay(string name) => FactoryPrefabLibraryBuilder.GameplayDir + "/" + name + ".prefab";
    }
}
#endif
