using UnityEngine;

/// <summary>
/// Simple torch that lights when player gets near and stays lit.
/// </summary>
[RequireComponent(typeof(Light))]
public class Torch : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float detectionRange = 3f;
    [SerializeField] private float lightIntensity = 2.5f;
    [SerializeField] private float lightRange = 12f;
    [SerializeField] private Color lightColor = new Color(1f, 0.6f, 0.3f);
    
    [Header("Visuals (Optional)")]
    [SerializeField] private GameObject flameEffect;
    [SerializeField] private ParticleSystem particles;
    
    [Header("Audio")]
    [SerializeField] private AudioClip torchLightSound;
    [SerializeField] private float soundVolume = 0.7f;
    
    [Header("Debug")]
    [SerializeField] private bool showDebug = true;
    
    private Light torchLight;
    private Transform playerTransform;
    private bool isLit = false;
    private AudioSource audioSource;
    
    public bool IsLit => isLit;
    
    void Start()
    {
        // Setup light
        torchLight = GetComponent<Light>();
        torchLight.type = LightType.Point;
        torchLight.intensity = 0f;
        torchLight.range = lightRange;
        torchLight.color = lightColor;
        torchLight.enabled = true;
        
        // Setup audio
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f; // 3D sound
        audioSource.volume = soundVolume;
        
        // Find player
        FindPlayer();
        
        // Hide flame initially
        if (flameEffect != null) flameEffect.SetActive(false);
        if (particles != null) particles.Stop();
        
        if (showDebug)
            Debug.Log($"Torch '{name}' ready. Detection range: {detectionRange}m");
    }
    
    void FindPlayer()
    {
        // Try to find player by tag
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        
        // If not found by tag, try by PlayerController
        if (player == null)
        {
            PlayerController pc = FindAnyObjectByType<PlayerController>();
            if (pc != null)
            {
                player = pc.gameObject;
                if (showDebug)
                    Debug.LogWarning($"Torch: Found player via PlayerController. Adding 'Player' tag...");
                player.tag = "Player";
            }
        }
        
        if (player != null)
        {
            playerTransform = player.transform;
            if (showDebug)
                Debug.Log($"Torch '{name}': Player found!");
        }
        else
        {
            Debug.LogError($"Torch '{name}': Cannot find player! Make sure player exists in scene.");
        }
    }
    
    void Update()
    {
        // If already lit, nothing to do
        if (isLit) return;
        
        // If no player, try to find again
        if (playerTransform == null)
        {
            FindPlayer();
            return;
        }
        
        // Check distance to player
        float distance = Vector3.Distance(transform.position, playerTransform.position);
        
        if (distance <= detectionRange)
        {
            LightTorch();
        }
    }
    
    void LightTorch()
    {
        if (isLit) return;
        
        isLit = true;
        
        // Turn on light
        torchLight.intensity = lightIntensity;
        
        // Show flame
        if (flameEffect != null) flameEffect.SetActive(true);
        if (particles != null) particles.Play();
        
        // Play sound effect
        if (torchLightSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(torchLightSound, soundVolume);
            if (showDebug)
                Debug.Log($"<color=cyan>🔊 Playing torch sound</color>");
        }
        
        // Register with lighting manager
        if (LightingManager.Instance != null)
        {
            LightingManager.Instance.RegisterLight(torchLight);
            LightingManager.Instance.ForceVisibilityUpdate();
        }
        
        // Notify manager
        if (TorchManager.Instance != null)
        {
            TorchManager.Instance.NotifyTorchLit(this);
        }
        
        if (showDebug)
            Debug.Log($"<color=orange>🔥 Torch '{name}' LIT!</color>");
    }
    
    // Public method to manually light torch
    public void Light()
    {
        LightTorch();
    }
    
    void OnDrawGizmos()
    {
        if (!showDebug) return;
        
        // Draw detection range
        Gizmos.color = isLit ? Color.cyan : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        
        // Draw light range when lit
        if (isLit)
        {
            Gizmos.color = new Color(1f, 0.6f, 0.3f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, lightRange);
        }
        
        // Draw line to player if found and in range
        if (playerTransform != null && !isLit)
        {
            float dist = Vector3.Distance(transform.position, playerTransform.position);
            if (dist <= detectionRange * 1.5f)
            {
                Gizmos.color = dist <= detectionRange ? Color.green : Color.yellow;
                Gizmos.DrawLine(transform.position, playerTransform.position);
            }
        }
    }
}
