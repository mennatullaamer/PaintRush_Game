using UnityEngine;
using UnityEngine.InputSystem;

public class ColorAbility : MonoBehaviour
{
    public float redRadius = 4f;
    public float freezeSeconds = 6f;
    public float bounceSeconds = 10f;

    private PlayerColor playerColor;

    void Awake()
    {
        playerColor = GetComponent<PlayerColor>();
    }

    void Start()
    {
        SetHiddenPlatforms(false);
    }

    void Update()
    {
        if (Time.timeScale <= 0f || (GameManager.Instance != null && GameManager.Instance.GameplayInputBlocked)) return;
        if (Keyboard.current == null) return;
        if (Keyboard.current.eKey.wasPressedThisFrame) UseColor();
    }

    void UseColor()
    {
        bool used = false;

        switch (playerColor.currentColor)
        {
            case PaintColor.Red: used = UseRed(); break;
            case PaintColor.Blue: used = UseBlue(); break;
            case PaintColor.Yellow: used = UseYellow(); break;
        }

        if (used) playerColor.SetColor(PaintColor.None);
    }

    bool UseRed()
    {
        bool used = false;
        foreach (Collider hit in Physics.OverlapSphere(transform.position, redRadius))
        {
            if (hit.CompareTag("WoodenBox") || hit.CompareTag("RedBarrier"))
            {
                Destroy(hit.gameObject);
                used = true;
            }
        }
        return used;
    }

    bool UseBlue()
    {
        bool used = false;

        foreach (GameObject go in GameObject.FindGameObjectsWithTag("MovingPlatform"))
        {
            PatrolMover m = go.GetComponent<PatrolMover>();
            if (m != null) { m.Freeze(freezeSeconds); used = true; }
        }
        foreach (GameObject go in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            PatrolMover m = go.GetComponent<PatrolMover>();
            if (m != null) { m.Freeze(freezeSeconds); used = true; }
        }
        return used;
    }

    bool UseYellow()
    {
        foreach (GameObject go in GameObject.FindGameObjectsWithTag("BouncePad"))
        {
            BouncePad b = go.GetComponent<BouncePad>();
            if (b != null) b.Activate(bounceSeconds);
        }
        SetHiddenPlatforms(true);
        return true;
    }

    void SetHiddenPlatforms(bool visible)
    {
        foreach (GameObject go in GameObject.FindGameObjectsWithTag("HiddenPlatform"))
        {
            Renderer r = go.GetComponent<Renderer>();
            Collider c = go.GetComponent<Collider>();
            if (r != null) r.enabled = visible;
            if (c != null) c.enabled = visible;
        }
    }
}