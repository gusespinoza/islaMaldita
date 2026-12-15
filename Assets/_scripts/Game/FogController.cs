using UnityEngine;

public class FogController : MonoBehaviour
{
    [Header("Configuración de niebla")]
    public bool fogEnabled = true;
    public Color fogColor = new Color(0.72f, 0.83f, 0.91f);
    public FogMode fogMode = FogMode.Linear;
    public float fogStart = 8f;
    public float fogEnd = 70f;

    void Awake()
    {
        ApplyFogSettings();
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