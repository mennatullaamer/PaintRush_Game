using System;
using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    public sealed class ZoneAFactoryPower : MonoBehaviour
    {
        [Serializable]
        private sealed class Station
        {
            public Renderer[] accents;
            public Renderer conduit;
            public Transform motion;
            public Light lamp;
            public Vector3 origin;
            public Color color;
            public PaintColor paint;
            [NonSerialized] public float progress;
            [NonSerialized] public Vector3 impact;
            [NonSerialized] public float radius;
            [NonSerialized] public float lampIntensity;
        }

        [SerializeField] private ReceivingPaintSwitch receiving;
        [SerializeField] private PaintableTarget inspectionBarrier;
        [SerializeField] private PatrolMover shuttle;
        [SerializeField] private Collider dispatchBridge;
        [SerializeField] private EnergyCell transferCell;
        [SerializeField] private ZoneAObjectives objectives;
        [SerializeField] private GameManager game;
        [SerializeField] private Station[] stations;
        [SerializeField] private Light warehouseLight;
        [SerializeField] private Transform powerBeacon;

        [SerializeField] private Renderer[] warehouseSurfaces;

        private MaterialPropertyBlock block;
        private Vector3?[] impacts;
        private float warehouseRadius;
        private static readonly int Saturation = Shader.PropertyToID("_Saturation");
        private static readonly int RevealCenter = Shader.PropertyToID("_RevealCenter");
        private static readonly int RevealRadius = Shader.PropertyToID("_RevealRadius");
        private static readonly int RevealSoftness = Shader.PropertyToID("_RevealSoftness");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private AudioSource motor;
        private AudioClip startSound;
        private float fullIntensity;
        private float powerUp;
        private bool sawBlueFreeze;

        public int RestoredStations { get; private set; }
        public float PowerUp => powerUp;
        public float GetStationProgress(int index) => stations[index].progress;

        public void RecordImpact(int index, Vector3 point)
        {
            if (stations[index].progress == 0f)
                impacts[index] = point;
        }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            impacts = new Vector3?[stations.Length];
            warehouseRadius = RevealExtent(warehouseSurfaces, powerBeacon.position);
            ApplySurfaces(warehouseSurfaces, powerBeacon.position, 0f, 0f);
            fullIntensity = warehouseLight.intensity;
            warehouseLight.intensity = fullIntensity * 0.72f;
            var source = new GameObject("Machinery startup audio");
            source.transform.SetParent(transform, false);
            motor = source.AddComponent<AudioSource>();
            motor.playOnAwake = false;
            motor.spatialBlend = 1f;
            motor.minDistance = 3f;
            motor.maxDistance = 18f;
            startSound = CreateMotorSound();
            foreach (Station station in stations)
            {
                station.lampIntensity = station.lamp.intensity;
                station.impact = station.origin;
                Apply(station, 0f);
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            sawBlueFreeze |= shuttle.IsFrozen;
            Advance(0, receiving.Powered, receiving.Impact);
            Advance(1, inspectionBarrier == null, impacts[1] ?? stations[1].origin);
            Advance(2, sawBlueFreeze && transferCell == null, impacts[2] ?? stations[2].origin);
            Advance(3, dispatchBridge.enabled, impacts[3] ?? stations[3].origin);

            if (RestoredStations != stations.Length || powerUp >= 1f)
                return;

            if (powerUp == 0f)
            {
                PlayStartup(powerBeacon.position, 0.78f);
                PaintShotEffectsPool.Instance?.SpawnPickupBurst(powerBeacon.position, PaintColor.Yellow);
            }

            powerUp = Mathf.MoveTowards(powerUp, 1f, Time.deltaTime / 2.4f);
            float amount = Mathf.SmoothStep(0f, 1f, powerUp);
            ApplySurfaces(warehouseSurfaces, powerBeacon.position, warehouseRadius * amount, amount);
            warehouseLight.intensity = Mathf.Lerp(fullIntensity * 0.72f, fullIntensity * 1.15f, amount);
            foreach (Station station in stations)
                station.lamp.intensity = station.lampIntensity * (1f + 0.19f * amount);
        }

        private void Advance(int index, bool ready, Vector3 impact)
        {
            if (!ready)
                return;

            Station station = stations[index];
            if (station.progress == 0f)
            {
                station.impact = impact;
                station.radius = RevealExtent(station.accents, impact);
                PlayStartup(station.origin, 1f + 0.07f * index);
                PaintShotEffectsPool.Instance?.SpawnPickupBurst(station.origin, station.paint);
            }

            if (station.progress < 1f)
            {
                station.progress = Mathf.MoveTowards(station.progress, 1f, Time.deltaTime / 1.55f);
                Apply(station, Mathf.SmoothStep(0f, 1f, station.progress));
                if (station.progress >= 1f)
                    RestoredStations++;
            }

            station.motion.Rotate(Vector3.right, 110f * station.progress * Time.deltaTime, Space.Self);
        }

        private void Apply(Station station, float amount)
        {
            ApplySurfaces(station.accents, station.impact, station.radius * amount, amount);

            station.conduit.GetPropertyBlock(block);
            block.SetColor(BaseColor, Color.Lerp(new Color(0.15f, 0.15f, 0.15f), station.color, amount));
            block.SetColor(EmissionColor, station.color * (0.65f * amount));
            station.conduit.SetPropertyBlock(block);
            station.lamp.intensity = station.lampIntensity * amount;
        }

        private static float RevealExtent(Renderer[] surfaces, Vector3 center)
        {
            float extent = 0f;
            foreach (Renderer surface in surfaces)
                extent = Mathf.Max(extent, Vector3.Distance(center, surface.bounds.center) + surface.bounds.extents.magnitude);
            return extent + 1f;
        }

        private void ApplySurfaces(Renderer[] surfaces, Vector3 center, float radius, float progress)
        {
            foreach (Renderer surface in surfaces)
            {
                surface.GetPropertyBlock(block, 0);
                block.SetFloat(Saturation, progress >= 1f ? 1f : 0f);
                block.SetVector(RevealCenter, center);
                block.SetFloat(RevealRadius, radius);
                block.SetFloat(RevealSoftness, 0.8f);
                surface.SetPropertyBlock(block, 0);
            }
        }

        public void PlayFactoryStartup(Vector3 origin) => PlayStartup(origin, .75f);

        private void PlayStartup(Vector3 origin, float pitch)
        {
            motor.transform.position = origin;
            motor.pitch = pitch;
            motor.PlayOneShot(startSound, 0.28f * MenuAudio.Sfx);
        }

        private static AudioClip CreateMotorSound()
        {
            const int rate = 24000;
            var samples = new float[rate];
            float phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                phase += (54f + 103f * Mathf.SmoothStep(0f, 1f, t)) * (2f * Mathf.PI / rate);
                float envelope = Mathf.Min(t * 18f, 1f) * Mathf.Pow(1f - t, 1.3f);
                float motor = Mathf.Sin(phase) * 0.49f + Mathf.Sin(phase * 2f) * 0.25f;
                float contactor = Mathf.Sin(t * 2f * Mathf.PI * 840f) * Mathf.Exp(-t * 38f) * 0.25f;
                samples[i] = motor * envelope + contactor;
            }

            AudioClip clip = AudioClip.Create("PaintRush motor spin-up", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (startSound != null)
                Destroy(startSound);
        }

        // The gameplay HUD owns restoration display across all four zones.
        private void OnGUI()
        {
            if (game.GetComponent<GameplayHud>() != null || Event.current.type != EventType.Repaint || !objectives.IsInZone || game.state != GameState.Playing)
                return;

            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            Rect safe = Screen.safeArea;
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 800f, Screen.height / 440f), 0.5f, 2f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float x = safe.xMax / scale - 189f;
            float top = (Screen.height - safe.yMax) / scale;
            float y = top + (safe.width / scale < 455f ? 142f : 70f);
            try
            {
                GUI.color = new Color(.05f, .07f, .10f, .94f);
                GUI.DrawTexture(new Rect(x, y, 175f, receiving.Powered && (powerUp == 0f || powerUp == 1f) ? 42f : 60f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(x + 8f, y + 2f, 164f, 22f), $"Factory restoration  {RestoredStations}/{stations.Length}");
                for (int i = 0; i < stations.Length; i++)
                {
                    GUI.color = Color.Lerp(new Color(.24f, .27f, .30f), stations[i].color, stations[i].progress);
                    GUI.DrawTexture(new Rect(x + 9f + i * 40f, y + 26f, 36f, 5f), Texture2D.whiteTexture);
                }

                GUI.color = Color.white;
                if (!receiving.Powered)
                    GUI.Label(new Rect(x + 8f, y + 36f, 164f, 20f), "Yellow: Receiving panel");
                else if (powerUp > 0f && powerUp < 1f)
                    GUI.Label(new Rect(x + 8f, y + 33f, 164f, 22f), "Zone A online");
            }
            finally
            {
                GUI.color = oldColor;
                GUI.matrix = oldMatrix;
            }
        }
    }
}