using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages global darkness, visibility masking, and light-based reveal system.
/// Controls which objects are visible based on light exposure and handles progressive darkness intensity.
/// </summary>
public class LightingManager : MonoBehaviour
{
    #region Singleton
    private static LightingManager instance;
    private static bool isQuitting = false;
    private static bool isDestroying = false;
    
    public static LightingManager Instance
    {
        get
        {
            // Don't create new instances during application quit or scene unload
            if (isQuitting || isDestroying)
            {
                return null;
            }
            
            if (instance == null)
            {
                instance = FindAnyObjectByType<LightingManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("LightingManager");
                    instance = go.AddComponent<LightingManager>();
                    Debug.Log("LightingManager: Created singleton instance");
                }
            }
            return instance;
        }
    }
    #endregion

    [Header("Darkness Settings")]
    [SerializeField] private float baseAmbientIntensity = 0.1f;
    [SerializeField] private Color darknessColor = new Color(0.05f, 0.05f, 0.1f);
    [SerializeField] private float darknessMultiplier = 1f;
    [SerializeField] [Range(0f, 1f)] private float currentDarknessLevel = 0.8f;

    [Header("Visibility Settings")]
    [SerializeField] private float visibilityCheckInterval = 0.1f; // Check frequently for responsive reveal
    [SerializeField] private float lightExposureThreshold = 0.3f; // Lower = easier to reveal
    [SerializeField] private float hysteresis = 0.2f; // Buffer zone to prevent flickering on hide
    [SerializeField] private bool enableOcclusionChecking = false; // Disable by default - causes flickering
    [SerializeField] private LayerMask visibilityRaycastMask = ~0;

    [Header("Progressive Difficulty")]
    [SerializeField] private float darknessIncreasePerLevel = 0.05f;
    [SerializeField] private float maxDarknessLevel = 0.95f;
    [SerializeField] private int currentLevel = 1;

    [Header("Debug")]
    [SerializeField] private bool showDebugGizmos = false;
    [SerializeField] private bool logVisibilityChanges = false;

    // Tracking systems
    private List<Light> sceneLights = new List<Light>();
    private List<ILightRevealed> revealableObjects = new List<ILightRevealed>();
    private Dictionary<ILightRevealed, bool> objectVisibilityStates = new Dictionary<ILightRevealed, bool>();
    private Dictionary<ILightRevealed, float> smoothedIntensities = new Dictionary<ILightRevealed, float>();
    private float nextVisibilityCheck = 0f;
    private const float intensityIncreaseSpeed = 20f; // Fast reveal (instant feel)
    private const float intensityDecreaseSpeed = 2f; // Slow hide (prevents flicker)

    // Ambient light backup
    private Color originalAmbientColor;
    private float originalAmbientIntensity;

    #region Unity Lifecycle

    private void Awake()
    {
        // Singleton enforcement
        if (instance != null && instance != this)
        {
            Debug.LogWarning("LightingManager: Multiple instances detected. Destroying duplicate.");
            Destroy(gameObject);
            return;
        }
        instance = this;

        InitializeLightingSystem();
    }

    private void Start()
    {
        RefreshSceneLights();
        ApplyDarknessSettings();
    }

    private void Update()
    {
        // Periodic visibility checks for performance
        if (Time.time >= nextVisibilityCheck)
        {
            UpdateObjectVisibility();
            nextVisibilityCheck = Time.time + visibilityCheckInterval;
        }
    }

    private void OnDestroy()
    {
        // Mark that we're destroying to prevent recreation
        isDestroying = true;
        
        // Restore original ambient lighting
        RestoreAmbientLighting();
        
        // Clear singleton instance if this is the active instance
        if (instance == this)
        {
            instance = null;
        }
    }

    private void OnApplicationQuit()
    {
        // Prevent creating new instances during shutdown
        isQuitting = true;
        isDestroying = true;
    }
    
    private void OnEnable()
    {
        // Reset destroying flag when scene loads
        isDestroying = false;
    }

    #endregion

    #region Initialization

    private void InitializeLightingSystem()
    {
        // Store original ambient settings
        originalAmbientColor = RenderSettings.ambientLight;
        originalAmbientIntensity = RenderSettings.ambientIntensity;

        Debug.Log($"LightingManager: Initialized with darkness level {currentDarknessLevel:F2}");
    }

    #endregion

    #region Light Management

    /// <summary>
    /// Refreshes the list of all lights in the scene.
    /// Call this when lights are added or removed dynamically.
    /// </summary>
    public void RefreshSceneLights()
    {
        sceneLights.Clear();
        Light[] allLights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        sceneLights.AddRange(allLights);
        
        Debug.Log($"LightingManager: Found {sceneLights.Count} lights in scene");
    }

    /// <summary>
    /// Registers a light with the lighting manager.
    /// </summary>
    public void RegisterLight(Light light)
    {
        if (light != null && !sceneLights.Contains(light))
        {
            sceneLights.Add(light);
            if (logVisibilityChanges)
                Debug.Log($"LightingManager: Registered light '{light.gameObject.name}'");
        }
    }

    /// <summary>
    /// Unregisters a light from the lighting manager.
    /// </summary>
    public void UnregisterLight(Light light)
    {
        if (light != null && sceneLights.Contains(light))
        {
            sceneLights.Remove(light);
            if (logVisibilityChanges)
                Debug.Log($"LightingManager: Unregistered light '{light.gameObject.name}'");
        }
    }

    #endregion

    #region Revealable Object Management

    /// <summary>
    /// Registers an object that should be revealed/hidden by light.
    /// </summary>
    public void RegisterRevealableObject(ILightRevealed revealable)
    {
        if (revealable != null && !revealableObjects.Contains(revealable))
        {
            revealableObjects.Add(revealable);
            objectVisibilityStates[revealable] = false;
            
            if (logVisibilityChanges)
                Debug.Log($"LightingManager: Registered revealable object");
        }
    }

    /// <summary>
    /// Unregisters a revealable object.
    /// </summary>
    public void UnregisterRevealableObject(ILightRevealed revealable)
    {
        if (revealable != null && revealableObjects.Contains(revealable))
        {
            revealableObjects.Remove(revealable);
            objectVisibilityStates.Remove(revealable);
            smoothedIntensities.Remove(revealable);
            
            if (logVisibilityChanges)
                Debug.Log($"LightingManager: Unregistered revealable object");
        }
    }

    #endregion

    #region Visibility System

    /// <summary>
    /// Updates visibility for all registered revealable objects.
    /// Uses hysteresis and intensity smoothing to prevent flickering.
    /// </summary>
    private void UpdateObjectVisibility()
    {
        float deltaTime = Time.deltaTime;
        
        foreach (var revealable in revealableObjects)
        {
            if (revealable == null) continue;

            Vector3 position = revealable.GetPosition();
            bool wasVisible = objectVisibilityStates.ContainsKey(revealable) && objectVisibilityStates[revealable];
            
            // Get raw intensity and smooth it over time
            float rawIntensity = GetLightIntensityAtPosition(position);
            
            if (!smoothedIntensities.ContainsKey(revealable))
            {
                smoothedIntensities[revealable] = rawIntensity;
            }
            
            // Use different speeds for increase vs decrease (fast reveal, slow hide)
            float currentSmoothed = smoothedIntensities[revealable];
            float smoothSpeed = (rawIntensity > currentSmoothed) 
                ? intensityIncreaseSpeed  // FAST when getting brighter (instant reveal)
                : intensityDecreaseSpeed; // SLOW when getting darker (prevent flicker)
            
            float smoothedIntensity = Mathf.Lerp(
                currentSmoothed, 
                rawIntensity, 
                smoothSpeed * deltaTime
            );
            smoothedIntensities[revealable] = smoothedIntensity;
            
            // Use hysteresis: different thresholds for revealing vs hiding
            float threshold = wasVisible 
                ? lightExposureThreshold - hysteresis  // Lower threshold to hide (needs to get darker)
                : lightExposureThreshold + hysteresis;  // Higher threshold to reveal (needs to get brighter)
            
            bool isVisible = smoothedIntensity >= threshold;

            // Only update if visibility state changed
            if (wasVisible != isVisible)
            {
                objectVisibilityStates[revealable] = isVisible;
                
                if (isVisible)
                {
                    revealable.OnRevealed();
                }
                else
                {
                    revealable.OnHidden();
                }

                if (logVisibilityChanges)
                    Debug.Log($"LightingManager: Object visibility changed to {isVisible} (smoothed: {smoothedIntensity:F3}, raw: {rawIntensity:F3}, threshold: {threshold:F3})");
            }
        }
    }

    /// <summary>
    /// Checks if a position is sufficiently lit by any light source.
    /// </summary>
    public bool IsPositionLit(Vector3 position, float threshold = -1f)
    {
        if (threshold < 0f)
            threshold = lightExposureThreshold;

        float totalLightIntensity = GetLightIntensityAtPosition(position);
        return totalLightIntensity >= threshold;
    }

    /// <summary>
    /// Calculates the total light intensity at a given position.
    /// Returns a value from 0 (completely dark) to 1+ (fully lit).
    /// </summary>
    public float GetLightIntensityAtPosition(Vector3 position)
    {
        float totalIntensity = 0f;

        foreach (Light light in sceneLights)
        {
            if (light == null || !light.enabled) continue;

            // Calculate contribution based on light type
            float contribution = 0f;

            switch (light.type)
            {
                case LightType.Point:
                    contribution = CalculatePointLightContribution(light, position);
                    break;
                case LightType.Spot:
                    contribution = CalculateSpotLightContribution(light, position);
                    break;
                case LightType.Directional:
                    contribution = light.intensity * 0.1f; // Directional lights affect everything
                    break;
            }

            totalIntensity += contribution;
        }

        // Normalize intensity (typically 0-1 range, but can exceed 1 if multiple bright lights)
        return Mathf.Clamp01(totalIntensity / 3f); // Divide by 3 to normalize typical light intensity
    }

    private float CalculatePointLightContribution(Light light, Vector3 position)
    {
        float distance = Vector3.Distance(light.transform.position, position);
        
        // If outside range, no contribution
        if (distance > light.range)
            return 0f;

        // Check for occlusion only if enabled (disabled by default to prevent flickering)
        if (enableOcclusionChecking && CheckLightOcclusion(light.transform.position, position))
            return 0f;

        // Calculate falloff with smoother curve to reduce flickering
        float normalizedDistance = distance / light.range;
        float falloff = 1f - normalizedDistance;
        falloff = Mathf.SmoothStep(0f, 1f, falloff); // Smoother than square falloff

        return light.intensity * falloff;
    }

    private float CalculateSpotLightContribution(Light light, Vector3 position)
    {
        Vector3 directionToPoint = (position - light.transform.position).normalized;
        float distance = Vector3.Distance(light.transform.position, position);

        // Outside range check
        if (distance > light.range)
            return 0f;

        // Check if within spotlight cone
        float angle = Vector3.Angle(light.transform.forward, directionToPoint);
        if (angle > light.spotAngle * 0.5f)
            return 0f;

        // Check for occlusion only if enabled
        if (enableOcclusionChecking && CheckLightOcclusion(light.transform.position, position))
            return 0f;

        // Calculate falloff with smoother curves
        float normalizedDistance = distance / light.range;
        float distanceFalloff = Mathf.SmoothStep(0f, 1f, 1f - normalizedDistance);

        float normalizedAngle = angle / (light.spotAngle * 0.5f);
        float angleFalloff = Mathf.SmoothStep(0f, 1f, 1f - normalizedAngle);

        return light.intensity * distanceFalloff * angleFalloff;
    }

    private bool CheckLightOcclusion(Vector3 lightPosition, Vector3 targetPosition)
    {
        // Optional occlusion check - can be disabled for performance
        Vector3 direction = targetPosition - lightPosition;
        float distance = direction.magnitude;

        // Raycast to check for obstacles
        if (Physics.Raycast(lightPosition, direction.normalized, out RaycastHit hit, distance, visibilityRaycastMask))
        {
            // Hit something before reaching target
            return hit.point != targetPosition;
        }

        return false; // No occlusion
    }

    #endregion

    #region Darkness Control

    /// <summary>
    /// Applies the current darkness settings to the scene.
    /// </summary>
    public void ApplyDarknessSettings()
    {
        float adjustedIntensity = baseAmbientIntensity * (1f - currentDarknessLevel) * darknessMultiplier;
        
        RenderSettings.ambientLight = Color.Lerp(darknessColor, Color.white, adjustedIntensity);
        RenderSettings.ambientIntensity = adjustedIntensity;

        Debug.Log($"LightingManager: Applied darkness level {currentDarknessLevel:F2}, ambient intensity {adjustedIntensity:F2}");
    }

    /// <summary>
    /// Sets the current darkness level (0 = bright, 1 = completely dark).
    /// </summary>
    public void SetDarknessLevel(float level)
    {
        currentDarknessLevel = Mathf.Clamp01(level);
        ApplyDarknessSettings();
    }

    /// <summary>
    /// Increases darkness for the next level.
    /// </summary>
    public void ProgressToNextLevel()
    {
        currentLevel++;
        float newDarknessLevel = currentDarknessLevel + darknessIncreasePerLevel;
        SetDarknessLevel(Mathf.Min(newDarknessLevel, maxDarknessLevel));
        
        Debug.Log($"LightingManager: Progressed to level {currentLevel}, darkness {currentDarknessLevel:F2}");
    }

    /// <summary>
    /// Resets darkness to initial level.
    /// </summary>
    public void ResetDarkness()
    {
        currentLevel = 1;
        currentDarknessLevel = 0.8f;
        ApplyDarknessSettings();
    }

    /// <summary>
    /// Restores original ambient lighting settings.
    /// </summary>
    private void RestoreAmbientLighting()
    {
        RenderSettings.ambientLight = originalAmbientColor;
        RenderSettings.ambientIntensity = originalAmbientIntensity;
    }

    #endregion

    #region Public Utilities

    /// <summary>
    /// Gets the current darkness level (0-1).
    /// </summary>
    public float GetDarknessLevel()
    {
        return currentDarknessLevel;
    }

    /// <summary>
    /// Gets the current level number.
    /// </summary>
    public int GetCurrentLevel()
    {
        return currentLevel;
    }

    /// <summary>
    /// Gets all active lights in the scene.
    /// </summary>
    public List<Light> GetSceneLights()
    {
        return new List<Light>(sceneLights);
    }

    /// <summary>
    /// Forces an immediate visibility update for all objects.
    /// </summary>
    public void ForceVisibilityUpdate()
    {
        UpdateObjectVisibility();
    }

    #endregion

    #region Debug Visualization

    private void OnDrawGizmos()
    {
        if (!showDebugGizmos) return;

        // Draw light ranges
        Gizmos.color = Color.yellow;
        foreach (Light light in sceneLights)
        {
            if (light == null || !light.enabled) continue;

            if (light.type == LightType.Point)
            {
                Gizmos.DrawWireSphere(light.transform.position, light.range);
            }
        }

        // Draw revealable object positions
        Gizmos.color = Color.cyan;
        foreach (var revealable in revealableObjects)
        {
            if (revealable == null) continue;
            
            Vector3 pos = revealable.GetPosition();
            bool isLit = IsPositionLit(pos);
            Gizmos.color = isLit ? Color.green : Color.red;
            Gizmos.DrawWireSphere(pos, 0.5f);
        }
    }

    #endregion
}

/// <summary>
/// Interface for objects that can be revealed or hidden by light.
/// Implement this interface on objects that should respond to lighting changes.
/// </summary>
public interface ILightRevealed
{
    /// <summary>
    /// Returns the world position of the object to check for light exposure.
    /// </summary>
    Vector3 GetPosition();

    /// <summary>
    /// Called when the object becomes visible due to light exposure.
    /// </summary>
    void OnRevealed();

    /// <summary>
    /// Called when the object becomes hidden in darkness.
    /// </summary>
    void OnHidden();
}
