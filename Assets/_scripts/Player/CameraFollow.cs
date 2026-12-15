using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private float _distance = 10f;
    [SerializeField] private float _smoothSpeed = 5f;
    [SerializeField] private float _mouseSensitivity = 3f;

    [Header("Temblor ambiental (continuo, sutil)")]
    [SerializeField] private VolcanoController _volcano;
    [SerializeField] private float _maxAmbientAngle = 0.8f;
    [SerializeField] private float _ambientFrequency = 1.5f;

    [Header("Temblor grande (evento puntual)")]
    [SerializeField] private float _burstDuration = 3f;
    [SerializeField] private float[] _burstAnglePerTremor = { 1.5f, 3f, 5f }; // aumenta con cada evento
    [SerializeField] private float _burstFrequency = 10f;

    private Transform _target;
    private float _yaw = 0f;
    private float _pitch = 20f;

    private Vector3 _smoothedPosition;
    private bool _initialized;

    private float _noiseSeedX;
    private float _noiseSeedZ;

    private float _burstTimer;
    private float _currentBurstDuration; // duración real del burst activo (puede variar según quién lo dispare)
    private float _currentBurstAngle;

    // --- Modo cinemático (fin de partida) ---
    private bool _cinematicMode;
    private Vector3 _cinematicPosition;
    private Transform _cinematicLookTarget;

    private void Start()
    {
        if (_volcano == null)
        {
            _volcano = FindFirstObjectByType<VolcanoController>();
        }

        if (_volcano != null)
        {
            _volcano.OnMajorTremor += HandleMajorTremor;
        }

        _noiseSeedX = Random.Range(0f, 1000f);
        _noiseSeedZ = Random.Range(0f, 1000f);
    }

    private void OnDestroy()
    {
        if (_volcano != null)
        {
            _volcano.OnMajorTremor -= HandleMajorTremor;
        }
    }

    private void HandleMajorTremor(int index)
    {
        float angle = index < _burstAnglePerTremor.Length
            ? _burstAnglePerTremor[index]
            : _burstAnglePerTremor[_burstAnglePerTremor.Length - 1];

        StartBurst(angle, _burstDuration);
    }

    // Punto de entrada genérico para cualquier golpe de cámara puntual (temblores del volcán,
    // o la explosión final) — cada uno con su propio ángulo y duración, sin pisarse.
    public void TriggerShake(float angle, float duration)
    {
        StartBurst(angle, duration);
    }

    private void StartBurst(float angle, float duration)
    {
        _burstTimer = duration;
        _currentBurstDuration = duration;
        _currentBurstAngle = angle;
    }

    public void SetTarget(Transform target)
    {
        _target = target;
    }

    // Corta el seguimiento normal del jugador y deja la cámara fija mirando hacia lookTarget,
    // desde la posición indicada. Pensado para la secuencia de fin de partida.
    public void EnterCinematicMode(Vector3 position, Transform lookTarget)
    {
        _cinematicMode = true;
        _cinematicPosition = position;
        _cinematicLookTarget = lookTarget;
    }

    private void Update()
    {
        if (!_cinematicMode && Input.GetMouseButton(1))
        {
            _yaw += Input.GetAxis("Mouse X") * _mouseSensitivity;
            _pitch -= Input.GetAxis("Mouse Y") * _mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch, -20f, 80f);
        }

        if (_burstTimer > 0f)
        {
            _burstTimer -= Time.deltaTime;
        }
    }

    private void LateUpdate()
    {
        if (_cinematicMode)
        {
            transform.position = _cinematicPosition;
            if (_cinematicLookTarget != null)
            {
                transform.LookAt(_cinematicLookTarget.position);
            }

            ApplyRotationalShake();
            return;
        }

        if (_target == null) return;

        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0);
        Vector3 desiredPosition = _target.position - (rotation * Vector3.forward * _distance);

        if (!_initialized)
        {
            _smoothedPosition = desiredPosition;
            _initialized = true;
        }
        else
        {
            _smoothedPosition = Vector3.Lerp(_smoothedPosition, desiredPosition, _smoothSpeed * Time.deltaTime);
        }

        transform.position = _smoothedPosition;
        transform.LookAt(_target.position + Vector3.up * 1.5f);

        // El shake rotacional se aplica DESPUÉS del LookAt, para que no se cancele.
        ApplyRotationalShake();
    }

    private void ApplyRotationalShake()
    {
        float burstProgress = _currentBurstDuration > 0f ? _burstTimer / _currentBurstDuration : 0f;
        float burstEase = burstProgress * burstProgress;
        float totalAngle = burstEase * _currentBurstAngle;

        if (totalAngle <= 0.001f) return;

        float t = Time.time * _burstFrequency;

        float rollPitch = (Mathf.PerlinNoise(_noiseSeedX, t) - 0.5f) * 2f * totalAngle;
        float rollRoll = (Mathf.PerlinNoise(_noiseSeedZ, t) - 0.5f) * 2f * totalAngle;

        transform.rotation *= Quaternion.Euler(rollPitch, 0f, rollRoll);
    }
}