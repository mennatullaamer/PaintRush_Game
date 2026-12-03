using System.Collections;
using UnityEngine;

public class ColorBarrel : MonoBehaviour
{
    public PaintColor color;
    public float respawnSeconds = 5f;

    private Renderer rend;
    private Collider col;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        col = GetComponent<Collider>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerColor player = other.GetComponent<PlayerColor>();
        if (player == null) return;

        player.SetColor(color);
        StartCoroutine(Respawn());
    }

    IEnumerator Respawn()
    {
        rend.enabled = false;
        col.enabled = false;
        yield return new WaitForSeconds(respawnSeconds);
        rend.enabled = true;
        col.enabled = true;
    }
}