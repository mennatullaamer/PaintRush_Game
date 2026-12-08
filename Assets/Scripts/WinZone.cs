using UnityEngine;

public class WinZone : MonoBehaviour
{
    [SerializeField] private PaintRush.FactoryCoreConsole requiredConsole;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || (requiredConsole != null && !requiredConsole.CanFinish)) return;
        GameManager.Instance.Win();
    }
}