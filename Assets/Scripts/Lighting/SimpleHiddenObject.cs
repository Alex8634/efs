using UnityEngine;

/// <summary>
/// SIMPLE version - no fancy fading, just instant show/hide.
/// This WILL work if the lighting system is set up correctly.
/// Attach this instead of LightRevealedObject for testing.
/// </summary>
public class SimpleHiddenObject : MonoBehaviour, ILightRevealed
{
    [Header("Settings")]
    [SerializeField] private bool startHidden = true;
    [SerializeField] private bool debugLog = false; // Disable spam
    [SerializeField] private float hideDelay = 0.3f; // Delay before hiding prevents flickering

    private Renderer myRenderer;
    private bool isCurrentlyRevealed = false;
    private bool hideScheduled = false;

    private void Awake()
    {
        // Get the renderer
        myRenderer = GetComponent<Renderer>();
        
        if (myRenderer == null)
        {
            Debug.LogError($"SimpleHiddenObject on '{gameObject.name}' has NO RENDERER! Add a MeshRenderer or SpriteRenderer!");
            return;
        }

        // Start hidden or visible
        myRenderer.enabled = !startHidden;
        isCurrentlyRevealed = !startHidden;
        
        if (debugLog)
        {
            Debug.Log($"[SimpleHiddenObject] '{gameObject.name}' initialized. Renderer enabled: {myRenderer.enabled}");
        }
    }

    private void Start()
    {
        // Register with LightingManager
        if (LightingManager.Instance == null)
        {
            Debug.LogError($"[SimpleHiddenObject] '{gameObject.name}' - LightingManager NOT FOUND!");
            return;
        }

        LightingManager.Instance.RegisterRevealableObject(this);
        
        if (debugLog)
        {
            Debug.Log($"[SimpleHiddenObject] '{gameObject.name}' registered with LightingManager at position {transform.position}");
        }
    }

    private void OnDisable()
    {
        // Cancel any pending hide
        if (hideScheduled)
        {
            CancelInvoke(nameof(PerformHide));
            hideScheduled = false;
        }

        if (LightingManager.Instance != null)
        {
            LightingManager.Instance.UnregisterRevealableObject(this);
        }
    }

    // ILightRevealed interface implementation
    public Vector3 GetPosition()
    {
        return transform.position;
    }

    public void OnRevealed()
    {
        if (myRenderer == null) return;

        // Cancel any pending hide
        if (hideScheduled)
        {
            CancelInvoke(nameof(PerformHide));
            hideScheduled = false;
        }

        if (!isCurrentlyRevealed)
        {
            isCurrentlyRevealed = true;
            myRenderer.enabled = true;
            
            if (debugLog)
            {
                Debug.Log($"★★★ [SimpleHiddenObject] '{gameObject.name}' REVEALED! Renderer NOW ENABLED ★★★");
            }
        }
    }

    public void OnHidden()
    {
        if (myRenderer == null) return;

        if (isCurrentlyRevealed && !hideScheduled)
        {
            // Schedule hide with delay to prevent flickering
            if (hideDelay > 0f)
            {
                hideScheduled = true;
                Invoke(nameof(PerformHide), hideDelay);
            }
            else
            {
                PerformHide();
            }
        }
    }

    private void PerformHide()
    {
        hideScheduled = false;
        isCurrentlyRevealed = false;
        myRenderer.enabled = false;
        
        if (debugLog)
        {
            Debug.Log($"[SimpleHiddenObject] '{gameObject.name}' hidden. Renderer disabled.");
        }
    }

    private void OnDrawGizmos()
    {
        // Draw sphere to show this object's check position
        Gizmos.color = isCurrentlyRevealed ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
    }

    // Manual testing methods
    [ContextMenu("Test: Force Reveal")]
    public void TestReveal()
    {
        OnRevealed();
    }

    [ContextMenu("Test: Force Hide")]
    public void TestHide()
    {
        OnHidden();
    }

    [ContextMenu("Test: Check Light At Position")]
    public void TestCheckLight()
    {
        if (LightingManager.Instance == null)
        {
            Debug.LogError("No LightingManager!");
            return;
        }

        Vector3 pos = transform.position;
        float intensity = LightingManager.Instance.GetLightIntensityAtPosition(pos);
        bool isLit = LightingManager.Instance.IsPositionLit(pos);

        Debug.Log("=== LIGHT CHECK ===");
        Debug.Log($"Object: {gameObject.name}");
        Debug.Log($"Position: {pos}");
        Debug.Log($"Light Intensity: {intensity:F3}");
        Debug.Log($"Is Lit: {isLit}");
        Debug.Log($"Currently Revealed: {isCurrentlyRevealed}");
        Debug.Log("===================");
    }
}
