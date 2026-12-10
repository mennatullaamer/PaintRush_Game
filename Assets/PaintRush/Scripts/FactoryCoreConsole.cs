using Unity.Cinemachine;
using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1000)]
    public sealed class FactoryCoreConsole : MonoBehaviour
    {
        public const int RequiredEnergy = 5;
        [SerializeField] private Transform player;
        [SerializeField] private GameManager game;
        [SerializeField] private ExitDoor exit;
        [SerializeField] private FactoryDistrictRestoration restoration;
        [SerializeField] private Renderer[] energyLamps;
        [SerializeField] private FactoryReactorVisuals reactorVisuals;
        [SerializeField, Min(0.5f)] private float reach = 2.25f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock lampColor;
        private int displayedEnergy = -1;
        private bool starting;
        private bool online;
        private bool doorStarted;
        private float elapsed;
        private Camera shotCamera;
        private CinemachineBrain brain;
        private StarterAssets.ThirdPersonController locomotion;
        private Vector3 gameplayPosition;
        private Quaternion gameplayRotation;
        private float gameplayFov;
        private bool brainWasEnabled;
        private float revealElapsed;
        private Vector3 liftPosition;
        private readonly RaycastHit[] cameraHits = new RaycastHit[24];
        private const float LegDuration = 2.15f;
        private static readonly Vector3[] ShotPositions =
        {
            new(-2, 5.2f, 14), new(4, 5.3f, 5), new(1, 5.2f, -6),
            new(0, 3.9f, -11), new(0, 3.9f, -13.5f), new(-1, 5.2f, -20),
            new(0, 5.3f, -27), new(2, 5.2f, -19), new(0, 3.9f, -13.5f),
            new(0, 3.9f, -11), new(-3, 5.2f, 2), new(-2, 5.15f, 15)
        };
        private static readonly Vector3[] ShotFocus =
        {
            new(2, 1.5f, 15), new(-5, 1.4f, 8), new(3, 1.2f, -5),
            new(0, 2.15f, -17), new(5, 1.8f, -21), new(-7, 1.6f, -25),
            new(0, 1.4f, -35), new(5, 1.4f, -15), new(0, 2.0f, -7),
            new(0, 2.1f, -5), new(6, 1.7f, 11), new(0, 2.15f, 21)
        };

        public event System.Action<string> Feedback;
        public bool IsNear => (player.position - transform.position).sqrMagnitude <= reach * reach;
        public bool IsStarting => starting;
        public bool IsOnline => online;
        public FactoryDistrictRestoration Restoration => restoration;
        public bool ObjectivesReady => restoration.ReadyForCore;
        public bool CanFinish => online && exit.IsFullyOpen && game.EnergyCellCount >= RequiredEnergy
            && restoration.FinalPowerReady;

        private void Awake()
        {
            lampColor = new MaterialPropertyBlock();
            player.TryGetComponent(out locomotion);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            int energy = game.EnergyCellCount;
            if (energy != displayedEnergy)
            {
                displayedEnergy = energy;
                for (int i = 0; i < energyLamps.Length; i++)
                {
                    Renderer lamp = energyLamps[i];
                    lamp.GetPropertyBlock(lampColor);
                    lampColor.SetColor(BaseColor, i < energy
                        ? new Color(.22f, 1f, .73f) : new Color(.18f, .21f, .23f));
                    lamp.SetPropertyBlock(lampColor);
                }
            }

            if (game.state == GameState.Playing && !game.GameplayInputBlocked && !online && !starting && IsNear && energy >= RequiredEnergy && ObjectivesReady
                && (locomotion != null ? locomotion.Grounded : player.GetComponent<CharacterController>().isGrounded))
                BeginSequence();
        }

        private void BeginSequence()
        {
            starting = true;
            game.BeginCompletion();
            game.CinematicActive = true;
            if (locomotion != null) locomotion.MovementLocked = true;
            shotCamera = Camera.main;
            if (shotCamera != null)
            {
                brain = shotCamera.GetComponent<CinemachineBrain>();
                gameplayPosition = shotCamera.transform.position;
                gameplayRotation = shotCamera.transform.rotation;
                gameplayFov = shotCamera.fieldOfView;
                liftPosition = new Vector3(gameplayPosition.x, 5.15f, gameplayPosition.z);
                brainWasEnabled = brain != null && brain.enabled;
                if (brainWasEnabled) brain.enabled = false;
            }

            FindFirstObjectByType<ZoneAFactoryPower>()?.PlayFactoryStartup(transform.position);
            reactorVisuals?.Ignite();
            restoration.StartFinalPower(transform.position + Vector3.up * .65f);
            PaintShotEffectsPool.Instance?.SpawnPickupBurst(transform.position + Vector3.up * 1.15f, PaintColor.Yellow);

            Feedback?.Invoke("Starting the Factory Core");
        }

        private void LateUpdate()
        {
            if (!starting) return;
            elapsed += Time.deltaTime;
            if (!doorStarted && elapsed >= 1.8f)
            {
                doorStarted = true;
                exit.Open();
                PaintShotEffectsPool.Instance?.SpawnPickupBurst(transform.position + Vector3.up, PaintColor.Red);
                PaintShotEffectsPool.Instance?.SpawnPickupBurst(transform.position + Vector3.up * 1.55f, PaintColor.Blue);
            }

            if (!exit.IsFullyOpen || !restoration.FinalPowerReady)
                return;

            revealElapsed += Time.deltaTime;
            float total = LegDuration * (ShotPositions.Length + 1) + 2.5f;
            if (shotCamera != null && revealElapsed < total)
            {
                if (revealElapsed < 2.5f)
                    LiftAboveExit();
                else
                    UpdateReveal(Mathf.Min((revealElapsed - 2.5f) / LegDuration, ShotPositions.Length + .999f));
                return;
            }

            if (shotCamera != null)
            {
                shotCamera.transform.SetPositionAndRotation(gameplayPosition, gameplayRotation);
                shotCamera.fieldOfView = gameplayFov;
            }
            if (brainWasEnabled && brain != null) brain.enabled = true;
            game.CinematicActive = false;
            if (locomotion != null) locomotion.MovementLocked = false;
            starting = false;
            online = true;
            game.RefreshPresentation();
            Feedback?.Invoke("The Factory Core is online. Walk through the exit.");
        }

        private void LiftAboveExit()
        {
            float t = Mathf.SmoothStep(0f, 1f, revealElapsed / 2.5f);
            Vector3 position = AvoidGeometry(shotCamera.transform.position, Vector3.Lerp(gameplayPosition, liftPosition, t));
            Vector3 focus = ShotFocus[0] - position;
            shotCamera.transform.SetPositionAndRotation(position,
                Quaternion.Slerp(gameplayRotation, Quaternion.LookRotation(focus), t));
            shotCamera.fieldOfView = Mathf.Lerp(gameplayFov, 66f, t);
            if (revealElapsed + Time.deltaTime >= 2.5f) liftPosition = position;
        }

        private void UpdateReveal(float progress)
        {
            int segment = Mathf.FloorToInt(progress);
            float t = progress - segment;
            bool entering = segment == 0;
            bool returning = segment == ShotPositions.Length;
            if (entering || returning) t = Mathf.SmoothStep(0f, 1f, t);

            Vector3 from = entering ? liftPosition : ShotPositions[segment - 1];
            Vector3 to = returning ? gameplayPosition : ShotPositions[segment];
            Vector3 previous = segment <= 1 ? liftPosition : ShotPositions[segment - 2];
            Vector3 next = segment >= ShotPositions.Length - 1 ? gameplayPosition : ShotPositions[segment + 1];
            Vector3 desired = Spline(previous, from, to, next, t);
            Vector3 current = shotCamera.transform.position;
            Vector3 actual = AvoidGeometry(current, Vector3.MoveTowards(current, desired, 10f * Time.deltaTime));
            Vector3 fromLook = entering ? ShotFocus[0] : ShotFocus[segment - 1];
            Vector3 toLook = returning ? gameplayPosition + gameplayRotation * Vector3.forward * 5f : ShotFocus[segment];
            Vector3 view = Vector3.Lerp(fromLook, toLook, Mathf.SmoothStep(0f, 1f, t)) - actual;
            Quaternion rotation = view.sqrMagnitude > .01f ? Quaternion.LookRotation(view) : shotCamera.transform.rotation;
            if (returning) rotation = Quaternion.Slerp(rotation, gameplayRotation, t);
            shotCamera.transform.SetPositionAndRotation(actual, rotation);
            float wideFov = 66f + 5f * Mathf.Sin(Mathf.PI * progress / (ShotPositions.Length + 1));
            shotCamera.fieldOfView = entering ? Mathf.Lerp(66f, wideFov, t)
                : returning ? Mathf.Lerp(wideFov, gameplayFov, t) : wideFov;
        }

        private Vector3 AvoidGeometry(Vector3 current, Vector3 desired)
        {
            Vector3 delta = desired - current;
            Vector3 position = SweepCamera(current, delta, out Vector3 normal);
            if (normal == Vector3.zero) return position;

            // Follow the obstacle instead of pinning the shot against its first contact.
            Vector3 slide = Vector3.ProjectOnPlane(desired - position, normal);
            return SweepCamera(position, slide, out _);
        }

        private Vector3 SweepCamera(Vector3 origin, Vector3 delta, out Vector3 normal)
        {
            normal = Vector3.zero;
            float distance = delta.magnitude;
            if (distance < .001f) return origin;
            Vector3 direction = delta / distance;
            int playerLayer = player.gameObject.layer;
            int count = Physics.SphereCastNonAlloc(origin, .24f, direction, cameraHits, distance, ~(1 << playerLayer),
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                float clearance = cameraHits[i].distance - .05f;
                if (clearance >= distance) continue;
                distance = Mathf.Max(0f, clearance);
                normal = cameraHits[i].normal;
            }
            return origin + direction * distance;
        }

        private static Vector3 Spline(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            return .5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t
                + (3f * b - a - 3f * c + d) * t * t * t);
        }
    }
}
