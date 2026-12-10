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
        private Vector3 gameplayPosition, shotPosition;
        private Quaternion gameplayRotation, shotRotation;
        private float gameplayFov;

        public event System.Action<string> Feedback;
        public bool IsNear => (player.position - transform.position).sqrMagnitude <= reach * reach;
        public bool IsStarting => starting;
        public bool IsOnline => online;
        public bool CanFinish => online && exit.IsFullyOpen && game.EnergyCellCount >= RequiredEnergy
            && restoration.FinalPowerReady;

        private void Awake() => lampColor = new MaterialPropertyBlock();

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

            if (game.state == GameState.Playing && !online && !starting && IsNear && energy >= RequiredEnergy
                && player.GetComponent<CharacterController>().isGrounded)
                BeginSequence();
        }

        private void BeginSequence()
        {
            starting = true;
            game.BeginCompletion();
            game.CinematicActive = true;
            locomotion = player.GetComponent<StarterAssets.ThirdPersonController>();
            if (locomotion != null) locomotion.MovementLocked = true;
            shotCamera = Camera.main;
            if (shotCamera != null)
            {
                brain = shotCamera.GetComponent<CinemachineBrain>();
                gameplayPosition = shotCamera.transform.position;
                gameplayRotation = shotCamera.transform.rotation;
                gameplayFov = shotCamera.fieldOfView;
                // Keep the shot on the approach side of the door, above the player.
                shotPosition = transform.position + new Vector3(3.2f, 2.65f, -3.9f);
                Vector3 focus = Vector3.Lerp(transform.position + Vector3.up * 1.15f,
                    exit.transform.position + Vector3.up * .4f, .48f);
                shotRotation = Quaternion.LookRotation(focus - shotPosition);
                if (brain != null) brain.enabled = false;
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

            bool returning = elapsed >= 4.1f && exit.IsFullyOpen && restoration.FinalPowerReady;
            if (returning) returnProgress = Mathf.MoveTowards(returnProgress, 1f, Time.deltaTime / 1.05f);
            if (shotCamera != null)
            {
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 1.1f))
                    * (1f - Mathf.SmoothStep(0f, 1f, returnProgress));
                shotCamera.transform.SetPositionAndRotation(Vector3.Lerp(gameplayPosition, shotPosition, blend),
                    Quaternion.Slerp(gameplayRotation, shotRotation, blend));
                shotCamera.fieldOfView = Mathf.Lerp(gameplayFov, 53f, blend);
            }

            if (returnProgress < 1f) return;
            if (brain != null) brain.enabled = true;
            game.CinematicActive = false;
            if (locomotion != null) locomotion.MovementLocked = false;
            starting = false;
            online = true;
            Feedback?.Invoke("The Factory Core is online. Walk through the exit.");
        }

        private float returnProgress;
    }
}