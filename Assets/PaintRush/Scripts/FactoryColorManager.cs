using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Orchestrates the factory-wide color restoration wave from the Main Transformer.
/// Uses global shader uniforms (_PR_GlobalRevealCenter / Radius / Softness) plus
/// per-Colorable RevealFrom() so restored colors remain permanently lit.
/// </summary>
public class FactoryColorManager : MonoBehaviour
{
    public static FactoryColorManager Instance { get; private set; }

    private static readonly List<Colorable> registeredColorables = new List<Colorable>(256);

    private static readonly int GlobalCenterId = Shader.PropertyToID("_PR_GlobalRevealCenter");
    private static readonly int GlobalRadiusId = Shader.PropertyToID("_PR_GlobalRevealRadius");
    private static readonly int GlobalSoftnessId = Shader.PropertyToID("_PR_GlobalRevealSoftness");

    private Coroutine waveRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ClearGlobalWaveUniforms();
    }

    public static void Register(Colorable colorable)
    {
        if (colorable != null && !registeredColorables.Contains(colorable))
            registeredColorables.Add(colorable);
    }

    public static void Unregister(Colorable colorable)
    {
        if (colorable != null)
            registeredColorables.Remove(colorable);
    }

    /// <summary>
    /// Triggers the grand colour restoration wave outward from origin (typically the Main Transformer).
    /// </summary>
    public static void RevealAll(Vector3 origin)
    {
        RevealAll(origin, 22f, 85f);
    }

    public static void RevealAll(Vector3 origin, float waveSpeed, float maxRadius)
    {
        FactoryColorManager mgr = EnsureInstance();
        mgr.StartWave(origin, Mathf.Max(1f, waveSpeed), Mathf.Max(5f, maxRadius));
    }

    public static void RevealAllInstant()
    {
        if (Instance != null && Instance.waveRoutine != null)
        {
            Instance.StopCoroutine(Instance.waveRoutine);
            Instance.waveRoutine = null;
        }

        Shader.SetGlobalVector(GlobalCenterId, Vector4.zero);
        Shader.SetGlobalFloat(GlobalRadiusId, 999f);
        Shader.SetGlobalFloat(GlobalSoftnessId, 1f);

        for (int i = 0; i < registeredColorables.Count; i++)
        {
            if (registeredColorables[i] != null)
                registeredColorables[i].RevealInstant();
        }
    }

    public static void ResetAllToGray()
    {
        if (Instance != null && Instance.waveRoutine != null)
        {
            Instance.StopCoroutine(Instance.waveRoutine);
            Instance.waveRoutine = null;
        }

        ClearGlobalWaveUniforms();

        for (int i = 0; i < registeredColorables.Count; i++)
        {
            if (registeredColorables[i] != null)
                registeredColorables[i].ResetToGray();
        }
    }

    public static void ClearGlobalWaveUniforms()
    {
        Shader.SetGlobalVector(GlobalCenterId, Vector4.zero);
        Shader.SetGlobalFloat(GlobalRadiusId, 0f);
        Shader.SetGlobalFloat(GlobalSoftnessId, 3.0f);
    }

    private static FactoryColorManager EnsureInstance()
    {
        if (Instance != null) return Instance;
        Instance = FindFirstObjectByType<FactoryColorManager>();
        if (Instance != null) return Instance;

        GameObject go = new GameObject("FactoryColorManager");
        Instance = go.AddComponent<FactoryColorManager>();
        return Instance;
    }

    private void StartWave(Vector3 origin, float waveSpeed, float maxRadius)
    {
        if (waveRoutine != null) StopCoroutine(waveRoutine);
        waveRoutine = StartCoroutine(WaveRoutine(origin, waveSpeed, maxRadius));
    }

    private IEnumerator WaveRoutine(Vector3 origin, float waveSpeed, float maxRadius)
    {
        // Include any Colorables active in scene even if not yet registered.
        Colorable[] allInScene = FindObjectsByType<Colorable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < allInScene.Length; i++)
            Register(allInScene[i]);

        Shader.SetGlobalVector(GlobalCenterId, new Vector4(origin.x, origin.y, origin.z, 1f));
        Shader.SetGlobalFloat(GlobalSoftnessId, 3.5f);

        float radius = 0f;
        HashSet<Colorable> triggered = new HashSet<Colorable>();

        while (radius < maxRadius)
        {
            radius += waveSpeed * Time.deltaTime;
            Shader.SetGlobalFloat(GlobalRadiusId, radius);

            for (int i = registeredColorables.Count - 1; i >= 0; i--)
            {
                Colorable c = registeredColorables[i];
                if (c == null)
                {
                    registeredColorables.RemoveAt(i);
                    continue;
                }

                if (!c.IsRevealed && !triggered.Contains(c))
                {
                    if (Vector3.Distance(c.GetWorldCenter(), origin) <= radius)
                    {
                        triggered.Add(c);
                        c.RevealFrom(origin, 0.75f);
                    }
                }
            }

            yield return null;
        }

        Shader.SetGlobalFloat(GlobalRadiusId, maxRadius);
        for (int i = 0; i < registeredColorables.Count; i++)
        {
            if (registeredColorables[i] != null && !registeredColorables[i].IsRevealed)
                registeredColorables[i].RevealInstant();
        }

        waveRoutine = null;
    }
}
