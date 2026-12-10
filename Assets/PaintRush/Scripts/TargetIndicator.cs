using UnityEngine;
using UnityEngine.UI;

namespace PaintRush
{
    /// <summary>
    /// World-space color-coded icon indicator (Wrench / Snowflake / Lightning) and
    /// freeze duration bar above interactive PaintableTarget objects.
    /// Excluded from grayscale conversion so targets remain distinguishable in the gray factory.
    /// </summary>
    public class TargetIndicator : MonoBehaviour
    {
        [SerializeField] private PaintColor requiredColor = PaintColor.Red;
        [SerializeField] private float heightOffset = 1.6f;

        private GameObject badgeRoot;
        private Image iconImage;
        private Image ringImage;
        private Image freezeFillImage;
        private GameObject freezeBarRoot;
        private Camera mainCam;
        private Transform aimSurface;
        private bool mounted;
        private Vector3 mountedNormal;
        private float mountedDiameter;

        private bool completed;
        private float freezeTotalDuration;
        private float freezeRemaining;

        private static Sprite wrenchSprite;
        private static Sprite snowflakeSprite;
        private static Sprite lightningSprite;
        private static Sprite circleSprite;

        public void Initialize(PaintColor color, Transform surface = null, float customHeightOffset = -1f)
        {
            requiredColor = color;
            aimSurface = surface;
            if (customHeightOffset > 0f) heightOffset = customHeightOffset;
            EnsureBadgeBuilt();
            ApplyColorVisuals();
        }

        public void InitializeMounted(PaintColor color, Vector3 outward, float diameter)
        {
            mounted = true;
            mountedNormal = outward;
            mountedDiameter = diameter;
            Initialize(color, transform);
        }

        private void Start()
        {
            mainCam = Camera.main;
            EnsureBadgeBuilt();
            ApplyColorVisuals();
        }

        private void LateUpdate()
        {
            if (badgeRoot == null) return;

            if (mainCam == null) mainCam = Camera.main;
            if (!mounted && mainCam != null && badgeRoot.activeSelf)
            {
                badgeRoot.transform.rotation = Quaternion.LookRotation(
                    badgeRoot.transform.position - mainCam.transform.position,
                    Vector3.up);
            }

            if (freezeRemaining > 0f)
            {
                freezeRemaining -= Time.deltaTime;
                if (freezeFillImage != null && freezeTotalDuration > 0.01f)
                    freezeFillImage.fillAmount = Mathf.Clamp01(freezeRemaining / freezeTotalDuration);

                if (freezeRemaining <= 0f && freezeBarRoot != null)
                    freezeBarRoot.SetActive(false);
            }
        }

        public void SetCompleted(bool isDone)
        {
            completed = isDone;
            if (badgeRoot != null)
                badgeRoot.SetActive(!completed);
        }

        public void ShowFreezeTimer(float duration)
        {
            EnsureBadgeBuilt();
            freezeTotalDuration = Mathf.Max(0.1f, duration);
            freezeRemaining = freezeTotalDuration;

            if (badgeRoot != null) badgeRoot.SetActive(true);
            if (freezeBarRoot != null) freezeBarRoot.SetActive(true);
            if (freezeFillImage != null) freezeFillImage.fillAmount = 1f;
        }

        private void EnsureBadgeBuilt()
        {
            if (badgeRoot != null) return;
            EnsureSprites();

            Transform anchor = aimSurface != null ? aimSurface : transform;
            float autoY = aimSurface != null ? .58f : ComputeAutoHeightOffset();

            badgeRoot = new GameObject("TargetIndicator_Canvas");
            badgeRoot.layer = LayerMask.NameToLayer("UI") >= 0 ? LayerMask.NameToLayer("UI") : 0;
            badgeRoot.transform.SetParent(anchor, false);
            // Compensate parent scale so badge size stays uniform in world meters.
            Vector3 ls = anchor.lossyScale;
            Vector3 invScale = new Vector3(
                Mathf.Abs(ls.x) > 0.01f ? 1f / ls.x : 1f,
                Mathf.Abs(ls.y) > 0.01f ? 1f / ls.y : 1f,
                Mathf.Abs(ls.z) > 0.01f ? 1f / ls.z : 1f);
            badgeRoot.transform.localScale = invScale * 0.0085f;
            badgeRoot.transform.localPosition = new Vector3(0f, autoY * invScale.y, 0f);
            if (mounted)
            {
                badgeRoot.transform.SetParent(null, false);
                badgeRoot.transform.SetPositionAndRotation(anchor.position + mountedNormal * .075f,
                    Quaternion.LookRotation(-mountedNormal));
                badgeRoot.transform.localScale = Vector3.one * (mountedDiameter / 84f);
                badgeRoot.transform.SetParent(anchor, true);
            }

            Canvas canvas = badgeRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform rt = badgeRoot.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(84f, 100f);

            // Dark circular backing
            GameObject bgGo = new GameObject("Backing");
            bgGo.transform.SetParent(badgeRoot.transform, false);
            Image bg = bgGo.AddComponent<Image>();
            bg.sprite = circleSprite;
            bg.color = new Color(0.08f, 0.10f, 0.13f, 0.85f);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.sizeDelta = new Vector2(68f, 68f);
            bgRt.anchoredPosition = mounted ? Vector2.zero : new Vector2(0f, 10f);

            // Colored outer ring
            GameObject ringGo = new GameObject("Ring");
            ringGo.transform.SetParent(bgGo.transform, false);
            ringImage = ringGo.AddComponent<Image>();
            ringImage.sprite = circleSprite;
            RectTransform ringRt = ringGo.GetComponent<RectTransform>();
            ringRt.sizeDelta = new Vector2(62f, 62f);

            // Inner dark disc for crisp contrast
            GameObject innerGo = new GameObject("Inner");
            innerGo.transform.SetParent(bgGo.transform, false);
            Image inner = innerGo.AddComponent<Image>();
            inner.sprite = circleSprite;
            inner.color = new Color(0.09f, 0.11f, 0.14f, 0.96f);
            innerGo.GetComponent<RectTransform>().sizeDelta = new Vector2(52f, 52f);

            // Icon sprite (Wrench / Snowflake / Lightning)
            GameObject iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(bgGo.transform, false);
            iconImage = iconGo.AddComponent<Image>();
            iconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(36f, 36f);

            // Freeze duration bar underneath
            freezeBarRoot = new GameObject("FreezeBar");
            freezeBarRoot.transform.SetParent(badgeRoot.transform, false);
            Image barBg = freezeBarRoot.AddComponent<Image>();
            barBg.color = new Color(0.06f, 0.08f, 0.11f, 0.9f);
            RectTransform barRt = freezeBarRoot.GetComponent<RectTransform>();
            barRt.sizeDelta = new Vector2(72f, 12f);
            barRt.anchoredPosition = new Vector2(0f, -32f);

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(freezeBarRoot.transform, false);
            freezeFillImage = fillGo.AddComponent<Image>();
            freezeFillImage.color = new Color(0.28f, 0.78f, 1.0f, 1f);
            freezeFillImage.type = Image.Type.Filled;
            freezeFillImage.fillMethod = Image.FillMethod.Horizontal;
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);

            freezeBarRoot.SetActive(false);
            badgeRoot.SetActive(!completed);
        }

        private float ComputeAutoHeightOffset()
        {
            Collider col = GetComponent<Collider>();
            if (col != null && col.enabled)
                return Mathf.Max(1.0f, col.bounds.max.y - transform.position.y + 0.75f);
            return heightOffset;
        }

        private void ApplyColorVisuals()
        {
            if (ringImage == null || iconImage == null) return;
            Color c = PaintShotEffectsPool.GetUnityColor(requiredColor);
            ringImage.color = c;
            iconImage.color = c;

            switch (requiredColor)
            {
                case PaintColor.Red: iconImage.sprite = wrenchSprite; break;
                case PaintColor.Blue: iconImage.sprite = snowflakeSprite; break;
                case PaintColor.Yellow: iconImage.sprite = lightningSprite; break;
            }
        }

        private static void EnsureSprites()
        {
            if (circleSprite != null) return;

            circleSprite = CreateProceduralSprite(32, (x, y, size) =>
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                return (nx * nx + ny * ny) <= 0.92f;
            });

            // Wrench icon
            wrenchSprite = CreateProceduralSprite(32, (x, y, size) =>
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                float rotX = (nx + ny) * 0.707f;
                float rotY = (-nx + ny) * 0.707f;
                bool shaft = Mathf.Abs(rotX) < 0.16f && rotY > -0.78f && rotY < 0.42f;
                float headDist = Mathf.Sqrt(rotX * rotX + (rotY - 0.50f) * (rotY - 0.50f));
                bool head = headDist < 0.40f && !(Mathf.Abs(rotX) < 0.17f && rotY > 0.45f);
                return shaft || head;
            });

            // Snowflake icon
            snowflakeSprite = CreateProceduralSprite(32, (x, y, size) =>
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                if (r > 0.85f) return false;
                bool axisV = Mathf.Abs(nx) < 0.11f;
                bool axisH = Mathf.Abs(ny) < 0.11f;
                bool diag1 = Mathf.Abs(nx - ny) < 0.13f && r < 0.72f;
                bool diag2 = Mathf.Abs(nx + ny) < 0.13f && r < 0.72f;
                bool core = r < 0.22f;
                return axisV || axisH || diag1 || diag2 || core;
            });

            // Lightning bolt icon
            lightningSprite = CreateProceduralSprite(32, (x, y, size) =>
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                bool top = ny >= -0.05f && ny <= 0.85f && nx >= -0.15f - (0.85f - ny) * 0.35f && nx <= 0.30f - (0.85f - ny) * 0.15f;
                bool bot = ny <= 0.08f && ny >= -0.85f && nx >= -0.22f + (ny + 0.85f) * 0.18f && nx <= 0.25f + (ny + 0.85f) * 0.35f;
                return top || bot;
            });
        }

        private static Sprite CreateProceduralSprite(int size, System.Func<int, int, int, bool> pixelFn)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                pixels[y * size + x] = pixelFn(x, y, size) ? Color.white : Color.clear;
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
