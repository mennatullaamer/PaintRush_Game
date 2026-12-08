using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    public sealed class ZoneAStageRestoration : MonoBehaviour
    {
        [SerializeField] private EnergyCell cell;
        [SerializeField] private Renderer[] accents;
        [SerializeField] private Light[] stationLights;
        [SerializeField, Min(0.1f)] private float duration = 1.45f;

        private static readonly int Saturation = Shader.PropertyToID("_Saturation");
        private MaterialPropertyBlock properties;
        private float[] restoredIntensities;
        private float progress;

        public float Progress => progress;

        private void Start()
        {
            properties = new MaterialPropertyBlock();
            restoredIntensities = new float[stationLights.Length];
            for (int i = 0; i < stationLights.Length; i++)
                restoredIntensities[i] = stationLights[i].intensity;

            Apply(0f);
        }

        private void Update()
        {
            // EnergyCell destroys itself only after its guarded collection succeeds.
            if (cell != null || progress >= 1f)
                return;

            progress = Mathf.MoveTowards(progress, 1f, Time.deltaTime / duration);
            Apply(Mathf.SmoothStep(0f, 1f, progress));
        }

        private void Apply(float amount)
        {
            // These scene-local accents each use one Colorable shader material.
            foreach (Renderer accent in accents)
            {
                accent.GetPropertyBlock(properties, 0);
                properties.SetFloat(Saturation, amount);
                accent.SetPropertyBlock(properties, 0);
            }

            for (int i = 0; i < stationLights.Length; i++)
                stationLights[i].intensity = restoredIntensities[i] * amount;
        }
    }
}
