using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

public class VideoTrigger : MonoBehaviour
{
    public VideoPlayer m_VideoPlayer;
    public string m_VideoFileName = "TetravexAiPs.mp4";
    
    public Key m_StartVideoKey = Key.Enter;
    public Key m_StopVideoKey = Key.Space;
    public Key m_ReturnToCastleKey = Key.Escape;
    public Key m_VideoForwardKey = Key.RightArrow;
    public Key m_VideoBackwardKey = Key.LeftArrow;
    
    public Camera m_PlayerCamera;
    public Camera m_CinemaCamera;

    public GameObject m_Particles;
    
    private bool m_AlreadyEntered;
    private bool m_AlreadyActive;

    void Start()
    {
        if (m_VideoPlayer == null)
            m_VideoPlayer = GetComponent<VideoPlayer>();

        string videoPath = Path.Combine(Application.streamingAssetsPath, m_VideoFileName);

        m_VideoPlayer.source = VideoSource.Url;
        m_VideoPlayer.url = videoPath;
        
        m_VideoPlayer.loopPointReached += OnVideoFinished;

        m_VideoPlayer.Prepare();
    }
    
    void Update()
    {
        if (Keyboard.current[m_ReturnToCastleKey].wasPressedThisFrame)
        {
            SwitchCamera(false);
            m_VideoPlayer.Pause();
            SetPlayerMovementDisabled(false);
            
            if (m_AlreadyActive)
            {
                m_AlreadyActive = false;
                m_Particles.SetActive(true);
            }
            else
            {
                m_AlreadyEntered = false;
                m_AlreadyActive = false;
                ReturnToCastle();
            }
        }
        
        if (m_AlreadyEntered && !m_AlreadyActive && Keyboard.current[m_StartVideoKey].wasPressedThisFrame)
        {
            m_AlreadyActive = true;
            SwitchCamera(true);
            m_Particles.SetActive(false);
            m_VideoPlayer.Play();
            SetPlayerMovementDisabled(true);
        }

        if (m_AlreadyActive && m_VideoPlayer.isPlaying)
        {
            if (Keyboard.current[m_StopVideoKey].wasPressedThisFrame)
            {
                m_VideoPlayer.Pause();
            }
        }
        
        else if (m_AlreadyActive && !m_VideoPlayer.isPlaying)
        {
            if (Keyboard.current[m_StopVideoKey].wasPressedThisFrame)
            {
                m_VideoPlayer.Play();
            }
        }

        if (m_AlreadyActive)
        {
            if (Keyboard.current[m_VideoForwardKey].wasPressedThisFrame)
            {
                SeekVideo(5d);
            }
            else if (Keyboard.current[m_VideoBackwardKey].wasPressedThisFrame)
            {
                SeekVideo(-5d);
            }
        }
    }

    private void SeekVideo(double offset)
    {
        double targetTime = m_VideoPlayer.time + offset;
        if (targetTime < 0d)
        {
            targetTime = 0d;
        }

        double videoLength = m_VideoPlayer.length;
        if (videoLength > 0d && targetTime > videoLength)
        {
            targetTime = videoLength;
        }

        m_VideoPlayer.time = targetTime;
    }
    
    private void OnTriggerEnter(Collider collision)
    {
        if (collision.CompareTag("Player") && !m_AlreadyActive)
        {
            m_AlreadyEntered = true;
        }
    }
    
    private void OnTriggerExit(Collider collision)
    {
        if (collision.CompareTag("Player") && !m_AlreadyActive)
        {
            m_AlreadyEntered = false;
        }
    }

    void OnVideoFinished(VideoPlayer videoPlayer)
    {
        SetPlayerMovementDisabled(false);
        SwitchCamera(false);

        // Quan s'acaben els 35 minuts, tornem automàticament al castell
        ReturnToCastle();
    }

    private void SetPlayerMovementDisabled(bool disabled)
    {
        
        GameController.GetGameController().GetPlayer().DisableMovement(disabled);
    }
    
    bool IsVideoPlaying()
    {
        return m_VideoPlayer.isPlaying;
    }
    
    void SwitchCamera(bool watchingMovie)
    {
        m_CinemaCamera.gameObject.SetActive(watchingMovie);
        m_PlayerCamera.gameObject.SetActive(!watchingMovie);
    }

    void ReturnToCastle()
    {
        // Fem servir el teu GameController existent perquè el Mario surti davant del quadre
        GameController gc = GameController.GetGameController();
        if (gc != null)
        {
            gc.ReturnToCastle( true);
        }
        else
        {
            // Fallback per si proves aquesta escena sola sense venir des del castell
            UnityEngine.SceneManagement.SceneManager.LoadScene("Castle");
        }
    }
}