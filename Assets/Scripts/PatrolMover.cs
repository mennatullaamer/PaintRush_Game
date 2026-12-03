using UnityEngine;

public class PatrolMover : MonoBehaviour
{
    public Vector3 moveOffset = new Vector3(0, 0, 5);
    public float speed = 2f;
    public bool carryPlayer = false;

    private Vector3 startPos;
    private float phase = 0f;
    private float freezeTimer = 0f;
    public bool IsFrozen { get { return freezeTimer > 0f; } }
    void Start()
    {
        startPos = transform.position;
    }

    public void Freeze(float seconds)
    {
        freezeTimer = seconds;
    }

    void Update()
    {
        if (freezeTimer > 0f)
        {
            freezeTimer -= Time.deltaTime;
            return;
        }

        Vector3 before = transform.position;
        phase += Time.deltaTime * speed / moveOffset.magnitude;
        transform.position = startPos + moveOffset * Mathf.PingPong(phase, 1f);

        if (carryPlayer)
        {
            Vector3 delta = transform.position - before;
            Vector3 center = transform.position + Vector3.up * 0.85f;
            Vector3 half = new Vector3(transform.lossyScale.x / 2f, 0.6f, transform.lossyScale.z / 2f);
            foreach (Collider hit in Physics.OverlapBox(center, half))
            {
                if (hit.CompareTag("Player"))
                {
                    CharacterController cc = hit.GetComponent<CharacterController>();
                    if (cc != null) cc.Move(delta);
                }
            }
        }
    }
}