using UnityEngine;

public class EnemyHit : MonoBehaviour
{
    public float hitRadius = 1.3f;
    private PatrolMover mover;
    private readonly Collider[] playerHits = new Collider[4];
    private int playerMask;

    void Awake()
    {
        mover = GetComponent<PatrolMover>();
        var player = GameObject.FindWithTag("Player");
        playerMask = player == null ? Physics.AllLayers : 1 << player.layer;
    }

    void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.state != GameState.Playing
            || GameManager.Instance.IsPaused || GameManager.Instance.CinematicActive
            || (mover != null && mover.IsFrozen)) return;

        int count = Physics.OverlapSphereNonAlloc(transform.position, hitRadius, playerHits, playerMask);
        for (int i = 0; i < count; i++)
        {
            if (playerHits[i].CompareTag("Player"))
            {
                GameManager.Instance.Lose("A patrol robot caught you.");
                return;
            }
        }
    }
}
