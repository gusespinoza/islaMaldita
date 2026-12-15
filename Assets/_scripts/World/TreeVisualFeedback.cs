using UnityEngine;

public class TreeVisualFeedback : MonoBehaviour
{
    [SerializeField] private FusionDemo.ResourceNode _resourceNode;
    [SerializeField] private GameObject _fullTree;
    [SerializeField] private GameObject _stump;
    [SerializeField] private float _shakeAmountHand = 30f;
    [SerializeField] private float _shakeAmountAxe = 25f;
    [SerializeField] private float _shakeDuration = 2f;
    [SerializeField] private float _leanPerHit = 8f;

    private int _lastKnownHits = -1;
    private float _shakeTimer;
    private Quaternion _baseRotation;
    private bool _baseRotationCaptured;

    private void Update()
    {
        if (_resourceNode == null || _resourceNode.Object == null || !_resourceNode.Object.IsValid) return;
        
        if (!_baseRotationCaptured)
        {
            _baseRotation = _fullTree.transform.localRotation;
            _baseRotationCaptured = true;
        }

        if (_lastKnownHits == -1)
        {
            _lastKnownHits = _resourceNode.HitsRemaining;
        }

        if (_resourceNode.HitsRemaining < _lastKnownHits)
        {
            _shakeTimer = _shakeDuration;
            Debug.Log("Shake activado por golpe.");
            _lastKnownHits = _resourceNode.HitsRemaining;
        }

        bool depleted = _resourceNode.IsDepleted;
        _fullTree.SetActive(!depleted);
        _stump.SetActive(depleted);
        if (depleted) return;

        int hitsTaken = _resourceNode.HitsToDeplete - _resourceNode.HitsRemaining;
        float targetLean = hitsTaken * _leanPerHit;

        float shakeOffset = 0f;
        if (_shakeTimer > 0f)
        {
            _shakeTimer -= Time.deltaTime;
            float amount = _resourceNode.LastHitWasBonus ? _shakeAmountAxe : _shakeAmountHand;
            float t = _shakeTimer / _shakeDuration;
            //shakeOffset = Mathf.Sin(Time.time * 10f) * amount * t;
            shakeOffset = Mathf.Sin(Time.time * 35f) * amount * t;
        }

        Quaternion leanRotation = _baseRotation * Quaternion.Euler(0, 0, targetLean);
        Quaternion shakeRotation = Quaternion.Euler(0, 0, shakeOffset);
        _fullTree.transform.localRotation = leanRotation * shakeRotation;
    }
}