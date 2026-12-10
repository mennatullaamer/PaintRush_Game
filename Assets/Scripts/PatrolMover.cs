using UnityEngine;

public class PatrolMover : MonoBehaviour
{
    public Vector3 moveOffset = new Vector3(0, 0, 5);
    public float speed = 2f;
    public bool carryPlayer = false;

    public Transform robotVisual;
    public Animator robotAnimator;
    private Vector3 startPos;
    private float phase = 0f;
    private readonly Collider[] riders = new Collider[4];
    private int playerMask;
    private bool isEnemy;
    private float freezeTimer = 0f;
    public bool IsFrozen { get { return freezeTimer > 0f; } }
    void Start()
    {
        isEnemy = GetComponent<EnemyHit>() != null;
        startPos = transform.position;
        if (carryPlayer)
        {
            var player = GameObject.FindWithTag("Player");
            playerMask = player == null ? Physics.AllLayers : 1 << player.layer;
        }
    }

    public void Freeze(float seconds)
    {
        freezeTimer = seconds;
    }

    void Update()
    {
        if (isEnemy && GameManager.Instance != null && GameManager.Instance.CinematicActive)
            return;

        if (freezeTimer > 0f)
        {
            freezeTimer -= Time.deltaTime;

            if (robotAnimator != null)
                robotAnimator.speed = 0f;

            return;
        }

        if (robotAnimator != null)
            robotAnimator.speed = 1f;

        Vector3 before = transform.position;
        phase += Time.deltaTime * speed / moveOffset.magnitude;
        transform.position = startPos + moveOffset * Mathf.PingPong(phase, 1f);
        if (robotVisual != null)
        {
            Vector3 direction = transform.position - before;
            direction.y = 0;

            if (direction.sqrMagnitude > 0.000001f)
            {
                robotVisual.rotation = Quaternion.LookRotation(direction);
            }
        }

        if (carryPlayer)
        {
            Vector3 delta = transform.position - before;
            Vector3 center = transform.position + Vector3.up * 0.85f;
            Vector3 half = new Vector3(transform.lossyScale.x / 2f, 0.6f, transform.lossyScale.z / 2f);
            int count = Physics.OverlapBoxNonAlloc(center, half, riders, Quaternion.identity, playerMask);
            for (int i = 0; i < count; i++)
            {
                Collider hit = riders[i];
                if (hit.CompareTag("Player"))
                {
                    CharacterController cc = hit.GetComponent<CharacterController>();
                    if (cc != null) cc.Move(delta);
                }
            }
        }
    }
}
