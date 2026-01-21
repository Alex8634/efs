using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Tracks all torches and completion progress.
/// </summary>
public class TorchManager : MonoBehaviour
{
    private static TorchManager instance;
    private static bool isQuitting = false;
    
    public static TorchManager Instance
    {
        get
        {
            // Don't create new instances during application quit or scene unload
            if (isQuitting)
            {
                return null;
            }
            
            if (instance == null)
            {
                instance = FindAnyObjectByType<TorchManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("TorchManager");
                    instance = go.AddComponent<TorchManager>();
                }
            }
            return instance;
        }
    }
    
    [Header("Settings")]
    [SerializeField] private bool showDebugUI = false;
    
    [Header("Events")]
    public UnityEvent OnAllTorchesLit = new UnityEvent();
    
    private List<Torch> allTorches = new List<Torch>();
    private List<Torch> litTorches = new List<Torch>();
    private bool hasTriggeredCompletion = false;
    
    public int TotalTorches => allTorches.Count;
    public int LitTorches => litTorches.Count;
    public float CompletionPercent => allTorches.Count > 0 ? (float)litTorches.Count / allTorches.Count : 0f;
    public bool AllLit => allTorches.Count > 0 && litTorches.Count == allTorches.Count;
    
    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }
    
    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
    
    void OnApplicationQuit()
    {
        isQuitting = true;
    }
    
    void Start()
    {
        RefreshTorches();
    }
    
    public void RefreshTorches()
    {
        allTorches.Clear();
        litTorches.Clear();
        
        Torch[] torches = FindObjectsByType<Torch>(FindObjectsSortMode.None);
        allTorches.AddRange(torches);
        
        foreach (Torch torch in torches)
        {
            if (torch.IsLit)
            {
                litTorches.Add(torch);
            }
        }
        
        Debug.Log($"TorchManager: Found {allTorches.Count} torches ({litTorches.Count} lit)");
    }
    
    public void NotifyTorchLit(Torch torch)
    {
        if (!allTorches.Contains(torch))
        {
            allTorches.Add(torch);
        }
        
        if (!litTorches.Contains(torch))
        {
            litTorches.Add(torch);
        }
        
        Debug.Log($"TorchManager: {litTorches.Count}/{allTorches.Count} torches lit ({CompletionPercent:P0})");
        
        if (AllLit && !hasTriggeredCompletion)
        {
            hasTriggeredCompletion = true;
            Debug.Log("<color=green>🎉 ALL TORCHES LIT! Level Complete!</color>");
            
            // Trigger event for all listeners (like doors)
            OnAllTorchesLit?.Invoke();
        }
    }
    
    void OnGUI()
    {
        if (!showDebugUI) return;
        
        GUILayout.BeginArea(new Rect(10, 10, 300, 150));
        GUILayout.Box("=== TORCH MANAGER ===");
        GUILayout.Label($"Total Torches: {allTorches.Count}");
        GUILayout.Label($"Lit Torches: {litTorches.Count}");
        GUILayout.Label($"Progress: {CompletionPercent:P0}");
        if (AllLit)
        {
            GUILayout.Label("<color=green>✓ ALL LIT!</color>");
        }
        GUILayout.EndArea();
    }
}
