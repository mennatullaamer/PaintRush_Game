using UnityEngine;

public class ExitDoor : MonoBehaviour
{
    public float openHeight = 4.5f;
    public float openSpeed = 3f;

    private bool opened = false;
    private Vector3 openPos, closedPos;
    private float progress;
    public bool IsFullyOpen => opened && progress >= 1f;

    void Start()
    {
        closedPos = transform.position;
        openPos = closedPos + Vector3.up * openHeight;
    }

    public void Open()
    {
        opened = true;
    }

    void Update()
    {
        if (opened)
        {
            progress = Mathf.MoveTowards(progress, 1f, openSpeed * Time.deltaTime / Mathf.Max(.01f, openHeight));
            transform.position = Vector3.Lerp(closedPos, openPos, Mathf.SmoothStep(0f, 1f, progress));
        }
    }
}