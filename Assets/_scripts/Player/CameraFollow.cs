using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private float _distance = 10f;
    [SerializeField] private float _smoothSpeed = 5f;
    [SerializeField] private float _mouseSensitivity = 3f;

    [Header("Colisión y encuadre")]
    [SerializeField] private float _collisionRadius = 0.3f;
    [SerializeField] private LayerMask _collisionMask = ~0;
    [SerializeField] private float _lookHeight = 1.5f;

    [Header("Sensación de movimiento")]
    [SerializeField] private float _baseFov = 60f;
    [SerializeField] private float _sprintFov = 65f;
    [SerializeField] private float _fovSmoothSpeed = 5f;
    [SerializeField] private float _landShakeDuration = 0.15f;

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
    private Camera _camera;
    private bool _sprinting;
    private float _targetLookHeight;
    private float _landShakeTimer;
    private float _landShakeAngle;
    private readonly RaycastHit[] _collisionHits = new RaycastHit[32];
    private readonly Collider[] _collisionOverlaps = new Collider[32];
    private bool _collisionBufferWarningLogged;

    private float _noiseSeedX;
    private float _noiseSeedZ;

    private float _burstTimer;
    private float _currentBurstDuration; // duración real del burst activo (puede variar según quién lo dispare)
    private float _currentBurstAngle;

    // --- Modo cinemático (fin de partida) ---
    private bool _cinematicMode;
    private Vector3 _cinematicPosition;
    private Transform _cinematicLookTarget;

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        if (_camera == null)
        {
            Debug.LogError($"{nameof(CameraFollow)} requires a Camera on the same GameObject.", this);
        }
        _targetLookHeight = _lookHeight;
    }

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
        _initialized = false;
    }

    public void SetLookHeight(float height)
    {
        _targetLookHeight = Mathf.Max(0f, height);
    }

    public void SetSprinting(bool sprinting)
    {
        _sprinting = sprinting;
    }

    public void TriggerLandShake(float intensity)
    {
        _landShakeAngle = Mathf.Max(0f, intensity);
        _landShakeTimer = Mathf.Max(0f, _landShakeDuration);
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
            _pitch = Mathf.Clamp(_pitch, -30f, 65f);
        }

        if (_burstTimer > 0f)
        {
            _burstTimer -= Time.deltaTime;
        }
        if (_landShakeTimer > 0f)
        {
            _landShakeTimer -= Time.deltaTime;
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

        float smoothFactor = 1f - Mathf.Exp(-Mathf.Max(0f, _smoothSpeed) * Time.deltaTime);
        _lookHeight = Mathf.Lerp(_lookHeight, _targetLookHeight, smoothFactor);
        Vector3 lookPosition = _target.position + Vector3.up * _lookHeight;
        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0);
        Vector3 desiredPosition = lookPosition - (rotation * Vector3.forward * _distance);
        desiredPosition = ResolveCameraCollision(lookPosition, desiredPosition);

        if (!_initialized)
        {
            _smoothedPosition = desiredPosition;
            _initialized = true;
        }
        else
        {
            _smoothedPosition = Vector3.Lerp(_smoothedPosition, desiredPosition, smoothFactor);
        }

        _smoothedPosition = ResolveCameraCollision(lookPosition, _smoothedPosition);
        transform.position = _smoothedPosition;
        if ((lookPosition - transform.position).sqrMagnitude > 0.0001f)
        {
            transform.LookAt(lookPosition);
        }

        if (_camera != null)
        {
            float fovFactor = 1f - Mathf.Exp(-Mathf.Max(0f, _fovSmoothSpeed) * Time.deltaTime);
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, _sprinting ? _sprintFov : _baseFov, fovFactor);
        }

        // El shake rotacional se aplica DESPUÉS del LookAt, para que no se cancele.
        ApplyRotationalShake();
    }

    private Vector3 ResolveCameraCollision(Vector3 origin, Vector3 desiredPosition)
    {
        Vector3 offset = desiredPosition - origin;
        float distance = offset.magnitude;
        if (distance <= 0.0001f) return desiredPosition;

        float radius = Mathf.Max(0.01f, _collisionRadius);
        int overlapCount = Physics.OverlapSphereNonAlloc(origin, radius, _collisionOverlaps,
            _collisionMask, QueryTriggerInteraction.Ignore);
        if (overlapCount == _collisionOverlaps.Length)
        {
            if (!_collisionBufferWarningLogged)
            {
                Debug.LogWarning($"{nameof(CameraFollow)} collision buffer is full; camera remains at its target.", this);
                _collisionBufferWarningLogged = true;
            }
            return origin;
        }
        for (int i = 0; i < overlapCount; i++)
        {
            Collider overlap = _collisionOverlaps[i];
            if (overlap != null && !overlap.transform.IsChildOf(_target))
            {
                return origin;
            }
        }

        int count = Physics.SphereCastNonAlloc(origin, radius,
            offset / distance, _collisionHits, distance, _collisionMask, QueryTriggerInteraction.Ignore);
        if (count == _collisionHits.Length)
        {
            if (!_collisionBufferWarningLogged)
            {
                Debug.LogWarning($"{nameof(CameraFollow)} collision buffer is full; camera remains at its target.", this);
                _collisionBufferWarningLogged = true;
            }
            return origin;
        }

        float allowedDistance = distance;
        for (int i = 0; i < count; i++)
        {
            Collider hitCollider = _collisionHits[i].collider;
            if (hitCollider != null && !hitCollider.transform.IsChildOf(_target))
            {
                allowedDistance = Mathf.Min(allowedDistance, _collisionHits[i].distance);
            }
        }
        return origin + offset / distance * allowedDistance;
    }

    private void ApplyRotationalShake()
    {
        float burstProgress = _currentBurstDuration > 0f ? _burstTimer / _currentBurstDuration : 0f;
        float burstEase = burstProgress * burstProgress;
        float landProgress = _landShakeDuration > 0f ? Mathf.Clamp01(_landShakeTimer / _landShakeDuration) : 0f;
        float totalAngle = burstEase * _currentBurstAngle + landProgress * landProgress * _landShakeAngle;
        float ambientAngle = _volcano != null ? _volcano.CurrentIntensity * _maxAmbientAngle : 0f;

        if (totalAngle <= 0.001f && ambientAngle <= 0.001f) return;

        float t = Time.time * _burstFrequency;
        float ambientTime = Time.time * _ambientFrequency;

        float rollPitch = (Mathf.PerlinNoise(_noiseSeedX, t) - 0.5f) * 2f * totalAngle
            + (Mathf.PerlinNoise(_noiseSeedX, ambientTime) - 0.5f) * 2f * ambientAngle;
        float rollRoll = (Mathf.PerlinNoise(_noiseSeedZ, t) - 0.5f) * 2f * totalAngle
            + (Mathf.PerlinNoise(_noiseSeedZ, ambientTime) - 0.5f) * 2f * ambientAngle;

        transform.rotation *= Quaternion.Euler(rollPitch, 0f, rollRoll);
    }
}