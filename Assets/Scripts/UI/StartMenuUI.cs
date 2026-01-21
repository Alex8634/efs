using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Simple start menu with Play and Help buttons
/// </summary>
public class StartMenuUI : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject helpPanel;

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button helpButton;
    [SerializeField] private Button closeHelpButton;

    [Header("Help Content")]
    [SerializeField] private string helpText = 
        "HOW TO PLAY:\n\n" +
        "• Move with WASD or Arrow Keys\n" +
        "• Walk near torches to light them\n" +
        "• Light all torches to complete the level\n" +
        "• You glow to help you see in the dark\n\n" +
        "Press ESC to pause during gameplay";

    void Start()
    {
        SetupButtons();
        ShowMenu();
    }

    void SetupButtons()
    {
        if (playButton != null)
            playButton.onClick.AddListener(OnPlayClicked);
        
        if (helpButton != null)
            helpButton.onClick.AddListener(OnHelpClicked);
        
        if (closeHelpButton != null)
            closeHelpButton.onClick.AddListener(OnCloseHelpClicked);

        Debug.Log("StartMenuUI: Buttons setup complete");
    }

    void ShowMenu()
    {
        if (menuPanel != null)
            menuPanel.SetActive(true);
        
        if (helpPanel != null)
            helpPanel.SetActive(false);

        // Pause the game while in menu
        Time.timeScale = 0f;
    }

    void ShowHelp()
    {
        if (helpPanel != null)
            helpPanel.SetActive(true);
    }

    void HideHelp()
    {
        if (helpPanel != null)
            helpPanel.SetActive(false);
        
        showDebugHelp = false;
    }

    void HideMenu()
    {
        if (menuPanel != null)
            menuPanel.SetActive(false);
        
        if (helpPanel != null)
            helpPanel.SetActive(false);
    }

    void OnPlayClicked()
    {
        Debug.Log("StartMenuUI: Play button clicked - Starting game!");
        HideMenu();
        
        // Resume game time
        Time.timeScale = 1f;
        
        // Optionally notify other systems that game has started
        // You could send a message or event here if needed
    }

    void OnHelpClicked()
    {
        Debug.Log("StartMenuUI: Help button clicked");
        ShowHelp();
        showDebugHelp = true;
    }

    void OnCloseHelpClicked()
    {
        Debug.Log("StartMenuUI: Closing help");
        HideHelp();
    }

    public string GetHelpText()
    {
        return helpText;
    }

    private bool showDebugHelp = false;

    // Debug UI if no Canvas is set up
    void OnGUI()
    {
        // Only show debug UI if buttons aren't assigned
        if (playButton == null || helpButton == null)
        {
            // Only show menu if time is paused (menu is active)
            if (Time.timeScale == 0f)
            {
                // Draw full-screen solid background to hide the game
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0.1f, 0.1f, 0.15f, 1f), 0, 0);

                GUIStyle buttonStyle = new GUIStyle(GUI.skin.button);
                buttonStyle.fontSize = 24;
                buttonStyle.padding = new RectOffset(20, 20, 10, 10);

                GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
                titleStyle.fontSize = 48;
                titleStyle.fontStyle = FontStyle.Bold;
                titleStyle.alignment = TextAnchor.MiddleCenter;
                titleStyle.normal.textColor = Color.yellow;

                GUIStyle helpStyle = new GUIStyle(GUI.skin.box);
                helpStyle.fontSize = 20;
                helpStyle.padding = new RectOffset(20, 20, 20, 20);
                helpStyle.normal.textColor = Color.white;
                helpStyle.alignment = TextAnchor.UpperLeft;
                helpStyle.wordWrap = true;


                // Center the menu
                float screenWidth = Screen.width;
                float screenHeight = Screen.height;
                float menuWidth = 400;
                float menuHeight = 300;
                float menuX = (screenWidth - menuWidth) / 2;
                float menuY = (screenHeight - menuHeight) / 2 - 50;

                GUILayout.BeginArea(new Rect(menuX, menuY, menuWidth, menuHeight));
                
                GUILayout.Label("THE NIGHTLIGHT", titleStyle);
                GUILayout.Space(30);

                if (GUILayout.Button("PLAY", buttonStyle, GUILayout.Height(60)))
                {
                    OnPlayClicked();
                }

                GUILayout.Space(20);

                if (GUILayout.Button("HELP", buttonStyle, GUILayout.Height(60)))
                {
                    OnHelpClicked();
                }

                GUILayout.EndArea();

                // Show help popup if help was clicked
                if ((helpPanel != null && helpPanel.activeSelf) || (helpPanel == null && showDebugHelp))
                {
                    // Draw darker overlay for help popup
                    GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0, 0, 0, 0.8f), 0, 0);

                    float helpWidth = 700;
                    float helpHeight = 500;
                    float helpX = (screenWidth - helpWidth) / 2;
                    float helpY = (screenHeight - helpHeight) / 2;

                    GUILayout.BeginArea(new Rect(helpX, helpY, helpWidth, helpHeight));
                    
                    GUILayout.Box(helpText, helpStyle, GUILayout.Height(380));
                    GUILayout.Space(10);
                    
                    if (GUILayout.Button("CLOSE", buttonStyle, GUILayout.Height(50)))
                    {
                        OnCloseHelpClicked();
                    }

                    GUILayout.EndArea();
                }
            }
        }
    }
}
