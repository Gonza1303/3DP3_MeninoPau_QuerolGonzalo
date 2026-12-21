using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;
using FMODUnity;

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
    public GameObject m_VideoAudio;

    private StudioEventEmitter m_AudioEmitter;
    private bool m_AlreadyEntered;
    private bool m_AlreadyActive;
    private float m_LastSyncTime = -1f;

    void Start()
    {
        if (m_VideoPlayer == null)
            m_VideoPlayer = GetComponent<VideoPlayer>();

        if (m_VideoAudio != null)
            m_AudioEmitter = m_VideoAudio.GetComponent<StudioEventEmitter>();

        string videoPath = Path.Combine(Application.streamingAssetsPath, m_VideoFileName);

        m_VideoPlayer.source = VideoSource.Url;
        m_VideoPlayer.url = videoPath;

        m_VideoPlayer.loopPointReached += OnVideoFinished;

        StopVideoAudio();
        m_VideoPlayer.Prepare();
    }

    private void OnDisable()
    {
        if (m_VideoPlayer != null)
            m_VideoPlayer.loopPointReached -= OnVideoFinished;

        StopVideoAudio();
    }

    void Update()
    {
        if (Keyboard.current[m_ReturnToCastleKey].wasPressedThisFrame)
        {
            SwitchCamera(false);
            m_VideoPlayer.Pause();
            PauseVideoAudio(true);
            SetPlayerMovementDisabled(false);

            if (m_AlreadyActive)
            {
                m_AlreadyActive = false;
                if (m_Particles != null)
                    m_Particles.SetActive(true);
            }
            else
            {
                m_AlreadyEntered = false;
                m_AlreadyActive = false;
                StopVideoAudio();
                ReturnToCastle();
            }
        }

        if (m_AlreadyEntered && !m_AlreadyActive && Keyboard.current[m_StartVideoKey].wasPressedThisFrame)
        {
            m_AlreadyActive = true;
            SwitchCamera(true);
            if (m_Particles != null)
                m_Particles.SetActive(false);

            PlayVideoAudio();
            m_VideoPlayer.Play();
            SetPlayerMovementDisabled(true);
            m_LastSyncTime = Time.unscaledTime;
        }

        if (m_AlreadyActive && m_VideoPlayer.isPlaying)
        {
            SyncAudioWithVideo();

            if (Keyboard.current[m_StopVideoKey].wasPressedThisFrame)
            {
                m_VideoPlayer.Pause();
                PauseVideoAudio(true);
            }
        }
        else if (m_AlreadyActive && !m_VideoPlayer.isPlaying)
        {
            if (Keyboard.current[m_StopVideoKey].wasPressedThisFrame)
            {
                PauseVideoAudio(false);
                m_VideoPlayer.Play();
                m_LastSyncTime = Time.unscaledTime;
            }
        }

        if (m_AlreadyActive)
        {
            if (Keyboard.current[m_VideoForwardKey].wasPressedThisFrame)
                SeekVideo(5d);
            else if (Keyboard.current[m_VideoBackwardKey].wasPressedThisFrame)
                SeekVideo(-5d);
        }
    }

    private void SyncAudioWithVideo()
    {
        if (m_AudioEmitter == null || !m_AudioEmitter.EventInstance.isValid())
            return;

        if (Time.unscaledTime - m_LastSyncTime < 2f)
            return;

        m_AudioEmitter.EventInstance.getTimelinePosition(out int audioPosMs);
        int videoPosMs = Mathf.RoundToInt((float)(m_VideoPlayer.time * 1000d));

        if (Mathf.Abs(videoPosMs - audioPosMs) > 150)
        {
            m_AudioEmitter.EventInstance.setTimelinePosition(videoPosMs);
            m_LastSyncTime = Time.unscaledTime;
        }
    }

    private void PlayVideoAudio()
    {
        if (m_VideoAudio != null && !m_VideoAudio.activeSelf)
            m_VideoAudio.SetActive(true);

        if (m_AudioEmitter == null)
            return;

        if (!m_AudioEmitter.IsPlaying())
            m_AudioEmitter.Play();
        else
            m_AudioEmitter.EventInstance.setPaused(false);

        if (m_AudioEmitter.EventInstance.isValid())
        {
            int videoPosMs = Mathf.RoundToInt((float)(m_VideoPlayer.time * 1000d));
            m_AudioEmitter.EventInstance.setTimelinePosition(videoPosMs);
        }
    }

    private void PauseVideoAudio(bool paused)
    {
        if (m_AudioEmitter != null && m_AudioEmitter.EventInstance.isValid())
        {
            m_AudioEmitter.EventInstance.setPaused(paused);
        }
    }

    private void StopVideoAudio()
    {
        if (m_AudioEmitter != null)
            m_AudioEmitter.Stop();

        if (m_VideoAudio != null && m_VideoAudio.activeSelf)
            m_VideoAudio.SetActive(false);
    }

    private void SeekVideo(double offset)
    {
        double targetTime = m_VideoPlayer.time + offset;
        if (targetTime < 0d)
            targetTime = 0d;

        double videoLength = m_VideoPlayer.length;
        if (videoLength > 0d && targetTime > videoLength)
            targetTime = videoLength;

        m_VideoPlayer.time = targetTime;

        if (m_AudioEmitter != null && m_AudioEmitter.EventInstance.isValid())
        {
            int positionMs = Mathf.RoundToInt((float)(targetTime * 1000d));
            m_AudioEmitter.EventInstance.setTimelinePosition(positionMs);
            m_LastSyncTime = Time.unscaledTime;
        }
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
        StopVideoAudio();
        SetPlayerMovementDisabled(false);
        SwitchCamera(false);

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
        GameController gc = GameController.GetGameController();
        if (gc != null)
        {
            gc.ReturnToCastle(true);
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("Castle");
        }
    }
}