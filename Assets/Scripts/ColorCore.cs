using UnityEngine;

public class ColorCore : MonoBehaviour
{
    void Update()
    {
        transform.Rotate(0f, 90f * Time.deltaTime, 0f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        ExitDoor door = FindFirstObjectByType<ExitDoor>();
        if (door != null) door.Open();
        Destroy(gameObject);
    }
}