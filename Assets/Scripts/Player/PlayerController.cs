using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Smooth player movement with physics-based acceleration and collision
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float maxSpeed = 6f;
    [SerializeField] private float acceleration = 20f;
    [SerializeField] private float deceleration = 25f;
    [SerializeField] private float rotationSpeed = 12f;
    
    private Rigidbody rb;
    private Vector3 velocity = Vector3.zero;
    private Vector3 inputDirection = Vector3.zero;

    void Awake()
    {
        // Get or create Rigidbody
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        
        // Configure Rigidbody for top-down movement
        rb.useGravity = false;  // No gravity for top-down
        rb.linearDamping = 0f;  // We'll handle deceleration manually
        rb.angularDamping = 0f;
        
        // Lock Y position and ALL rotations to prevent glitching
        rb.constraints = RigidbodyConstraints.FreezePositionY | 
                         RigidbodyConstraints.FreezeRotationX | 
                         RigidbodyConstraints.FreezeRotationY | 
                         RigidbodyConstraints.FreezeRotationZ;
        
        // Ensure we have a collider
        if (GetComponent<Collider>() == null)
        {
            BoxCollider collider = gameObject.AddComponent<BoxCollider>();
            Debug.Log("PlayerController: Auto-created BoxCollider");
        }
        
        Debug.Log("PlayerController: Physics setup complete");
    }

    void Update()
    {
        HandleInput();
        HandleRotation();
    }

    void FixedUpdate()
    {
        // Use FixedUpdate for physics-based movement
        HandleMovement();
    }

    void HandleInput()
    {
        // Get input using NEW Input System
        float x = 0;
        float z = 0;

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) z = 1;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) z = -1;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x = -1;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x = 1;
        }

        // Normalize diagonal movement
        inputDirection = new Vector3(x, 0, z).normalized;
    }

    void HandleMovement()
    {
        // Calculate target velocity
        Vector3 targetVelocity = inputDirection * maxSpeed;

        // Smooth acceleration or deceleration
        float currentAccel = (inputDirection.magnitude > 0.1f) ? acceleration : deceleration;
        velocity = Vector3.Lerp(velocity, targetVelocity, currentAccel * Time.fixedDeltaTime);

        // Apply movement using Rigidbody (handles collisions automatically)
        rb.linearVelocity = new Vector3(velocity.x, rb.linearVelocity.y, velocity.z);
    }

    void HandleRotation()
    {
        // Smoothly rotate to face movement direction
        if (velocity.magnitude > 0.2f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(velocity);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    // Public helper methods
    public bool IsMoving() => velocity.magnitude > 0.1f;
    public Vector3 GetVelocity() => velocity;
}
