using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    public sealed class FactoryMachineActivation : MonoBehaviour
    {
        private PaintColor color;
        private Vector3 ventLocal;
        private Material particleMaterial;
        private Light statusLight;
        private bool active;

        internal static Color Tint(PaintColor color) => color switch
        {
            PaintColor.Red => new Color(1f, .24f, .09f),
            PaintColor.Blue => new Color(.13f, .66f, 1f),
            _ => new Color(1f, .8f, .14f)
        };

        internal void Configure(PaintColor required, Vector3 face, Vector3 outward)
        {
            color = required;
            ventLocal = transform.InverseTransformPoint(face + outward * .17f + Vector3.up * .83f);
        }

        internal void Activate()
        {
            if (active) return;
            active = true;

            foreach (Animator animator in GetComponentsInChildren<Animator>(true))
                foreach (AnimatorControllerParameter parameter in animator.parameters)
                    if (parameter.type == AnimatorControllerParameterType.Bool && parameter.name == "Powered")
                        animator.SetBool(parameter.nameHash, true);

            ParticleSystem[] authored = GetComponentsInChildren<ParticleSystem>(true);
            foreach (ParticleSystem effect in authored)
            {
                effect.gameObject.SetActive(true);
                effect.Play();
            }

            var fixture = new GameObject("Machine online light");
            fixture.transform.SetParent(transform, false);
            fixture.transform.localPosition = ventLocal;
            statusLight = fixture.AddComponent<Light>();
            statusLight.type = LightType.Point;
            statusLight.range = 2.6f;
            statusLight.color = Tint(color);
            statusLight.intensity = color == PaintColor.Yellow ? 2.2f : 1.5f;

            if (authored.Length == 0 && color != PaintColor.Yellow)
                StartVent(fixture.transform.position);
        }

        private void StartVent(Vector3 position)
        {
            bool hot = color == PaintColor.Red;
            var vent = new GameObject(hot ? "Furnace ignition" : "Coolant purge");
            vent.transform.position = position;
            vent.transform.rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
            vent.transform.SetParent(transform, true);
            var flame = vent.AddComponent<ParticleSystem>();
            flame.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = flame.main;
            main.startColor = hot
                ? new ParticleSystem.MinMaxGradient(new Color(1f, .2f, .055f), new Color(1f, .8f, .24f))
                : new ParticleSystem.MinMaxGradient(new Color(.22f, .64f, .94f, .6f), new Color(.74f, .9f, 1f, .74f));
            main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.45f, 1.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(.045f, .14f);
            main.maxParticles = 45;
            var emission = flame.emission;
            emission.rateOverTime = hot ? 28f : 9f;
            var shape = flame.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = .14f;
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader != null)
            {
                particleMaterial = new Material(shader);
                vent.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMaterial;
            }
            flame.Play();
        }

        private void Update()
        {
            if (active && statusLight != null && color == PaintColor.Red)
                statusLight.intensity = 1.5f + .26f * Mathf.Sin(Time.time * 12f);
        }

        private void OnDestroy()
        {
            if (particleMaterial != null) Destroy(particleMaterial);
        }
    }
}
