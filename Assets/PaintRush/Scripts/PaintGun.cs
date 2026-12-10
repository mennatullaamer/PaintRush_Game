using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PaintRush
{
    /// <summary>
    /// Core Paint Gun controller attached to Robo (PlayerArmature):
    /// - Holds 3 colours (Red, Blue, Yellow), starting with 3 ammo each.
    /// - Left Mouse = fire, Q or Mouse Wheel = switch colour, Right Mouse = shoulder aim.
    /// - Raycasts from camera center ignoring the Player layer; fires visual shot muzzle -> hit point.
    /// - Updates gun emissive muzzle tip, barrel ring, and canister via MaterialPropertyBlock.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class PaintGun : MonoBehaviour
    {
        [Header("Ammo & Firing")]
        [SerializeField] private int startingAmmoPerColor = 3;
        [SerializeField] private int maxAmmoPerColor = 5;
        [SerializeField] private float fireCooldown = 0.22f;
        [SerializeField] private float maxRange = 80f;
        [SerializeField] private LayerMask aimLayerMask = ~0;

        [Header("Gun Attachment")]
        [SerializeField] private GameObject gunPrefab;
        [SerializeField] private Transform gunSocket;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private Vector3 socketLocalPosition = new Vector3(-0.028f, -0.075f, -0.004f);
        [SerializeField] private Vector3 socketLocalEuler = new Vector3(-8f, 180f, 0f);

        [Header("Audio Slots (optional)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip fireRedClip;
        [SerializeField] private AudioClip fireBlueClip;
        [SerializeField] private AudioClip fireYellowClip;
        [SerializeField] private AudioClip switchColorClip;
        [SerializeField] private AudioClip impactClip;
        [SerializeField] private AudioClip deniedClip;
        [SerializeField] private AudioClip emptyClip;

        public PaintColor ActiveColor => colorOrder[activeIndex];
        public int MaxAmmoPerColor => maxAmmoPerColor;
        public bool IsAiming { get; private set; }
        public bool HasValidTarget { get; private set; }
        public bool CurrentTargetAcceptsActiveColor { get; private set; }
        public PaintColor CurrentTargetRequiredColor { get; private set; }
        public Vector2 AimScreenCenter => mainCamera != null ? mainCamera.pixelRect.center
            : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        public Transform MuzzleTransform => muzzlePoint;

        public event Action<PaintColor> OnColorChanged;
        public event Action<PaintColor, int> OnAmmoChanged;
        public event Action<string> OnFeedbackMessage;

        private static readonly PaintColor[] colorOrder = { PaintColor.Red, PaintColor.Blue, PaintColor.Yellow };
        private readonly int[] ammo = new int[3];
        private readonly RaycastHit[] raycastBuffer = new RaycastHit[16];
        private int activeIndex = 0;
        private float nextFireTime = 0f;

        private Camera mainCamera;
        private Renderer[] indicatorRenderers;
        private MaterialPropertyBlock mpb;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            mpb = new MaterialPropertyBlock();
            for (int i = 0; i < ammo.Length; i++)
    ammo[i] = Mathf.Clamp(startingAmmoPerColor, 0, maxAmmoPerColor);

            // Ignore Player layer (8) and Ignore Raycast (2) by default.
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer < 0) playerLayer = gameObject.layer;
            int excludeMask = (1 << playerLayer) | (1 << 2);
            aimLayerMask &= ~excludeMask;

            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();
        }

        private void Start()
        {
            mainCamera = Camera.main;
            EnsureEffectsPool();
            EnsureGunAttached();
            SyncGunVisualColor();

            // Notify any listeners of initial state
            OnColorChanged?.Invoke(ActiveColor);
            for (int i = 0; i < colorOrder.Length; i++)
                OnAmmoChanged?.Invoke(colorOrder[i], ammo[i]);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || (GameManager.Instance != null && GameManager.Instance.GameplayInputBlocked))
            {
                IsAiming = false;
                queuedShotUntil = 0f;
                faceShotUntil = 0f;
                if (locomotion != null)
                {
                    locomotion.FaceAim = false;
                    locomotion.RearAimMovement = false;
                }
                return;
            }
            if (mainCamera == null) mainCamera = Camera.main;
            HandleAimInput();
            if (locomotion == null) TryGetComponent(out locomotion);
            if (locomotion != null)
            {
                locomotion.FaceAim = FacesAim;
                locomotion.RearAimMovement = IsAiming;
            }
            HandleSwitchInput();
        }

        // Cinemachine's default LateUpdate applies the camera pose before this runs.
        private void LateUpdate()
        {
            if (Time.timeScale <= 0f || (GameManager.Instance != null && GameManager.Instance.GameplayInputBlocked))
                return;

            UpdateAimPreview();
            HandleFireInput();
        }

        public int GetAmmo(PaintColor color)
        {
            int idx = ColorToIndex(color);
            return idx >= 0 ? ammo[idx] : 0;
        }

        public bool AddAmmo(PaintColor color, int amount)
        {
            int idx = ColorToIndex(color);
            if (idx < 0 || amount <= 0) return false;
            int before = ammo[idx];
            ammo[idx] = Mathf.Clamp(before + amount, 0, maxAmmoPerColor);
            if (ammo[idx] != before)
                OnAmmoChanged?.Invoke(color, ammo[idx]);

            int added = ammo[idx] - before;
            OnFeedbackMessage?.Invoke(added > 0 ? $"Refilled +{added} {color}" : $"{color} paint full");
            return true;
        }

        public void SetColor(PaintColor color)
        {
            int idx = ColorToIndex(color);
            if (idx < 0 || idx == activeIndex) return;
            activeIndex = idx;
            SyncGunVisualColor();
            PlayClip(switchColorClip);
            OnColorChanged?.Invoke(ActiveColor);
        }

        private void HandleAimInput()
        {
            if (Mouse.current == null) return;
            IsAiming = Mouse.current.rightButton.isPressed;
        }

        private void HandleSwitchInput()
        {
            int dir = 0;
            if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
                dir = 1;

            if (Mouse.current != null)
            {
                float scrollY = Mouse.current.scroll.ReadValue().y;
                if (scrollY > 0.01f) dir = -1;
                else if (scrollY < -0.01f) dir = 1;
            }

            if (dir != 0)
            {
                activeIndex = (activeIndex + dir + colorOrder.Length) % colorOrder.Length;
                SyncGunVisualColor();
                PlayClip(switchColorClip);
                OnColorChanged?.Invoke(ActiveColor);
            }
        }

        private float queuedShotUntil;

        private void HandleFireInput()
        {
            if (GameManager.Instance != null && GameManager.Instance.CinematicActive)
            {
                queuedShotUntil = 0f;
                return;
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Time.time >= nextFireTime)
            {
                queuedShotUntil = Time.time + .22f;
                faceShotUntil = Time.time + .44f;
            }

            if (queuedShotUntil <= 0f) return;
            float bearing = mainCamera != null ? mainCamera.transform.eulerAngles.y : transform.eulerAngles.y;
            bool facingShot = Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, bearing)) <= 12f;
            if (!facingShot && Time.time < queuedShotUntil) return;

            queuedShotUntil = 0f;
            nextFireTime = Time.time + fireCooldown;
            Fire();
        }

        private void UpdateAimPreview()
        {
            HasValidTarget = false;
            CurrentTargetAcceptsActiveColor = false;
            CurrentTargetRequiredColor = PaintColor.None;

            if (TryGetCenterScreenHit(out RaycastHit hit, out _))
            {
                IPaintable paintable = ResolvePaintable(hit.collider);
                Vector3 muzzle = GetMuzzlePosition();
                if (paintable != null && !TryGetMuzzleBlock(ref muzzle, hit.point, hit.collider, out _))
                {
                    HasValidTarget = true;
                    if (paintable is PaintableTarget pt)
                    {
                        CurrentTargetRequiredColor = pt.GetRequiredColor();
                        CurrentTargetAcceptsActiveColor = pt.AcceptsColor(ActiveColor);
                    }
                    else
                        CurrentTargetAcceptsActiveColor = true;
                }
            }
        }

        private StarterAssets.ThirdPersonController locomotion;
        private float faceShotUntil;
        public bool FacesAim => IsAiming || Time.time < faceShotUntil || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        public void Fire()
        {
            if (Time.timeScale <= 0f || (GameManager.Instance != null && GameManager.Instance.GameplayInputBlocked)) return;
            faceShotUntil = Time.time + .44f;
            if (ammo[activeIndex] <= 0)
            {
                PlayClip(emptyClip);
                OnFeedbackMessage?.Invoke($"Out of {ActiveColor} paint!");
                return;
            }

            ammo[activeIndex]--;
            PaintColor firedColor = ActiveColor;
            OnAmmoChanged?.Invoke(firedColor, ammo[activeIndex]);

            Vector3 muzzlePos = GetMuzzlePosition();
            bool didHit = TryGetCenterScreenHit(out RaycastHit hit, out Ray ray);
            Vector3 targetPoint = didHit ? hit.point : (ray.origin + ray.direction * maxRange);
            Vector3 targetNormal = didHit ? hit.normal : -ray.direction;

            bool accepted = true;
            if (TryGetMuzzleBlock(ref muzzlePos, targetPoint, didHit ? hit.collider : null, out RaycastHit obstruction))
            {
                targetPoint = obstruction.point;
                targetNormal = obstruction.normal;
                accepted = false;
                PlayClip(deniedClip);
            }
            else if (didHit)
            {
                IPaintable paintable = ResolvePaintable(hit.collider);
                if (paintable != null)
                {
                    if (paintable is PaintableTarget pt)
                        accepted = pt.AcceptsColor(firedColor);

                    bool alreadyPowered = paintable is PaintableTarget completed && completed.IsCompleted;
                    paintable.OnPainted(firedColor, hit.point, hit.normal);
                    if (accepted && paintable is PaintableTarget painted)
                        OnFeedbackMessage?.Invoke(alreadyPowered ? "Already online" : painted.SuccessFeedback);
                    PlayClip(accepted ? impactClip : deniedClip);
                    if (!accepted) OnFeedbackMessage?.Invoke("Wrong colour");
                }
                else
                {
                    accepted = false;
                    PlayClip(deniedClip);
                }
            }

            PlayFireClip(firedColor);

            if (PaintShotEffectsPool.Instance != null)
                PaintShotEffectsPool.Instance.SpawnShot(muzzlePos, targetPoint, targetNormal, firedColor, accepted);
        }

        private Vector3 GetMuzzlePosition() => muzzlePoint != null
            ? muzzlePoint.position : transform.position + Vector3.up * 1.3f + transform.forward * .45f;

        private bool TryGetMuzzleBlock(ref Vector3 muzzle, Vector3 target, Collider intendedCollider, out RaycastHit hit)
        {
            // Guard both the muzzle protruding through cover and the visible paint trajectory.
            Vector3 body = new Vector3(transform.position.x, muzzle.y, transform.position.z);
            Vector3 reach = muzzle - body;
            if (Physics.Raycast(body, reach.normalized, out hit, reach.magnitude, aimLayerMask, QueryTriggerInteraction.Ignore))
            {
                muzzle = hit.point + hit.normal * .015f;
                return true;
            }

            Vector3 shot = target - muzzle;
            return Physics.Raycast(muzzle, shot.normalized, out hit, Mathf.Max(0f, shot.magnitude - .015f),
                aimLayerMask, QueryTriggerInteraction.Ignore) && hit.collider != intendedCollider;
        }

        public static IPaintable ResolvePaintable(Collider collider)
        {
            IPaintable paintable = collider.GetComponentInParent<IPaintable>();
            return paintable is PaintableTarget target && !target.AcceptsHit(collider) ? null : paintable;
        }

        private bool TryGetCenterScreenHit(out RaycastHit bestHit, out Ray centerRay)
        {
            centerRay = mainCamera != null
                ? mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
                : new Ray(transform.position + Vector3.up * 1.4f, transform.forward);

            int count = Physics.RaycastNonAlloc(centerRay, raycastBuffer, maxRange, aimLayerMask, QueryTriggerInteraction.Collide);
            RaycastHit[] hits = raycastBuffer;
            if (count == raycastBuffer.Length)
            {
                hits = Physics.RaycastAll(centerRay, maxRange, aimLayerMask, QueryTriggerInteraction.Collide);
                count = hits.Length;
            }

            float minDistance = float.MaxValue;
            bool found = false;
            bestHit = default;

            for (int i = 0; i < count; i++)
            {
                RaycastHit h = hits[i];
                if (h.collider == null) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                // Ignore triggers (e.g. ColorBarrel, WinZone) unless they belong to an IPaintable raycast proxy (e.g. HiddenPlatform).
                if (h.collider.isTrigger && ResolvePaintable(h.collider) == null) continue;
                if (h.distance < minDistance)
                {
                    minDistance = h.distance;
                    bestHit = h;
                    found = true;
                }
            }

            return found;
        }

        private void EnsureEffectsPool()
        {
            if (PaintShotEffectsPool.Instance != null) return;
            GameObject poolGo = new GameObject("PaintShotEffectsPool");
            poolGo.AddComponent<PaintShotEffectsPool>();
        }

        public void EnsureGunAttached()
        {
            if (gunSocket == null)
            {
                Transform rightHand = FindRightHandBone();
                if (rightHand != null)
                {
                    Transform existingSocket = rightHand.Find("RightHand_GunSocket");
                    if (existingSocket != null)
                    {
                        gunSocket = existingSocket;
                    }
                    else
                    {
                        GameObject sock = new GameObject("RightHand_GunSocket");
                        sock.transform.SetParent(rightHand, false);
                        sock.transform.localPosition = socketLocalPosition;
                        sock.transform.localRotation = Quaternion.Euler(socketLocalEuler);
                        gunSocket = sock.transform;
                    }
                }
            }

            if (gunSocket != null && gunSocket.childCount == 0 && gunPrefab != null)
            {
                GameObject gunInst = Instantiate(gunPrefab, gunSocket, false);
                gunInst.name = "Robo_PaintGun";
                gunInst.layer = gameObject.layer;
                SetLayerRecursive(gunInst, gameObject.layer);
            }

            if (gunSocket != null)
            {
                if (muzzlePoint == null)
                {
                    Transform found = FindChildRecursive(gunSocket, "MuzzlePoint");
                    muzzlePoint = found != null ? found : gunSocket;
                }
                CacheIndicatorRenderers();
            }
        }

        private void CacheIndicatorRenderers()
        {
            if (gunSocket == null) return;
            var list = new System.Collections.Generic.List<Renderer>();
            foreach (Renderer r in gunSocket.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                if (n.Contains("MuzzleTip") || n.Contains("BarrelRing") || n.Contains("Canister"))
                    list.Add(r);
            }
            indicatorRenderers = list.ToArray();
        }

        private void SyncGunVisualColor()
        {
            if (indicatorRenderers == null || indicatorRenderers.Length == 0)
                CacheIndicatorRenderers();
            if (indicatorRenderers == null) return;

            Color c = PaintShotEffectsPool.GetUnityColor(ActiveColor);
            Color emissive = c * 2.4f;
            for (int i = 0; i < indicatorRenderers.Length; i++)
            {
                Renderer r = indicatorRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, c);
                mpb.SetColor(ColorId, c);
                mpb.SetColor(EmissionColorId, emissive);
                r.SetPropertyBlock(mpb);
            }
        }

        private Transform FindRightHandBone()
        {
            Animator anim = GetComponent<Animator>();
            if (anim != null && anim.isHuman)
            {
                Transform bone = anim.GetBoneTransform(HumanBodyBones.RightHand);
                if (bone != null) return bone;
            }
            return FindChildRecursive(transform, "Right_Hand");
        }

        private static Transform FindChildRecursive(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == name) return c;
                Transform deep = FindChildRecursive(c, name);
                if (deep != null) return deep;
            }
            return null;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            for (int i = 0; i < go.transform.childCount; i++)
                SetLayerRecursive(go.transform.GetChild(i).gameObject, layer);
        }

        private void PlayFireClip(PaintColor c)
        {
            switch (c)
            {
                case PaintColor.Red: PlayClip(fireRedClip); break;
                case PaintColor.Blue: PlayClip(fireBlueClip); break;
                case PaintColor.Yellow: PlayClip(fireYellowClip); break;
            }
        }

        private void PlayClip(AudioClip clip)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip, MenuAudio.Sfx);
        }

        private static int ColorToIndex(PaintColor c)
        {
            switch (c)
            {
                case PaintColor.Red: return 0;
                case PaintColor.Blue: return 1;
                case PaintColor.Yellow: return 2;
                default: return -1;
            }
        }
    }
}
