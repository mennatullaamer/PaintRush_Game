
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

    [Header("Refill Station Settings")]
    public bool permanentRefillStation = false;

    [Header("Audio (optional)")]
    public AudioSource audioSource;
    public AudioClip refillClip;

    private Renderer[] renderers;
    private Collider col;

    public bool IsAvailable => available;

    private bool available = true;

    private bool CanInteract()
    {
        return available &&
               Time.timeScale > 0f &&
               (GameManager.Instance == null ||
                !GameManager.Instance.GameplayInputBlocked);
    }

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        col = GetComponent<Collider>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (!permanentRefillStation || !CanInteract())
            return;

        if (Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame)
            return;

        GameObject player =
            GameObject.FindGameObjectWithTag("Player");

        if (player == null)
            return;

        PaintGun gun = player.GetComponent<PaintGun>();

        if (!TryGetInteractionDistance(gun, out float distance))
            return;

        foreach (ColorBarrel barrel in FindObjectsByType<ColorBarrel>(
                     FindObjectsSortMode.None))
        {
            if (barrel == this)
                continue;

            if (barrel.TryGetInteractionDistance(
                    gun, out float otherDistance))
            {
                if (otherDistance < distance ||
                    (otherDistance == distance &&
                     barrel.GetInstanceID() < GetInstanceID()))
                    return;
            }
        }

        Refill(gun, gun.GetComponent<PlayerColor>());
    }

    public bool TryGetInteractionDistance(
        PaintGun gun, out float distance)
    {
        distance = float.PositiveInfinity;

        if (!isActiveAndEnabled ||
            !available ||
            !permanentRefillStation ||
            gun == null)
            return false;

        Vector3 interactionPoint = col != null
            ? col.bounds.center
            : transform.position;

        distance = Vector3.Distance(
            gun.transform.position,
            interactionPoint);

        return distance <= interactRange;
    }

    void OnTriggerEnter(Collider other)
    {
        if (permanentRefillStation ||
            !CanInteract() ||
            !other.CompareTag("Player"))
            return;

        PaintGun gun = other.GetComponent<PaintGun>();
        PlayerColor playerColor =
            other.GetComponent<PlayerColor>();

        Refill(gun, playerColor);
    }

    private void Refill(
        PaintGun gun, PlayerColor playerColor)
    {
        if (!CanInteract())
            return;

        if (gun != null)
        {
            int currentAmmo = gun.GetAmmo(color);

            int missingAmmo =
                gun.MaxAmmoPerColor - currentAmmo;

            if (missingAmmo <= 0)
                return;

            int amount = permanentRefillStation
                ? missingAmmo
                : Mathf.Min(refillAmount, missingAmmo);

            gun.AddAmmo(color, amount);

            if (gun.GetAmmo(color) <= currentAmmo)
                return;
        }
        else if (playerColor != null &&
                 !permanentRefillStation)
        {
            playerColor.SetColor(color);
        }
        else
        {
            return;
        }

        Vector3 effectPosition = col != null
            ? col.bounds.center
            : transform.position;

        if (PaintShotEffectsPool.Instance != null)
        {
            PaintShotEffectsPool.Instance.SpawnPickupBurst(
                effectPosition + Vector3.up * 0.4f,
                color);
        }

        if (audioSource != null && refillClip != null)
        {
            audioSource.PlayOneShot(
                refillClip, MenuAudio.Sfx);
        }

        if (!permanentRefillStation)
            StartCoroutine(Respawn());
    }

    IEnumerator Respawn()
    {
        available = false;

        SetVisualsActive(false);

        if (col != null)
            col.enabled = false;

        yield return new WaitForSeconds(respawnSeconds);

        SetVisualsActive(true);

        if (col != null)
            col.enabled = true;

        available = true;
    }

    private void SetVisualsActive(bool active)
    {
        if (renderers == null)
            return;

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].enabled = active;
        }
    }
}
