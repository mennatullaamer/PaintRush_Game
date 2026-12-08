using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    public sealed class RoboPaintLights : MonoBehaviour
    {
        [SerializeField] private PaintGun paintGun;
        [SerializeField] private Renderer[] emitters;
        [SerializeField] private Transform eyes;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock properties;
        private Vector3 openEyes;

        private void Awake()
        {
            openEyes = eyes.localScale;
        }

        private void OnEnable()
        {
            paintGun.OnColorChanged += SetColor;
            SetColor(paintGun.ActiveColor);
        }

        private void OnDisable()
        {
            paintGun.OnColorChanged -= SetColor;
            eyes.localScale = openEyes;
        }

        private void Update()
        {
            float phase = Mathf.Repeat(Time.time, 5.7f);
            float blink = phase > 5.51f ? Mathf.Sin((phase - 5.51f) * Mathf.PI / 0.19f) : 0f;
            eyes.localScale = new Vector3(openEyes.x, openEyes.y * (1f - 0.88f * blink), openEyes.z);
        }

        private void SetColor(PaintColor color)
        {
            properties ??= new MaterialPropertyBlock();
            Color signal = color switch
            {
                PaintColor.Blue => new Color(0.17f, 0.63f, 1f),
                PaintColor.Yellow => new Color(1f, 0.73f, 0.17f),
                _ => new Color(1f, 0.21f, 0.25f)
            };

            foreach (Renderer emitter in emitters)
            {
                emitter.GetPropertyBlock(properties);
                properties.SetColor(BaseColor, signal * 0.67f);
                properties.SetColor(EmissionColor, signal * 1.20f);
                emitter.SetPropertyBlock(properties);
            }
        }
    }
}
