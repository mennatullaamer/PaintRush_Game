using System.Collections;
using PaintRush;
using UnityEngine;
using UnityEngine.InputSystem;

public class ColorBarrel : MonoBehaviour
{
    public PaintColor color;
    public int refillAmount = 2;
    public float respawnSeconds = 5f;
    public float interactRange = 2.4f;

    [Header("Audio (optional)")]
    public AudioSource audioSource;
    public AudioClip refillClip;

    private Renderer[] renderers;
    private Collider col;
    public bool IsAvailable => available;

    private bool available = true;
    private PaintGun nearbyGun;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        col = GetComponent<Collider>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (!available) return;
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;

        PaintGun gun = nearbyGun;
        if (gun == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                gun = player.GetComponent<PaintGun>();
        }

        if (TryGetInteractionDistance(gun, out _))
            Refill(gun, gun.GetComponent<PlayerColor>());
    }

    public bool TryGetInteractionDistance(PaintGun gun, out float distance)
    {
        distance = float.PositiveInfinity;
        if (!isActiveAndEnabled || !available || gun == null)
            return false;

        distance = Vector3.Distance(gun.transform.position, transform.position);
        return nearbyGun == gun || distance <= interactRange;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!available || !other.CompareTag("Player")) return;

        PaintGun gun = other.GetComponent<PaintGun>();
        PlayerColor playerColor = other.GetComponent<PlayerColor>();
        nearbyGun = gun;

        if (gun != null || playerColor != null)
            Refill(gun, playerColor);
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            nearbyGun = null;
    }

    private void Refill(PaintGun gun, PlayerColor playerColor)
    {
        if (!available) return;

        if (gun != null)
            gun.AddAmmo(color, refillAmount);
        else if (playerColor != null)
            playerColor.SetColor(color);
        else
            return;

        if (PaintShotEffectsPool.Instance != null)
            PaintShotEffectsPool.Instance.SpawnPickupBurst(transform.position + Vector3.up * 0.4f, color);

        if (audioSource != null && refillClip != null)
            audioSource.PlayOneShot(refillClip);

        StartCoroutine(Respawn());
    }

    IEnumerator Respawn()
    {
        available = false;
        nearbyGun = null;
        SetVisualsActive(false);
        if (col != null) col.enabled = false;
        yield return new WaitForSeconds(respawnSeconds);
        SetVisualsActive(true);
        if (col != null) col.enabled = true;
        available = true;
    }

    private void SetVisualsActive(bool active)
    {
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null) renderers[i].enabled = active;
        }
    }
}