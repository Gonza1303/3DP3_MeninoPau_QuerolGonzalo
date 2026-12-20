using FMODUnity;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(MarioController))]
public class MarioSFX : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private EventReference m_Footsteps;
    [SerializeField] private EventReference m_Run;
    [SerializeField] private EventReference m_Jump;
    [SerializeField] private EventReference m_BigJump;
    [SerializeField, Min(0f)] private float m_RunCooldown = 5f;

    [Header("Combat")]
    [SerializeField] private EventReference m_Punch;
    [SerializeField] private EventReference m_Effort;
    [SerializeField] private EventReference m_Scream;

    [Header("Other")]
    [SerializeField] private EventReference m_LevelStart;
    [SerializeField] private EventReference m_Idle;
    [SerializeField] private EventReference m_CameraSFX;
    [SerializeField, Min(1f)] private float m_IdleInterval = 15f;
    [SerializeField, Min(0f)] private float m_CameraCooldown = 3f;
    [SerializeField, Min(0f)] private float m_CameraTurnThreshold = 1f;

    private MarioController m_Mario;
    private Animator m_Animator;
    private PlayerHealthManager m_Health;
    private Camera m_Camera;
    private int m_PreviousHealth;
    private float m_NextFootstepTime;
    private float m_NextRunTime;
    private float m_NextIdleTime;
    private float m_NextCameraTime;
    private Quaternion m_PreviousCameraRotation;

    private void Awake()
    {
        m_Mario = GetComponent<MarioController>();
        m_Animator = GetComponent<Animator>();
        m_Camera = m_Mario.m_Camera;
    }

    private void OnEnable()
    {
        m_Mario.OnJumped += PlayJump;
        m_Mario.OnWallJumped += PlayEffort;
        m_Mario.OnEnemyBounce += PlayBounce;
        m_Mario.OnPunched += PlayPunch;

        m_Health = PlayerHealthManager.Instance;
        if (m_Health != null)
        {
            m_PreviousHealth = m_Health.CurrentHealth;
            m_Health.OnHealthUpdated += OnHealthChanged;
        }

        if (m_Camera != null)
            m_PreviousCameraRotation = m_Camera.transform.rotation;
    }

    private void Start()
    {
        Play(m_LevelStart, "event:/SFX/Mario/LevelStart");
        m_NextIdleTime = Time.time + m_IdleInterval;
    }

    private void OnDisable()
    {
        if (m_Mario != null)
        {
            m_Mario.OnJumped -= PlayJump;
            m_Mario.OnWallJumped -= PlayEffort;
            m_Mario.OnEnemyBounce -= PlayBounce;
            m_Mario.OnPunched -= PlayPunch;
        }

        if (m_Health != null)
            m_Health.OnHealthUpdated -= OnHealthChanged;
    }

    private void Update()
    {
        if (m_Health != null && m_Health.IsDead())
            return;

        float l_Speed = m_Animator.GetFloat("Speed");
        if (m_Mario.m_IsGrounded && l_Speed > 0f)
        {
            if (l_Speed >= 0.9f && Time.time >= m_NextRunTime)
            {
                Play(m_Run, "event:/SFX/Mario/Run");
                m_NextRunTime = Time.time + m_RunCooldown;
            }
        }
        else
            m_NextFootstepTime = Time.time;

        if (m_Mario.m_IsIdle && Time.time >= m_NextIdleTime)
        {
            Play(m_Idle, "event:/SFX/Mario/Idle");
            m_NextIdleTime = Time.time + m_IdleInterval;
        }
        else if (!m_Mario.m_IsIdle)
            m_NextIdleTime = Time.time + m_IdleInterval;

        if (m_Camera != null)
        {
            float l_CameraTurn = Quaternion.Angle(
                m_PreviousCameraRotation,
                m_Camera.transform.rotation);
            if (l_CameraTurn >= m_CameraTurnThreshold && Time.time >= m_NextCameraTime)
            {
                Play(m_CameraSFX, "event:/SFX/Mario/Camera");
                m_NextCameraTime = Time.time + m_CameraCooldown;
            }

            m_PreviousCameraRotation = m_Camera.transform.rotation;
        }
    }

    private void OnHealthChanged(int health)
    {
        if (health < m_PreviousHealth)
        {
            if (health <= 0)
                Play(m_Scream, "event:/SFX/Mario/Scream");
            else
                Play(m_Effort, "event:/SFX/Mario/Effort");
        }

        m_PreviousHealth = health;
    }

    private void PlayJump(int jumpId)
    {
        if (jumpId >= 2)
            Play(m_BigJump, "event:/SFX/Mario/BigJump");
        else
            Play(m_Jump, "event:/SFX/Mario/Jump");
    }

    private void PlayBounce()
    {
        Play(m_Jump, "event:/SFX/Mario/Jump");
    }

    private void PlayEffort()
    {
        Play(m_Effort, "event:/SFX/Mario/Effort");
    }

    private void PlayPunch(int punchId)
    {
        Play(m_Punch, "event:/SFX/Mario/Punch");
    }

    private void Play(EventReference sound, string fallbackPath)
    {
        if (!sound.IsNull)
            RuntimeManager.PlayOneShot(sound, transform.position);
        else
            RuntimeManager.PlayOneShot(fallbackPath, transform.position);
    }
}
