using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance;   // so anything can call CameraFollow.Instance.Shake(...)

    public Transform target;
    public float smoothTime = 0.2f;

    private Vector3 currentVelocity = Vector3.zero;
    private Vector3 followPosition;        // where the camera would be without shaking

    private float shakeTimeLeft;
    private float shakeDuration;
    private float shakeStrength;

    void Awake()
    {
        Instance = this;
        followPosition = transform.position;
    }

    void LateUpdate()
    {
        if (target != null)
        {
            // Keep the camera's original Z (-10) so it stays in front of the 2D world
            Vector3 targetPosition = new Vector3(target.position.x, target.position.y, followPosition.z);
            followPosition = Vector3.SmoothDamp(followPosition, targetPosition, ref currentVelocity, smoothTime);
        }

        // Screen shake: a random offset that fades out over the shake duration
        Vector3 shakeOffset = Vector3.zero;
        if (shakeTimeLeft > 0f)
        {
            shakeTimeLeft -= Time.unscaledDeltaTime;
            float fade = shakeTimeLeft / shakeDuration;
            shakeOffset = (Vector3)(Random.insideUnitCircle * shakeStrength * fade);
        }

        transform.position = followPosition + shakeOffset;
    }

    public void Shake(float strength, float duration)
    {
        if (!SettingsData.ScreenShake) return;
        // Don't let a small shake cancel a bigger one that is still going
        if (shakeTimeLeft > 0f && strength < shakeStrength) return;
        shakeStrength = strength;
        shakeDuration = duration;
        shakeTimeLeft = duration;
    }
}
