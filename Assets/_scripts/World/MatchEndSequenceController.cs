using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class MatchEndSequenceController : MonoBehaviour
{
    [Header("Cámara cinemática")]
    [SerializeField] private Transform _cinematicCameraPoint; // ubícalo a mano en el Editor, mirando toda la isla
    [SerializeField] private Transform _islandLookTarget;     // un punto aprox. al centro de la isla

    [Header("Explosión (solo si termina por erupción)")]
    [SerializeField] private ParticleSystem _explosionParticles;
    [SerializeField] private Image _flashImage; // Image blanca full-screen, Alpha en 0 por defecto
    [SerializeField] private float _flashDuration = 0.15f;
    [SerializeField] private float _explosionShakeAngle = 8f;
    [SerializeField] private float _explosionShakeDuration = 2f;
    [SerializeField] private float _anticipationDelay = 0.3f; // pequeña pausa antes del golpe, para que se sienta

    [Header("Timing")]
    [SerializeField] private float _delayBeforeResultScreen = 3f;

    [SerializeField] private EndScreenUI _endScreenUI;

    private RoundManager _roundManager;
    private CameraFollow _cameraFollow;

    private void OnEnable()
    {
        StartCoroutine(SubscribeWhenReady());
    }

    private IEnumerator SubscribeWhenReady()
    {
        while (_roundManager == null)
        {
            _roundManager = RoundManager.Instance;
            yield return null;
        }

        _roundManager.OnMatchEnded += HandleMatchEnded;
    }

    private void OnDisable()
    {
        if (_roundManager != null)
        {
            _roundManager.OnMatchEnded -= HandleMatchEnded;
        }
    }

    private void HandleMatchEnded(MatchState result)
    {
        StartCoroutine(PlaySequence(result));
    }

    private IEnumerator PlaySequence(MatchState result)
    {
        _cameraFollow = FindFirstObjectByType<CameraFollow>();

        if (_cameraFollow != null && _cinematicCameraPoint != null)
        {
            _cameraFollow.EnterCinematicMode(_cinematicCameraPoint.position, _islandLookTarget);
        }

        if (result == MatchState.GameOverEruption)
        {
            yield return PlayExplosion();
        }

        yield return new WaitForSeconds(_delayBeforeResultScreen);

        if (_endScreenUI != null)
        {
            _endScreenUI.ShowResult(result);
        }
    }

    private IEnumerator PlayExplosion()
    {
        yield return new WaitForSeconds(_anticipationDelay);

        var volcano = FindFirstObjectByType<VolcanoController>();
        if (volcano != null) volcano.TriggerFinalBurst();

        if (_explosionParticles != null) _explosionParticles.Play(); // opcional, si armas un VFX dedicado más adelante

        if (_cameraFollow != null) _cameraFollow.TriggerShake(_explosionShakeAngle, _explosionShakeDuration);

        yield return StartCoroutine(FlashScreen());
    }

    private IEnumerator FlashScreen()
    {
        if (_flashImage == null) yield break;

        Color c = _flashImage.color;

        float t = 0f;
        while (t < _flashDuration)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(0f, 1f, t / _flashDuration);
            _flashImage.color = c;
            yield return null;
        }

        float fadeOut = _flashDuration * 2f;
        t = 0f;
        while (t < fadeOut)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(1f, 0f, t / fadeOut);
            _flashImage.color = c;
            yield return null;
        }
    }
}