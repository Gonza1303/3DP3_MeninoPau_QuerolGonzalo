using FMODUnity;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(KoopaEnemy))]
public class KoopaSFX : MonoBehaviour
{
    [Header("Idle")]
    [SerializeField] private EventReference m_Idle;
    [SerializeField, Min(1f)] private float m_IdleInterval = 12f;
    [SerializeField, Min(0f)] private float m_IdleDistance = 10f;

    [Header("Combat")]
    [SerializeField] private EventReference m_ReceiveHit;
    [SerializeField] private EventReference m_Death;
    [SerializeField] private EventReference m_HitMario;
    [SerializeField] private EventReference m_KillMario;

    private KoopaEnemy m_Koopa;
    private Transform m_Player;

    private void Awake() => m_Koopa = GetComponent<KoopaEnemy>();

    private void OnEnable()
    {
        m_Koopa.OnPatrolStarted += StartIdle;
        m_Koopa.OnAlerted += StopIdle;
        m_Koopa.OnReceivedHit += PlayReceiveHit;
        m_Koopa.OnDied += PlayDeath;
        m_Koopa.OnHitMario += PlayHitMario;
        m_Koopa.OnKilledMario += PlayKillMario;
        SetIdle(true);
    }

    private void OnDisable()
    {
        CancelInvoke();
        if (m_Koopa == null)
            return;

        m_Koopa.OnPatrolStarted -= StartIdle;
        m_Koopa.OnAlerted -= StopIdle;
        m_Koopa.OnReceivedHit -= PlayReceiveHit;
        m_Koopa.OnDied -= PlayDeath;
        m_Koopa.OnHitMario -= PlayHitMario;
        m_Koopa.OnKilledMario -= PlayKillMario;
    }

    private void StartIdle() => SetIdle(true);
    private void StopIdle() => SetIdle(false);

    public void SetIdle(bool idle)
    {
        CancelInvoke(nameof(TryPlayIdle));
        if (idle && isActiveAndEnabled)
            InvokeRepeating(nameof(TryPlayIdle), m_IdleInterval, m_IdleInterval);
    }

    private void TryPlayIdle()
    {
        // The current FMOD event is 2D, so distant Koopas need a distance check.
        if (m_Player == null)
        {
            GameObject l_Player = GameObject.FindGameObjectWithTag("Player");
            if (l_Player == null) return;
            m_Player = l_Player.transform;
        }

        if ((m_Player.position - transform.position).sqrMagnitude <= m_IdleDistance * m_IdleDistance)
            Play(m_Idle, "event:/SFX/Koopa/Idle");
    }

    private void PlayReceiveHit()
    {
        SetIdle(false);
        Play(m_ReceiveHit, "event:/SFX/Koopa/ReceieveHit");
    }

    private void PlayHitMario() => Play(m_HitMario, "event:/SFX/Koopa/HitMario");
    private void PlayKillMario() => Play(m_KillMario, "event:/SFX/Koopa/KillMario");

    private void PlayDeath()
    {
        SetIdle(false);
        Play(m_Death, "event:/SFX/Koopa/Death");
    }

    private void Play(EventReference sound, string fallbackPath)
    {
        if (!isActiveAndEnabled)
            return;

        if (!sound.IsNull)
            RuntimeManager.PlayOneShot(sound, transform.position);
        else
            RuntimeManager.PlayOneShot(fallbackPath, transform.position);
    }
}
