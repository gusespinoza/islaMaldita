using UnityEngine;

[ExecuteAlways]
public class VolcanoController : MonoBehaviour
{
    [Header("Fuente de intensidad")]
    [Tooltip("Actívalo para previsualizar en Edit Mode o iterar valores rápido sin correr una partida real. Desactivado, usa el timer real del RoundManager.")]
    [SerializeField, Range(0f, 1f)] private float _testIntensity = 0f;
    [SerializeField] private bool _useTestIntensity = true; // dejar en true mientras se itera VFX; pasar a false para probar con el timer real

    [Header("Humo")]
    [SerializeField] private ParticleSystem _smokeParticles;
    [SerializeField] private float _minEmissionRate = 20f;
    [SerializeField] private float _maxEmissionRate = 150f;
    [SerializeField] private float _minSmokeSizeMin = 1f;
    [SerializeField] private float _minSmokeSizeMax = 3f;
    [SerializeField] private float _maxSmokeSizeMin = 3f;
    [SerializeField] private float _maxSmokeSizeMax = 9f;
    [SerializeField] private float _minSmokeSpeed = 1f;
    [SerializeField] private float _maxSmokeSpeed = 3f;

    [Header("Escupir lava/rocas")]
    [SerializeField] private ParticleSystem _lavaSpitParticles;
    [SerializeField, Range(0f, 1f)] private float _spitThreshold = 0.7f;
    [SerializeField] private float _maxSpitRate = 10f;

    [Header("Nube persistente")]
    [SerializeField] private ParticleSystem _smokeCloudParticles;
    [SerializeField] private float _minCloudEmissionRate = 0.1f;
    [SerializeField] private float _maxCloudEmissionRate = 3f;

    [Header("Temblores grandes (eventos puntuales)")]
    [SerializeField] private float[] _tremorThresholds = { 0.33f, 0.66f, 0.95f };

    [Header("Golpe de temblor (lava)")]
    [SerializeField] private int _tremorBurstCount = 25;
    [SerializeField] private float _tremorSpitBoostDuration = 4f;
    [SerializeField] private float _tremorSpitRateMultiplier = 3f;

    [Header("Golpe final (erupción / fin de partida)")]
    [SerializeField] private int _finalBurstCount = 150;
    [SerializeField] private float _finalBurstSpitBoostDuration = 6f;

    public event System.Action<int> OnMajorTremor; // 0, 1, 2 = primer, segundo, tercer temblor

    private int _nextTremorIndex = 0;

    public float CurrentIntensity { get; private set; }
    private float _tremorSpitTimer;

    [ContextMenu("Reset Tremors (testing)")]
    private void ResetTremors() => _nextTremorIndex = 0;

    private void UpdateSmokeCloud(float intensity)
    {
        if (_smokeCloudParticles == null) return;

        var emission = _smokeCloudParticles.emission;
        emission.rateOverTime = Mathf.Lerp(_minCloudEmissionRate, _maxCloudEmissionRate, intensity);
    }

    private void Update()
    {
        CurrentIntensity = _useTestIntensity ? _testIntensity : GetIntensityFromGameSystem();

        UpdateSmoke(CurrentIntensity);
        UpdateLavaSpit(CurrentIntensity);
        UpdateSmokeCloud(CurrentIntensity);
        CheckMajorTremors();
    }

    private void CheckMajorTremors()
    {
        if (!Application.isPlaying) return; // los temblores solo cuentan en gameplay real, no en preview de Edit Mode

        if (_nextTremorIndex >= _tremorThresholds.Length) return;

        if (CurrentIntensity >= _tremorThresholds[_nextTremorIndex])
        {
            OnMajorTremor?.Invoke(_nextTremorIndex);
            TriggerLavaTremorBurst();
            _nextTremorIndex++;
        }
    }

    private void TriggerLavaTremorBurst()
    {
        if (_lavaSpitParticles == null) return;

        _lavaSpitParticles.Emit(_tremorBurstCount);
        _tremorSpitTimer = _tremorSpitBoostDuration;
    }

    // Llamar desde MatchEndSequenceController en el momento del estallido final —
    // mismo sistema que los temblores normales, pero mucho más intenso y sostenido.
    public void TriggerFinalBurst()
    {
        if (_lavaSpitParticles == null) return;

        _lavaSpitParticles.Emit(_finalBurstCount);
        _tremorSpitTimer = _finalBurstSpitBoostDuration;
    }

    private float GetIntensityFromGameSystem()
    {
        // Fuente real: el timer de erupción vive en RoundManager (Networked),
        // así que todos los clientes ven el mismo valor sin que este script
        // tenga que sincronizar nada por su cuenta.
        if (!Application.isPlaying) return 0f;

        var round = RoundManager.Instance;
        if (round == null) return 0f; // aún no spawneó (ej. en el menú, o un frame antes del spawn)
        if (round.EruptionTotalDuration <= 0f) return 0f; // evita división por cero si no se configuró aún

        return Mathf.Clamp01(1f - (round.EruptionTimeRemaining / round.EruptionTotalDuration));
    }

    private void UpdateSmoke(float intensity)
    {
        if (_smokeParticles == null) return;

        var emission = _smokeParticles.emission;
        emission.rateOverTime = Mathf.Lerp(_minEmissionRate, _maxEmissionRate, intensity);

        var main = _smokeParticles.main;

        float sizeLow = Mathf.Lerp(_minSmokeSizeMin, _maxSmokeSizeMin, intensity);
        float sizeHigh = Mathf.Lerp(_minSmokeSizeMax, _maxSmokeSizeMax, intensity);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeLow, sizeHigh);

        main.startSpeed = Mathf.Lerp(_minSmokeSpeed, _maxSmokeSpeed, intensity);
    }

    private void UpdateLavaSpit(float intensity)
    {
        if (_lavaSpitParticles == null) return;

        var emission = _lavaSpitParticles.emission;

        if (_tremorSpitTimer > 0f)
        {
            _tremorSpitTimer -= Time.deltaTime;
        }

        if (intensity < _spitThreshold && _tremorSpitTimer <= 0f)
        {
            emission.rateOverTime = 0f;
            return;
        }

        float spitProgress = Mathf.InverseLerp(_spitThreshold, 1f, intensity);
        float baseRate = Mathf.Lerp(0f, _maxSpitRate, spitProgress);

        float boostProgress = _tremorSpitBoostDuration > 0f ? _tremorSpitTimer / _tremorSpitBoostDuration : 0f;
        float boostEase = boostProgress * boostProgress; // golpe fuerte al inicio, decae rápido
        float boostedRate = baseRate * Mathf.Lerp(1f, _tremorSpitRateMultiplier, boostEase);

        emission.rateOverTime = boostedRate;
    }
}