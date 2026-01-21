using UnityEngine;

/// <summary>
/// Simple player animations: floating idle animation and glow pulse.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerAnimator : MonoBehaviour
{
    [Header("Float Animation")]
    [SerializeField] private bool enableFloating = true;
    [SerializeField] private float floatSpeed = 1.5f;
    [SerializeField] private float floatAmount = 0.15f;
    
    [Header("Rotation")]
    [SerializeField] private bool enableSmoothRotation = true;
    [SerializeField] private float rotationSpeed = 10f;
    
    private PlayerController playerController;
    private Vector3 startPosition;
    private float floatPhase;
    
    void Awake()
    {
        playerController = GetComponent<PlayerController>();
        startPosition = transform.position;
        floatPhase = Random.Range(0f, Mathf.PI * 2f);
    }
    
    void Update()
    {
        // Floating animation
        if (enableFloating)
        {
            floatPhase += Time.deltaTime * floatSpeed;
            float yOffset = Mathf.Sin(floatPhase) * floatAmount;
            Vector3 newPos = transform.position;
            newPos.y = startPosition.y + yOffset;
            transform.position = newPos;
        }
        
        // Smooth rotation towards movement direction
        if (enableSmoothRotation && playerController != null && playerController.IsMoving())
        {
            Vector3 velocity = playerController.GetVelocity();
            if (velocity.magnitude > 0.1f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(velocity);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
        }
    }
    
    /// <summary>
    /// Update start position when player moves to new location
    /// </summary>
    public void UpdateStartPosition()
    {
        startPosition = transform.position;
    }
}
