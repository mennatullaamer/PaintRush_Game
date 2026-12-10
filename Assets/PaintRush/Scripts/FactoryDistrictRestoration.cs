using System.Collections.Generic;
using UnityEngine;

namespace PaintRush
{
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public sealed class FactoryDistrictRestoration : MonoBehaviour
    {
        private const int Receiving = 0;
        private const int Inspection = 1;
        private const int Transfer = 2;
        private const int Dispatch = 3;
        private const int ConveyorService = 4;
        internal const int ConveyorPatrol = 5;
        private const int MachineService = 6;
        internal const int MachinePatrol = 7;
        private const int Compound = 8;
        internal const int GuardHall = 9;
        private const int ControlStation = 10;
        private const int CompoundEast = 11;
        private const int CompoundDeck = 12;
        internal const int CompoundCrate = 13;
        private const int DistrictCount = 11;
        private const int YellowMachine = 14;
        private static readonly string[] ChallengeRobots =
        {
            "Enemy_ZoneC_FastPatrol", "Enemy_ZoneC_Guard_L", "Enemy_ZoneC_Guard_R"
        };

        private sealed class Objective
        {
            public PaintableTarget target;
            public FactoryMachineActivation machine;
            public int district;
            public string title;
            public string hint;
            public bool completed;
        }

        private readonly List<Objective> objectives = new(10);
        private readonly Dictionary<PaintableTarget, Objective> objectivesByTarget = new();
        private readonly HashSet<int> objectiveDistricts = new();
        private readonly Dictionary<MeshRenderer, int> rendererOwners = new();
        [SerializeField] private Material redTargetFinish, blueTargetFinish, yellowTargetFinish;
        private Material socketHousing;
        public int ExplicitRendererCount => rendererOwners.Count;
        private static readonly int OwnerId = Shader.PropertyToID("_PR_FactoryOwner");
        private readonly PatrolMover[] challengeRobots = new PatrolMover[3];
        private readonly Dictionary<PaintableTarget, int> challengeSlots = new();
        private readonly bool[] challengeHits = new bool[3];
        public int RegularCompleted { get; private set; }
        public int FrozenRobots { get; private set; }
        public bool ChallengeComplete { get; private set; }
        public bool ChallengeActive => RegularCompleted == 10 && !ChallengeComplete;
        public int RegisteredRegularCount => objectives.Count;
        private static readonly int SplitCompoundId = Shader.PropertyToID("_PR_SplitCompound");

        private static readonly Vector3[] LightPositions =
        {
            new(-5, 5, -35), new(-8, 5, -28), new(4, 5, -24), new(10, 5, -16),
            new(-6, 5, -8), new(3, 5, -3), new(-5, 5, 2), new(4, 5, 8),
            new(-5, 5, 13), new(-3, 5, 18.8f), new(0, 5, 23),
            new(7, 5, 14), new(-12, 5, 12), new(-6, 5, 16), new(-12, 5, -4)
        };

        private static readonly int WavesId = Shader.PropertyToID("_PR_ObjectiveWaves");
        private static readonly int RoomsId = Shader.PropertyToID("_PR_ObjectiveRoom");
        private static readonly int LayoutId = Shader.PropertyToID("_PR_FactoryReviewLayout");
        private static readonly int RoleId = Shader.PropertyToID("_PR_FactoryRole");

        [SerializeField] private Shader regionalShader;
        [SerializeField] private bool reviewLayout;

        private sealed class Region
        {
            public bool activated;
            public Vector3 origin;
            public float radius;
            public float extent;
            public Light fill;
        }

        private sealed class Encounter
        {
            public readonly HashSet<PaintableTarget> members = new();
            public readonly HashSet<PaintableTarget> frozen = new();
            public Vector3 lastHit;
            public float threshold;
        }

        private static readonly Unity.Profiling.ProfilerMarker PrepareMarker = new("PaintRush.Prepare factory finishes");
        private readonly List<Material> rendererMaterials = new();
        private readonly Region[] regions = new Region[LightPositions.Length];
        private readonly Vector4[] waves = new Vector4[LightPositions.Length];
        private readonly Vector4[] rooms = new Vector4[LightPositions.Length];
        private readonly Dictionary<int, Encounter> encounters = new();
        private readonly Dictionary<PaintableTarget, Encounter> encounterByTarget = new();
        private readonly HashSet<string> repairedNodes = new();
        private readonly List<PaintableTarget> watchedTargets = new();
        private readonly Dictionary<(Material source, int role, int owner), Material> finishes = new();
        private readonly Vector3?[] reviewHits = new Vector3?[4];
        private Transform player;
        private PaintableTarget crate;
        private PaintableTarget cratePanel;
        private PaintableTarget deckPanel;
        private PaintableTarget deck;
        private Transform deckStanchion;
        private Collider[] deckSurfaces;

        public (string title, string hint) CurrentObjective(Vector3 position, int cells)
        {
            if (ChallengeComplete)
                return ("Factory Restored - 11/11 Objectives Complete",
                    cells < FactoryCoreConsole.RequiredEnergy
                        ? $"Collect the remaining {FactoryCoreConsole.RequiredEnergy - cells} Energy Cells."
                        : "Approach the Factory Core, then walk through the exit.");
            if (ChallengeActive)
                return ("Final Objective: Freeze all 3 robots at the same time.",
                    $"Robots Frozen: {FrozenRobots}/3\nShoot all three before the first recovers.");
            Objective nearest = null;
            float distance = 8f * 8f;
            foreach (Objective objective in objectives)
            {
                if (objective.completed || objective.target == null) continue;
                Vector3 focus = objective.target.HitSurface != null
                    ? objective.target.HitSurface.transform.position : objective.target.transform.position;
                float candidate = (focus - position).sqrMagnitude;
                if (candidate >= distance) continue;
                distance = candidate;
                nearest = objective;
            }
            return nearest == null ? ("Factory Restoration", "Explore the factory and restore the remaining gray areas.")
                : (nearest.title + " - " + nearest.target.GetRequiredColor(), nearest.hint);
        }

        private ColorCore core;
        private bool hasCore;
        private bool consoleControlsFinal;
        private Vector3 coreOrigin;
        private ZoneAFactoryPower reviewPower;
        private EnergyCell legacyReceivingCell;
        private EnergyCell legacyTransferCell;
        private bool hasLegacyReceiving;
        private bool hasLegacyTransfer;
        private Light keyLight;
        private float keyIntensity;
        private bool publishedFinal;
        private float finalBlend;

        public int SurfaceCount { get; private set; }
        public int SharedFinishCount => finishes.Count;
        public int CompletedRegions { get; private set; }
        public int TotalRegions => DistrictCount;
        public bool ReadyForCore => consoleControlsFinal ? ChallengeComplete : CompletedRegions >= DistrictCount - 1;
        public bool FinalPowerReady => IsRestored(ControlStation) && finalBlend >= 1f;

        public void StartFinalPower(Vector3 origin)
        {
            if (ReadyForCore) Begin(ControlStation, origin);
        }
        public bool IsRestored(int region) => rooms[region].x > 0.5f;
        public Vector3 WaveOrigin(int region) => regions[region].origin;

        private void Start()
        {
            var scene = gameObject.scene;
            Shader.SetGlobalFloat(LayoutId, reviewLayout ? 1f : 0f);
            consoleControlsFinal = FindFirstObjectByType<FactoryCoreConsole>() != null;
            Shader.SetGlobalFloat(SplitCompoundId, consoleControlsFinal ? 1f : 0f);
            if (consoleControlsFinal) SetUpObjectives();
            for (int i = 0; i < regions.Length; i++)
            {
                var fixture = new GameObject($"Regional factory fill {i + 1}");
                fixture.transform.SetParent(transform, false);
                fixture.transform.position = !reviewLayout && i < ConveyorService
                    ? new Vector3(LightPositions[i].x, 5, -19f + i * 1.6f) : LightPositions[i];
                Light light = fixture.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = i < ConveyorService ? 13f : 11f;
                light.color = i == Inspection || i == Dispatch || i == ControlStation
                    ? new Color(1f, .86f, .66f) : new Color(.84f, .94f, 1f);
                light.intensity = 0f;
                regions[i] = new Region { fill = light };
            }

            using (PrepareMarker.Auto())
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.CompareTag("Player"))
                    player = root.transform;

                if (root.name == "Directional Light" && root.TryGetComponent(out keyLight))
                {
                    keyIntensity = keyLight.intensity;
                    keyLight.intensity *= .75f;
                }

                if (core == null)
                    core = root.GetComponentInChildren<ColorCore>();

                if (reviewPower == null)
                    reviewPower = root.GetComponentInChildren<ZoneAFactoryPower>();

                if (!reviewLayout)
                {
                    foreach (EnergyCell cell in root.GetComponentsInChildren<EnergyCell>())
                    {
                        if (cell.name == "Energy 1 - loading deck")
                            legacyReceivingCell = cell;
                        else if (cell.name == "Energy 3 - transfer landing")
                            legacyTransferCell = cell;
                    }
                }

                foreach (PaintableTarget target in root.GetComponentsInChildren<PaintableTarget>())
                    Watch(target);

                if (root.name == "Room1_Decor" || root.name == "Zone A factory power"
                    || root.name == "Plane" || root.name.StartsWith("Wall_"))
                    foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
                        Prepare(renderer);
            }

            hasCore = core != null;
            if (hasCore) coreOrigin = core.transform.position;
            hasLegacyReceiving = legacyReceivingCell != null;
            hasLegacyTransfer = legacyTransferCell != null;
            if (cratePanel != null) cratePanel.gameObject.SetActive(crate == null);
            if (deckStanchion != null) deckStanchion.gameObject.SetActive(deck.IsCompleted);
            Publish();
        }

        private void SetUpObjectives()
        {
            var targets = new Dictionary<string, PaintableTarget>();
            var objects = new Dictionary<string, Transform>();
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    objects.TryAdd(child.name, child);
                foreach (PaintableTarget target in root.GetComponentsInChildren<PaintableTarget>(true))
                    if (!targets.TryAdd(target.name, target))
                        Debug.LogWarning($"Duplicate paintable scene name: {target.name}", target);
            }

            crate = targets["WoodenBox_ZoneC_Puzzle"];
            deck = targets["HiddenPlatform_2"];
            var receiving = targets["Receiving yellow startup panel"];
            receiving.SetObjectiveSurface(BuildSocket(receiving.transform, PaintColor.Yellow, FaceOf(receiving.transform, Vector3.back, 0f), Vector3.back));
            var barrier = targets["Red packing barrier"];
            Bounds gate = barrier.GetComponent<Collider>().bounds;
            Vector3 gateFace = new Vector3(gate.center.x, Mathf.Min(1.62f, gate.max.y - .5f), gate.min.z);
            barrier.SetObjectiveSurface(BuildSocket(barrier.transform, PaintColor.Red, gateFace, Vector3.back));
            Register(targets["Receiving yellow startup panel"], Receiving, "Receiving Door", "Use yellow on the startup switch by the first door.");
            Register(targets["Red packing barrier"], Inspection, "Inspection Barrier", "Use red on the barrier in front of the inspection cage.");
            RegisterMachine(targets["Machine_ZoneB_Cooler"], ConveyorService, Vector3.forward,
                "Conveyor Cooler", "Go past the right conveyor and face the blue cooler port.");
            RegisterMachine(targets["Machine_L"], MachineService, Vector3.right,
                "West Repair Machine", "Use red on the repair port beside the west aisle.");
            RegisterMachine(targets["Machine_Window_L"], MachinePatrol, Vector3.right,
                "West Cooling Machine", "Use blue on the windowed machine in the west aisle.");
            RegisterMachine(targets["Machine_Fortified_R"], YellowMachine, Vector3.right,
                "West Power Machine", "Use yellow on the large port just before the conveyor controls.");

            Transform right = objects["ControlPanel_C_R1"];
            Transform left = objects["ControlPanel_C_L1"];
            right.gameObject.SetActive(true);
            left.gameObject.SetActive(true);
            RegisterMounted(right, "Right Loading Controls", CompoundEast, PaintColor.Red, Vector3.left,
                "Use red on the console to the right of the loading aisle.");
            RegisterMounted(left, "Left Loading Controls", Compound, PaintColor.Blue, Vector3.right,
                "Use blue on the console to the left of the loading aisle.");

            Transform pillar = objects["Pillar_C_L3"];
            cratePanel = RegisterMounted(pillar, "West Storage Controls", CompoundCrate, PaintColor.Red, Vector3.back,
                "Break the west crate to expose the red control panel on the pillar.");
            Transform rail = new GameObject("Upper deck power stanchion").transform;
            deckStanchion = rail;
            rail.SetParent(deck.transform, true);
            rail.position = deck.transform.position + new Vector3(-1.56f, .68f, .35f);
            CreateTrim(rail, "Deck power riser", rail.position, Quaternion.identity, new Vector3(.22f, .93f, .25f), Housing());
            deckPanel = CreateMountedTarget(rail, "Upper Deck Power", PaintColor.Yellow,
                rail.position + new Vector3(.14f, .44f, 0f), Vector3.right);
            deckSurfaces = new[] { deckPanel.HitSurface };
            deckPanel.HitSurface.enabled = false;
            Register(deckPanel, CompoundDeck, "Upper Deck Power", "Climb to the last Energy Cell and aim west at the deck rail.", rail);
            foreach (string template in new[] { "PuzzleNode_C_Red", "PuzzleNode_C_Blue", "PuzzleNode_C_Yellow" })
                targets[template].gameObject.SetActive(false);

            for (int i = 0; i < ChallengeRobots.Length; i++)
            {
                PaintableTarget robot = targets[ChallengeRobots[i]];
                challengeRobots[i] = robot.GetComponent<PatrolMover>();
                challengeSlots.Add(robot, i);
                robot.SetFreezeDuration(18f);
            }
            if (objectives.Count != 10) Debug.LogError("SampleScene must register exactly ten regular restoration objectives.", this);
        }

        private void RegisterMachine(PaintableTarget target, int district, Vector3 outward, string title, string hint)
        {
            Vector3 face = FaceOf(target.transform, outward, 1.62f);
            target.SetObjectiveSurface(BuildSocket(target.transform, target.GetRequiredColor(), face, outward));
            Objective objective = Register(target, district, title, hint, target.transform);
            objective.machine = target.gameObject.AddComponent<FactoryMachineActivation>();
            objective.machine.Configure(target.GetRequiredColor(), face, outward);
        }

        private PaintableTarget RegisterMounted(Transform host, string title, int district, PaintColor color, Vector3 outward, string hint)
        {
            PaintableTarget target = CreateMountedTarget(host, title, color, FaceOf(host, outward, 1.55f), outward);
            Register(target, district, title, hint, host);
            return target;
        }

        private static Vector3 FaceOf(Transform host, Vector3 outward, float height)
        {
            Bounds bounds = default;
            bool found = false;
            foreach (MeshRenderer renderer in host.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.enabled) continue;
                if (found) bounds.Encapsulate(renderer.bounds);
                else { bounds = renderer.bounds; found = true; }
            }
            if (!found) throw new System.InvalidOperationException($"Objective host {host.name} has no visible mounting surface.");
            Vector3 face = bounds.center + Vector3.Scale(bounds.extents, outward);
            face.y = Mathf.Clamp(host.position.y + height, bounds.min.y + .28f, bounds.max.y - .28f);
            var probe = new Ray(face + outward * 2f, -outward);
            float nearest = float.PositiveInfinity;
            foreach (Collider surface in host.GetComponentsInChildren<Collider>())
            {
                if (surface.isTrigger || !surface.Raycast(probe, out RaycastHit hit, 8f) || hit.distance >= nearest) continue;
                face = hit.point;
                nearest = hit.distance;
            }
            return face;
        }

        private PaintableTarget CreateMountedTarget(Transform host, string label, PaintColor color, Vector3 face, Vector3 outward)
        {
            Collider socket = BuildSocket(host, color, face, outward);
            var target = socket.gameObject.AddComponent<PaintableTarget>();
            socket.name = "ColorBeacon " + label;
            target.SetMode(color switch
            {
                PaintColor.Red => PaintableTarget.TargetMode.PermanentRepairRed,
                PaintColor.Blue => PaintableTarget.TargetMode.PermanentCoolBlue,
                _ => PaintableTarget.TargetMode.PermanentPowerYellow
            });
            target.SetObjectiveSurface(socket);
            return target;
        }

        private Collider BuildSocket(Transform host, PaintColor color, Vector3 face, Vector3 outward)
        {
            Quaternion rotation = Quaternion.LookRotation(outward) * Quaternion.Euler(90f, 0f, 0f);
            CreateDisc(host, "Objective socket backplate", face + outward * .016f, rotation,
                1.02f, .15f, Housing());
            Material finish = color == PaintColor.Red ? redTargetFinish
                : color == PaintColor.Blue ? blueTargetFinish : yellowTargetFinish;
            GameObject ring = CreateDisc(host, "ColorBeacon activation ring", face + outward * .115f,
                rotation, .91f, .075f, finish != null ? finish : Housing());
            CreateDisc(ring.transform, "ColorBeacon contrast disc", face + outward * .15f,
                rotation, .68f, .025f, Housing());
            var hit = ring.AddComponent<MeshCollider>();
            hit.sharedMesh = ring.GetComponent<MeshFilter>().sharedMesh;
            hit.convex = true;
            hit.isTrigger = true;
            var indicator = ring.AddComponent<TargetIndicator>();
            indicator.InitializeMounted(color, outward, .89f);
            return hit;
        }

        private static GameObject CreateDisc(Transform parent, string label, Vector3 position,
            Quaternion rotation, float diameter, float thickness, Material material)
        {
            var disc = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            disc.transform.SetPositionAndRotation(position, rotation);
            disc.transform.localScale = new Vector3(diameter, thickness * .5f, diameter);
            disc.transform.SetParent(parent, true);
            disc.GetComponent<MeshFilter>().sharedMesh = GetDiscMesh();
            disc.GetComponent<MeshRenderer>().sharedMaterial = material;
            return disc;
        }

        private static Mesh discMesh;

        private static Mesh GetDiscMesh()
        {
            if (discMesh != null) return discMesh;
            var primitive = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            primitive.SetActive(false);
            discMesh = primitive.GetComponent<MeshFilter>().sharedMesh;
            Destroy(primitive);
            return discMesh;
        }

        private static GameObject CreateTrim(Transform parent, string label, Vector3 position, Quaternion rotation, Vector3 size, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = label;
            part.transform.SetPositionAndRotation(position, rotation);
            part.transform.localScale = size;
            part.transform.SetParent(parent, true);
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part;
        }

        private Material Housing()
        {
            if (socketHousing == null)
                socketHousing = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.19f, .23f, .25f) };
            return socketHousing;
        }

        private Objective Register(PaintableTarget target, int district, string title, string hint, Transform host = null)
        {
            if (objectivesByTarget.ContainsKey(target) || !objectiveDistricts.Add(district))
                throw new System.InvalidOperationException($"Duplicate restoration target or district: {title} / {district}.");
            var objective = new Objective { target = target, district = district, title = title, hint = hint };
            objectives.Add(objective);
            objectivesByTarget.Add(target, objective);
            if (host == null) return objective;
            foreach (MeshRenderer renderer in host.GetComponentsInChildren<MeshRenderer>())
            {
                bool objectiveHousing = renderer.name == "Deck power riser" || renderer.name == "Objective socket backplate";
                if (!objectiveHousing && IsGameplayVisual(renderer.transform)) continue;
                if (!rendererOwners.TryAdd(renderer, district))
                    throw new System.InvalidOperationException($"Renderer {renderer.name} is assigned to more than one objective.");
            }
            return objective;
        }

        private void UpdateChallenge()
        {
            FrozenRobots = 0;
            for (int i = 0; i < challengeRobots.Length; i++)
                if (challengeHits[i] && challengeRobots[i] != null && challengeRobots[i].IsFrozen) FrozenRobots++;
            if (!ChallengeActive || FrozenRobots != challengeRobots.Length) return;

            ChallengeComplete = true;
            CompletedRegions = DistrictCount;
            Begin(ConveyorPatrol, player.position);
            Begin(GuardHall, player.position);
        }

        private void Watch(PaintableTarget target)
        {
            target.PaintAccepted += OnPaintAccepted;
            watchedTargets.Add(target);
            if (consoleControlsFinal || !target.TryGetComponent<EnemyHit>(out _))
                return;

            int region = target.transform.position.z < 0f ? ConveyorPatrol
                : target.transform.position.z < 12f ? MachinePatrol : GuardHall;
            if (!encounters.TryGetValue(region, out Encounter encounter))
            {
                encounter = new Encounter { threshold = region == ConveyorPatrol ? -0.85f : region == MachinePatrol ? 10.65f : 20.02f };
                encounters.Add(region, encounter);
            }

            encounter.members.Add(target);
            encounterByTarget.Add(target, encounter);
        }

        private void OnPaintAccepted(PaintableTarget target, Vector3 point)
        {
            if (consoleControlsFinal)
            {
                if (ChallengeActive && challengeSlots.TryGetValue(target, out int slot))
                    challengeHits[slot] = true;
                if (!objectivesByTarget.TryGetValue(target, out Objective objective) || objective.completed) return;
                objective.completed = true;
                RegularCompleted++;
                CompletedRegions = RegularCompleted;
                Begin(objective.district, point);
                objective.machine?.Activate();
                reviewPower?.PlayFactoryStartup(point);
                target.FinishObjective(point);
                return;
            }

            if (encounterByTarget.TryGetValue(target, out Encounter encounter))
            {
                encounter.frozen.Add(target);
                encounter.lastHit = point;
                return;
            }

            switch (target.name)
            {
                case "Receiving yellow startup panel":
                    reviewHits[Receiving] = point;
                    break;
                case "WoodenBox_ZoneA_Secret":
                case "WoodenBox_ZoneA_R":
                    if (!reviewLayout) Begin(Receiving, point);
                    break;
                case "Red packing barrier":
                    if (reviewLayout) reviewHits[Inspection] = point;
                    else Begin(Inspection, point);
                    break;
                case "Blue transfer shuttle":
                    reviewHits[Transfer] = point;
                    break;
                case "Yellow dispatch bridge":
                    if (reviewLayout) reviewHits[Dispatch] = point;
                    else Begin(Dispatch, point);
                    break;
                case "Machine_ZoneB_ConveyorCtrl":
                case "Machine_ZoneB_Cooler":
                case "BouncePad_ZoneB":
                    Begin(ConveyorService, point);
                    break;
                case "Machine_L":
                case "Machine_Window_L":
                case "Machine_Fortified_R":
                    Begin(MachineService, point);
                    break;
                case "PuzzleNode_C_Red":
                case "PuzzleNode_C_Blue":
                case "PuzzleNode_C_Yellow":
                    repairedNodes.Add(target.name);
                    if (repairedNodes.Count == 3) Begin(Compound, point);
                    break;
            }
        }

        private void Update()
        {
            if (regions[0] == null || Time.timeScale <= 0f)
                return;

            if (GameManager.Instance != null && GameManager.Instance.state == GameState.Lost)
                return;

            if (cratePanel != null && !cratePanel.gameObject.activeSelf && crate == null)
                cratePanel.gameObject.SetActive(true);
            if (deckStanchion != null && deck.IsCompleted && !deckStanchion.gameObject.activeSelf)
                deckStanchion.gameObject.SetActive(true);
            if (deckPanel != null && !deckPanel.IsCompleted && player != null)
            {
                Vector3 relative = player.position - deck.transform.position;
                bool onDeck = deck.IsCompleted && relative.y >= -.14f && relative.y <= 1.7f
                    && Mathf.Abs(relative.x) <= 2.6f && Mathf.Abs(relative.z) <= 2.6f;
                foreach (Collider surface in deckSurfaces)
                    if (surface.isTrigger) surface.enabled = onDeck;
            }

            if (consoleControlsFinal) UpdateChallenge();

            if (reviewPower != null)
                for (int i = consoleControlsFinal ? 2 : 0; i < reviewHits.Length; i++)
                    if (reviewPower.GetStationProgress(i) > 0f)
                        Begin(i, reviewHits[i] ?? LightPositions[i]);

            if (hasLegacyReceiving && legacyReceivingCell == null)
                Begin(Receiving, new Vector3(-15.25f, 1.36f, -17.45f));

            if (hasLegacyTransfer && legacyTransferCell == null && reviewHits[Transfer].HasValue)
                Begin(Transfer, reviewHits[Transfer].Value);

            if (player != null)
                foreach (var pair in encounters)
                {
                    Encounter encounter = pair.Value;
                    if (encounter.frozen.Count == encounter.members.Count && player.position.z >= encounter.threshold)
                        Begin(pair.Key, encounter.lastHit);
                }

            if (!consoleControlsFinal && hasCore && core == null)
                Begin(ControlStation, coreOrigin);

            bool dirty = false;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < regions.Length; i++)
            {
                Region region = regions[i];
                if (!region.activated || IsRestored(i))
                    continue;

                region.radius = Mathf.MoveTowards(region.radius, region.extent, 19f * dt);
                waves[i] = new Vector4(region.origin.x, region.origin.y, region.origin.z, region.radius);
                region.fill.intensity = Mathf.SmoothStep(0f, 4f, Mathf.Clamp01(region.radius / 18f));
                dirty = true;
                if (region.radius >= region.extent)
                {
                    rooms[i].x = 1f;

                }
            }

            if (dirty)
            {
                if (!consoleControlsFinal)
                {
                    CompletedRegions = 0;
                    for (int i = 0; i < DistrictCount; i++)
                        if (IsRestored(i)) CompletedRegions++;
                }
                Publish();
            }
            if (IsRestored(ControlStation) && finalBlend < 1f)
            {
                finalBlend = Mathf.MoveTowards(finalBlend, 1f, dt * .7f);
                if (keyLight != null)
                    keyLight.intensity = keyIntensity * Mathf.Lerp(.75f, 1.06f, finalBlend);
                if (!publishedFinal)
                {
                    publishedFinal = true;
                    PaintShotEffectsPool.Instance?.SpawnPickupBurst(LightPositions[ControlStation], PaintColor.Yellow);
                }
            }
        }

        private void Begin(int index, Vector3 origin)
        {
            Region region = regions[index];
            if (region.activated)
                return;

            region.activated = true;
            region.origin = origin;
            float farWall = Mathf.Max(Mathf.Abs(-25f - origin.x), Mathf.Abs(25f - origin.x));
            float depth = index < ConveyorService ? 16f : 12f;
            region.extent = new Vector3(farWall, 10f, depth).magnitude + 2f;
        }

        private void Prepare(MeshRenderer renderer)
        {
            if (renderer.GetComponent<MeshFilter>() == null ||
                (!rendererOwners.ContainsKey(renderer) && IsGameplayVisual(renderer.transform)))
                return;

            renderer.GetSharedMaterials(rendererMaterials);
            int role = GetSurfaceRole(renderer);
            int owner = rendererOwners.TryGetValue(renderer, out int district) ? district + 1 : 0;
            bool changed = false;
            for (int i = 0; i < rendererMaterials.Count; i++)
            {
                Material original = rendererMaterials[i];
                if (original == null || original.renderQueue >= 3000 || !original.HasProperty("_BaseColor")
                    || original.shader.name.Contains("TextMeshPro") || original.shader.name.Contains("Unlit"))
                    continue;

                var key = (original, role, owner);
                if (!finishes.TryGetValue(key, out Material material))
                {
                    material = new Material(regionalShader) { name = original.name + " (district restoration)" };
                    material.CopyPropertiesFromMaterial(original);
                    material.SetFloat(RoleId, role);
                    material.SetFloat(OwnerId, owner);
                    finishes.Add(key, material);
                }

                rendererMaterials[i] = material;
                changed = true;
            }

            if (!changed)
                return;
            renderer.SetSharedMaterials(rendererMaterials);
            SurfaceCount++;
        }

        private static bool IsGameplayVisual(Transform t)
        {
            for (Transform parent = t; parent != null; parent = parent.parent)
            {
                string name = parent.name.ToLowerInvariant();
                if (name.Contains("targetindicator") || name.Contains("ghostoutline")
                    || name.Contains("paint tank") || name.Contains("paint refill")
                    || name.Contains("paintbarrel") || name.Contains("charge")
                    || name.Contains("lettering") || name.Contains("startup panel") || name.Contains("colorbeacon")
                    || name.Contains("direction arrow") || name.Contains("floor cue")
                    || name.Contains("zone threshold") || name.Contains("zonethreshold"))
                    return true;

                if (parent.TryGetComponent<EnergyCell>(out _) || parent.TryGetComponent<ColorCore>(out _)
                    || parent.TryGetComponent<EnemyHit>(out _) || parent.TryGetComponent<ColorBarrel>(out _)
                    || parent.TryGetComponent<BouncePad>(out _) || parent.TryGetComponent<PatrolMover>(out _)
                    || parent.TryGetComponent<WinZone>(out _))
                    return true;

                if (parent.TryGetComponent<PaintableTarget>(out _)
                    && (name.Contains("hidden") || name.Contains("bridge") || name.Contains("barrier")))
                    return true;
            }
            return false;
        }

        private static int GetSurfaceRole(Renderer renderer)
        {
            string name = renderer.name.ToLowerInvariant();
            if (name.Contains("floor") || name.Contains("walkway") || name == "plane") return 2;
            if (name.Contains("ceiling") || name.Contains("clerestory") || name.Contains("top channel")) return 3;
            if (name.Contains("beam") || name.Contains("column") || name.Contains("strut")
                || name.Contains("girder") || name.Contains("chord") || name.Contains("upright")) return 4;
            if (name.Contains("wall") || name.Contains("cassette") || name.Contains("side divider")) return 1;
            if (name.Contains("pipe") || name.Contains("conduit") || name.Contains("vent")
                || name.Contains("hydraulic")) return 5;
            if (name.Contains("container") || name.Contains("pressed side rib") || name.Contains("door leaf")
                || name.Contains("shelf") || name.Contains("conveyor trough")
                || name.Contains("loading deck") || name.Contains("drive housing")) return 6;
            return 0;
        }

        private void Publish()
        {
            Shader.SetGlobalVectorArray(WavesId, waves);
            Shader.SetGlobalVectorArray(RoomsId, rooms);
        }

        private void OnDestroy()
        {
            foreach (PaintableTarget target in watchedTargets)
                if (target != null)
                    target.PaintAccepted -= OnPaintAccepted;
            foreach (Material material in finishes.Values)
                Destroy(material);
            if (socketHousing != null) Destroy(socketHousing);
        }
    }
}
