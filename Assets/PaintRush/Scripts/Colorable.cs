using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stores each renderer's original color/texture properties on Awake and controls
/// grayscale vs original-color restoration via MaterialPropertyBlock (no material duplication).
/// Works with PaintRush/URP Colorable Lit (_Saturation, _RevealCenter, _RevealRadius, _RevealSoftness)
/// and provides a _BaseColor/_Color MPB fallback for standard URP materials.
/// </summary>
public class Colorable : MonoBehaviour
{
    private struct RendererOriginalState
    {
        public Renderer renderer;
        public Color[] baseColors;
        public Texture[] baseMaps;
        public Color[] emissionColors;
        public bool[] hasColorableShader;
        public bool[] hasBaseColor;
        public bool[] hasColor;
        public bool[] hasEmission;
    }

    [Header("Reveal Settings")]
    [SerializeField] private bool startGray = true;
    [SerializeField] private float revealDuration = 1.0f;
    [SerializeField] private float revealSoftness = 0.8f;

    public bool IsRevealed => isRevealed;

    private RendererOriginalState[] cachedRenderers;
    private MaterialPropertyBlock mpb;
    private Bounds combinedBounds;
    private bool hasValidBounds;
    private bool isRevealed;
    private bool isFrosted;
    private Coroutine revealRoutine;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly int SaturationId = Shader.PropertyToID("_Saturation");
    private static readonly int RevealCenterId = Shader.PropertyToID("_RevealCenter");
    private static readonly int RevealRadiusId = Shader.PropertyToID("_RevealRadius");
    private static readonly int RevealSoftnessId = Shader.PropertyToID("_RevealSoftness");

    private static readonly Color FrostTintColor = new Color(0.55f, 0.85f, 1.0f, 1f);
    private static readonly Color FrostEmissionColor = new Color(0.12f, 0.35f, 0.55f, 1f);

    private void Awake()
    {
        CacheRenderers();
        if (startGray)
            ResetToGray();
        else
            RevealInstant();
    }

    private void OnEnable()
    {
        FactoryColorManager.Register(this);
    }

    private void OnDisable()
    {
        FactoryColorManager.Unregister(this);
    }

    /// <summary>
    /// Captures original per-renderer colors/textures and bounds.
    /// Uses MeshFilter.sharedMesh.bounds as fallback when a renderer is disabled at Awake.
    /// </summary>
    public void CacheRenderers()
    {
        if (mpb == null) mpb = new MaterialPropertyBlock();

        Renderer[] all = GetComponentsInChildren<Renderer>(true);
        List<RendererOriginalState> list = new List<RendererOriginalState>(all.Length);
        hasValidBounds = false;

        for (int i = 0; i < all.Length; i++)
        {
            Renderer r = all[i];
            if (ShouldSkipRenderer(r)) continue;

            Material[] mats = r.sharedMaterials;
            int count = mats != null ? mats.Length : 0;
            if (count == 0) continue;

            RendererOriginalState state = new RendererOriginalState
            {
                renderer = r,
                baseColors = new Color[count],
                baseMaps = new Texture[count],
                emissionColors = new Color[count],
                hasColorableShader = new bool[count],
                hasBaseColor = new bool[count],
                hasColor = new bool[count],
                hasEmission = new bool[count]
            };

            for (int m = 0; m < count; m++)
            {
                Material mat = mats[m];
                if (mat == null) continue;

                state.hasColorableShader[m] = mat.HasProperty(SaturationId);
                state.hasBaseColor[m] = mat.HasProperty(BaseColorId);
                state.hasColor[m] = mat.HasProperty(ColorId);
                state.hasEmission[m] = mat.HasProperty(EmissionColorId);

                state.baseColors[m] = state.hasBaseColor[m]
                    ? mat.GetColor(BaseColorId)
                    : (state.hasColor[m] ? mat.GetColor(ColorId) : Color.white);

                if (mat.HasProperty(BaseMapId))
                    state.baseMaps[m] = mat.GetTexture(BaseMapId);
                else if (mat.HasProperty(MainTexId))
                    state.baseMaps[m] = mat.GetTexture(MainTexId);

                state.emissionColors[m] = state.hasEmission[m] ? mat.GetColor(EmissionColorId) : Color.black;
            }

            list.Add(state);
            EncapsulateRendererBounds(r);
        }

        cachedRenderers = list.ToArray();
    }

    private void EncapsulateRendererBounds(Renderer r)
    {
        Bounds b;
        if (r.enabled)
        {
            b = r.bounds;
        }
        else
        {
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Bounds local = mf.sharedMesh.bounds;
                Vector3 centerWorld = r.transform.TransformPoint(local.center);
                Vector3 sizeWorld = Vector3.Scale(local.size, r.transform.lossyScale);
                b = new Bounds(centerWorld, new Vector3(Mathf.Abs(sizeWorld.x), Mathf.Abs(sizeWorld.y), Mathf.Abs(sizeWorld.z)));
            }
            else
            {
                b = new Bounds(r.transform.position, r.transform.lossyScale);
            }
        }

        if (!hasValidBounds)
        {
            combinedBounds = b;
            hasValidBounds = true;
        }
        else
        {
            combinedBounds.Encapsulate(b);
        }
    }

    public Vector3 GetWorldCenter()
    {
        EnsureInitialized();
        return hasValidBounds ? combinedBounds.center : transform.position;
    }

    /// <summary>
    /// Gradually restores the target's original colors outward from hitPoint over ~1 second.
    /// </summary>
    public void RevealFrom(Vector3 hitPoint)
    {
        RevealFrom(hitPoint, revealDuration);
    }

    public void RevealFrom(Vector3 hitPoint, float durationSeconds)
    {
        EnsureInitialized();
        if (isRevealed && revealRoutine == null) return;

        if (revealRoutine != null) StopCoroutine(revealRoutine);
        if (!gameObject.activeInHierarchy)
        {
            RevealInstant();
            return;
        }

        revealRoutine = StartCoroutine(RevealRoutine(hitPoint, Mathf.Max(0.1f, durationSeconds)));
    }

    /// <summary>
    /// Immediately restores full original colors.
    /// </summary>
    public void RevealInstant()
    {
        EnsureInitialized();
        if (revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
            revealRoutine = null;
        }

        isRevealed = true;
        ApplyRevealParameters(transform.position, 999f, revealSoftness, 1f);
    }

    /// <summary>
    /// Resets the object to grayscale (0 saturation).
    /// </summary>
    public void ResetToGray()
    {
        EnsureInitialized();
        if (revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
            revealRoutine = null;
        }

        isRevealed = false;
        ApplyRevealParameters(transform.position, 0f, revealSoftness, 0f);
    }

    /// <summary>
    /// Applies or clears a temporary Blue frost tint without permanently altering
    /// the object's unrestored/restored color state.
    /// </summary>
    public void SetTemporaryFrost(bool frosted)
    {
        EnsureInitialized();
        if (isFrosted == frosted) return;
        isFrosted = frosted;

        if (cachedRenderers == null) return;

        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            RendererOriginalState state = cachedRenderers[i];
            if (state.renderer == null) continue;

            for (int slot = 0; slot < state.baseColors.Length; slot++)
            {
                state.renderer.GetPropertyBlock(mpb, slot);

                if (frosted)
                {
                    if (state.hasBaseColor[slot]) mpb.SetColor(BaseColorId, Color.Lerp(state.baseColors[slot], FrostTintColor, 0.72f));
                    if (state.hasColor[slot]) mpb.SetColor(ColorId, Color.Lerp(state.baseColors[slot], FrostTintColor, 0.72f));
                    if (state.hasEmission[slot]) mpb.SetColor(EmissionColorId, FrostEmissionColor);
                }
                else
                {
                    if (state.hasBaseColor[slot]) mpb.SetColor(BaseColorId, state.baseColors[slot]);
                    if (state.hasColor[slot]) mpb.SetColor(ColorId, state.baseColors[slot]);
                    if (state.hasEmission[slot]) mpb.SetColor(EmissionColorId, state.emissionColors[slot]);
                }

                state.renderer.SetPropertyBlock(mpb, slot);
            }
        }

        if (!frosted && revealRoutine == null)
        {
            if (isRevealed)
                ApplyRevealParameters(transform.position, 999f, revealSoftness, 1f);
            else
                ApplyRevealParameters(transform.position, 0f, revealSoftness, 0f);
        }
    }

    private IEnumerator RevealRoutine(Vector3 hitPoint, float duration)
    {
        isRevealed = true;
        float maxRadius = ComputeMaxDistanceFromPoint(hitPoint) + revealSoftness + 0.25f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            float currentRadius = Mathf.Lerp(0.05f, maxRadius, eased);
            ApplyRevealParameters(hitPoint, currentRadius, revealSoftness, 0f);
            yield return null;
        }

        ApplyRevealParameters(hitPoint, maxRadius, revealSoftness, 1f);
        revealRoutine = null;
    }

    private float ComputeMaxDistanceFromPoint(Vector3 point)
    {
        if (!hasValidBounds) return 3f;

        Vector3 c = combinedBounds.center;
        Vector3 e = combinedBounds.extents;
        float maxDist = 0.5f;

        for (int ix = -1; ix <= 1; ix += 2)
        for (int iy = -1; iy <= 1; iy += 2)
        for (int iz = -1; iz <= 1; iz += 2)
        {
            Vector3 corner = c + new Vector3(e.x * ix, e.y * iy, e.z * iz);
            float d = Vector3.Distance(point, corner);
            if (d > maxDist) maxDist = d;
        }

        return maxDist;
    }

    private void ApplyRevealParameters(Vector3 center, float radius, float softness, float saturation)
    {
        if (cachedRenderers == null) return;

        for (int i = 0; i < cachedRenderers.Length; i++)
        {
            RendererOriginalState state = cachedRenderers[i];
            if (state.renderer == null) continue;

            int subCount = state.baseColors.Length;
            float fallbackBlend = saturation > 0.5f
                ? saturation
                : Mathf.Clamp01(radius / Mathf.Max(0.5f, ComputeMaxDistanceFromPoint(center)));

            for (int slot = 0; slot < subCount; slot++)
            {
                state.renderer.GetPropertyBlock(mpb, slot);

                if (state.hasColorableShader[slot])
                {
                    mpb.SetFloat(SaturationId, saturation);
                    mpb.SetVector(RevealCenterId, new Vector4(center.x, center.y, center.z, 1f));
                    mpb.SetFloat(RevealRadiusId, radius);
                    mpb.SetFloat(RevealSoftnessId, softness);
                }
                else if (!isFrosted)
                {
                    Color orig = state.baseColors[slot];
                    float luma = orig.r * 0.2126f + orig.g * 0.7152f + orig.b * 0.0722f;
                    Color gray = new Color(luma * 0.85f, luma * 0.85f, luma * 0.85f, orig.a);
                    Color blended = Color.Lerp(gray, orig, fallbackBlend);

                    if (state.hasBaseColor[slot]) mpb.SetColor(BaseColorId, blended);
                    if (state.hasColor[slot]) mpb.SetColor(ColorId, blended);
                    if (state.hasEmission[slot]) mpb.SetColor(EmissionColorId, state.emissionColors[slot] * fallbackBlend);
                }

                state.renderer.SetPropertyBlock(mpb, slot);
            }
        }
    }

    private void EnsureInitialized()
    {
        if (cachedRenderers == null) CacheRenderers();
    }

    private static bool ShouldSkipRenderer(Renderer r)
    {
        if (r == null) return true;
        if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) return true;

        GameObject go = r.gameObject;
        if (go.layer == LayerMask.NameToLayer("UI")) return true;
        if (go.GetComponentInParent<Canvas>() != null) return true;
        if (go.CompareTag("Player") || go.GetComponentInParent<StarterAssets.ThirdPersonController>() != null) return true;
        if (go.GetComponentInParent<PaintRush.PaintGun>() != null) return true;
        if (go.GetComponentInParent<ColorBarrel>() != null) return true;
        if (go.GetComponentInParent<ColorCore>() != null) return true;
        if (go.CompareTag("Enemy") || go.GetComponentInParent<EnemyHit>() != null) return true;

        string n = go.name;
        if (n.Contains("ColorBeacon") || n.Contains("TargetIndicator") || n.Contains("GhostOutline"))
            return true;

        return false;
    }
}
