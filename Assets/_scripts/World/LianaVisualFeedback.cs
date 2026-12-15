using UnityEngine;

public class LianaVisualFeedback : MonoBehaviour
{
    [SerializeField] private FusionDemo.ResourceNode _resourceNode;
    [SerializeField] private GameObject[] _vines;
    [SerializeField] private GameObject _treeVisual;
    [SerializeField] private float _shakeAmount = 10f;
    [SerializeField] private float _shakeDuration = 0.3f;

    private int _lastKnownHits = -1;
    private float _shakeTimer;
    private Quaternion _baseRotation;
    private bool _baseRotationCaptured;

    private void Update()
    {
        if (!_baseRotationCaptured && _treeVisual != null)
        {
            _baseRotation = _treeVisual.transform.localRotation;
            _baseRotationCaptured = true;
        }

        if (_lastKnownHits == -1)
        {
            _lastKnownHits = _resourceNode.HitsRemaining;
            UpdateVines();
        }
        else if (_resourceNode.HitsRemaining != _lastKnownHits)
        {
            _shakeTimer = _shakeDuration;
            _lastKnownHits = _resourceNode.HitsRemaining;
            UpdateVines();
        }

        if (_treeVisual == null) return;

        float shakeOffset = 0f;
        if (_shakeTimer > 0f)
        {
            _shakeTimer -= Time.deltaTime;
            float t = _shakeTimer / _shakeDuration;
            shakeOffset = Mathf.Sin(Time.time * 35f) * _shakeAmount * t;
        }

        _treeVisual.transform.localRotation = _baseRotation * Quaternion.Euler(0, 0, shakeOffset);
    }

    private void UpdateVines()
    {
        int hitsTaken = _resourceNode.HitsToDeplete - _resourceNode.HitsRemaining;
        int vinesToRemove = hitsTaken * 2;

        for (int i = 0; i < _vines.Length; i++)
        {
            _vines[i].SetActive(i >= vinesToRemove);
        }
    }
}