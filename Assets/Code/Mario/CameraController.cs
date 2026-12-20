using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class CameraController : MonoBehaviour
{
    public float m_YawSpeed = 180.0f;   
    public float m_PitchSpeed = 90.0f;
    public float m_MaxPitch = 80.0f;
    public float m_MinPitch = -80.0f;
    float m_Yaw = 0.0f;
    float m_Pitch = 0.0f;
    public Transform m_LookAt;
    [SerializeField] private Transform m_IdleWaypoint;
    public float m_MinDistance = 5.0f;
    public float m_MaxDistance = 8.0f;
    [SerializeField] private float m_IdleTransitionDuration = 1.2f;

    public LayerMask m_LayerMask;
    public float m_AvoidWallsDistance = 5.0f;
    private bool m_IsTransitioningToIdleWaypoint;
    private float m_IdleTransitionElapsed;
    private float m_IdleStartYaw;
    private float m_IdleStartPitch;
    private float m_IdleTargetYaw;
    private float m_IdleTargetPitch;
    private float m_IdleTransitionDistance;

    [SerializeField] private float m_CancelMouseThreshold = 0.1f;
    private float m_IdleStartDistance;
    private float m_IdleTargetDistance;

    public bool TryMoveToIdleWaypoint()
    {
        if (m_IdleWaypoint == null || m_LookAt == null)
            return false;

        Vector3 l_Offset = m_IdleWaypoint.position - m_LookAt.position;
        Vector3 l_Direction = l_Offset.normalized;

        m_IdleStartYaw = m_Yaw;
        m_IdleStartPitch = m_Pitch;
        m_IdleTargetYaw = Mathf.Atan2(l_Direction.z, l_Direction.x) * Mathf.Rad2Deg;
        m_IdleTargetPitch = Mathf.Clamp(
            Mathf.Asin(Mathf.Clamp(l_Direction.y, -1.0f, 1.0f)) * Mathf.Rad2Deg,
            m_MinPitch,
            m_MaxPitch
        );

        m_IdleStartDistance = Mathf.Clamp(
            Vector3.Distance(m_LookAt.position, transform.position),
            m_MinDistance,
            m_MaxDistance
        );
        m_IdleTargetDistance = Mathf.Clamp(l_Offset.magnitude, m_MinDistance, m_MaxDistance);
        m_IdleTransitionDistance = m_IdleStartDistance;

        m_IdleTransitionElapsed = 0f;
        m_IsTransitioningToIdleWaypoint = true;

        return true;
    }

    public void CancelIdleWaypointTransition()
    {
        m_IsTransitioningToIdleWaypoint = false;
    }

    void Start()
    {
        if (m_LookAt == null)
            return;

        Vector3 l_Direction = (transform.position - m_LookAt.position).normalized;
        m_Yaw = Mathf.Atan2(l_Direction.z, l_Direction.x) * Mathf.Rad2Deg;
        m_Pitch = Mathf.Asin(Mathf.Clamp(l_Direction.y, -1.0f, 1.0f)) * Mathf.Rad2Deg;
    }

    void LateUpdate()
    {
        if (m_LookAt == null)
            return;

        Vector2 l_MouseDelta = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;

        if (m_IsTransitioningToIdleWaypoint)
        {
            if (l_MouseDelta.sqrMagnitude > m_CancelMouseThreshold * m_CancelMouseThreshold)
            {
                m_IsTransitioningToIdleWaypoint = false;
            }
            else
            {
                m_IdleTransitionElapsed += Time.deltaTime;
                float l_Progress = m_IdleTransitionDuration <= 0f
                    ? 1f
                    : Mathf.Clamp01(m_IdleTransitionElapsed / m_IdleTransitionDuration);
                float l_SmoothProgress = Mathf.SmoothStep(0f, 1f, l_Progress);

                m_Yaw = Mathf.LerpAngle(m_IdleStartYaw, m_IdleTargetYaw, l_SmoothProgress);
                m_Pitch = Mathf.Lerp(m_IdleStartPitch, m_IdleTargetPitch, l_SmoothProgress);
                m_IdleTransitionDistance = Mathf.Lerp(m_IdleStartDistance, m_IdleTargetDistance, l_SmoothProgress);

                if (l_Progress >= 1f)
                {
                    m_IsTransitioningToIdleWaypoint = false;
                }
            }
        }

        if (!m_IsTransitioningToIdleWaypoint)
        {
            m_Yaw -= l_MouseDelta.x * m_YawSpeed * Time.deltaTime;
            m_Pitch += l_MouseDelta.y * m_PitchSpeed * Time.deltaTime;
        }

        m_Pitch = Mathf.Clamp(m_Pitch, m_MinPitch, m_MaxPitch);
        
        float l_YawRadians = m_Yaw * Mathf.Deg2Rad;
        float l_PitchRadians = m_Pitch * Mathf.Deg2Rad;
        Vector3 l_Direction = new Vector3(Mathf.Cos(l_YawRadians) * Mathf.Cos(l_PitchRadians), Mathf.Sin(l_PitchRadians), Mathf.Sin(l_YawRadians) * Mathf.Cos(l_PitchRadians));
        float l_Distance = Vector3.Distance(m_LookAt.position, transform.position);
        float l_CameraDistance = m_IsTransitioningToIdleWaypoint
            ? m_IdleTransitionDistance
            : Mathf.Clamp(l_Distance, m_MinDistance, m_MaxDistance);
        Vector3 l_DesiredPosition = m_LookAt.position + l_Direction * l_CameraDistance;
        
        Ray l_Ray = new Ray(m_LookAt.position, l_Direction);
        if (Physics.Raycast(l_Ray, out RaycastHit l_RaycastHit, l_CameraDistance, m_LayerMask.value,
                QueryTriggerInteraction.Ignore))
        {
            l_DesiredPosition = l_RaycastHit.point - l_Direction * m_AvoidWallsDistance;
        }
        
        transform.position = l_DesiredPosition;

        transform.LookAt(m_LookAt.position);
    }
}
