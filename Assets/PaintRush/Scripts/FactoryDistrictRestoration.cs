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
        private const int ConveyorPatrol = 5;
        private const int MachineService = 6;
        private const int MachinePatrol = 7;
        private const int Compound = 8;
        private const int GuardHall = 9;
        private const int ControlStation = 10;

        private static readonly Vector3[] LightPositions =
        {
            new(-5, 5, -35), new(-8, 5, -28), new(4, 5, -24), new(10, 5, -16),
            new(-6, 5, -8), new(3, 5, -3), new(-5, 5, 2), new(4, 5, 8),
            new(6, 5, 14.5f), new(-3, 5, 18.8f), new(0, 5, 23)
        };

        private static readonly int WavesId = Shader.PropertyToID("_PR_FactoryWaves");
        private static readonly int RoomsId = Shader.PropertyToID("_PR_FactoryRoom");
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
        private readonly Dictionary<(Material source, int role), Material> finishes = new();
        private readonly Vector3?[] reviewHits = new Vector3?[4];
        private Transform player;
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
        public int TotalRegions => regions.Length;
        public bool FinalPowerReady => CompletedRegions == regions.Length && finalBlend >= 1f;

        public void StartFinalPower(Vector3 origin)
        {
            for (int i = 0; i < regions.Length; i++)
                Begin(i, origin);
        }
        public bool IsRestored(int region) => rooms[region].x > 0.5f;
        public Vector3 WaveOrigin(int region) => regions[region].origin;

        private void Start()
        {
            var scene = gameObject.scene;
            Shader.SetGlobalFloat(LayoutId, reviewLayout ? 1f : 0f);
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
                if (root.GetComponentInChildren<FactoryCoreConsole>() != null)
                    consoleControlsFinal = true;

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
            Publish();
        }

        private void Watch(PaintableTarget target)
        {
            target.PaintAccepted += OnPaintAccepted;
            watchedTargets.Add(target);
            if (!target.TryGetComponent<EnemyHit>(out _))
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

            if (reviewPower != null)
                for (int i = 0; i < reviewHits.Length; i++)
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
                    CompletedRegions++;
                }
            }

            if (dirty) Publish();
            if (CompletedRegions == regions.Length && finalBlend < 1f)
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
            if (renderer.GetComponent<MeshFilter>() == null || IsGameplayVisual(renderer.transform))
                return;

            renderer.GetSharedMaterials(rendererMaterials);
            int role = GetSurfaceRole(renderer);
            bool changed = false;
            for (int i = 0; i < rendererMaterials.Count; i++)
            {
                Material original = rendererMaterials[i];
                if (original == null || original.renderQueue >= 3000 || !original.HasProperty("_BaseColor")
                    || original.shader.name.Contains("TextMeshPro") || original.shader.name.Contains("Unlit"))
                    continue;

                var key = (original, role);
                if (!finishes.TryGetValue(key, out Material material))
                {
                    material = new Material(regionalShader) { name = original.name + " (district restoration)" };
                    material.CopyPropertiesFromMaterial(original);
                    material.SetFloat(RoleId, role);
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
        }
    }
}