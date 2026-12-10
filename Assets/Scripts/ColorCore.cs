using UnityEngine;

public class ColorCore : MonoBehaviour
{
    [SerializeField] private bool opensExitOnCollection = true;
    private bool collected;
    private Transform cellVisual;

    private void Start()
    {
        if (opensExitOnCollection) return;
        PaintRush.EnergyCell model = FindFirstObjectByType<PaintRush.EnergyCell>();
        if (model == null || model.Visual == null) return;

        foreach (Renderer oldVisual in GetComponentsInChildren<Renderer>()) oldVisual.enabled = false;
        cellVisual = Instantiate(model.Visual, transform);
        cellVisual.name = "Energy Cell visual";
        cellVisual.localPosition = Vector3.zero;
        foreach (Collider visualCollider in cellVisual.GetComponentsInChildren<Collider>())
            visualCollider.enabled = false;
    }

    void Update()
    {
        if (cellVisual != null) cellVisual.Rotate(0f, 75f * Time.deltaTime, 0f, Space.World);
        else transform.Rotate(0f, 90f * Time.deltaTime, 0f);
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