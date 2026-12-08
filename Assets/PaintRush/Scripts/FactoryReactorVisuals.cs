using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PaintRush
{
    [DisallowMultipleComponent]
    public sealed class FactoryReactorVisuals : MonoBehaviour
    {
        [SerializeField] private Transform chamber;
        [SerializeField] private Renderer[] goldEmitters;
        [SerializeField] private Renderer[] channels;
        [SerializeField] private Renderer[] indicators;
        [SerializeField] private Transform[] rings;
        [SerializeField] private Light reactorLight;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private Renderer[] shockRings;
        [SerializeField] private Light[] districtLights;
        [SerializeField] private Renderer[] districtConduits;
        [SerializeField] private Volume bloomVolume;

        private static readonly Color Gold = new(1f, .48f, .09f);
        private static readonly Color[] Paint = { new(1f,.12f,.19f), new(.09f,.51f,1f), new(1f,.74f,.13f) };
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int PowerWave = Shader.PropertyToID("_PR_FinalPowerWave");
        private MaterialPropertyBlock properties;
        private float elapsed;
        private bool running;
        private bool burst;
        private int nextDistrict;
        private readonly float[] lightAges = new float[4];

        public void Ignite()
        {
            if (running) return;
            elapsed = 0f;
            running = true;
        }

        private void Awake()
        {
            properties = new MaterialPropertyBlock();
            Shader.SetGlobalVector(PowerWave, Vector4.zero);
            ApplyReactor(0f);
            for (int i = 0; i < districtLights.Length; i++)
            {
                districtLights[i].intensity = 0f;
                lightAges[i] = -1f;
            }
            foreach (Renderer conduit in districtConduits)
                SetGlow(conduit, Color.cyan, 0f);
            foreach (Renderer ring in shockRings)
                ring.enabled = false;
        }

        private void Update()
        {
            if (!running) return;
            elapsed += Time.deltaTime;
            if (!burst && elapsed >= 1.25f)
            {
                burst = true;
                for (int i = 0; i < Paint.Length; i++)
                    Emit(chamber.position + Vector3.up * .5f, i, 34, 4.4f);
            }

            float charge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .22f) / 1.45f));
            ApplyReactor(charge);
            for (int i = 0; i < rings.Length; i++)
                rings[i].Rotate(Vector3.up, Time.deltaTime * charge * (i % 2 == 0 ? 70f : -92f), Space.Self);

            float burstAge = elapsed - 1.25f;
            for (int i = 0; i < shockRings.Length; i++)
            {
                float age = burstAge - i * .12f;
                bool visible = age >= 0f && age < .85f;
                Renderer shock = shockRings[i];
                shock.enabled = visible;
                if (!visible) continue;
                float expansion = Mathf.Lerp(.85f, 2.85f, age / .85f);
                shock.transform.localScale = new Vector3(expansion, .8f, expansion);
                SetGlow(shock, Paint[i], 1.25f * (1f - age / .85f));
            }

            float distance = Mathf.Max(0f, (elapsed - 1.6f) * 20f);
            Shader.SetGlobalVector(PowerWave, new Vector4(chamber.position.z - distance, 1f, 0f, 0f));
            while (nextDistrict < districtLights.Length && elapsed >= 1.55f + .92f * nextDistrict)
            {
                int index = nextDistrict++;
                lightAges[index] = 0f;
                Vector3 center = districtLights[index].transform.position - Vector3.up * .65f;
                for (int i = 0; i < Paint.Length; i++)
                    Emit(center + Vector3.right * (.48f * (i - 1)), i, 12, 3f);
            }

            for (int i = 0; i < nextDistrict; i++)
            {
                lightAges[i] += Time.deltaTime;
                float age = lightAges[i];
                districtLights[i].intensity = Mathf.SmoothStep(0f, 2.4f, Mathf.Clamp01(age * 2f))
                    + 3f * Mathf.Exp(-age * 3.9f);
                for (int channel = 0; channel < Paint.Length; channel++)
                    SetGlow(districtConduits[i * 3 + channel], Paint[channel],
                        Mathf.SmoothStep(0f, .82f, Mathf.Clamp01(age * 2f)) + .7f * Mathf.Exp(-age * 3.3f));
            }

            bloomVolume.weight = Mathf.Lerp(0f, .8f, charge);
        }

        private void ApplyReactor(float charge)
        {
            float pulse = charge * (1f + .14f * Mathf.Sin(elapsed * 5f));
            foreach (Renderer emitter in goldEmitters) SetGlow(emitter, Gold, 2.2f * pulse);
            for (int i = 0; i < channels.Length; i++) SetGlow(channels[i], Paint[i % 3], 1.7f * pulse);
            for (int i = 0; i < indicators.Length; i++)
            {
                float lit = running ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - i * .18f) * 7f)) : 0f;
                SetGlow(indicators[i], new Color(.31f, .95f, .72f), lit * 1.4f);
            }
            reactorLight.intensity = 5f * charge + (burst ? 8f * Mathf.Exp(-(elapsed - 1.25f) * 5f) : 0f);
        }

        private void Emit(Vector3 position, int color, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 direction = Random.onUnitSphere;
                var particle = new ParticleSystem.EmitParams
                {
                    position = position + direction * .22f,
                    velocity = direction * (speed * Random.Range(.35f, 1f)) + Vector3.up,
                    startSize = Random.Range(.035f, .095f),
                    startLifetime = Random.Range(.4f, 1.2f),
                    startColor = Paint[color]
                };
                sparks.Emit(particle, 1);
            }
        }

        private void SetGlow(Renderer renderer, Color color, float level)
        {
            renderer.GetPropertyBlock(properties);
            properties.SetColor(Emission, color * level);
            renderer.SetPropertyBlock(properties);
        }

        private void OnDestroy() => Shader.SetGlobalVector(PowerWave, Vector4.zero);
    }
}