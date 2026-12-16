using UnityEngine;

public class FogController : MonoBehaviour
{
    [Header("Configuración de niebla")]
    public bool fogEnabled = true;
    public Color fogColor = new Color(0.72f, 0.83f, 0.91f);
    public FogMode fogMode = FogMode.Linear;
    public float fogStart = 8f;
    public float fogEnd = 70f;

    private bool _previousFogEnabled;
    private Color _previousFogColor;
    private FogMode _previousFogMode;
    private float _previousFogStart;
    private float _previousFogEnd;
    private bool _hasPreviousSettings;

    void Awake()
    {
        _previousFogEnabled = RenderSettings.fog;
        _previousFogColor = RenderSettings.fogColor;
        _previousFogMode = RenderSettings.fogMode;
        _previousFogStart = RenderSettings.fogStartDistance;
        _previousFogEnd = RenderSettings.fogEndDistance;
        _hasPreviousSettings = true;
        ApplyFogSettings();
    }

    void OnDestroy()
    {
        if (!_hasPreviousSettings) return;

        RenderSettings.fog = _previousFogEnabled;
        RenderSettings.fogColor = _previousFogColor;
        RenderSettings.fogMode = _previousFogMode;
        RenderSettings.fogStartDistance = _previousFogStart;
        RenderSettings.fogEndDistance = _previousFogEnd;
    }

    public void ApplyFogSettings()
    {
        RenderSettings.fog = fogEnabled;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogMode = fogMode;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;
    }
}