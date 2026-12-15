using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Pon este script directo en el mismo GameObject que tiene el componente Button.
// Funciona solo, sin configurar nada más — usa los eventos de puntero que ya
// procesa el EventSystem que ya tienes en la escena.
[RequireComponent(typeof(RectTransform))]
public class UIButtonHoverAnimation : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Hover")]
    [SerializeField] private float _hoverScale = 1.08f;
    [SerializeField] private float _hoverDuration = 0.12f;

    [Header("Click")]
    [SerializeField] private float _clickScale = 0.94f;
    [SerializeField] private float _clickDuration = 0.06f;

    [Header("Color (opcional, deja vacío para no usarlo)")]
    [SerializeField] private Image _targetImage; // si lo asignas, se aclara un poco al pasar el mouse
    [SerializeField, Range(0f, 1f)] private float _hoverBrighten = 0.15f;

    private RectTransform _rect;
    private Vector3 _baseScale;
    private Color _baseColor;
    private bool _isHovering;
    private Coroutine _scaleRoutine;

    private void Awake()
    {
        _rect = GetComponent<RectTransform>();
        _baseScale = _rect.localScale;

        if (_targetImage != null)
        {
            _baseColor = _targetImage.color;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovering = true;
        AnimateTo(_baseScale * _hoverScale, _hoverDuration);

        if (_targetImage != null)
        {
            _targetImage.color = Color.Lerp(_baseColor, Color.white, _hoverBrighten);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovering = false;
        AnimateTo(_baseScale, _hoverDuration);

        if (_targetImage != null)
        {
            _targetImage.color = _baseColor;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        AnimateTo(_baseScale * _clickScale, _clickDuration);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        // Vuelve a hover si el mouse sigue encima, o al tamaño normal si ya se fue.
        AnimateTo(_isHovering ? _baseScale * _hoverScale : _baseScale, _clickDuration);
    }

    private void AnimateTo(Vector3 targetScale, float duration)
    {
        if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
        _scaleRoutine = StartCoroutine(ScaleRoutine(targetScale, duration));
    }

    private IEnumerator ScaleRoutine(Vector3 targetScale, float duration)
    {
        Vector3 startScale = _rect.localScale;
        float t = 0f;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime; // unscaled: sigue andando aunque el menú pause el timeScale
            float eased = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / duration), 3f);
            _rect.localScale = Vector3.Lerp(startScale, targetScale, eased);
            yield return null;
        }

        _rect.localScale = targetScale;
    }
}