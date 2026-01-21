using UnityEngine;

/// <summary>
/// Manages the player's dynamic light and glow effect.
/// </summary>
public class PlayerLight : MonoBehaviour
{
    [Header("Light Settings")]
    [SerializeField] private float lightRange = 8f;
    [SerializeField] private float lightIntensity = 3f;
    [SerializeField] private Color lightColor = new Color(0.8f, 0.9f, 1f); // Soft blue-white glow
    [SerializeField] private float pulseSpeed = 1.5f;
    [SerializeField] private float pulseAmount = 0.3f;

    private Light playerLight;
    private float baseIntensity;

    private void Awake()
    {
        // Get or create Light component
        playerLight = GetComponent<Light>();
        if (playerLight == null)
        {
            playerLight = gameObject.AddComponent<Light>();
            Debug.Log("PlayerLight: Auto-created Light component");
        }
        
        // Initialize light settings
        playerLight.type = LightType.Point;
        playerLight.range = lightRange;
        playerLight.intensity = lightIntensity;
        playerLight.color = lightColor;
        playerLight.shadows = LightShadows.Soft;

        baseIntensity = lightIntensity;
        
        Debug.Log($"PlayerLight initialized: Range={lightRange}, Intensity={lightIntensity}");
    }

    private void Start()
    {
        // Register with LightingManager if it exists
        if (LightingManager.Instance != null && playerLight != null)
        {
            LightingManager.Instance.RegisterLight(playerLight);
            Debug.Log("PlayerLight: Registered with LightingManager");
        }
    }

    private void OnDestroy()
    {
        // Unregister from LightingManager if it exists
        if (LightingManager.Instance != null && playerLight != null)
        {
            LightingManager.Instance.UnregisterLight(playerLight);
        }
    }

    private void Update()
    {
        HandleLightPulse();
    }

    private void HandleLightPulse()
    {
        // Create a gentle pulse effect for atmospheric feel
        float pulse = Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        playerLight.intensity = baseIntensity + (baseIntensity * pulse);
    }

    /// <summary>
    /// Sets the light range dynamically.
    /// </summary>
    public void SetLightRange(float range)
    {
        lightRange = range;
        playerLight.range = range;
    }

    /// <summary>
    /// Sets the light intensity dynamically.
    /// </summary>
    public void SetLightIntensity(float intensity)
    {
        lightIntensity = intensity;
        baseIntensity = intensity;
        playerLight.intensity = intensity;
    }

    /// <summary>
    /// Toggles the player light on/off.
    /// </summary>
    public void ToggleLight(bool enabled)
    {
        if (playerLight != null)
        {
            playerLight.enabled = enabled;
        }
    }

    /// <summary>
    /// Gets the current light range.
    /// </summary>
    public float GetLightRange()
    {
        return playerLight.range;
    }

    private void OnDrawGizmosSelected()
    {
        // Visualize light range in editor
        Gizmos.color = new Color(lightColor.r, lightColor.g, lightColor.b, 0.3f);
        float range = playerLight != null ? playerLight.range : lightRange;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
