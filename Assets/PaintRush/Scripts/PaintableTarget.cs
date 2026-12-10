using System.Collections;
using UnityEngine;

namespace PaintRush
{
    /// <summary>
    /// Connects gameplay targets (crates, barriers, freezeable movers/enemies, BouncePads,
    /// HiddenPlatforms, and permanent Repair/Cool/Power mechanisms) to IPaintable.
    /// Enforces Phase 5 restoration rules:
    /// - Permanent targets/mechanisms restore original colors via Colorable.RevealFrom(hitPoint).
    /// - Temporary Blue freezes show temporary frost + timer without permanent color reveal.
    /// - Destructible barriers produce burst + destruction without permanent color reveal.
    /// - Wrong colors trigger denied shake feedback only.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class PaintableTarget : MonoBehaviour, IPaintable
    {
        public enum TargetMode
        {
            AutoFromTag,
            BreakableRed,
            FreezableBlue,
            BouncePadYellow,
            HiddenPlatformYellow,
            PermanentRepairRed,
            PermanentCoolBlue,
            PermanentPowerYellow
        }

        [SerializeField] private TargetMode mode = TargetMode.AutoFromTag;
        [SerializeField] private float freezeSeconds = 6f;
        [SerializeField] private bool autoCreateIndicator = true;

        [SerializeField] private Collider hitSurface;

        private Vector3 restLocalPos;
        private Coroutine shakeRoutine;
        private Coroutine frostRoutine;
        private bool isActivated;

        private GameObject hiddenGhostOutline;
        private BoxCollider hiddenTriggerProxy;
        private Collider solidCollider;
        private TargetIndicator indicator;

        private static Material sharedGhostMaterial;

        private void Awake()
        {
            restLocalPos = transform.localPosition;
            if (mode == TargetMode.AutoFromTag)
                ResolveModeFromTag();
        }

        private void Start()
        {
            if (mode == TargetMode.HiddenPlatformYellow)
                SetupHiddenPlatformState();

            if (autoCreateIndicator)
                SetupIndicator();
        }

        public void SetMode(TargetMode newMode)
        {
            mode = newMode;
        }

        private void ResolveModeFromTag()
        {
            if (CompareTag("WoodenBox") || CompareTag("RedBarrier"))
                mode = TargetMode.BreakableRed;
            else if (CompareTag("Enemy") || CompareTag("MovingPlatform"))
                mode = TargetMode.FreezableBlue;
            else if (CompareTag("BouncePad"))
                mode = TargetMode.BouncePadYellow;
            else if (CompareTag("HiddenPlatform"))
                mode = TargetMode.HiddenPlatformYellow;
            else
                mode = TargetMode.PermanentPowerYellow;
        }

        public PaintColor GetRequiredColor()
        {
            switch (mode)
            {
                case TargetMode.BreakableRed:
                case TargetMode.PermanentRepairRed:
                    return PaintColor.Red;
                case TargetMode.FreezableBlue:
                case TargetMode.PermanentCoolBlue:
                    return PaintColor.Blue;
                case TargetMode.BouncePadYellow:
                case TargetMode.HiddenPlatformYellow:
                case TargetMode.PermanentPowerYellow:
                    return PaintColor.Yellow;
                default:
                    return PaintColor.None;
            }
        }

        public bool IsCompleted => isActivated;
        public Collider HitSurface => hitSurface;
        private bool objectiveFinished;
        public bool AcceptsHit(Collider collider) => !objectiveFinished && (hitSurface == null || hitSurface == collider);

        public void SetObjectiveSurface(Collider surface)
        {
            hitSurface = surface;
            autoCreateIndicator = false;
            indicator?.SetCompleted(true);
        }
        public void SetFreezeDuration(float seconds) => freezeSeconds = seconds;

        public void FinishObjective(Vector3 point)
        {
            objectiveFinished = true;
            indicator?.SetCompleted(true);
            if (hitSurface != null && hitSurface.isTrigger)
            {
                hitSurface.enabled = false;
                hitSurface.GetComponent<TargetIndicator>()?.SetCompleted(true);
                foreach (Renderer marker in hitSurface.GetComponentsInChildren<Renderer>())
                    marker.enabled = false;
            }
            if (hitSurface == null && this is ReceivingPaintSwitch && TryGetComponent(out Renderer panel))
                panel.enabled = false;
            PaintShotEffectsPool.Instance?.SpawnPickupBurst(point, GetRequiredColor());
        }

        public string SuccessFeedback => mode switch
        {
            TargetMode.BreakableRed => "Obstacle cleared",
            TargetMode.FreezableBlue => $"Frozen for {freezeSeconds:0.#} s",
            TargetMode.BouncePadYellow => "Launch pad powered",
            TargetMode.HiddenPlatformYellow => "Platform deployed",
            _ => hitSurface != null ? $"{GetRequiredColor()} socket online" : "Equipment restored"
        };

        public bool AcceptsColor(PaintColor color)
        {
            return color != PaintColor.None && color == GetRequiredColor();
        }

        public event System.Action<PaintableTarget, Vector3> PaintAccepted;

        public void OnPainted(PaintColor color, Vector3 hitPoint, Vector3 hitNormal)
        {
            if (objectiveFinished) return;
            if (!AcceptsColor(color))
            {
                TriggerDeniedFeedback();
                return;
            }

            if (isActivated && mode != TargetMode.FreezableBlue)
                return;

            PaintAccepted?.Invoke(this, hitPoint);

            switch (mode)
            {
                case TargetMode.BreakableRed:
                    if (PaintShotEffectsPool.Instance != null)
                        PaintShotEffectsPool.Instance.SpawnPickupBurst(transform.position + Vector3.up * 0.5f, PaintColor.Red);
                    Destroy(gameObject);
                    break;

                case TargetMode.FreezableBlue:
                    TriggerTemporaryBlueFreeze();
                    break;

                case TargetMode.BouncePadYellow:
                    if (!isActivated)
                    {
                        isActivated = true;
                        BouncePad pad = GetComponent<BouncePad>();
                        if (pad != null) pad.ActivatePermanent();
                        RevealTargetColor(hitPoint);
                        SetSocketFeedback(hitPoint);
                        if (indicator != null) indicator.SetCompleted(true);
                    }
                    break;

                case TargetMode.HiddenPlatformYellow:
                    if (!isActivated)
                    {
                        isActivated = true;
                        ActivateHiddenPlatform();
                        RevealTargetColor(hitPoint);
                        SetSocketFeedback(hitPoint);
                        if (indicator != null) indicator.SetCompleted(true);
                    }
                    break;

                case TargetMode.PermanentRepairRed:
                case TargetMode.PermanentCoolBlue:
                case TargetMode.PermanentPowerYellow:
                    if (!isActivated)
                    {
                        isActivated = true;
                        RevealTargetColor(hitPoint);
                        SetSocketFeedback(hitPoint);
                        if (indicator != null) indicator.SetCompleted(true);
                    }
                    break;
            }
        }

        private void TriggerTemporaryBlueFreeze()
        {
            PatrolMover mover = GetComponent<PatrolMover>();
            if (mover != null) mover.Freeze(freezeSeconds);

            // Temporary frost feedback only — never call Colorable.RevealFrom() on Blue freeze!
            if (PaintShotEffectsPool.Instance != null)
                PaintShotEffectsPool.Instance.SpawnPickupBurst(transform.position + Vector3.up * 0.4f, PaintColor.Blue);

            if (indicator != null)
                indicator.ShowFreezeTimer(freezeSeconds);

            if (frostRoutine != null) StopCoroutine(frostRoutine);
            frostRoutine = StartCoroutine(TemporaryFrostRoutine(freezeSeconds));
        }

        private IEnumerator TemporaryFrostRoutine(float duration)
        {
            Colorable colorable = GetComponentInParent<Colorable>();
            Renderer rend = GetComponent<Renderer>();
            MaterialPropertyBlock mpb = null;

            if (colorable != null)
            {
                colorable.SetTemporaryFrost(true);
            }
            else if (rend != null)
            {
                mpb = new MaterialPropertyBlock();
                rend.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", new Color(0.45f, 0.82f, 1f, 1f));
                mpb.SetColor("_Color", new Color(0.45f, 0.82f, 1f, 1f));
                rend.SetPropertyBlock(mpb);
            }

            yield return new WaitForSeconds(duration);

            if (colorable != null)
            {
                colorable.SetTemporaryFrost(false);
            }
            else if (rend != null)
            {
                rend.SetPropertyBlock(null);
            }

            frostRoutine = null;
        }

        private void SetupHiddenPlatformState()
        {
            if (isActivated) return;

            solidCollider = GetComponent<Collider>();
            if (solidCollider != null) solidCollider.enabled = false;
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.name.Contains("GhostOutline"))
                    r.enabled = false;
            }

            // Create a trigger proxy so Yellow Paint Gun raycasts hit the inactive platform
            // while Robo still falls through until it is powered.
            if (hiddenTriggerProxy == null)
            {
                GameObject proxyGo = new GameObject("HiddenPlatform_RaycastProxy");
                proxyGo.transform.SetParent(transform, false);
                hiddenTriggerProxy = proxyGo.AddComponent<BoxCollider>();
                hiddenTriggerProxy.isTrigger = true;
                hiddenTriggerProxy.size = Vector3.one;
            }

            // Faint ghost outline so the player can see where to shoot Yellow
            if (hiddenGhostOutline == null)
            {
                hiddenGhostOutline = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hiddenGhostOutline.name = "GhostOutline_Yellow";
                hiddenGhostOutline.transform.SetParent(transform, false);
                hiddenGhostOutline.transform.localScale = new Vector3(0.98f, 0.35f, 0.98f);
                Destroy(hiddenGhostOutline.GetComponent<Collider>());

                Renderer gr = hiddenGhostOutline.GetComponent<Renderer>();
                if (sharedGhostMaterial == null)
                {
                    Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
                    if (unlit == null) unlit = Shader.Find("Sprites/Default");
                    sharedGhostMaterial = new Material(unlit);
                    sharedGhostMaterial.SetOverrideTag("RenderType", "Transparent");
                    sharedGhostMaterial.SetFloat("_Surface", 1f);
                    sharedGhostMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    sharedGhostMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    sharedGhostMaterial.SetFloat("_ZWrite", 0f);
                    sharedGhostMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    Color c = new Color(1.0f, 0.83f, 0.16f, 0.25f);
                    sharedGhostMaterial.SetColor("_BaseColor", c);
                    sharedGhostMaterial.SetColor("_Color", c);
                    sharedGhostMaterial.renderQueue = 3000;
                }
                gr.sharedMaterial = sharedGhostMaterial;
                gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private void ActivateHiddenPlatform()
        {
            if (hiddenTriggerProxy != null)
                hiddenTriggerProxy.enabled = false;
            if (hiddenGhostOutline != null)
                hiddenGhostOutline.SetActive(false);

            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.name.Contains("GhostOutline"))
                    r.enabled = true;
            }
            if (solidCollider == null) solidCollider = GetComponent<Collider>();
            if (solidCollider != null) solidCollider.enabled = true;
            foreach (Collider c in GetComponentsInChildren<Collider>(true))
            {
                if (c != hiddenTriggerProxy) c.enabled = true;
            }
        }

        private void RevealTargetColor(Vector3 hitPoint)
        {
            Colorable colorable = GetComponentInParent<Colorable>();
            if (colorable != null)
                colorable.RevealFrom(hitPoint);
        }

        private void SetupIndicator()
        {
            indicator = GetComponent<TargetIndicator>();
            if (indicator == null)
                indicator = gameObject.AddComponent<TargetIndicator>();
            indicator.Initialize(GetRequiredColor(), hitSurface != null ? hitSurface.transform : null);
        }

        private void SetSocketFeedback(Vector3 hitPoint)
        {
            if (hitSurface == null)
                return;

            if (hitSurface.TryGetComponent(out Renderer renderer))
            {
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                var online = new Color(.28f, 1f, .72f);
                block.SetColor("_BaseColor", online);
                block.SetColor("_Color", online);
                block.SetColor("_EmissionColor", online);
                renderer.SetPropertyBlock(block);
            }

            PaintShotEffectsPool.Instance?.SpawnPickupBurst(hitPoint, GetRequiredColor());
        }

        private void TriggerDeniedFeedback(float amplitude = 0.06f, float duration = 0.18f)
        {
            if (shakeRoutine != null) StopCoroutine(shakeRoutine);
            shakeRoutine = StartCoroutine(ShakeRoutine(amplitude, duration));
        }

        private IEnumerator ShakeRoutine(float amplitude, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                Vector3 offset = Random.insideUnitSphere * amplitude * (1f - t / duration);
                offset.y = 0f;
                transform.localPosition = restLocalPos + offset;
                yield return null;
            }
            transform.localPosition = restLocalPos;
            shakeRoutine = null;
        }
    }
}
