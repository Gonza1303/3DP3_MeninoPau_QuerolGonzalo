using UnityEngine;

public class KoopaShell : MonoBehaviour, IRestartGameElement
{
    private enum TState
    {
        STOPPED,
        CARRIED,
        MOVING
    }

    [SerializeField] private float m_KickSpeed = 12f;
    [SerializeField] private float m_ThrowSpeed = 14f;
    [SerializeField] private float m_ThrowUpwardSpeed = 1.5f;
    [SerializeField] private float m_MaxSpeedDuration = 5f;
    [SerializeField] private float m_Slowdown = 2f;
    [SerializeField] private float m_BounceFactor = 0.75f;
    [SerializeField] private float m_StopSpeed = 0.15f;
    [SerializeField] private float m_PlayerHitCooldown = 0.75f;
    [SerializeField] private Vector3 m_CarryOffset = new Vector3(0f, 0f, 0.8f);

    private Rigidbody m_Rigidbody;
    private Collider m_Collider;
    private TState m_State = TState.STOPPED;
    private Vector3 m_VelocityBeforeCollision;
    private Vector3 m_MovementDirection;
    private float m_TargetHorizontalSpeed;
    private float m_NextPlayerHitTime;
    private float m_MovingDuration;

    public bool IsMoving => m_State == TState.MOVING;
    public bool CanBePickedUp => isActiveAndEnabled && m_State == TState.STOPPED;

    private void Awake()
    {
        CacheComponents();
    }

    private void Start()
    {
        GameController.GetGameController().AddRestartGameElement(this);
    }

    private void CacheComponents()
    {
        if (m_Rigidbody == null)
        {
            m_Rigidbody = GetComponent<Rigidbody>();
            m_Rigidbody.constraints |= RigidbodyConstraints.FreezeRotation;
            m_Rigidbody.linearDamping = 0f;
            m_Rigidbody.angularVelocity = Vector3.zero;
        }
        if (m_Collider == null)
            m_Collider = GetComponent<Collider>();
    }

    public void DropAt(Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(position, rotation);
        gameObject.SetActive(true);
        transform.SetParent(null, true);

        m_State = TState.STOPPED;
        m_MovingDuration = 0f;
        m_TargetHorizontalSpeed = 0f;
        m_MovementDirection = Vector3.zero;
        m_Rigidbody.isKinematic = false;
        m_Rigidbody.linearVelocity = Vector3.zero;
        m_Rigidbody.angularVelocity = Vector3.zero;
        m_Collider.enabled = true;
    }

    public bool TryPickUp(Transform holdPoint)
    {
        if (!CanBePickedUp || holdPoint == null)
            return false;

        m_State = TState.CARRIED;
        m_Rigidbody.linearVelocity = Vector3.zero;
        m_Rigidbody.isKinematic = true;
        m_Collider.enabled = false;
        transform.SetParent(holdPoint, false);
        transform.localPosition = m_CarryOffset;
        transform.localRotation = Quaternion.identity;
        return true;
    }

    public void Throw(Vector3 direction)
    {
        if (m_State != TState.CARRIED)
            return;

        transform.SetParent(null, true);
        m_Collider.enabled = true;
        m_Rigidbody.isKinematic = false;
        StartMoving(direction.normalized * m_ThrowSpeed + Vector3.up * m_ThrowUpwardSpeed);
    }

    public bool HandlePlayerContact(Vector3 playerPosition, bool stomped)
    {
        if (stomped)
        {
            if (IsMoving)
                Stop();
            else
                KickAwayFrom(playerPosition);

            return false;
        }

        if (m_State == TState.STOPPED)
        {
            KickAwayFrom(playerPosition);
            m_NextPlayerHitTime = Time.time + m_PlayerHitCooldown;
            return true;
        }

        if (!IsMoving || Time.time < m_NextPlayerHitTime)
            return false;

        m_NextPlayerHitTime = Time.time + m_PlayerHitCooldown;
        return true;
    }

    public void RestartGame()
    {
        CacheComponents();
        transform.SetParent(null, true);
        m_State = TState.STOPPED;
        m_NextPlayerHitTime = 0f;
        m_MovingDuration = 0f;
        m_TargetHorizontalSpeed = 0f;
        m_MovementDirection = Vector3.zero;
        m_Rigidbody.linearVelocity = Vector3.zero;
        m_Rigidbody.isKinematic = false;
        m_Collider.enabled = true;
        gameObject.SetActive(false);
    }

    private void FixedUpdate()
    {
        if (!IsMoving)
            return;

        m_MovingDuration += Time.fixedDeltaTime;
        if (m_MovingDuration < m_MaxSpeedDuration)
        {
            m_Rigidbody.linearVelocity = new Vector3(
                m_MovementDirection.x * m_TargetHorizontalSpeed,
                m_Rigidbody.linearVelocity.y,
                m_MovementDirection.z * m_TargetHorizontalSpeed);
            m_VelocityBeforeCollision = m_Rigidbody.linearVelocity;
            return;
        }

        Vector3 l_HorizontalVelocity = new Vector3(
            m_Rigidbody.linearVelocity.x,
            0f,
            m_Rigidbody.linearVelocity.z);
        l_HorizontalVelocity = Vector3.MoveTowards(
            l_HorizontalVelocity,
            Vector3.zero,
            m_Slowdown * Time.fixedDeltaTime);
        m_Rigidbody.linearVelocity = new Vector3(
            l_HorizontalVelocity.x,
            m_Rigidbody.linearVelocity.y,
            l_HorizontalVelocity.z);

        if (l_HorizontalVelocity.sqrMagnitude <= m_StopSpeed * m_StopSpeed)
        {
            m_Rigidbody.linearVelocity = new Vector3(
                0f,
                m_Rigidbody.linearVelocity.y,
                0f);
            m_State = TState.STOPPED;
        }

        m_VelocityBeforeCollision = m_Rigidbody.linearVelocity;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (TryCollectCoin(collision.collider))
            return;

        if (collision.collider.GetComponentInParent<MarioController>() != null ||
            collision.collider.CompareTag("Player"))
        {
            if (IsMoving)
                KeepMovingInCurrentDirection();
            return;
        }

        if (!IsMoving)
            return;

        Enemy l_Enemy = collision.collider.GetComponentInParent<Enemy>();
        if (l_Enemy != null)
        {
            l_Enemy.Kill();
            return;
        }

        ContactPoint l_Contact = collision.GetContact(0);
        Vector3 l_WallNormal = new Vector3(l_Contact.normal.x, 0f, l_Contact.normal.z);
        if (l_WallNormal.sqrMagnitude < 0.25f)
            return;

        Vector3 l_HorizontalVelocity = new Vector3(
            m_VelocityBeforeCollision.x,
            0f,
            m_VelocityBeforeCollision.z);
        Vector3 l_BounceVelocity = Vector3.Reflect(
            l_HorizontalVelocity,
            l_WallNormal.normalized);
        if (l_BounceVelocity.sqrMagnitude == 0f)
            return;

        m_MovementDirection = l_BounceVelocity.normalized;
        float l_BounceSpeed = m_TargetHorizontalSpeed;
        if (m_MovingDuration >= m_MaxSpeedDuration)
            l_BounceSpeed = l_BounceVelocity.magnitude * m_BounceFactor;

        m_Rigidbody.linearVelocity = new Vector3(
            m_MovementDirection.x * l_BounceSpeed,
            m_Rigidbody.linearVelocity.y,
            m_MovementDirection.z * l_BounceSpeed);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryCollectCoin(other);
    }

    private bool TryCollectCoin(Collider other)
    {
        CoinItem l_Coin = other.GetComponentInParent<CoinItem>();
        if (l_Coin == null || !l_Coin.CanPick())
            return false;

        l_Coin.Pick();
        return true;
    }

    private void KeepMovingInCurrentDirection()
    {
        float l_HorizontalSpeed = m_TargetHorizontalSpeed;
        if (m_MovingDuration >= m_MaxSpeedDuration)
        {
            l_HorizontalSpeed = new Vector2(
                m_VelocityBeforeCollision.x,
                m_VelocityBeforeCollision.z).magnitude;
        }

        m_Rigidbody.linearVelocity = new Vector3(
            m_MovementDirection.x * l_HorizontalSpeed,
            m_Rigidbody.linearVelocity.y,
            m_MovementDirection.z * l_HorizontalSpeed);
    }

    private void KickAwayFrom(Vector3 playerPosition)
    {
        Vector3 l_Direction = transform.position - playerPosition;
        l_Direction.y = 0f;
        if (l_Direction.sqrMagnitude < 0.001f)
            l_Direction = transform.forward;
        l_Direction.Normalize();

        transform.SetParent(null, true);
        m_Collider.enabled = true;
        m_Rigidbody.isKinematic = false;
        StartMoving(l_Direction * m_KickSpeed + Vector3.up * m_ThrowUpwardSpeed);
    }

    private void Stop()
    {
        m_Rigidbody.linearVelocity = Vector3.zero;
        m_MovingDuration = 0f;
        m_TargetHorizontalSpeed = 0f;
        m_MovementDirection = Vector3.zero;
        m_State = TState.STOPPED;
    }

    private void StartMoving(Vector3 velocity)
    {
        m_Rigidbody.linearVelocity = velocity;
        m_Rigidbody.angularVelocity = Vector3.zero;

        Vector3 l_HorizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
        m_TargetHorizontalSpeed = l_HorizontalVelocity.magnitude;
        m_MovementDirection = l_HorizontalVelocity.sqrMagnitude > 0f
            ? l_HorizontalVelocity.normalized
            : transform.forward;
        m_MovingDuration = 0f;
        m_VelocityBeforeCollision = velocity;
        m_State = TState.MOVING;
    }
}
