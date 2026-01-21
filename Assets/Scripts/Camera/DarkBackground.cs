using UnityEngine;

/// <summary>
/// Sets the camera background to dark/black for atmospheric effect.
/// Attach this to your Main Camera.
/// </summary>
[RequireComponent(typeof(Camera))]
public class DarkBackground : MonoBehaviour
{
    [Header("Background Settings")]
    [Tooltip("Background color (pure black = 0,0,0)")]
    [SerializeField] private Color backgroundColor = Color.black;
    
    [Tooltip("Use solid color instead of skybox")]
    [SerializeField] private bool useSolidColor = true;
    
    [Header("Fog Settings (Optional)")]
    [Tooltip("Enable fog for extra atmosphere")]
    [SerializeField] private bool enableFog = true;
    
    [Tooltip("Fog color (should match background)")]
    [SerializeField] private Color fogColor = Color.black;
    
    [Tooltip("Fog density (0.01 = light, 0.1 = heavy)")]
    [SerializeField] private float fogDensity = 0.02f;
    
    private Camera mainCamera;
    
    void Start()
    {
        mainCamera = GetComponent<Camera>();
        ApplySettings();
    }
    
    void ApplySettings()
    {
        // Set camera background
        if (useSolidColor)
        {
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = backgroundColor;
        }
        else
        {
            mainCamera.clearFlags = CameraClearFlags.Skybox;
        }
        
        // Apply fog settings
        RenderSettings.fog = enableFog;
        if (enableFog)
        {
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = fogDensity;
        }
        
        Debug.Log($"DarkBackground: Applied dark background (Color: {backgroundColor})");
    }
    
    // Update in editor when values change
    void OnValidate()
    {
        if (Application.isPlaying && mainCamera != null)
        {
            ApplySettings();
        }
    }
}
