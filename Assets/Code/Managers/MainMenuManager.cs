using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    public static MainMenuManager Instance { get; private set; }
    public GameObject m_MainMenu;
    public GameObject m_ButtonsMenu;
    private bool m_MainMenuActive = true;
    private float m_ButtonsMenuTimeRemaining;

    private const float ButtonsMenuTimeout = 15f;

    private void Awake()
    {
        Instance = this;
    }

    public void Update()
    {
        if (Keyboard.current.anyKey.isPressed && m_MainMenuActive)
        {
            ShowButtonsMenu();
        }

        if (!m_MainMenuActive && m_ButtonsMenu.activeSelf)
        {
            m_ButtonsMenuTimeRemaining -= Time.unscaledDeltaTime;
            if (m_ButtonsMenuTimeRemaining <= 0f)
            {
                ShowMainMenu();
            }
        }
    }

    private void ShowButtonsMenu()
    {
        m_MainMenuActive = false;
        m_MainMenu.SetActive(false);
        m_ButtonsMenu.SetActive(true);
        m_ButtonsMenuTimeRemaining = ButtonsMenuTimeout;
    }

    private void ShowMainMenu()
    {
        m_MainMenuActive = true;
        m_MainMenu.SetActive(true);
        m_ButtonsMenu.SetActive(false);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void LoadLevel()
    {
        AudioManager.Instance.StopMusic();
        SceneManager.LoadScene("Castle");
    }
}
