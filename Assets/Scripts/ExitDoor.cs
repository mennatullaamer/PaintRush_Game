using UnityEngine;

public class ExitDoor : MonoBehaviour
{
    public float openHeight = 4.5f;
    public float openSpeed = 3f;

    private bool opened = false;
    private Vector3 openPos;

    void Start()
    {
        openPos = transform.position + Vector3.up * openHeight;
    }

    public void Open()
    {
        opened = true;
    }

    void Update()
    {
        if (opened)
        {
            transform.position = Vector3.MoveTowards(transform.position, openPos, openSpeed * Time.deltaTime);
        }
    }
}