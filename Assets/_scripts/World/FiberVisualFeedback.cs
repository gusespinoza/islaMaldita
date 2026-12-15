using UnityEngine;

public class FiberVisualFeedback : MonoBehaviour
{
    [SerializeField] private FusionDemo.ResourceNode _resourceNode;
    [SerializeField] private GameObject _leaves;
    [SerializeField] private GameObject _base;
    [SerializeField] private float _leavesShakeAmount = 25f;
    [SerializeField] private float _baseShakeAmount = 5f;
    [SerializeField] private float _shakeDuration = 0.4f;

    private int _lastKnownHits = -1;
    private float _shakeTimer;
    private Quaternion _leavesBaseRotation;
    private Quaternion _baseBaseRotation;
    private bool _rotationsCaptured;

    private void Update()
    {
        if (_resourceNode == null || _resourceNode.Object == null || !_resourceNode.Object.IsValid) return;

        if (!_rotationsCaptured)
        {
            _leavesBaseRotation = _leaves.transform.localRotation;
            if (_base != null) _baseBaseRotation = _base.transform.localRotation;
            _rotationsCaptured = true;
        }

        if (_lastKnownHits == -1)
        {
            _lastKnownHits = _resourceNode.HitsRemaining;
        }
        else if (_resourceNode.HitsRemaining != _lastKnownHits)
        {
            _shakeTimer = _shakeDuration;
            _lastKnownHits = _resourceNode.HitsRemaining;
        }

        bool depleted = _resourceNode.IsDepleted;
        _leaves.SetActive(!depleted);
        if (depleted) return;

        float t = 0f;
        if (_shakeTimer > 0f)
        {
            _shakeTimer -= Time.deltaTime;
            t = _shakeTimer / _shakeDuration;
        }

        float leavesShake = Mathf.Sin(Time.time * 35f) * _leavesShakeAmount * t;
        _leaves.transform.localRotation = _leavesBaseRotation * Quaternion.Euler(0, 0, leavesShake);

        if (_base != null)
        {
            float baseShake = Mathf.Sin(Time.time * 35f) * _baseShakeAmount * t;
            _base.transform.localRotation = _baseBaseRotation * Quaternion.Euler(0, 0, baseShake);
        }
    }
}