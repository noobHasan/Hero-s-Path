using UnityEngine;

// Day 29 : small camera shake, and a wider view while sprinting
[DefaultExecutionOrder(1000)]
public class CameraShake : MonoBehaviour
{
    static float power, duration, timeLeft;
    public float sprintFov = 12f;
    private Camera cam;
    private float extraFov;

    public static void Shake(float newPower, float newDuration)
    {
        power = newPower;
        duration = timeLeft = newDuration;
    }

    void Awake()
    {
        cam = GetComponent<Camera>();
        timeLeft = 0f;
    }

    void LateUpdate()
    {
        bool fast = PlayerController.instance.isSprinting || PlayerController.instance.speedBoost > 1f;
        extraFov = Mathf.Lerp(extraFov, fast ? sprintFov : 0f, 5f * Time.deltaTime);
        cam.fieldOfView += extraFov;

        if (timeLeft <= 0f) return;
        timeLeft -= Time.unscaledDeltaTime;
        transform.position += Random.insideUnitSphere * power * (timeLeft / duration);
    }
}
