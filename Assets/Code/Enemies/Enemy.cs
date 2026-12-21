using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public abstract class Enemy : MonoBehaviour, IRestartGameElement
{
    public event Action OnPatrolStarted;
    public event Action OnAlerted;
    public event Action OnReceivedHit;
    public event Action OnDied;
    public event Action OnHitMario;
    public event Action OnKilledMario;

    PlayerHealthManager m_PlayerHealth;

    private enum TState
    {
        IDLE = 0,
        PATROL,
        CHASE,
        HIT,
        DIE
    }

    protected NavMeshAgent m_NavMeshAgent;
    private TState m_CurrentState = TState.IDLE;
    private TState m_PreviousState;
    Animator m_Animator;

    [Header("Patrol")]
    public List<Transform> m_Waypoints;
    private int m_CurrentPatrolId;

    [Header("Alert")]
    public float m_AlertDistance = 10.0f;
    public float m_ViewDistance = 15.0f;
    public float m_ViewAngle = 90.0f;
    public float m_AlertRotationSpeed = 90.0f;
    public Transform m_EyesTransform;
    private float m_AlertRotation;
    public LayerMask m_ObstacleLayerMask;

    [Header("Chase")]
    public float m_MaxChaseDistance = 20.0f;
    public float m_ChaseSpeed = 10.0f;

    private Vector3 m_StartPosition;
    private Quaternion m_StartRotation;

    [Header("Hit")]
    public float m_HitDuration = 0.3f;
    private float m_HitTimer;
    private Vector3 m_RecoilVelocity;
    public float m_RecoilForce = 10.0f;

    [Header("Death")]
    private bool m_IsDying;
    private bool m_HasImpacted;

    protected virtual void Awake()
    {
        m_NavMeshAgent = GetComponent<NavMeshAgent>();
        m_Animator = GetComponent<Animator>();
        m_StartPosition = transform.position;
        m_StartRotation = transform.rotation;
    }

    protected virtual void Start()
    {
        SetIdleState();
        GameController.GetGameController().AddRestartGameElement(this);
        m_PlayerHealth = PlayerHealthManager.Instance;
    }

    protected virtual void Update()
    {
        switch (m_CurrentState)
        {
            case TState.IDLE:
                UpdateIdleState();
                break;
            case TState.PATROL:
                m_Animator.SetBool("Alert", false);
                UpdatePatrolState();
                break;
            case TState.CHASE:
                m_Animator.SetBool("Alert", true);  
                UpdateChaseState();
                break;
            case TState.HIT:
                UpdateHitState();
                break;
            case TState.DIE:
                UpdateDieState();
                break;
        }
    }

    protected virtual void SetIdleState()
    {
        m_CurrentState = TState.IDLE;
    }

    protected virtual void SetPatrolState()
    {
        bool l_WasPatrolling = m_CurrentState == TState.PATROL;
        m_CurrentState = TState.PATROL;
        if (!l_WasPatrolling)
            OnPatrolStarted?.Invoke();
        m_CurrentPatrolId = GetClosestPatrolWaypoint();
        m_NavMeshAgent.isStopped = false;
        m_NavMeshAgent.destination = m_Waypoints[m_CurrentPatrolId].position;
    }

    protected int GetClosestPatrolWaypoint()
    {
        int l_WaypointId = 0;
        float l_MaxDistance = 0.0f;

        for (int i = 0; i < m_Waypoints.Count; i++)
        {
            float l_Distance = (transform.position - m_Waypoints[i].position).sqrMagnitude;
            if (i == 0 || l_Distance < l_MaxDistance)
            {
                l_MaxDistance = l_Distance;
                l_WaypointId = i;
            }
        }

        return l_WaypointId;
    }

    protected virtual void SetChaseState()
    {
        bool l_WasChasing = m_CurrentState == TState.CHASE;
        m_CurrentState = TState.CHASE;
        m_NavMeshAgent.isStopped = false;
        if (!l_WasChasing)
            OnAlerted?.Invoke();
    }

    public virtual void SetHitState(Vector3 hitDirection)
    {
        if (m_CurrentState == TState.DIE || m_CurrentState == TState.HIT)
            return;

        m_PreviousState = m_CurrentState;
        m_CurrentState = TState.HIT;
        m_HitTimer = m_HitDuration;
        OnReceivedHit?.Invoke();

        hitDirection.y = 0.0f;
        m_RecoilVelocity = hitDirection.normalized * m_RecoilForce;

        m_NavMeshAgent.isStopped = true;
        m_NavMeshAgent.ResetPath();
    }

    public virtual void Kill()
    {
        if (m_CurrentState == TState.DIE)
            return;

        m_CurrentState = TState.DIE;
        OnDied?.Invoke();
        m_NavMeshAgent.isStopped = true;
        m_NavMeshAgent.velocity = Vector3.zero;
        m_NavMeshAgent.ResetPath();
        gameObject.SetActive(false);
    }

    public void NotifyPlayerHit(bool playerDies)
    {
        if (playerDies)
            OnKilledMario?.Invoke();
        else
            OnHitMario?.Invoke();
    }

    public virtual void RestartGame()
    {
        gameObject.SetActive(true);
        m_IsDying = false;
        m_HasImpacted = false;

        m_NavMeshAgent.enabled = true;
        m_CurrentState = TState.IDLE;
        m_PreviousState = TState.IDLE;
        m_CurrentPatrolId = 0;
        m_AlertRotation = 0.0f;
        transform.SetPositionAndRotation(m_StartPosition, m_StartRotation);
        m_NavMeshAgent.ResetPath();
        m_NavMeshAgent.isStopped = false;
    }

    protected virtual void UpdateIdleState()
    {
        SetPatrolState();
    }

    protected virtual void UpdatePatrolState()
    {
        if (SeesPlayer() && !m_PlayerHealth.IsDead())
        {
            SetChaseState();
            return;
        }
        if (HasArrivedToWaypoint())
        {
            MoveToNextWaypoint();
        }
    }

    protected bool HasArrivedToWaypoint()
    {
        return !m_NavMeshAgent.hasPath && !m_NavMeshAgent.pathPending;
    }

    protected void MoveToNextWaypoint()
    {
        m_CurrentPatrolId = (m_CurrentPatrolId + 1) % m_Waypoints.Count;
        m_NavMeshAgent.destination = m_Waypoints[m_CurrentPatrolId].position;
    }

    protected virtual bool SeesPlayer()
    {
        Vector3 l_DirectionToPlayer = GetPlayerPosition() - m_EyesTransform.position;

        if (l_DirectionToPlayer.magnitude > m_ViewDistance)
            return false;

        float l_DotProduct = Vector3.Dot(m_EyesTransform.forward, l_DirectionToPlayer.normalized);
        float l_CosEnemyEdgeConeAngle = Mathf.Cos(m_ViewAngle * 0.5f * Mathf.Deg2Rad);

        if (l_DotProduct < l_CosEnemyEdgeConeAngle)
            return false;

        bool l_HitObstacle = Physics.Raycast(
            m_EyesTransform.position,
            l_DirectionToPlayer.normalized,
            out RaycastHit l_Hit,
            l_DirectionToPlayer.magnitude,
            m_ObstacleLayerMask
        );

        return !l_HitObstacle;
    }

    protected Vector3 GetPlayerPosition()
    {
        return GameController.GetGameController().GetPlayerCenter();
    }

    protected virtual void UpdateChaseState()
    {
        Vector3 l_PlayerPosition = GetPlayerPosition();
        Vector3 l_DirectionToPlayer = l_PlayerPosition - transform.position;

        if (l_DirectionToPlayer.magnitude > m_MaxChaseDistance || m_PlayerHealth.IsDead())
        {
            SetPatrolState();
            return;
        }

        SetNextChasePosition(l_PlayerPosition, l_DirectionToPlayer);
    }

    protected virtual void SetNextChasePosition(Vector3 playerPosition, Vector3 directionToPlayer)
    {
        m_NavMeshAgent.destination = playerPosition;
    }

    protected virtual void UpdateHitState()
    {
        m_NavMeshAgent.Move(m_RecoilVelocity * Time.deltaTime);
        m_RecoilVelocity = Vector3.Lerp(m_RecoilVelocity, Vector3.zero, 5.0f * Time.deltaTime);

        m_HitTimer -= Time.deltaTime;
        if (m_HitTimer <= 0.0f)
            SetChaseState();
    }

    protected virtual void UpdateDieState()
    {
        m_CurrentState = TState.DIE;
    }

    protected virtual void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.gameObject.CompareTag("Player"))
        {
            GameController.GetGameController().GetPlayer().Recoil(hit.normal);
            SetHitState(hit.normal);
        }
    }

    protected virtual void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("PunchHitbox"))
            Kill();
    }
}
