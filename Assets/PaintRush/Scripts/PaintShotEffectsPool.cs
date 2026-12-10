using System.Collections.Generic;
using UnityEngine;

namespace PaintRush
{
    /// <summary>
    /// Object-pooled additive/emissive visual effects for Paint Gun shots:
    /// - Muzzle flash
    /// - Traveling projectile/beam with trail
    /// - Impact flash, expanding ring, and particle burst
    /// - Denied feedback burst (when hitting wrong colour or non-paintable surface)
    /// Zero per-shot allocations after initialization.
    /// </summary>
    public class PaintShotEffectsPool : MonoBehaviour
    {
        public static PaintShotEffectsPool Instance { get; private set; }

        [Header("Pool Sizing")]
        [SerializeField] private int poolSize = 16;

        [Header("Timing")]
        [SerializeField] private float shotTravelTime = 0.08f;
        [SerializeField] private float beamDuration = 0.35f;
        [SerializeField] private float impactDuration = 0.45f;

        private struct ActiveShot
        {
            public GameObject root;
            public Transform projectile;
            public LineRenderer line;
            public ParticleSystem particles;
            public Transform ring;
            public Transform flash;
            public Renderer projectileRenderer;
            public Renderer ringRenderer;
            public Renderer flashRenderer;
            public Vector3 startPos;
            public Vector3 endPos;
            public Vector3 hitNormal;
            public PaintColor paintColor;
            public Color color;
            public float elapsed;
            public float totalDuration;
            public bool impactSpawned;
            public bool accepted;
            public PaintShotAudio audio;
            public PaintImpactReaction reaction;
            public AudioClip authoredSplash, authoredReaction;
        }

        private readonly Queue<ActiveShot> freeShots = new Queue<ActiveShot>();
        private readonly List<ActiveShot> activeShots = new List<ActiveShot>();

        private Material additiveBeamMat;
        private Material emissiveShapeMat;
        private Mesh sphereMesh;
        private Mesh cylinderMesh;
        private MaterialPropertyBlock mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            mpb = new MaterialPropertyBlock();
            InitSharedAssets();
            WarmPool();
        }

        private void InitSharedAssets()
        {
            GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphereMesh = s.GetComponent<MeshFilter>().sharedMesh;
            Destroy(s);

            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinderMesh = c.GetComponent<MeshFilter>().sharedMesh;
            Destroy(c);

            Shader particleUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleUnlit == null) particleUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (particleUnlit == null) particleUnlit = Shader.Find("Sprites/Default");

            additiveBeamMat = new Material(particleUnlit);
            if (additiveBeamMat.HasProperty("_Surface")) additiveBeamMat.SetFloat("_Surface", 1f); // Transparent
            if (additiveBeamMat.HasProperty("_Blend")) additiveBeamMat.SetFloat("_Blend", 2f); // Additive
            additiveBeamMat.SetColor(BaseColorId, Color.white);
            additiveBeamMat.SetColor(ColorId, Color.white);
            additiveBeamMat.renderQueue = 3000;

            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (urpUnlit == null) urpUnlit = particleUnlit;
            emissiveShapeMat = new Material(urpUnlit);
            if (emissiveShapeMat.HasProperty("_Surface")) emissiveShapeMat.SetFloat("_Surface", 1f);
            if (emissiveShapeMat.HasProperty("_Blend")) emissiveShapeMat.SetFloat("_Blend", 2f);
            emissiveShapeMat.renderQueue = 3000;
        }

        private void WarmPool()
        {
            for (int i = 0; i < poolSize; i++)
                freeShots.Enqueue(CreatePooledShot(i));
        }

        private ActiveShot CreatePooledShot(int index)
        {
            GameObject root = new GameObject("PooledPaintShot_" + index);
            root.transform.SetParent(transform, false);
            root.SetActive(false);

            // Projectile orb
            GameObject proj = new GameObject("Projectile");
            proj.transform.SetParent(root.transform, false);
            proj.transform.localScale = Vector3.one * 0.16f;
            proj.AddComponent<MeshFilter>().sharedMesh = sphereMesh;
            MeshRenderer projRend = proj.AddComponent<MeshRenderer>();
            projRend.sharedMaterial = emissiveShapeMat;
            projRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Glowing trail beam
            LineRenderer lr = root.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.08f;
            lr.endWidth = 0.03f;
            lr.sharedMaterial = additiveBeamMat;
            lr.numCapVertices = 4;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.useWorldSpace = true;

            // Impact flash sphere
            GameObject flash = new GameObject("ImpactFlash");
            flash.transform.SetParent(root.transform, false);
            flash.AddComponent<MeshFilter>().sharedMesh = sphereMesh;
            MeshRenderer flashRend = flash.AddComponent<MeshRenderer>();
            flashRend.sharedMaterial = emissiveShapeMat;
            flashRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flash.SetActive(false);

            // Expanding impact ring (flattened cylinder disc)
            GameObject ring = new GameObject("ImpactRing");
            ring.transform.SetParent(root.transform, false);
            ring.AddComponent<MeshFilter>().sharedMesh = cylinderMesh;
            MeshRenderer ringRend = ring.AddComponent<MeshRenderer>();
            ringRend.sharedMaterial = emissiveShapeMat;
            ringRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.SetActive(false);

            // Impact particle burst
            GameObject psGo = new GameObject("ImpactBurst");
            psGo.transform.SetParent(root.transform, false);
            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            ParticleSystemRenderer psr = psGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = additiveBeamMat;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.gravityModifier = 0.6f;
            main.maxParticles = 24;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.12f;

            return new ActiveShot
            {
                root = root,
                projectile = proj.transform,
                line = lr,
                particles = ps,
                ring = ring.transform,
                flash = flash.transform,
                projectileRenderer = projRend,
                ringRenderer = ringRend,
                flashRenderer = flashRend
            };
        }

        internal void SpawnShot(Vector3 muzzlePos, Vector3 hitPos, Vector3 hitNormal, PaintColor paintColor,
            bool accepted, PaintShotAudio audio, PaintImpactReaction reaction, AudioClip authoredSplash, AudioClip authoredReaction)
        {
            ActiveShot shot = freeShots.Count > 0 ? freeShots.Dequeue() : CreatePooledShot(activeShots.Count + poolSize);
            Color c = GetUnityColor(paintColor);
            if (!accepted) c = Color.Lerp(c, new Color(0.5f, 0.5f, 0.55f), 0.45f);

            shot.startPos = muzzlePos;
            shot.endPos = hitPos;
            shot.hitNormal = hitNormal.sqrMagnitude > 0.001f ? hitNormal.normalized : (muzzlePos - hitPos).normalized;
            shot.paintColor = paintColor;
            shot.color = c;
            shot.elapsed = 0f;
            shot.totalDuration = Mathf.Max(beamDuration, shotTravelTime + impactDuration);
            shot.impactSpawned = false;
            shot.accepted = accepted;
            shot.audio = audio;
            shot.reaction = reaction;
            shot.authoredSplash = authoredSplash;
            shot.authoredReaction = authoredReaction;

            shot.root.SetActive(true);
            shot.projectile.gameObject.SetActive(true);
            shot.projectile.position = muzzlePos;
            shot.flash.gameObject.SetActive(false);
            shot.ring.gameObject.SetActive(false);

            ApplyColorToRenderer(shot.projectileRenderer, c * 2.5f);
            shot.line.enabled = true;
            shot.line.startColor = c * 2.2f;
            shot.line.endColor = c * 1.4f;
            shot.line.SetPosition(0, muzzlePos);
            shot.line.SetPosition(1, muzzlePos);

            activeShots.Add(shot);
        }

        public void SpawnPickupBurst(Vector3 pos, PaintColor paintColor)
        {
            ActiveShot shot = freeShots.Count > 0 ? freeShots.Dequeue() : CreatePooledShot(activeShots.Count + poolSize);
            Color c = GetUnityColor(paintColor);

            shot.startPos = pos;
            shot.endPos = pos;
            shot.hitNormal = Vector3.up;
            shot.paintColor = paintColor;
            shot.color = c;
            shot.elapsed = shotTravelTime;
            shot.totalDuration = shotTravelTime + impactDuration;
            shot.impactSpawned = false;
            shot.accepted = true;
            shot.audio = null;

            shot.root.SetActive(true);
            shot.projectile.gameObject.SetActive(false);
            shot.line.enabled = false;
            activeShots.Add(shot);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = activeShots.Count - 1; i >= 0; i--)
            {
                ActiveShot shot = activeShots[i];
                shot.elapsed += dt;

                float travelT = Mathf.Clamp01(shot.elapsed / Mathf.Max(0.01f, shotTravelTime));
                Vector3 currentTip = Vector3.Lerp(shot.startPos, shot.endPos, travelT);

                if (shot.projectile.gameObject.activeSelf)
                {
                    shot.projectile.position = currentTip;
                    if (travelT >= 1f) shot.projectile.gameObject.SetActive(false);
                }

                if (shot.line.enabled)
                {
                    float beamAlpha = 1f - Mathf.Clamp01((shot.elapsed - shotTravelTime * 0.5f) / beamDuration);
                    Color hdr = shot.color * (2.2f * beamAlpha);
                    hdr.a = beamAlpha;
                    shot.line.startColor = hdr;
                    shot.line.endColor = hdr * 0.7f;
                    shot.line.SetPosition(0, shot.startPos);
                    shot.line.SetPosition(1, currentTip);
                    shot.line.widthMultiplier = Mathf.Lerp(0.02f, 1.0f, beamAlpha);
                    if (beamAlpha <= 0.01f) shot.line.enabled = false;
                }

                if (!shot.impactSpawned && shot.elapsed >= shotTravelTime)
                {
                    shot.impactSpawned = true;
                    TriggerImpact(ref shot);
                }

                if (shot.impactSpawned)
                {
                    float impT = Mathf.Clamp01((shot.elapsed - shotTravelTime) / impactDuration);
                    float inv = 1f - impT;

                    if (shot.flash.gameObject.activeSelf)
                    {
                        float s = Mathf.Lerp(0.45f, 0.05f, impT) * (shot.accepted ? 1f : 0.6f);
                        shot.flash.localScale = Vector3.one * s;
                        ApplyColorToRenderer(shot.flashRenderer, shot.color * (2.8f * inv));
                    }

                    if (shot.ring.gameObject.activeSelf)
                    {
                        float r = Mathf.Lerp(0.18f, shot.accepted ? 1.25f : 0.55f, impT);
                        shot.ring.localScale = new Vector3(r, 0.015f, r);
                        ApplyColorToRenderer(shot.ringRenderer, shot.color * (2.0f * inv));
                    }
                }

                if (shot.elapsed >= shot.totalDuration)
                {
                    shot.root.SetActive(false);
                    activeShots.RemoveAt(i);
                    freeShots.Enqueue(shot);
                }
                else
                {
                    activeShots[i] = shot;
                }
            }
        }

        private void TriggerImpact(ref ActiveShot shot)
        {
            Vector3 pos = shot.endPos + shot.hitNormal * 0.03f;
            if (shot.audio != null) shot.audio.Land(pos, shot.reaction, shot.authoredSplash, shot.authoredReaction);
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, shot.hitNormal);

            shot.flash.gameObject.SetActive(true);
            shot.flash.position = pos;
            shot.flash.localScale = Vector3.one * 0.4f;
            ApplyColorToRenderer(shot.flashRenderer, shot.color * 2.8f);

            shot.ring.gameObject.SetActive(true);
            shot.ring.position = pos;
            shot.ring.rotation = rot;
            shot.ring.localScale = new Vector3(0.2f, 0.015f, 0.2f);
            ApplyColorToRenderer(shot.ringRenderer, shot.color * 2.0f);

            shot.particles.transform.position = pos;
            shot.particles.transform.rotation = Quaternion.LookRotation(shot.hitNormal);
            var main = shot.particles.main;
            main.startColor = shot.color * 1.8f;
            ConfigureImpactParticles(main, shot.paintColor);
            shot.particles.Emit(shot.accepted ? GetImpactParticleCount(shot.paintColor) : 8);
        }

        private static void ConfigureImpactParticles(ParticleSystem.MainModule main, PaintColor paintColor)
        {
            // Give each ability a distinct motion signature while keeping the same pooled effect.
            switch (paintColor)
            {
                case PaintColor.Red: // Fast, heavier fragments read as a fracture.
                    main.startSpeed = new ParticleSystem.MinMaxCurve(3.8f, 7f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.11f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
                    main.gravityModifier = 0.9f;
                    break;
                case PaintColor.Blue: // Slow, buoyant particles read as cold energy.
                    main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.17f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
                    main.gravityModifier = 0f;
                    break;
                case PaintColor.Yellow: // Quick, light sparks read as an electrical activation.
                    main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7.5f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.4f);
                    main.gravityModifier = 0.08f;
                    break;
                default:
                    main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
                    main.gravityModifier = 0.6f;
                    break;
            }
        }

        private static int GetImpactParticleCount(PaintColor paintColor)
        {
            switch (paintColor)
            {
                case PaintColor.Red: return 24;
                case PaintColor.Blue: return 16;
                case PaintColor.Yellow: return 22;
                default: return 18;
            }
        }

        private void ApplyColorToRenderer(Renderer rend, Color color)
        {
            if (rend == null) return;
            rend.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColorId, color);
            mpb.SetColor(ColorId, color);
            mpb.SetColor(EmissionColorId, color);
            rend.SetPropertyBlock(mpb);
        }

        public static Color GetUnityColor(PaintColor paintColor)
        {
            switch (paintColor)
            {
                case PaintColor.Red: return new Color(1.0f, 0.28f, 0.34f, 1f);
                case PaintColor.Blue: return new Color(0.12f, 0.56f, 1.0f, 1f);
                case PaintColor.Yellow: return new Color(1.0f, 0.83f, 0.16f, 1f);
                default: return Color.white;
            }
        }
    }
}
