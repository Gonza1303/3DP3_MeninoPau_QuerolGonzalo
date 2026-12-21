using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public interface IRestartGameElement
{
    void RestartGame();
}
public class GameController : MonoBehaviour
{
    public Transform m_DestroyObjects;
    public GameObject m_GameOverPanel;
    public GameObject m_PauseMenuPanel;
    public GameObject m_WinningPanel;
    static GameController m_GameController = null;
    
    public Key m_GameOverRestartKeyCode = Key.Enter;
    public Key m_PauseKeyCode = Key.P;
    
    static string m_LastLevelPlayed;
    
    MarioController m_Player;
    bool m_GameOver;
    private bool m_Won;

    List<IRestartGameElement> m_RestartGameElements = new List<IRestartGameElement>();
    /*
    Turret m_CurrentTurretLaserAudio;
    WallLaser m_CurrentWallLaserAudio;
    
    List<Turret> m_Turrets = new List<Turret>();
    List<WallLaser> m_WallLasers = new List<WallLaser>();
    List<Companion> m_Companions = new List<Companion>();
    List<RefractionCube> m_RefractionCubes = new List<RefractionCube>();*/
    
    Fade m_Fade;
    
    //public AudioClip m_GameOverRestartSFX;

    private void Awake()
    {
        if (m_GameController == null)
        {
            m_GameController = this;
            GameObject.DontDestroyOnLoad(gameObject);
        }
        else
        {
            m_GameController.m_DestroyObjects = m_DestroyObjects;
            m_GameController.m_GameOverPanel = m_GameOverPanel;
            m_GameController.m_PauseMenuPanel = m_PauseMenuPanel;
            m_GameController.m_WinningPanel = m_WinningPanel;
            m_GameController.SetWinningPanel(false);
            m_GameController.m_Fade = null;
            m_GameController.m_RestartGameElements.Clear();
            if (CoinManager.Instance != null)
                m_GameController.AddRestartGameElement(CoinManager.Instance);
            if (PlayerHealthManager.Instance != null)
                m_GameController.AddRestartGameElement(PlayerHealthManager.Instance);
            GameObject.Destroy(gameObject);
            return;
        }
        SetGameOverPanel(false);
        SetWinningPanel(false);
    }

    public void RestartGame()
    {
        foreach (IRestartGameElement l_RestartGameElement in m_RestartGameElements)
            l_RestartGameElement.RestartGame();
    }

    public void AddRestartGameElement(IRestartGameElement l_RestartGameElement)
    {
        m_RestartGameElements.Add(l_RestartGameElement);
    }

    private void OnDestroy()
    {
        if (m_GameController == this)
            m_GameController = null;
    }
    
    public void Update()
    {
        if (m_GameOver || m_Won)
        {
            if (Keyboard.current[m_GameOverRestartKeyCode].wasPressedThisFrame)
                Restart();

            return;
        }

        if (Keyboard.current[m_PauseKeyCode].wasPressedThisFrame)
        {
            Pause(true);
        }
        
        //UpdateLaserAudio();
    }
    
    public void SetPlayer(MarioController player)
    {
        m_Player = player;
    }

    public MarioController GetPlayer()
    {
        return m_Player;
    }

    public Vector3 GetPlayerCenter()
    {
        return m_Player.m_CenterMario.position;
    }
    
    static public GameController GetGameController()
    {
        return m_GameController;
    }

    public void EnterLevel(string sceneName)
    {
        m_LastLevelPlayed = sceneName;
        SceneManager.LoadScene(sceneName);
    }
    
    public void ReturnToCastle(bool levelCompleted)
    {
        /*
        if (levelCompleted && !string.IsNullOrEmpty(m_LastLevelPlayed))
        {
            if (!m_CompletedLevels.Contains(m_LastLevelPlayed))
            {
                m_CompletedLevels.Add(m_LastLevelPlayed);
                m_StarsCount++;
            }
        }*/

        m_GameOver = false;
        m_Won = false;
        SceneManager.LoadScene("Castle");
    }
    
    public void Pause(bool pause)
    {
        if (pause)
        {
            Time.timeScale = 0f;
            m_PauseMenuPanel.SetActive(true);
            m_Player.DisableMovement(true);
        }
        else
        {
            Time.timeScale = 1f;
            m_PauseMenuPanel.SetActive(false);
            m_Player.DisableMovement(false);
        }
    }
    
    public void Resume()
    {
        Pause(false);
    }

    public void Exit()
    {
        Pause(false);
        if (SoundManager.Instance != null)
            SoundManager.Instance.StopMusic();
        else
            Debug.LogWarning("FMOD SoundManager is unavailable; cannot stop music on exit.", this);

        m_LastLevelPlayed = "";
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        
        SceneManager.LoadScene("MainMenu");
    }

    public void Restart()
    {
        bool l_WasGameOver = m_GameOver;
        string l_SceneName = SceneManager.GetActiveScene().name;
        m_GameOver = false;
        m_Won = false;
        SetGameOverPanel(false);
        Time.timeScale = 1f;
        PlayerHealthManager l_PlayerHealthManager = PlayerHealthManager.Instance;
        bool l_ReturnToMainMenu = l_WasGameOver &&
                                  l_PlayerHealthManager != null &&
                                  l_PlayerHealthManager.m_Lifes <= 0;
        if (l_PlayerHealthManager != null)
        {
            if (l_WasGameOver && l_PlayerHealthManager.m_Lifes > 0)
                l_PlayerHealthManager.RestartHealth();
            else
            {
                l_PlayerHealthManager.ResetRun();
                MarioController.ClearCheckpointProgress();
            }
        }
        else
            MarioController.ClearCheckpointProgress();

        string l_TargetSceneName = l_ReturnToMainMenu ? "MainMenu" : l_SceneName;
        if (l_ReturnToMainMenu)
        {
            m_LastLevelPlayed = "";
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        Fade l_Fade = m_Fade;
        if (l_Fade == null)
            l_Fade = FindObjectOfType<Fade>(true);

        if (l_Fade != null)
            StartCoroutine(l_Fade.FadeOut(() => SceneManager.LoadScene(l_TargetSceneName)));
        else
            SceneManager.LoadScene(l_TargetSceneName);
    }

    public void GameOver()
    {
        if (m_GameOver || m_Won)
            return;

        m_GameOver = true;
        if (m_Player != null)
            m_Player.SetGameOver(true);
        SetGameOverPanel(true);
        if (SoundManager.Instance != null)
            SoundManager.Instance.StopMusic();
        else
            Debug.LogWarning("FMOD SoundManager is unavailable; cannot stop music on game over.", this);

        Time.timeScale = 0f;
    }

    public void Win()
    {
        if (m_Won || m_GameOver)
            return;

        m_Won = true;
        if (m_Player != null)
            m_Player.SetGameOver(true);
        SetWinningPanel(true);
        Time.timeScale = 0f;
    }

    private void SetWinningPanel(bool active)
    {
        if (m_WinningPanel != null)
            m_WinningPanel.SetActive(active);
    }
    
    /*
    private void UpdateLaserAudio()
    {
        if (m_Player == null)
        {
            StopCurrentLaserAudio();
            return;
        }

        Turret l_ClosestTurret = null;
        float l_ClosestTurretDistance = float.MaxValue;

        foreach (Turret l_Turret in m_Turrets)
        {
            if (l_Turret == null || !l_Turret.IsLaserActive)
            {
                continue;
            }

            float l_Distance = (l_Turret.transform.position - m_Player.transform.position).sqrMagnitude;

            if (l_Distance < l_ClosestTurretDistance)
            {
                l_ClosestTurretDistance = l_Distance;
                l_ClosestTurret = l_Turret;
            }
        }

        WallLaser l_ClosestWallLaser = null;
        float l_ClosestWallLaserDistance = float.MaxValue;

        foreach (WallLaser l_WallLaser in m_WallLasers)
        {
            if (l_WallLaser == null || !l_WallLaser.IsLaserActive)
            {
                continue;
            }

            float l_Distance =(l_WallLaser.transform.position - m_Player.transform.position).sqrMagnitude;

            if (l_Distance < l_ClosestWallLaserDistance)
            {
                l_ClosestWallLaserDistance = l_Distance;
                l_ClosestWallLaser = l_WallLaser;
            }
        }

        if (l_ClosestTurret != null && l_ClosestTurretDistance > l_ClosestTurret.LaserAudioMaxDistance * l_ClosestTurret.LaserAudioMaxDistance)
        {
            l_ClosestTurret = null;
        }

        if (l_ClosestWallLaser != null && l_ClosestWallLaserDistance > l_ClosestWallLaser.LaserAudioMaxDistance * l_ClosestWallLaser.LaserAudioMaxDistance)
        {
            l_ClosestWallLaser = null;
        }

        if (l_ClosestTurret != null && l_ClosestWallLaser != null)
        {
            if (l_ClosestWallLaserDistance < l_ClosestTurretDistance)
            {
                l_ClosestTurret = null;
            }
            else
            {
                l_ClosestWallLaser = null;
            }
        }

        if (l_ClosestTurret == null && l_ClosestWallLaser == null)
        {
            StopCurrentLaserAudio();
            return;
        }

        if (m_CurrentTurretLaserAudio == l_ClosestTurret && m_CurrentWallLaserAudio == l_ClosestWallLaser)
        {
            return;
        }

        StopCurrentLaserAudio();

        if (l_ClosestTurret != null)
        {
            m_CurrentTurretLaserAudio = l_ClosestTurret;
            l_ClosestTurret.StartLaserAudio();
        }
        else
        {
            m_CurrentWallLaserAudio = l_ClosestWallLaser;
            l_ClosestWallLaser.StartLaserAudio();
        }
    }

    private void StopCurrentLaserAudio()
    {
        if (m_CurrentTurretLaserAudio != null)
        {
            m_CurrentTurretLaserAudio.StopLaserAudio();
            m_CurrentTurretLaserAudio = null;
        }

        if (m_CurrentWallLaserAudio != null)
        {
            m_CurrentWallLaserAudio.StopLaserAudio();
            m_CurrentWallLaserAudio = null;
        }
    } */

    
    public void SetGameOver()
    {
        if (m_GameOver)
            return;

        m_GameOver = true;
        //StopCurrentLaserAudio();
        SetGameOverPanel(true);
        //m_Player.SetGameOver(true);

        /*
        foreach (Turret l_Turret in m_Turrets)
        {
            if (l_Turret != null)
            {
                l_Turret.StopLaserAudio();
            }
        }

        foreach (WallLaser l_WallLaser in m_WallLasers)
        {
            if (l_WallLaser != null)
            {
                l_WallLaser.StopLaserAudio();
            }
        }

        foreach (RefractionCube l_RefractionCube in m_RefractionCubes)
        {
            if (l_RefractionCube != null)
            {
                l_RefractionCube.StopRefractionAudio();
            }
        }*/
    }

    void SetGameOverPanel(bool active)
    {
        if (m_GameOverPanel != null)
            m_GameOverPanel.SetActive(active);
    }
    
    public string GetLastLevelPlayed()
    {
        return m_LastLevelPlayed;
    }
    
    public void SetLastLevelPlayed(string levelName)
    {
        m_LastLevelPlayed = levelName;
    }
    
    /*
    public void AddTurret(Turret turret)
    {
        m_Turrets.Add(turret);
    }

    public List<Turret> GetTurrets()
    {
        return m_Turrets;
    }

    public void AddWallLaser(WallLaser wallLaser)
    {
        m_WallLasers.Add(wallLaser);
    }

    public List<WallLaser> GetWallLasers()
    {
        return m_WallLasers;
    }
    
    public void AddCompanion(Companion companion)
    {
        m_Companions.Add(companion);
    }

    public List<Companion> GetCompanions()
    {
        return m_Companions;
    }
    
    public void AddRefractionCube(RefractionCube refractionCube)
    {
        m_RefractionCubes.Add(refractionCube);
    }
    
    public List<RefractionCube> GetRefractionCubes()
    {
        return m_RefractionCubes;
    }
    */
    public void SetFade(Fade fade)
    {
        m_Fade = fade;
    }
    
    public Fade GetFade()
    {
        return m_Fade;
    }
}
