using UnityEngine;

/// <summary>
/// Simple door that rotates 90 degrees when all torches are lit.
/// </summary>
public class Door : MonoBehaviour
{
    [Header("Rotation Settings")]
    [SerializeField] private Vector3 rotationAxis = Vector3.up; // Y axis by default
    [SerializeField] private float rotationAngle = 90f; // How much to rotate
    [SerializeField] private float rotationSpeed = 2f; // Speed of rotation
    [SerializeField] private bool smoothRotation = true; // Use smooth interpolation
    
    [Header("Hinge/Pivot Settings")]
    [SerializeField] private bool useHingePivot = true;
    [SerializeField] private HingePosition hingePosition = HingePosition.Left;
    [SerializeField] private Transform customPivot; // Optional: Use a specific transform as pivot
    
    public enum HingePosition
    {
        Left,    // Hinge on left side
        Right,   // Hinge on right side
        Front,   // Hinge on front side
        Back     // Hinge on back side
    }
    
    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip openSound;
    [SerializeField] private float soundVolume = 0.7f;
    
    [Header("Collider (Optional)")]
    [SerializeField] private bool disableColliderWhenOpen = true;
    
    [Header("Trigger Mode")]
    [SerializeField] private bool useEventSystem = true; // Use TorchManager event (recommended)
    
    private Quaternion closedRotation;
    private Quaternion openRotation;
    private Vector3 closedPosition;
    private Vector3 pivotPoint;
    private bool isOpening = false;
    private bool isOpen = false;
    private Collider doorCollider;
    private Transform pivotTransform; // Parent pivot if we create one
    
    void Awake()
    {
        // Get components
        doorCollider = GetComponent<Collider>();
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
        
        // Setup pivot-based rotation if enabled
        if (useHingePivot)
        {
            SetupHingePivot();
        }
        else
        {
            // Store the starting rotation (center-based rotation)
            closedRotation = transform.rotation;
            closedPosition = transform.position;
            
            // Calculate the open rotation (90 degrees around specified axis)
            Quaternion deltaRotation = Quaternion.AngleAxis(rotationAngle, rotationAxis);
            openRotation = closedRotation * deltaRotation;
        }
        
        Debug.Log($"Door '{gameObject.name}': Ready. Will rotate {rotationAngle}° around {rotationAxis} when all torches lit.");
    }
    
    void SetupHingePivot()
    {
        // Use custom pivot if provided
        if (customPivot != null)
        {
            pivotTransform = customPivot;
            closedRotation = transform.rotation;
            closedPosition = transform.position;
            pivotPoint = pivotTransform.position;
            
            Quaternion rotation = Quaternion.AngleAxis(rotationAngle, rotationAxis);
            openRotation = closedRotation * rotation;
            
            Debug.Log($"Door '{gameObject.name}': Using custom pivot at {pivotPoint}");
            return;
        }
        
        // Calculate hinge position based on door bounds
        Renderer renderer = GetComponent<Renderer>();
        Collider collider = GetComponent<Collider>();
        Bounds bounds;
        
        if (renderer != null)
        {
            bounds = renderer.bounds;
        }
        else if (collider != null)
        {
            bounds = collider.bounds;
        }
        else
        {
            Debug.LogWarning($"Door '{gameObject.name}': No Renderer or Collider found. Using transform center as pivot.");
            useHingePivot = false;
            SetupHingePivot(); // Retry without hinge
            return;
        }
        
        // Determine pivot point based on hinge position
        pivotPoint = bounds.center;
        
        switch (hingePosition)
        {
            case HingePosition.Left:
                pivotPoint.x = bounds.min.x;
                break;
            case HingePosition.Right:
                pivotPoint.x = bounds.max.x;
                break;
            case HingePosition.Front:
                pivotPoint.z = bounds.max.z;
                break;
            case HingePosition.Back:
                pivotPoint.z = bounds.min.z;
                break;
        }
        
        // Keep pivot at the bottom of the door (floor level)
        pivotPoint.y = bounds.min.y;
        
        // Store original state
        closedRotation = transform.rotation;
        closedPosition = transform.position;
        
        // Calculate open rotation
        Quaternion hingeRotation = Quaternion.AngleAxis(rotationAngle, rotationAxis);
        openRotation = closedRotation * hingeRotation;
        
        Debug.Log($"Door '{gameObject.name}': Hinge set to {hingePosition} at {pivotPoint}");
    }
    
    void Start()
    {
        // Subscribe to TorchManager event if using event system
        if (useEventSystem && TorchManager.Instance != null)
        {
            TorchManager.Instance.OnAllTorchesLit.AddListener(OnAllTorchesLit);
            Debug.Log($"Door '{gameObject.name}': Subscribed to TorchManager event.");
        }
    }
    
    void OnDestroy()
    {
        // Unsubscribe from event
        if (useEventSystem && TorchManager.Instance != null)
        {
            TorchManager.Instance.OnAllTorchesLit.RemoveListener(OnAllTorchesLit);
        }
    }
    
    void OnAllTorchesLit()
    {
        // Called by TorchManager when all torches are lit
        if (!isOpen && !isOpening)
        {
            OpenDoor();
        }
    }
    
    void Update()
    {
        // Check if all torches are lit (only if not using event system)
        if (!useEventSystem && !isOpen && !isOpening && TorchManager.Instance != null && TorchManager.Instance.AllLit)
        {
            OpenDoor();
        }
        
        // Handle smooth rotation
        if (isOpening && smoothRotation)
        {
            if (useHingePivot)
            {
                // Rotate around pivot point
                RotateAroundPivot(rotationSpeed * Time.deltaTime);
                
                // Check if rotation is complete
                if (Quaternion.Angle(transform.rotation, openRotation) < 0.1f)
                {
                    SetFinalOpenState();
                }
            }
            else
            {
                // Simple center rotation
                transform.rotation = Quaternion.Lerp(transform.rotation, openRotation, rotationSpeed * Time.deltaTime);
                
                // Check if rotation is complete
                if (Quaternion.Angle(transform.rotation, openRotation) < 0.1f)
                {
                    transform.rotation = openRotation;
                    isOpening = false;
                    isOpen = true;
                    
                    // Disable collider if configured
                    if (disableColliderWhenOpen && doorCollider != null)
                    {
                        doorCollider.enabled = false;
                    }
                    
                    Debug.Log($"Door '{gameObject.name}': Fully open!");
                }
            }
        }
    }
    
    void RotateAroundPivot(float speed)
    {
        // Calculate current angle
        float currentAngle = Quaternion.Angle(closedRotation, transform.rotation);
        float targetAngle = rotationAngle;
        
        // Lerp the angle
        float newAngle = Mathf.Lerp(currentAngle, targetAngle, speed);
        
        // Calculate rotation difference
        float angleDelta = newAngle - currentAngle;
        
        // Rotate around pivot point
        transform.RotateAround(pivotPoint, rotationAxis, angleDelta);
    }
    
    void SetFinalOpenState()
    {
        // Ensure exact final position/rotation by recalculating from pivot
        transform.rotation = closedRotation;
        transform.position = closedPosition;
        
        // Apply exact rotation around pivot
        Quaternion deltaRotation = Quaternion.AngleAxis(rotationAngle, rotationAxis);
        
        // Calculate new position after rotation around pivot
        Vector3 direction = closedPosition - pivotPoint;
        direction = deltaRotation * direction;
        transform.position = pivotPoint + direction;
        transform.rotation = closedRotation * deltaRotation;
        
        isOpening = false;
        isOpen = true;
        
        // Disable collider if configured
        if (disableColliderWhenOpen && doorCollider != null)
        {
            doorCollider.enabled = false;
        }
        
        Debug.Log($"Door '{gameObject.name}': Fully open!");
    }
    
    void OpenDoor()
    {
        Debug.Log($"Door '{gameObject.name}': All torches lit! Opening...");
        
        // Play sound
        if (audioSource != null && openSound != null)
        {
            audioSource.PlayOneShot(openSound, soundVolume);
        }
        
        if (smoothRotation)
        {
            // Start smooth rotation
            isOpening = true;
        }
        else
        {
            // Instant rotation
            if (useHingePivot)
            {
                SetFinalOpenState();
            }
            else
            {
                transform.rotation = openRotation;
                isOpen = true;
                
                // Disable collider if configured
                if (disableColliderWhenOpen && doorCollider != null)
                {
                    doorCollider.enabled = false;
                }
            }
            
            Debug.Log($"Door '{gameObject.name}': Instantly opened!");
        }
    }
    
    /// <summary>
    /// Manually open the door (for testing or other triggers)
    /// </summary>
    public void Open()
    {
        if (!isOpen && !isOpening)
        {
            OpenDoor();
        }
    }
    
    /// <summary>
    /// Check if door is open
    /// </summary>
    public bool IsOpen() => isOpen;
    
    /// <summary>
    /// Check if door is currently opening
    /// </summary>
    public bool IsOpening() => isOpening;
    
    void OnDrawGizmosSelected()
    {
        // Visualize the hinge pivot point
        if (useHingePivot)
        {
            Vector3 gizmoPivot;
            
            if (Application.isPlaying)
            {
                gizmoPivot = pivotPoint;
            }
            else
            {
                // Calculate pivot for editor preview
                Renderer renderer = GetComponent<Renderer>();
                Collider collider = GetComponent<Collider>();
                
                if (renderer != null || collider != null)
                {
                    Bounds bounds = renderer != null ? renderer.bounds : collider.bounds;
                    gizmoPivot = bounds.center;
                    
                    switch (hingePosition)
                    {
                        case HingePosition.Left:
                            gizmoPivot.x = bounds.min.x;
                            break;
                        case HingePosition.Right:
                            gizmoPivot.x = bounds.max.x;
                            break;
                        case HingePosition.Front:
                            gizmoPivot.z = bounds.max.z;
                            break;
                        case HingePosition.Back:
                            gizmoPivot.z = bounds.min.z;
                            break;
                    }
                    
                    gizmoPivot.y = bounds.min.y;
                }
                else
                {
                    gizmoPivot = transform.position;
                }
            }
            
            // Draw hinge pivot point
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(gizmoPivot, 0.2f);
            Gizmos.DrawLine(gizmoPivot, gizmoPivot + rotationAxis * 2f);
            
            // Draw rotation arc preview
            Gizmos.color = Color.green;
            Vector3 doorToPivot = transform.position - gizmoPivot;
            for (int i = 0; i <= 10; i++)
            {
                float angle = (rotationAngle * i) / 10f;
                Quaternion rot = Quaternion.AngleAxis(angle, rotationAxis);
                Vector3 point = gizmoPivot + (rot * doorToPivot);
                Gizmos.DrawWireSphere(point, 0.3f);
            }
        }
        else
        {
            // Draw simple rotation indicator for center rotation
            Gizmos.color = Color.green;
            Quaternion startRot = Application.isPlaying ? closedRotation : transform.rotation;
            Quaternion deltaRotation = Quaternion.AngleAxis(rotationAngle, rotationAxis);
            Quaternion targetRot = startRot * deltaRotation;
            
            Vector3 forward = targetRot * Vector3.forward;
            Gizmos.DrawRay(transform.position, forward * 2f);
            Gizmos.DrawWireCube(transform.position + forward * 2f, Vector3.one * 0.5f);
        }
    }
}
