using UnityEngine;

public class EnemyHit : MonoBehaviour
{
    public float hitRadius = 1.3f;
    private PatrolMover mover;

    void Awake()
    {
        mover = GetComponent<PatrolMover>();
    }

    void Update()
    {
        if (mover != null && mover.IsFrozen) return;

        foreach (Collider hit in Physics.OverlapSphere(transform.position, hitRadius))
        {
            if (hit.CompareTag("Player"))
            {
                GameManager.Instance.Lose("Caught by the enemy!");
                return;
            }
        }
    }
}