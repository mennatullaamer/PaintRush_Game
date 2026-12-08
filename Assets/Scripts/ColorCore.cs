using UnityEngine;

public class ColorCore : MonoBehaviour
{
    [SerializeField] private bool opensExitOnCollection = true;
    private bool collected;

    void Update()
    {
        transform.Rotate(0f, 90f * Time.deltaTime, 0f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected || !other.CompareTag("Player")) return;

        collected = true;
        if (GameManager.Instance != null) GameManager.Instance.CollectEnergyCell();

        ExitDoor door = opensExitOnCollection ? FindFirstObjectByType<ExitDoor>() : null;
        if (door != null) door.Open();
        Destroy(gameObject);
    }
}