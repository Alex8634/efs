using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Simple in-game HUD that displays torch progress
/// </summary>
public class GameHUD : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private TextMeshProUGUI torchProgressText;
    [SerializeField] private GameObject levelCompletePanel;

    [Header("Settings")]
    [SerializeField] private float fontSize = 40f;
    [SerializeField] private bool useDebugUI = true;

    private int currentLit = 0;
    private int currentTotal = 0;
    private bool levelComplete = false;

    void Start()
    {
        if (torchProgressText != null)
            torchProgressText.fontSize = fontSize;

        if (levelCompletePanel != null)
            levelCompletePanel.SetActive(false);

        // Register with TorchManager
        if (TorchManager.Instance != null)
        {
            UpdateTorchProgress(TorchManager.Instance.LitTorches, TorchManager.Instance.TotalTorches);
        }
    }

    void Update()
    {
        // Update torch progress from TorchManager
        if (TorchManager.Instance != null)
        {
            int lit = TorchManager.Instance.LitTorches;
            int total = TorchManager.Instance.TotalTorches;

            if (lit != currentLit || total != currentTotal)
            {
                UpdateTorchProgress(lit, total);
            }

            // Note: Level completion is now triggered by GoalTrigger script
            // when player reaches the "Final" object
        }

        // ESC to restart (simple pause)
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex
            );
        }
    }

    public void UpdateTorchProgress(int lit, int total)
    {
        currentLit = lit;
        currentTotal = total;

        if (torchProgressText != null)
        {
            torchProgressText.text = $"Torches: {lit}/{total}";
        }
    }

    public void ShowLevelComplete()
    {
        levelComplete = true;

        if (levelCompletePanel != null)
        {
            levelCompletePanel.SetActive(true);
        }

        Debug.Log("<color=green>🎉 LEVEL COMPLETE!</color>");
    }

    // Debug UI fallback
    void OnGUI()
    {
        if (!useDebugUI) return;

        // Only show if TextMeshPro UI isn't set up AND game is playing (not paused by menu)
        if (torchProgressText == null && Time.timeScale > 0f)
        {
            GUIStyle bigStyle = new GUIStyle(GUI.skin.label);
            bigStyle.fontSize = 40;
            bigStyle.fontStyle = FontStyle.Bold;
            bigStyle.normal.textColor = Color.yellow;

            GUIStyle completeStyle = new GUIStyle(GUI.skin.box);
            completeStyle.fontSize = 48;
            completeStyle.fontStyle = FontStyle.Bold;
            completeStyle.normal.textColor = Color.green;
            completeStyle.alignment = TextAnchor.MiddleCenter;

            // Top-left HUD - Simple and clean
            GUILayout.BeginArea(new Rect(20, 20, 400, 100));
            
            if (levelComplete)
            {
                GUILayout.Label("ALL TORCHES LIT!", bigStyle);
            }
            else
            {
                GUILayout.Label($"Torches: {currentLit}/{currentTotal}", bigStyle);
            }
            
            GUILayout.EndArea();

            // Level complete popup
            if (levelComplete)
            {
                float width = 600;
                float height = 300;
                float x = (Screen.width - width) / 2;
                float y = (Screen.height - height) / 2;

                GUILayout.BeginArea(new Rect(x, y, width, height));
                GUILayout.Box("LEVEL COMPLETE!", completeStyle, GUILayout.Height(150));
                GUILayout.Space(20);
                
                GUIStyle buttonStyle = new GUIStyle(GUI.skin.button);
                buttonStyle.fontSize = 24;
                
                if (GUILayout.Button("Back to Menu (ESC)", buttonStyle, GUILayout.Height(60)))
                {
                    UnityEngine.SceneManagement.SceneManager.LoadScene(
                        UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex
                    );
                }
                GUILayout.EndArea();
            }
        }
    }
}
