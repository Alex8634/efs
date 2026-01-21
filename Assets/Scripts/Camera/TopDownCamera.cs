using UnityEngine;

/// <summary>
/// Top-down camera controller that smoothly follows the player
/// Camera maintains fixed rotation and only follows on horizontal plane (X and Z)
/// </summary>
public class TopDownCamera : MonoBehaviour
{
    [Header("Target Settings")]
    [Tooltip("The player transform to follow")]
    [SerializeField] private Transform target;
    
    [Header("Camera Position")]
    [Tooltip("Height of the camera above the ground")]
    [SerializeField] private float height = 15f;
    
    [Tooltip("Horizontal offset from target (X and Z only)")]
    [SerializeField] private Vector2 offset = Vector2.zero;
    
    [Header("Follow Settings")]
    [Tooltip("How quickly camera follows target (higher = snappier)")]
    [SerializeField] private float followSpeed = 10f;
    
    [Tooltip("Enable smooth damping instead of lerp for more natural movement")]
    [SerializeField] private bool useSmoothDamp = true;
    
    [Tooltip("Smooth damp time (lower = faster response)")]
    [SerializeField] private float smoothTime = 0.2f;
    
    [Header("Camera Shake")]
    [Tooltip("Enable camera shake effects")]
    [SerializeField] private bool enableShake = true;
    
    [Tooltip("Current shake intensity")]
    private float shakeIntensity = 0f;
    
    [Tooltip("How quickly shake decays")]
    [SerializeField] private float shakeDecay = 5f;
    
    // Private variables
    private Vector3 velocity = Vector3.zero;
    private Vector3 shakeOffset = Vector3.zero;
    private Vector3 desiredPosition;
    private Quaternion initialRotation;
    
    void Start()
    {
        // Store initial rotation - camera will never rotate from this
        initialRotation = transform.rotation;
        
        // Auto-find player if not assigned
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
                Debug.Log("TopDownCamera: Auto-found player with tag 'Player'");
            }
            else
            {
                // Try to find PlayerController component
                PlayerController playerController = FindFirstObjectByType<PlayerController>();
                if (playerController != null)
                {
                    target = playerController.transform;
                    Debug.Log("TopDownCamera: Auto-found player via PlayerController component");
                }
                else
                {
                    Debug.LogWarning("TopDownCamera: No target assigned and couldn't find player!");
                }
            }
        }
        
        // Initialize camera position
        if (target != null)
        {
            UpdateDesiredPosition();
            transform.position = desiredPosition;
        }
    }
    
    void LateUpdate()
    {
        if (target == null) return;
        
        // Update desired position based on target
        UpdateDesiredPosition();
        
        // Move camera smoothly (only on horizontal plane)
        if (useSmoothDamp)
        {
            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, desiredPosition, followSpeed * Time.deltaTime);
        }
        
        // Apply camera shake if active
        if (enableShake && shakeIntensity > 0.01f)
        {
            ApplyShake();
        }
        
        // Maintain fixed rotation
        transform.rotation = initialRotation;
    }
    
    /// <summary>
    /// Calculate the desired camera position based on target position
    /// Only follows on X and Z axes, Y (height) is fixed
    /// </summary>
    void UpdateDesiredPosition()
    {
        // Follow target on X and Z, maintain fixed height
        desiredPosition = new Vector3(
            target.position.x + offset.x,
            height,
            target.position.z + offset.y
        );
    }
    
    /// <summary>
    /// Apply camera shake effect
    /// </summary>
    void ApplyShake()
    {
        // Generate random shake offset
        shakeOffset = Random.insideUnitSphere * shakeIntensity;
        transform.position += shakeOffset;
        
        // Decay shake intensity
        shakeIntensity = Mathf.Max(0f, shakeIntensity - shakeDecay * Time.deltaTime);
    }
    
    /// <summary>
    /// Trigger camera shake with specified intensity and duration
    /// </summary>
    /// <param name="intensity">Shake magnitude</param>
    public void Shake(float intensity)
    {
        if (enableShake)
        {
            shakeIntensity = Mathf.Max(shakeIntensity, intensity);
        }
    }
    
    /// <summary>
    /// Trigger camera shake with custom intensity and duration
    /// </summary>
    /// <param name="intensity">Shake magnitude</param>
    /// <param name="duration">How long the shake lasts</param>
    public void Shake(float intensity, float duration)
    {
        if (enableShake)
        {
            shakeIntensity = intensity;
            shakeDecay = intensity / duration;
        }
    }
    
    /// <summary>
    /// Stop any ongoing camera shake
    /// </summary>
    public void StopShake()
    {
        shakeIntensity = 0f;
        shakeOffset = Vector3.zero;
    }
    
    /// <summary>
    /// Set a new target for the camera to follow
    /// </summary>
    /// <param name="newTarget">New transform to follow</param>
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (target != null)
        {
            UpdateDesiredPosition();
        }
    }
    
    /// <summary>
    /// Instantly snap camera to target position (no smoothing)
    /// </summary>
    public void SnapToTarget()
    {
        if (target != null)
        {
            UpdateDesiredPosition();
            transform.position = desiredPosition;
            velocity = Vector3.zero;
        }
    }
    
    /// <summary>
    /// Set camera height
    /// </summary>
    public void SetHeight(float newHeight)
    {
        height = newHeight;
    }
    
#if UNITY_EDITOR
    /// <summary>
    /// Draw gizmos in editor to visualize camera setup
    /// </summary>
    void OnDrawGizmosSelected()
    {
        if (target != null)
        {
            // Draw line from camera to target
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, target.position);
            
            // Draw target point
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(target.position, 0.5f);
            
            // Draw desired position
            UpdateDesiredPosition();
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(desiredPosition, 0.3f);
        }
    }
#endif
}
