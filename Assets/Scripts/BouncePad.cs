using UnityEngine;
using StarterAssets;

public class BouncePad : MonoBehaviour
{
    public float launchSpeed = 12.5f;
    public float detectHeight = 1.5f;
    public bool showInactivePad = true;

    private bool active = false;
    private bool permanent = false;
    private float timer = 0f;
    private bool wasInside = false;
    private Renderer rend;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        if (rend != null) rend.enabled = showInactivePad;
    }

    public void Activate(float seconds)
    {
        active = true;
        timer = seconds;
        if (rend != null) rend.enabled = true;
    }

    public void ActivatePermanent()
    {
        active = true;
        permanent = true;
        if (rend != null) rend.enabled = true;
    }

    void Update()
    {
        if (!active || Time.timeScale <= 0f) return;

        if (!permanent)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                active = false;
                if (rend != null) rend.enabled = showInactivePad;
                return;
            }
        }

        Vector3 center = transform.position + Vector3.up * (detectHeight / 2f);
        Vector3 half = new Vector3(transform.lossyScale.x / 2f, detectHeight / 2f, transform.lossyScale.z / 2f);

        bool inside = false;
        foreach (Collider hit in Physics.OverlapBox(center, half, transform.rotation))
        {
            ThirdPersonController tpc = hit.GetComponent<ThirdPersonController>();
            if (tpc != null)
            {
                tpc.Launch(launchSpeed);
                inside = true;
            }
        }

        if (inside && !wasInside) Debug.Log("BouncePad launch!");
        wasInside = inside;
    }
}