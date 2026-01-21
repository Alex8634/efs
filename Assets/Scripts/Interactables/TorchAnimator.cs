using UnityEngine;

/// <summary>
/// Adds flame flicker animation to lit torches.
/// </summary>
public class TorchAnimator : MonoBehaviour
{
    [Header("Flicker Settings")]
    [SerializeField] private bool enableFlicker = true;
    [SerializeField] private float flickerSpeed = 8f;
    [SerializeField] private float intensityVariation = 0.2f;
    
    private Light torchLight;
    private Torch torch;
    private float baseIntensity;
    private float noiseOffset;
    
    void Start()
    {
        torchLight = GetComponent<Light>();
        torch = GetComponent<Torch>();
        
        if (torchLight != null)
        {
            baseIntensity = torchLight.intensity;
        }
        
        noiseOffset = Random.Range(0f, 100f);
    }
    
    void Update()
    {
        if (!enableFlicker || torchLight == null || torch == null) return;
        if (!torch.IsLit) return;
        
        // Update base intensity from light
        if (baseIntensity == 0f && torchLight.intensity > 0f)
        {
            baseIntensity = torchLight.intensity;
        }
        
        // Flicker using Perlin noise
        float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, noiseOffset);
        float flicker = (noise - 0.5f) * intensityVariation;
        torchLight.intensity = baseIntensity + (baseIntensity * flicker);
    }
}
