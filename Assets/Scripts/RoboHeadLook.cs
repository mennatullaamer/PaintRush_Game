using UnityEngine;

[DefaultExecutionOrder(100)]
public class RoboHeadLook : MonoBehaviour
{
    [Header("References")]
    public Transform head;
    public Transform cameraTarget;

    [Header("Head Look Settings")]
    public float maxLookUp = 35f;
    public float maxLookDown = 25f;
    public float maxLookSide = 45f;
    public float smoothSpeed = 8f;

    private float currentPitch;
    private float currentYaw;

    void LateUpdate()
    {
        if (head == null || cameraTarget == null)
            return;

        if (Time.deltaTime <= 0f)
            return;

        Vector3 localDirection =
            transform.InverseTransformDirection(
                cameraTarget.forward);

        float targetYaw = Mathf.Atan2(
            localDirection.x,
            localDirection.z) * Mathf.Rad2Deg;

        float targetPitch = -Mathf.Atan2(
            localDirection.y,
            new Vector2(
                localDirection.x,
                localDirection.z).magnitude
            ) * Mathf.Rad2Deg;

        targetYaw = Mathf.Clamp(
            targetYaw, -maxLookSide, maxLookSide);

        targetPitch = Mathf.Clamp(
            targetPitch, -maxLookUp, maxLookDown);

        float blend = 1f - Mathf.Exp(
            -smoothSpeed * Time.deltaTime);

        currentYaw = Mathf.LerpAngle(
            currentYaw, targetYaw, blend);

        currentPitch = Mathf.LerpAngle(
            currentPitch, targetPitch, blend);

        Quaternion lookOffset =
            Quaternion.AngleAxis(
                currentYaw, transform.up)
            * Quaternion.AngleAxis(
                currentPitch, transform.right);

        head.rotation =
            lookOffset * head.rotation;
    }
}