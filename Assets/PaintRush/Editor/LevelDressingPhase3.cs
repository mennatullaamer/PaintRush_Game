#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PaintRush.Editor
{
    /// <summary>
    /// Phase 3 dressing builder:
    /// - Zone C (Machines): large machines, tanks, pillars, cables, control panels, rotating arms/cogs,
    ///   moving & hidden platforms, 3 enemies (1 fast patrol + 2 breaker guards), compound R+B+Y puzzle.
    /// - Zone D (Exit): detailed ExitDoor framing, Generator, Main Transformer with lighting & lever.
    /// - Factory Structure: upper structural walls, wall ribs, floor framing, full ceiling with trusses/beams.
    /// Preserves all existing objects and Phase 2 Dressing_Zone_A / Dressing_Zone_B.
    /// </summary>
    public static class LevelDressingPhase3
    {
        private const StaticEditorFlags StaticPropFlags =
            StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.ContributeGI |
            StaticEditorFlags.OccluderStatic |
            StaticEditorFlags.OccludeeStatic;

        private const string MaterialsDir = "Assets/PaintRush/Materials";

        [MenuItem("Tools/PaintRush/Apply Phase 3 Dressing (Zones C, D & Structure)")]
        public static void ApplyPhase3Dressing()
        {
            PaintRushTagLayerSetup.EnsureTagsAndLayers();
            FactoryPrefabLibraryBuilder.EnsureFolder(MaterialsDir);

            // Ensure structural URP Lit materials exist
            Material wallUpperMat = GetOrCreateUrpLit("PR_Struct_WallDark", new Color(0.16f, 0.18f, 0.21f), 0.35f, 0.38f);
            Material trussSteelMat = GetOrCreateUrpLit("PR_Struct_TrussSteel", new Color(0.12f, 0.13f, 0.16f), 0.70f, 0.50f);
            Material ceilingMat = GetOrCreateUrpLit("PR_Struct_Ceiling", new Color(0.09f, 0.10f, 0.12f), 0.25f, 0.30f);
            Material floorTrimMat = GetOrCreateUrpLit("PR_Struct_FloorTrim", new Color(0.22f, 0.24f, 0.28f), 0.55f, 0.45f);
            Material copperMat = GetOrCreateUrpLit("PR_CopperCoil", new Color(0.76f, 0.44f, 0.22f), 0.85f, 0.60f);
            Material transformerGlowMat = GetOrCreateUrpLit("PR_TransformerGlow", new Color(0.25f, 0.85f, 1.0f), 0.1f, 0.85f, new Color(0.25f, 0.85f, 1.0f) * 2.4f);
            Material beaconRedMat = GetOrCreateUrpLit("PR_BeaconRed", new Color(0.95f, 0.22f, 0.22f), 0.1f, 0.80f, new Color(1.0f, 0.22f, 0.22f) * 2.0f);
            Material nodeRedMat = GetOrCreateUrpLit("PR_NodeRed", new Color(0.90f, 0.22f, 0.24f), 0.2f, 0.65f, new Color(0.90f, 0.20f, 0.20f) * 1.4f);
            Material nodeBlueMat = GetOrCreateUrpLit("PR_NodeBlue", new Color(0.18f, 0.55f, 0.96f), 0.2f, 0.65f, new Color(0.18f, 0.55f, 0.96f) * 1.4f);
            Material nodeYellowMat = GetOrCreateUrpLit("PR_NodeYellow", new Color(0.96f, 0.82f, 0.18f), 0.2f, 0.65f, new Color(0.96f, 0.82f, 0.18f) * 1.4f);

            GameObject roomDecor = GameObject.Find("Room1_Decor");
            Transform roomRoot = roomDecor != null ? roomDecor.transform : null;

            Transform zoneC = FindOrCreateChild(roomRoot, "Zone_C_Machines");
            Transform zoneD = FindOrCreateChild(roomRoot, "Zone_D_Exit");

            Transform dressC = RecreateParent(zoneC, "Dressing_Zone_C");
            Transform dressD = RecreateParent(zoneD, "Dressing_Zone_D");
            Transform dressStruct = RecreateParent(roomRoot, "Dressing_FactoryStructure");

            DressZoneC(dressC, nodeRedMat, nodeBlueMat, nodeYellowMat);
            DressZoneD(dressD, trussSteelMat, wallUpperMat, copperMat, transformerGlowMat, beaconRedMat);
            BuildFactoryStructure(dressStruct, wallUpperMat, trussSteelMat, ceilingMat, floorTrimMat);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[PaintRush] Phase 3 dressing applied: Dressing_Zone_C, Dressing_Zone_D, Dressing_FactoryStructure.");
        }

        [MenuItem("Tools/PaintRush/Clear Phase 3 Dressing (Zones C, D & Structure)")]
        public static void ClearPhase3Dressing()
        {
            DestroyByName("Dressing_Zone_C");
            DestroyByName("Dressing_Zone_D");
            DestroyByName("Dressing_FactoryStructure");
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[PaintRush] Cleared Phase 3 dressing.");
        }

        // =====================================================================
        // ZONE C — MACHINES
        // =====================================================================
        private static void DressZoneC(Transform root, Material nodeRedMat, Material nodeBlueMat, Material nodeYellowMat)
        {
            // 1. Large machines & hoppers (placed cleanly around existing Zone_C_Machines & PaintBarrels)
            PlaceStatic(root, Props("PR_Machine_Standard"), "Machine_C_EastBig1", new Vector3(15.2f, 0f, 16.5f), -90f);
            PlaceStatic(root, Props("PR_Machine_Fortified"), "Machine_C_EastBig2", new Vector3(19.2f, 0f, 16.5f), 180f);
            PlaceStatic(root, Props("PR_Machine_Window"), "Machine_C_EastMid", new Vector3(11.8f, 0f, 14.5f), -90f);
            PlaceStatic(root, Props("PR_Hopper_Round"), "Hopper_C_EastRear", new Vector3(18.5f, 0f, 13.5f), 0f);
            PlaceStatic(root, Props("PR_Machine_Standard"), "Machine_C_WestRear", new Vector3(-19.5f, 0f, 18.2f), 90f);
            PlaceStatic(root, Props("PR_Scanner_High"), "Scanner_C_WestMid", new Vector3(-12.8f, 0f, 13.8f), 90f);
            PlaceStatic(root, Props("PR_Machine_Fortified"), "Machine_C_WestFront", new Vector3(-17.8f, 0f, 1.5f), 90f);

            // 2. Industrial vertical tanks along outer flanks
            PlaceStatic(root, Prim("PR_Tank_Vertical"), "Tank_C_W1", new Vector3(-22.2f, 0f, 1.8f), 0f);
            PlaceStatic(root, Prim("PR_Tank_Vertical"), "Tank_C_W2", new Vector3(-22.2f, 0f, 15.2f), 0f);
            PlaceStatic(root, Prim("PR_Tank_Vertical"), "Tank_C_W3", new Vector3(-22.2f, 0f, 18.6f), 0f);
            PlaceStatic(root, Prim("PR_Tank_Vertical"), "Tank_C_E1", new Vector3(22.2f, 0f, 2.2f), 0f);
            PlaceStatic(root, Prim("PR_Tank_Vertical"), "Tank_C_E2", new Vector3(22.2f, 0f, 15.2f), 0f);
            PlaceStatic(root, Prim("PR_Tank_Vertical"), "Tank_C_E3", new Vector3(22.2f, 0f, 18.6f), 0f);

            // 3. Control panels & hanging screens
            PlaceStatic(root, Props("PR_Screen_Panel"), "ControlPanel_C_L1", new Vector3(-8.2f, 0f, 13.0f), 45f);
            PlaceStatic(root, Props("PR_Screen_Panel"), "ControlPanel_C_R1", new Vector3(8.2f, 0f, 12.8f), -45f);
            PlaceStatic(root, Props("PR_Screen_Panel"), "ControlPanel_C_E2", new Vector3(13.2f, 0f, 12.4f), 0f);
            PlaceStatic(root, Props("PR_Screen_Hanging"), "Screen_Hanging_C_Mid", new Vector3(0f, 5.4f, 6.0f), 0f);
            PlaceStatic(root, Props("PR_Screen_Hanging"), "Screen_Hanging_C_Rear", new Vector3(0f, 5.4f, 16.5f), 0f);

            // 4. Pillars framing the main Zone C aisle (clear of RedBarrier_Main at x=-4..4, z=11.5)
            PlaceStatic(root, Props("PR_Pillar_Yellow"), "Pillar_C_L1", new Vector3(-5.8f, 0f, 6.2f), 0f);
            PlaceStatic(root, Props("PR_Pillar_Yellow"), "Pillar_C_R1", new Vector3(5.8f, 0f, 6.2f), 0f);
            PlaceStatic(root, Props("PR_Pillar_Tall"), "Pillar_C_L2", new Vector3(-5.8f, 0f, 12.2f), 0f);
            PlaceStatic(root, Props("PR_Pillar_Tall"), "Pillar_C_R2", new Vector3(5.8f, 0f, 12.2f), 0f);
            PlaceStatic(root, Props("PR_Pillar_Yellow"), "Pillar_C_L3", new Vector3(-5.8f, 0f, 19.6f), 0f);
            PlaceStatic(root, Props("PR_Pillar_Yellow"), "Pillar_C_R3", new Vector3(5.8f, 0f, 19.6f), 0f);

            // 5. Cable bundles linking machines, refill stations, and the puzzle bay
            PlaceStatic(root, Prim("PR_Cable_Bundle"), "Cable_C_L1", new Vector3(-4.8f, 0f, 2.5f), 0f);
            PlaceStatic(root, Prim("PR_Cable_Bundle"), "Cable_C_L2", new Vector3(-4.8f, 0f, 7.5f), 0f);
            PlaceStatic(root, Prim("PR_Cable_Bundle"), "Cable_C_R1", new Vector3(4.8f, 0f, 2.5f), 0f);
            PlaceStatic(root, Prim("PR_Cable_Bundle"), "Cable_C_R2", new Vector3(4.8f, 0f, 8.2f), 0f);
            PlaceStatic(root, Prim("PR_Cable_Bundle"), "Cable_C_Puzzle1", new Vector3(6.8f, 0f, 17.5f), 90f);
            PlaceStatic(root, Prim("PR_Cable_Bundle"), "Cable_C_Puzzle2", new Vector3(2.8f, 0f, 19.6f), 90f);

            // 6. Rotating Mechanical Arms (dynamic, oscillating) & Rotating Cogs (dynamic, spinning)
            PlaceRotatingArm(root, Props("PR_RobotArm_A"), "RotatingArm_C_W1", new Vector3(-16.2f, 0f, 6.5f), 90f, 35f, 35f, 0f);
            PlaceRotatingArm(root, Props("PR_RobotArm_B"), "RotatingArm_C_E1", new Vector3(16.5f, 0f, 6.0f), -90f, 40f, 40f, 1.4f);
            PlaceRotatingArm(root, Props("PR_RobotArm_A"), "RotatingArm_C_E2", new Vector3(16.5f, 0f, 14.5f), 180f, 32f, 30f, 2.3f);
            PlaceRotatingArm(root, Props("PR_RobotArm_B"), "RotatingArm_C_W2", new Vector3(-11.2f, 0f, 19.0f), 0f, 38f, 35f, 0.7f);

            PlaceSpinningCog(root, "RotatingCog_C_W1", new Vector3(-13.0f, 2.8f, 3.0f), Vector3.up, 55f);
            PlaceSpinningCog(root, "RotatingCog_C_E1", new Vector3(13.0f, 2.8f, 3.2f), Vector3.up, -65f);
            PlaceSpinningCog(root, "RotatingCog_C_E2", new Vector3(15.2f, 3.2f, 16.5f), Vector3.up, 75f);
            PlaceSpinningCog(root, "RotatingCog_C_W2", new Vector3(-13.0f, 2.8f, 9.5f), Vector3.up, -50f);

            // 7. Moving & Hidden Platforms in Zone C (plus elevated east catwalk)
            GameObject movingCEast = PlaceDynamic(root, Gameplay("PR_Platform_Moving"), "MovingPlatform_ZoneC_East", new Vector3(14.5f, 2.2f, 11.2f), 0f);
            if (movingCEast != null)
            {
                PatrolMover pm = movingCEast.GetComponent<PatrolMover>();
                if (pm != null)
                {
                    pm.moveOffset = new Vector3(0f, 0f, 5.2f);
                    pm.speed = 2.0f;
                    pm.carryPlayer = true;
                }
            }
            PlaceStatic(root, Props("PR_Catwalk_Straight"), "Catwalk_C_EastGoal", new Vector3(14.5f, 2.4f, 18.8f), 90f);
            PlaceDynamic(root, Gameplay("PR_Platform_Hidden"), "HiddenPlatform_ZoneC_West", new Vector3(-11.0f, 2.2f, 11.5f), 0f);
            PlaceDynamic(root, Gameplay("PR_Platform_Hidden"), "HiddenPlatform_ZoneC_East", new Vector3(10.5f, 2.6f, 16.2f), 0f);

            // 8. 3 Enemy Robots in Zone C: 1 Fast Patrol + 2 Breaker Guards
            CreateEnemyRobot(root, "Enemy_ZoneC_FastPatrol", new Vector3(3.5f, 1.0f, 7.2f), new Vector3(-7.0f, 0f, 0f), 4.2f, 1.25f);
            CreateEnemyRobot(root, "Enemy_ZoneC_Guard_L", new Vector3(-4.5f, 1.0f, 18.4f), new Vector3(2.4f, 0f, 0f), 1.6f, 1.20f);
            CreateEnemyRobot(root, "Enemy_ZoneC_Guard_R", new Vector3(2.0f, 1.0f, 18.4f), new Vector3(2.4f, 0f, 0f), 1.6f, 1.20f);

            // 9. Compound Red + Blue + Yellow Puzzle + Zone Breaker housing + Refills (no soft-lock)
            BuildCompoundPuzzleZoneC(root, nodeRedMat, nodeBlueMat, nodeYellowMat);

            // 10. Dense prop clusters (pallets, crates, barrels, cones, warnings, pipes, lamps)
            PlaceStatic(root, Prim("PR_Pallet"), "Pallet_C_L1", new Vector3(-16.5f, 0f, 6.2f), 0f);
            PlaceStatic(root, Props("PR_BoxLarge"), "BoxLarge_C_L1", new Vector3(-16.5f, 0.18f, 6.2f), 12f);
            PlaceStatic(root, Prim("PR_Barrel_Industrial"), "Barrel_C_L1", new Vector3(-18.2f, 0f, 7.6f), 0f);
            PlaceStatic(root, Prim("PR_Barrel_Industrial"), "Barrel_C_L2", new Vector3(-14.8f, 0f, 19.2f), 30f);

            PlaceStatic(root, Prim("PR_Pallet"), "Pallet_C_R1", new Vector3(17.5f, 0f, 1.8f), 0f);
            PlaceStatic(root, Props("PR_BoxWide"), "BoxWide_C_R1", new Vector3(17.5f, 0.18f, 1.8f), 90f);
            PlaceStatic(root, Prim("PR_Barrel_Industrial"), "Barrel_C_R1", new Vector3(19.2f, 0f, 3.2f), 0f);
            PlaceStatic(root, Props("PR_Cone"), "Cone_C_CenterL", new Vector3(-4.2f, 0f, 1.5f), 0f);
            PlaceStatic(root, Props("PR_Cone"), "Cone_C_CenterR", new Vector3(4.2f, 0f, 1.5f), 0f);
            PlaceStatic(root, Props("PR_Warning_Orange"), "Warning_C_BarrierL", new Vector3(-4.6f, 0f, 10.6f), 0f);
            PlaceStatic(root, Props("PR_Warning_Traffic"), "Warning_C_BarrierR", new Vector3(4.6f, 0f, 10.6f), 0f);
            PlaceStatic(root, Props("PR_Arrow_Floor"), "Arrow_C_Mid", new Vector3(0f, 0.03f, 5.5f), 0f);
            PlaceStatic(root, Props("PR_Arrow_Floor"), "Arrow_C_ExitApproach", new Vector3(0f, 0.03f, 16.5f), 0f);

            // Overhead & wall pipe runs (sleek 0.38 scale, exact 3.04m spacing)
            PlacePipeRunX(root, "OverheadPipe_C_1", 4.0f, 5.8f, -20.5f, 20.5f, 0.38f);
            PlacePipeRunX(root, "OverheadPipe_C_2", 14.5f, 5.8f, -20.5f, 20.5f, 0.38f);
            PlacePipeRunZ(root, "Pipe_C_Left", -24.1f, 2.7f, 1.5f, 19.5f, 0.38f);
            PlacePipeRunZ(root, "Pipe_C_Right", 24.1f, 2.7f, 1.5f, 19.5f, 0.38f);

            PlaceStatic(root, Prim("PR_Lamp_Hanging"), "Lamp_C_Center1", new Vector3(0f, 6.4f, 4.0f), 0f);
            PlaceStatic(root, Prim("PR_Lamp_Hanging"), "Lamp_C_Center2", new Vector3(0f, 6.4f, 14.0f), 0f);
            PlaceStatic(root, Prim("PR_Lamp_Hanging"), "Lamp_C_Left", new Vector3(-13.5f, 6.4f, 9.0f), 0f);
            PlaceStatic(root, Prim("PR_Lamp_Hanging"), "Lamp_C_Right", new Vector3(13.5f, 6.4f, 9.0f), 0f);

            // Depth/silhouette accent lights in Zone C
            CreatePointLight(root, "Light_C_Silhouette_W", new Vector3(-14f, 5.2f, 10f), new Color(0.35f, 0.65f, 1.0f), 8f, 18f);
            CreatePointLight(root, "Light_C_Silhouette_E", new Vector3(14f, 5.2f, 15f), new Color(1.0f, 0.65f, 0.32f), 8f, 18f);
        }

        private static void BuildCompoundPuzzleZoneC(Transform root, Material redMat, Material blueMat, Material yellowMat)
        {
            GameObject puzzleRoot = new GameObject("CompoundPuzzle_ZoneC");
            puzzleRoot.transform.SetParent(root, false);

            // Step 1 (Red): Breakable wooden barricade + Red repair node
            PlaceDynamic(puzzleRoot.transform, Gameplay("PR_WoodenBox_Breakable"), "WoodenBox_ZoneC_Puzzle", new Vector3(6.2f, 0f, 14.8f), 0f);
            GameObject redNode = PlaceStatic(puzzleRoot.transform, Props("PR_Machine_Fortified"), "PuzzleNode_C_Red", new Vector3(8.5f, 0f, 15.0f), -90f);
            AddColorBeaconCap(redNode, new Vector3(0f, 2.8f, 0f), redMat);

            // Step 2 (Blue): Coolant manifold node (guards & moving platform frozen with Blue)
            GameObject blueNode = PlaceStatic(puzzleRoot.transform, Props("PR_Machine_Window"), "PuzzleNode_C_Blue", new Vector3(8.5f, 0f, 17.8f), -90f);
            AddColorBeaconCap(blueNode, new Vector3(0f, 2.8f, 0f), blueMat);

            // Step 3 (Yellow): Bounce pad + Yellow power node + Zone Breaker console
            PlaceDynamic(puzzleRoot.transform, Gameplay("PR_BouncePad"), "BouncePad_ZoneC_Puzzle", new Vector3(10.8f, 0.05f, 13.8f), 0f);
            GameObject yellowNode = PlaceStatic(puzzleRoot.transform, Props("PR_Machine_Standard"), "PuzzleNode_C_Yellow", new Vector3(6.2f, 0f, 19.2f), 180f);
            AddColorBeaconCap(yellowNode, new Vector3(0f, 2.8f, 0f), yellowMat);
            PlaceStatic(puzzleRoot.transform, Props("PR_Lever_Single"), "ZoneBreaker_C_Lever", new Vector3(5.0f, 0f, 18.2f), 180f);

            // Accessible Refill Stations near Zone C puzzle (Red, Blue, Yellow)
            PlaceDynamic(puzzleRoot.transform, Gameplay("PR_RefillStation_Red"), "Refill_ZoneC_Red", new Vector3(4.0f, 0f, 13.4f), 0f);
            PlaceDynamic(puzzleRoot.transform, Gameplay("PR_RefillStation_Blue"), "Refill_ZoneC_Blue", new Vector3(4.0f, 0f, 15.8f), 0f);
            PlaceDynamic(puzzleRoot.transform, Gameplay("PR_RefillStation_Yellow"), "Refill_ZoneC_Yellow", new Vector3(8.2f, 0f, 12.6f), 0f);
        }

        // =====================================================================
        // ZONE D — EXIT (Large Exit Door Frame, Generator, Main Transformer + Lever)
        // =====================================================================
        private static void DressZoneD(
            Transform root,
            Material steelMat,
            Material wallMat,
            Material copperMat,
            Material glowMat,
            Material beaconRedMat)
        {
            // 1. Large Detailed Exit Door Portal Framing around existing ExitDoor (0, 2, 21)
            GameObject doorFrame = new GameObject("ExitDoor_PortalFrame");
            doorFrame.transform.SetParent(root, false);

            // Twin massive door pilasters flanking ExitDoor (x = ±4.4, z = 20.8)
            CreateStaticPrimitive(doorFrame.transform, "DoorPilaster_L", PrimitiveType.Cube, new Vector3(-4.45f, 2.75f, 20.9f), new Vector3(1.1f, 5.5f, 1.4f), steelMat, true);
            CreateStaticPrimitive(doorFrame.transform, "DoorPilaster_R", PrimitiveType.Cube, new Vector3(4.45f, 2.75f, 20.9f), new Vector3(1.1f, 5.5f, 1.4f), steelMat, true);
            // Overhead steel portal header & upper divider wall spanning x=-25..25 from y=4.0..9.5
            CreateStaticPrimitive(doorFrame.transform, "DoorHeader_Beam", PrimitiveType.Cube, new Vector3(0f, 4.75f, 20.9f), new Vector3(10.2f, 1.5f, 1.5f), steelMat, true);
            CreateStaticPrimitive(doorFrame.transform, "DoorUpperWall_L", PrimitiveType.Cube, new Vector3(-14.75f, 6.75f, 21.0f), new Vector3(20.5f, 5.5f, 0.8f), wallMat, true);
            CreateStaticPrimitive(doorFrame.transform, "DoorUpperWall_R", PrimitiveType.Cube, new Vector3(14.75f, 6.75f, 21.0f), new Vector3(20.5f, 5.5f, 0.8f), wallMat, true);
            CreateStaticPrimitive(doorFrame.transform, "DoorUpperWall_Center", PrimitiveType.Cube, new Vector3(0f, 7.5f, 21.0f), new Vector3(9.0f, 4.0f, 0.8f), wallMat, true);

            // Gate warning beacons & overhead Exit sign
            CreateStaticPrimitive(doorFrame.transform, "ExitBeacon_L", PrimitiveType.Cylinder, new Vector3(-4.45f, 5.7f, 20.6f), new Vector3(0.45f, 0.25f, 0.45f), beaconRedMat, false);
            CreateStaticPrimitive(doorFrame.transform, "ExitBeacon_R", PrimitiveType.Cylinder, new Vector3(4.45f, 5.7f, 20.6f), new Vector3(0.45f, 0.25f, 0.45f), beaconRedMat, false);
            PlaceStatic(doorFrame.transform, Props("PR_Screen_Hanging"), "ExitDoor_OverheadScreen", new Vector3(0f, 5.45f, 19.9f), 0f);
            PlaceStatic(doorFrame.transform, Props("PR_Arrow_Floor"), "ExitDoor_FloorArrow", new Vector3(0f, 0.03f, 22.0f), 0f);

            // 2. Main Transformer + Distinctive Lighting + Interactive Lever (accessible forecourt (-7.4, 0, 19.2))
            GameObject transformer = new GameObject("MainTransformer_Assembly");
            transformer.transform.SetParent(root, false);
            transformer.transform.position = new Vector3(-7.4f, 0f, 19.0f);

            PlaceStatic(transformer.transform, Props("PR_Machine_Fortified"), "MainTransformer_CoreHousing", Vector3.zero, 90f);
            CreateStaticPrimitive(transformer.transform, "Transformer_BasePlinth", PrimitiveType.Cube, new Vector3(0f, 0.15f, 0f), new Vector3(4.8f, 0.30f, 4.2f), steelMat, true);
            // High-voltage insulator towers & glowing core orb
            CreateStaticPrimitive(transformer.transform, "HV_Tower_L", PrimitiveType.Cylinder, new Vector3(-1.1f, 3.6f, 0.6f), new Vector3(0.45f, 1.4f, 0.45f), copperMat, true);
            CreateStaticPrimitive(transformer.transform, "HV_Tower_R", PrimitiveType.Cylinder, new Vector3(1.1f, 3.6f, 0.6f), new Vector3(0.45f, 1.4f, 0.45f), copperMat, true);
            CreateStaticPrimitive(transformer.transform, "HV_Crossbar", PrimitiveType.Cube, new Vector3(0f, 4.95f, 0.6f), new Vector3(2.8f, 0.22f, 0.28f), steelMat, false);
            CreateStaticPrimitive(transformer.transform, "Transformer_GlowCore", PrimitiveType.Sphere, new Vector3(0f, 4.95f, 0.6f), new Vector3(0.85f, 0.85f, 0.85f), glowMat, false);

            // Interactive Lever on front plinth
            PlaceDynamic(transformer.transform, Props("PR_Lever_Single"), "MainTransformer_Lever", new Vector3(1.9f, 0f, -1.6f), 180f);
            PlaceStatic(transformer.transform, Props("PR_Screen_Panel"), "MainTransformer_ControlPanel", new Vector3(-1.8f, 0f, -1.6f), 160f);

            // Distinctive Transformer lighting (SpotLight + PointLight)
            CreateSpotLight(transformer.transform, "MainTransformer_SpotLight", new Vector3(0f, 7.2f, -1.5f), Quaternion.Euler(65f, 0f, 0f), new Color(0.45f, 0.90f, 1.0f), 18f, 14f, 55f);
            CreatePointLight(transformer.transform, "MainTransformer_CoreLight", new Vector3(0f, 4.9f, 0.2f), new Color(0.35f, 0.88f, 1.0f), 10f, 12f);

            // Heavy cables from Main Transformer to Exit Door & Generator relay
            PlaceStatic(root, Prim("PR_Cable_Bundle"), "Cable_Transformer_ToDoor", new Vector3(-3.8f, 0f, 19.6f), 90f);

            // 3. Generator (inside Zone D chamber at (8.0, 0, 23.0) + forecourt relay console at (7.4, 0, 19.2))
            GameObject genChamber = new GameObject("ZoneD_Generator");
            genChamber.transform.SetParent(root, false);
            genChamber.transform.position = new Vector3(8.5f, 0f, 23.0f);

            PlaceStatic(genChamber.transform, Props("PR_Machine_Standard"), "Generator_TurbineBlock", Vector3.zero, -90f);
            CreateStaticPrimitive(genChamber.transform, "Generator_Base", PrimitiveType.Cube, new Vector3(0f, 0.15f, 0f), new Vector3(5.2f, 0.30f, 3.6f), steelMat, true);
            CreateStaticPrimitive(genChamber.transform, "Generator_CylinderCore", PrimitiveType.Cylinder, new Vector3(-0.6f, 2.2f, 0f), new Vector3(1.6f, 1.3f, 1.6f), copperMat, true);
            CreateStaticPrimitive(genChamber.transform, "Generator_Exhaust_L", PrimitiveType.Cylinder, new Vector3(1.4f, 3.4f, -0.7f), new Vector3(0.45f, 2.0f, 0.45f), steelMat, false);
            CreateStaticPrimitive(genChamber.transform, "Generator_Exhaust_R", PrimitiveType.Cylinder, new Vector3(1.4f, 3.4f, 0.7f), new Vector3(0.45f, 2.0f, 0.45f), steelMat, false);
            CreateStaticPrimitive(genChamber.transform, "Generator_StatusRing", PrimitiveType.Cylinder, new Vector3(-0.6f, 3.55f, 0f), new Vector3(1.7f, 0.12f, 1.7f), glowMat, false);
            CreatePointLight(genChamber.transform, "Generator_ChamberLight", new Vector3(-0.6f, 4.4f, 0f), new Color(1.0f, 0.80f, 0.35f), 9f, 14f);

            // Forecourt Power Relay + Exit Chamber flanking props
            PlaceStatic(root, Props("PR_Machine_Window"), "ZoneD_PowerRelay_Forecourt", new Vector3(7.5f, 0f, 19.2f), 180f);
            PlaceStatic(root, Prim("PR_Tank_Vertical"), "Tank_D_Chamber_W", new Vector3(-11.5f, 0f, 23.0f), 0f);
            PlaceStatic(root, Prim("PR_Barrel_Industrial"), "Barrel_D_Chamber_W1", new Vector3(-7.5f, 0f, 23.2f), 0f);
            PlaceStatic(root, Prim("PR_Barrel_Industrial"), "Barrel_D_Chamber_W2", new Vector3(-6.2f, 0f, 23.6f), 45f);
            PlaceStatic(root, Prim("PR_Railing_Segment"), "Rail_D_WinL", new Vector3(-3.2f, 0f, 23.0f), 90f);
            PlaceStatic(root, Prim("PR_Railing_Segment"), "Rail_D_WinR", new Vector3(3.2f, 0f, 23.0f), 90f);
            PlaceStatic(root, Props("PR_Warning_Traffic"), "Warning_D_L", new Vector3(-3.5f, 0f, 22.0f), 180f);
            PlaceStatic(root, Props("PR_Warning_Traffic"), "Warning_D_R", new Vector3(3.5f, 0f, 22.0f), 180f);
            PlaceStatic(root, Prim("PR_Lamp_Hanging"), "Lamp_D_ExitChamber", new Vector3(0f, 6.4f, 23.0f), 0f);
            CreatePointLight(root, "Light_D_ExitBeacon", new Vector3(0f, 4.8f, 23.2f), new Color(1.0f, 0.92f, 0.65f), 10f, 16f);
        }

        // =====================================================================
        // FACTORY STRUCTURE (Walls, Floor Framing, Full Ceiling + Trusses)
        // =====================================================================
        private static void BuildFactoryStructure(
            Transform root,
            Material wallMat,
            Material trussMat,
            Material ceilingMat,
            Material floorTrimMat)
        {
            // 1. Upper Structural Walls extending from y=4.0 up to y=9.6 (preserves existing Wall_* at y=0..4)
            GameObject walls = new GameObject("Structural_UpperWalls");
            walls.transform.SetParent(root, false);
            CreateStaticPrimitive(walls.transform, "UpperWall_Front", PrimitiveType.Cube, new Vector3(0f, 6.8f, -25.0f), new Vector3(51.0f, 5.6f, 1.0f), wallMat, true);
            CreateStaticPrimitive(walls.transform, "UpperWall_Back", PrimitiveType.Cube, new Vector3(0f, 6.8f, 25.0f), new Vector3(51.0f, 5.6f, 1.0f), wallMat, true);
            CreateStaticPrimitive(walls.transform, "UpperWall_Left", PrimitiveType.Cube, new Vector3(-25.0f, 6.8f, 0f), new Vector3(1.0f, 5.6f, 50.0f), wallMat, true);
            CreateStaticPrimitive(walls.transform, "UpperWall_Right", PrimitiveType.Cube, new Vector3(25.0f, 6.8f, 0f), new Vector3(1.0f, 5.6f, 50.0f), wallMat, true);

            // Architectural wall pilasters / ribs every 8m around the perimeter
            for (float z = -21f; z <= 21.1f; z += 6f)
            {
                CreateStaticPrimitive(walls.transform, $"WallRib_L_{z}", PrimitiveType.Cube, new Vector3(-24.45f, 4.75f, z), new Vector3(0.45f, 9.5f, 0.70f), trussMat, true);
                CreateStaticPrimitive(walls.transform, $"WallRib_R_{z}", PrimitiveType.Cube, new Vector3(24.45f, 4.75f, z), new Vector3(0.45f, 9.5f, 0.70f), trussMat, true);
            }
            for (float x = -18f; x <= 18.1f; x += 6f)
            {
                CreateStaticPrimitive(walls.transform, $"WallRib_F_{x}", PrimitiveType.Cube, new Vector3(x, 4.75f, -24.45f), new Vector3(0.70f, 9.5f, 0.45f), trussMat, true);
                CreateStaticPrimitive(walls.transform, $"WallRib_B_{x}", PrimitiveType.Cube, new Vector3(x, 4.75f, 24.45f), new Vector3(0.70f, 9.5f, 0.45f), trussMat, true);
            }

            // 2. Detailed Floor Framing (perimeter curbing + flush center walkway borders & zone dividers)
            GameObject floor = new GameObject("Floor_Framing");
            floor.transform.SetParent(root, false);
            CreateStaticPrimitive(floor.transform, "Curb_Front", PrimitiveType.Cube, new Vector3(0f, 0.08f, -24.35f), new Vector3(49.0f, 0.16f, 0.45f), floorTrimMat, true);
            CreateStaticPrimitive(floor.transform, "Curb_Back", PrimitiveType.Cube, new Vector3(0f, 0.08f, 24.35f), new Vector3(49.0f, 0.16f, 0.45f), floorTrimMat, true);
            CreateStaticPrimitive(floor.transform, "Curb_Left", PrimitiveType.Cube, new Vector3(-24.35f, 0.08f, 0f), new Vector3(0.45f, 0.16f, 49.0f), floorTrimMat, true);
            CreateStaticPrimitive(floor.transform, "Curb_Right", PrimitiveType.Cube, new Vector3(24.35f, 0.08f, 0f), new Vector3(0.45f, 0.16f, 49.0f), floorTrimMat, true);

            // Flush steel walkway trim strips along the main corridor (height 0.02 so Robo never snags)
            CreateStaticPrimitive(floor.transform, "SpineStrip_L", PrimitiveType.Cube, new Vector3(-3.9f, 0.01f, -2.0f), new Vector3(0.28f, 0.02f, 44.0f), floorTrimMat, false);
            CreateStaticPrimitive(floor.transform, "SpineStrip_R", PrimitiveType.Cube, new Vector3(3.9f, 0.01f, -2.0f), new Vector3(0.28f, 0.02f, 44.0f), floorTrimMat, false);

            // Zone transition threshold strips
            float[] zoneBordersZ = { -12.0f, 0.0f, 12.0f, 20.2f };
            foreach (float zb in zoneBordersZ)
            {
                CreateStaticPrimitive(floor.transform, $"ZoneThreshold_{zb}", PrimitiveType.Cube, new Vector3(0f, 0.01f, zb), new Vector3(48.0f, 0.02f, 0.35f), floorTrimMat, false);
            }

            // 3. Full Enclosed Ceiling + Industrial Trusses & Beams (y = 7.8..9.7)
            GameObject ceiling = new GameObject("Ceiling_And_Trusses");
            ceiling.transform.SetParent(root, false);

            CreateStaticPrimitive(ceiling.transform, "Ceiling_Deck", PrimitiveType.Cube, new Vector3(0f, 9.7f, 0f), new Vector3(51.5f, 0.4f, 51.5f), ceilingMat, true);

            // Longitudinal spine girders (no colliders needed high overhead)
            float[] girderXs = { -17.5f, -6.2f, 6.2f, 17.5f };
            foreach (float gx in girderXs)
            {
                CreateStaticPrimitive(ceiling.transform, $"RoofGirder_Long_{gx}", PrimitiveType.Cube, new Vector3(gx, 9.15f, 0f), new Vector3(0.45f, 0.70f, 49.0f), trussMat, false);
            }

            // Transverse roof trusses every 6m
            for (float z = -21f; z <= 21.1f; z += 6f)
            {
                GameObject truss = new GameObject($"RoofTruss_{z}");
                truss.transform.SetParent(ceiling.transform, false);
                truss.transform.localPosition = new Vector3(0f, 8.2f, z);

                CreateStaticPrimitive(truss.transform, "BottomChord", PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(49.0f, 0.32f, 0.36f), trussMat, false);
                CreateStaticPrimitive(truss.transform, "TopChord", PrimitiveType.Cube, new Vector3(0f, 1.1f, 0f), new Vector3(49.0f, 0.28f, 0.36f), trussMat, false);

                for (float x = -20f; x <= 20.1f; x += 5f)
                {
                    CreateStaticPrimitive(truss.transform, $"Strut_{x}", PrimitiveType.Cube, new Vector3(x, 0.55f, 0f), new Vector3(0.24f, 1.1f, 0.24f), trussMat, false);
                }

                SetStaticRecursive(truss, StaticPropFlags);
            }

            // Subtle interior depth fill lights so enclosed ceiling creates atmospheric factory silhouettes
            CreatePointLight(ceiling.transform, "AmbientFill_ZoneA", new Vector3(0f, 7.2f, -18f), new Color(0.85f, 0.90f, 1.0f), 5.5f, 22f);
            CreatePointLight(ceiling.transform, "AmbientFill_ZoneB", new Vector3(0f, 7.2f, -6f), new Color(0.75f, 0.82f, 0.95f), 4.5f, 22f);
            CreatePointLight(ceiling.transform, "AmbientFill_ZoneC", new Vector3(0f, 7.2f, 10f), new Color(0.60f, 0.70f, 0.88f), 4.0f, 22f);
        }

        // =====================================================================
        // HELPERS
        // =====================================================================
        private static void CreateEnemyRobot(Transform parent, string name, Vector3 startPos, Vector3 moveOffset, float speed, float hitRadius)
        {
            GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = name;
            enemy.tag = "Enemy";
            enemy.transform.SetParent(parent, false);
            enemy.transform.position = startPos;

            Material enemyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Enemy.mat");
            if (enemyMat != null)
                enemy.GetComponent<Renderer>().sharedMaterial = enemyMat;

            PatrolMover pm = enemy.AddComponent<PatrolMover>();
            pm.moveOffset = moveOffset;
            pm.speed = speed;
            pm.carryPlayer = false;

            EnemyHit eh = enemy.AddComponent<EnemyHit>();
            eh.hitRadius = hitRadius;

            Undo.RegisterCreatedObjectUndo(enemy, "Create Enemy Robot");
        }

        private static void PlaceRotatingArm(Transform parent, string prefabPath, string name, Vector3 pos, float rotY, float speed, float oscAngle, float phaseOffset)
        {
            GameObject go = PlaceDynamic(parent, prefabPath, name, pos, rotY);
            if (go == null) return;
            MechanicalRotator rot = go.AddComponent<MechanicalRotator>();
            rot.axis = Vector3.up;
            rot.speed = speed;
            rot.oscillate = true;
            rot.oscillateAngle = oscAngle;
            rot.phaseOffset = phaseOffset;
        }

        private static void PlaceSpinningCog(Transform parent, string name, Vector3 pos, Vector3 axis, float speed)
        {
            GameObject go = PlaceDynamic(parent, Props("PR_Cog_Medium"), name, pos, 0f);
            if (go == null) return;
            // Remove collider from high decorative spinning cogs so they don't snag cameras/players
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            MechanicalRotator rot = go.AddComponent<MechanicalRotator>();
            rot.axis = axis;
            rot.speed = speed;
            rot.oscillate = false;
        }

        private static void AddColorBeaconCap(GameObject parent, Vector3 localPos, Material mat)
        {
            if (parent == null) return;
            CreateStaticPrimitive(parent.transform, "ColorBeacon", PrimitiveType.Sphere, localPos, new Vector3(0.65f, 0.65f, 0.65f), mat, false);
        }

        private static void PlacePipeRunZ(Transform root, string prefix, float x, float y, float zMin, float zMax, float pipeScale)
        {
            float step = 8.0f * pipeScale;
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
            float step = 8.0f * pipeScale;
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
            if (go != null) SetStaticRecursive(go, StaticPropFlags);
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
            Undo.RegisterCreatedObjectUndo(inst, "Place Phase 3 Prop");
            return inst;
        }

        private static GameObject CreateStaticPrimitive(
            Transform parent,
            string name,
            PrimitiveType type,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (!keepCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticPropFlags);
            Undo.RegisterCreatedObjectUndo(go, "Create Structural Primitive");
            return go;
        }

        private static void CreatePointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            Undo.RegisterCreatedObjectUndo(go, "Create Point Light");
        }

        private static void CreateSpotLight(Transform parent, string name, Vector3 localPos, Quaternion localRot, Color color, float intensity, float range, float spotAngle)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = spotAngle;
            l.shadows = LightShadows.Soft;
            Undo.RegisterCreatedObjectUndo(go, "Create Spot Light");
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

        private static Transform RecreateParent(Transform parent, string name)
        {
            Transform existing = parent != null ? parent.Find(name) : null;
            if (existing != null)
                Undo.DestroyObjectImmediate(existing.gameObject);

            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(go, "Create Phase 3 Parent");
            return go.transform;
        }

        private static void DestroyByName(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go != null) Undo.DestroyObjectImmediate(go);
        }

        private static Material GetOrCreateUrpLit(string matName, Color baseColor, float metallic, float smoothness, Color? emission = null)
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

        private static string Props(string name) => FactoryPrefabLibraryBuilder.PropsDir + "/" + name + ".prefab";
        private static string Prim(string name) => FactoryPrefabLibraryBuilder.PrimitivesDir + "/" + name + ".prefab";
        private static string Gameplay(string name) => FactoryPrefabLibraryBuilder.GameplayDir + "/" + name + ".prefab";
    }
}
#endif
