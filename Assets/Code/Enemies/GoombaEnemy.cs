using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class GoombaEnemy : MonoBehaviour
{
    enum TState
    {
        IDLE = 0,
        PATROL,
        CHASE,
        HIT,
        DIE
    }
    
    private NavMeshAgent m_NavMeshAgent;
    private TState m_CurrentState = TState.IDLE;
    private TState m_PreviousState;
    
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
    
    private void Awake()
    {
        m_NavMeshAgent = GetComponent<NavMeshAgent>();
        m_StartPosition = transform.position;
        m_StartRotation = transform.rotation;
    }
    
    private void Start()
    {
        SetIdleState();
        GameController.GetGameController().AddEnemy(this);
    }
    
    private void Update()
    {
        Debug.Log("Current State: " + m_CurrentState);
        switch (m_CurrentState)
        {
            case TState.IDLE:
                UpdateIdleState();
                break;
            case TState.PATROL:
                UpdatePatrolState();
                break;
            case TState.CHASE:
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
    
    private void SetIdleState()
    {
        m_CurrentState = TState.IDLE;
    }
    
    private void SetPatrolState()
    {
        m_CurrentState = TState.PATROL;
        m_CurrentPatrolId = GetClosestPatrolWaypoint();
        m_NavMeshAgent.isStopped = false;
        m_NavMeshAgent.destination = m_Waypoints[m_CurrentPatrolId].position;
    }
    
    int GetClosestPatrolWaypoint()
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
    
    private void SetChaseState()
    {
        m_CurrentState = TState.CHASE;
        m_NavMeshAgent.isStopped = false;
    }

    public void SetHitState(Vector3 HitDirection)
    {
        if (m_CurrentState == TState.DIE || m_CurrentState == TState.HIT)
            return;

        m_PreviousState = m_CurrentState;
        m_CurrentState = TState.HIT;
        m_HitTimer = m_HitDuration;

        HitDirection.y = 0.0f;
        m_RecoilVelocity = HitDirection.normalized * m_RecoilForce;

        m_NavMeshAgent.isStopped = true;
        m_NavMeshAgent.ResetPath();
    }

    public void Kill()
    {
        m_CurrentState = TState.DIE;
        m_NavMeshAgent.isStopped = true;
        m_NavMeshAgent.velocity = Vector3.zero;
        m_NavMeshAgent.ResetPath();
        gameObject.SetActive(false);
    }
    
    public void Restart()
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
    
    private void UpdateIdleState()
    {
        SetPatrolState();
    }

    private void UpdatePatrolState()
    {
        if (SeesPlayer())
        {
            SetChaseState();
            return;
        }
        if (HasArrivedToWaypoint())
        {
            MoveToNextWaypoint();
        }
    }
    
    bool HasArrivedToWaypoint()
    {
        return !m_NavMeshAgent.hasPath &&  !m_NavMeshAgent.pathPending;
    }
    
    void MoveToNextWaypoint()
    {
        m_CurrentPatrolId = (m_CurrentPatrolId + 1) % m_Waypoints.Count;
        m_NavMeshAgent.destination = m_Waypoints[m_CurrentPatrolId].position;
    }
    
    bool SeesPlayer()
    {
        Vector3 l_DirectionToPlayer = GetPlayerPosition() - m_EyesTransform.position;
        
        if (l_DirectionToPlayer.magnitude > m_ViewDistance)
            return false;
        
        float l_DotProduct = Vector3.Dot(m_EyesTransform.forward,l_DirectionToPlayer.normalized);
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
    
    Vector3 GetPlayerPosition()
    {
        return GameController.GetGameController().GetPlayerCenter();
    }
    
    private void UpdateChaseState()
    {
        Vector3 l_PlayerPosition = GetPlayerPosition();
        Vector3 l_DirectionToPlayer = l_PlayerPosition - transform.position;

        if (l_DirectionToPlayer.magnitude > m_MaxChaseDistance)
        {
            SetPatrolState();
            return;
        }

        SetNextChasePosition(l_PlayerPosition, l_DirectionToPlayer);
    }
    
    void SetNextChasePosition(Vector3 playerPosition, Vector3 directionToPlayer)
    {
        m_NavMeshAgent.destination = playerPosition;
    }
    
    private void UpdateHitState()
    {
        m_NavMeshAgent.Move(m_RecoilVelocity * Time.deltaTime);
        m_RecoilVelocity = Vector3.Lerp(m_RecoilVelocity, Vector3.zero, 5.0f * Time.deltaTime);

        m_HitTimer -= Time.deltaTime;
        if (m_HitTimer <= 0.0f)
        {
            SetChaseState();
        }
    }
    
    private void UpdateDieState()
    {
        m_CurrentState = TState.DIE;
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.gameObject.tag == "Player")
        {
            GameController.GetGameController().GetPlayer().Recoil(hit.normal);
            SetHitState(hit.normal);
        }
    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "PunchHitbox")
        {
            Kill();
        }
    }
}
