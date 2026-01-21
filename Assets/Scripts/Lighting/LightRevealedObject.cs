using UnityEngine;

/// <summary>
/// Example component that demonstrates how to use the ILightRevealed interface.
/// Attach this to any GameObject that should be hidden/revealed by light.
/// </summary>
public class LightRevealedObject : MonoBehaviour, ILightRevealed
{
    [Header("Visibility Settings")]
    [SerializeField] private bool startHidden = true;
    [SerializeField] private float fadeDuration = 0.15f; // Faster reveal (was 0.5f)
    [SerializeField] private bool instantReveal = false; // Toggle for instant appearance
    
    [Header("Visual Effects")]
    [SerializeField] private bool useRendererFade = true;
    [SerializeField] private bool disableColliderWhenHidden = true;

    private Renderer[] renderers;
    private Collider[] colliders;
    private bool isRevealed = false;
    private float currentVisibility = 0f;
    private float targetVisibility = 0f;

    private void Awake()
    {
        // Get all renderers and colliders
        renderers = GetComponentsInChildren<Renderer>();
        colliders = GetComponentsInChildren<Collider>();

        // Start hidden if configured
        if (startHidden)
        {
            currentVisibility = 0f;
            targetVisibility = 0f;
            UpdateVisibility(0f);
        }
        else
        {
            currentVisibility = 1f;
            targetVisibility = 1f;
            UpdateVisibility(1f);
        }
    }

    private void Start()
    {
        // Register with LightingManager (use Start instead of OnEnable to ensure LightingManager exists)
        if (LightingManager.Instance != null)
        {
            LightingManager.Instance.RegisterRevealableObject(this);
            Debug.Log($"LightRevealedObject '{gameObject.name}' registered with LightingManager");
        }
        else
        {
            Debug.LogWarning($"LightRevealedObject '{gameObject.name}': LightingManager not found!");
        }
    }

    private void OnDisable()
    {
        // Unregister from LightingManager
        if (LightingManager.Instance != null)
        {
            LightingManager.Instance.UnregisterRevealableObject(this);
        }
    }

    private void Update()
    {
        // Smooth fade in/out (or instant if enabled)
        if (Mathf.Abs(currentVisibility - targetVisibility) > 0.01f)
        {
            if (instantReveal)
            {
                // Instant appearance
                currentVisibility = targetVisibility;
            }
            else
            {
                // Smooth fade
                float fadeSpeed = 1f / Mathf.Max(0.01f, fadeDuration);
                currentVisibility = Mathf.MoveTowards(currentVisibility, targetVisibility, fadeSpeed * Time.deltaTime);
            }
            UpdateVisibility(currentVisibility);
        }
    }

    #region ILightRevealed Implementation

    public Vector3 GetPosition()
    {
        return transform.position;
    }

    public void OnRevealed()
    {
        if (!isRevealed)
        {
            isRevealed = true;
            targetVisibility = 1f;
            Debug.Log($"[LightReveal] '{gameObject.name}' REVEALED by light! (position: {transform.position})");
        }
    }

    public void OnHidden()
    {
        if (isRevealed)
        {
            isRevealed = false;
            targetVisibility = 0f;
            Debug.Log($"[LightReveal] '{gameObject.name}' HIDDEN in darkness");
        }
    }

    #endregion

    #region Visibility Control

    private void UpdateVisibility(float visibility)
    {
        // Update renderers
        if (useRendererFade && renderers != null)
        {
            foreach (Renderer rend in renderers)
            {
                if (rend == null) continue;

                // Simple visibility toggle (you can enhance this with proper fade)
                rend.enabled = visibility > 0.1f;

                // For fade effect, you'd need to modify material alpha
                // This requires materials with transparent shaders
                /*
                foreach (Material mat in rend.materials)
                {
                    Color color = mat.color;
                    color.a = visibility;
                    mat.color = color;
                }
                */
            }
        }

        // Update colliders
        if (disableColliderWhenHidden && colliders != null)
        {
            foreach (Collider col in colliders)
            {
                if (col == null) continue;
                col.enabled = visibility > 0.1f;
            }
        }
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Manually reveal this object (bypassing light check).
    /// </summary>
    public void ForceReveal()
    {
        OnRevealed();
    }

    /// <summary>
    /// Manually hide this object (bypassing light check).
    /// </summary>
    public void ForceHide()
    {
        OnHidden();
    }

    /// <summary>
    /// Check if this object is currently revealed.
    /// </summary>
    public bool IsRevealed()
    {
        return isRevealed;
    }

    #endregion

    #region Debug

    private void OnDrawGizmosSelected()
    {
        // Show position that will be checked for light
        Gizmos.color = isRevealed ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
    }

    #endregion
}
