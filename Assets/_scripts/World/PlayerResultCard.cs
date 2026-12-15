using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class PlayerResultCard : MonoBehaviour
{
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _statusText;
    [SerializeField] private Image _borderImage; // el fondo del "cuadro con borde", mismo patrón que los slots de inventario

    [SerializeField] private Color _normalBorderColor = Color.gray;
    [SerializeField] private Color _traitorBorderColor = new Color(0.8f, 0.15f, 0.15f);
    [SerializeField] private Color _aliveColor = new Color(0.4f, 0.9f, 0.5f);
    [SerializeField] private Color _eliminatedColor = new Color(0.6f, 0.6f, 0.6f);

    [Header("Animación de aparición")]
    [SerializeField] private float _appearDuration = 0.35f;
    [SerializeField] private float _startScale = 0.7f;

    private CanvasGroup _canvasGroup;
    private RectTransform _rectTransform;

    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
        _rectTransform = GetComponent<RectTransform>();
    }

    public void Setup(string playerName, bool isTraitor, bool isEliminated)
    {
        if (_nameText != null) _nameText.SetText(playerName);

        if (_statusText != null)
        {
            _statusText.SetText(isEliminated ? "Eliminado" : "Sobrevivió");
            _statusText.color = isEliminated ? _eliminatedColor : _aliveColor;
        }

        if (_borderImage != null)
        {
            _borderImage.color = isTraitor ? _traitorBorderColor : _normalBorderColor;
        }
    }

    // delaySeconds permite escalonar la aparición entre varias tarjetas (llamado desde EndScreenUI).
    public void PlayAppearAnimation(float delaySeconds)
    {
        _canvasGroup.alpha = 0f;
        _rectTransform.localScale = Vector3.one * _startScale;
        StartCoroutine(AppearRoutine(delaySeconds));
    }

    private IEnumerator AppearRoutine(float delaySeconds)
    {
        yield return new WaitForSeconds(delaySeconds);

        float t = 0f;
        while (t < _appearDuration)
        {
            t += Time.deltaTime;
            float progress = t / _appearDuration;
            float eased = 1f - Mathf.Pow(1f - progress, 3f); // ease-out cúbico: rápido al inicio, suave al final

            _canvasGroup.alpha = eased;
            _rectTransform.localScale = Vector3.one * Mathf.Lerp(_startScale, 1f, eased);

            yield return null;
        }

        _canvasGroup.alpha = 1f;
        _rectTransform.localScale = Vector3.one;
    }
}