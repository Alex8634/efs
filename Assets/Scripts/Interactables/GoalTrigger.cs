using UnityEngine;

/// <summary>
/// Trigger that completes the level when player touches it.
/// Attach this to the "Final" object with a Trigger Collider.
/// </summary>
[RequireComponent(typeof(Collider))]
public class GoalTrigger : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private bool triggerOnce = true;
    [SerializeField] private string playerTag = "Player";
    
    [Header("Visual Feedback (Optional)")]
    [SerializeField] private GameObject glowEffect;
    [SerializeField] private ParticleSystem particles;
    
    [Header("Debug")]
    [SerializeField] private bool showDebug = true;
    
    private bool hasTriggered = false;
    
    void Start()
    {
        // Ensure collider is set to trigger
        Collider col = GetComponent<Collider>();
        if (!col.isTrigger)
        {
            col.isTrigger = true;
            if (showDebug)
                Debug.LogWarning($"GoalTrigger '{name}': Collider was not a trigger. Fixed automatically.");
        }
        
        if (showDebug)
            Debug.Log($"GoalTrigger '{name}' is ready!");
    }
    
    void OnTriggerEnter(Collider other)
    {
        // Check if it's the player
        if (other.CompareTag(playerTag) || other.GetComponent<PlayerController>() != null)
        {
            // Only trigger once if configured
            if (triggerOnce && hasTriggered)
                return;
            
            hasTriggered = true;
            
            if (showDebug)
                Debug.Log($"<color=green>🎯 Player reached '{name}'! Triggering level completion...</color>");
            
            // Activate visual effects
            if (glowEffect != null)
                glowEffect.SetActive(true);
            if (particles != null)
                particles.Play();
            
            // Trigger level completion
            TriggerCompletion();
        }
    }
    
    void TriggerCompletion()
    {
        // Find and trigger the GameHUD completion
        GameHUD hud = FindAnyObjectByType<GameHUD>();
        if (hud != null)
        {
            hud.ShowLevelComplete();
        }
        else
        {
            Debug.LogError("GoalTrigger: Could not find GameHUD in scene!");
        }
    }
    
    void OnDrawGizmos()
    {
        if (!showDebug) return;
        
        // Draw the trigger volume
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            Gizmos.color = hasTriggered ? Color.green : Color.cyan;
            
            // Draw based on collider type
            if (col is BoxCollider box)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawWireCube(box.center, box.size);
            }
            else if (col is SphereCollider sphere)
            {
                Gizmos.DrawWireSphere(transform.position + sphere.center, sphere.radius);
            }
        }
    }
}
