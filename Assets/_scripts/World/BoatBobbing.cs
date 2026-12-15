using UnityEngine;

public class BoatBobbing : MonoBehaviour
{
    [SerializeField] float bobSpeed = 1.2f;
    [SerializeField] float bobAmount = 0.15f;
    [SerializeField] float tiltSpeed = 0.8f;
    [SerializeField] float tiltAmount = 2f;

    Vector3 basePos;

    void Start() => basePos = transform.localPosition;

    void Update()
    {
        float y = Mathf.Sin(Time.time * bobSpeed) * bobAmount;
        transform.localPosition = basePos + Vector3.up * y;

        float tiltX = Mathf.Sin(Time.time * tiltSpeed * 0.8f) * tiltAmount;
        float tiltZ = Mathf.Cos(Time.time * tiltSpeed) * tiltAmount * 0.6f;
        transform.localRotation = Quaternion.Euler(tiltX, 0f, tiltZ);
    }
}