using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class MarioController : MonoBehaviour, IRestartGameElement
{
    public event Action<int> OnJumped;
    public event Action OnWallJumped;
    public event Action OnEnemyBounce;
    public event Action<int> OnPunched;

    Vector3 m_StartPosition;
    Quaternion m_StartRotation;
    CharacterController m_CharacterController;
    Animator m_Animator;
    public Camera m_Camera;
    PlayerHealthManager m_PlayerHealth;

    [Header("Idle Detection")]
    [SerializeField] private float m_CameraResetTimeout = 5f;
    [SerializeField] private float m_SpecialIdleTimeout = 10f;
    [SerializeField] private float m_IdlePositionThreshold = 0.02f;
    [SerializeField] private float m_IdleMouseDeltaThreshold = 0.1f;
    [SerializeField] private string m_SpecialIdleTrigger = "SpecialIdle";
    public bool m_IsIdle { get; private set; }
    private CameraController m_CameraController;
    private bool m_HasSpecialIdleTrigger;
    private float m_CameraStillTimer;
    private float m_PlayerStillTimer;
    private bool m_CameraResetForIdle;
    private Vector3 m_LastPlayerPosition;

    [Header("HorizontalMovement")]
    public float m_WalkSpeed = 4.0f;
    public float m_RunSpeed = 8.0f;
    public float m_RotationLerpPct = 10.0f;
    private Vector3 m_HorizontalVelocity = Vector3.zero;
    bool m_LongJump = false;
    public float m_LongJumpVelocity = 4.0f;

    [Header("VerticalMovement")] public float m_VerticalSpeed;
    float m_Gravity = Physics.gravity.y;
    public float m_WallGravityReduction = 3.0f;
    public float m_MaxWallVelocity = 2.0f;

    [Header("Jump")] 
    public float m_JumpSpeed = 10.0f;
    public bool m_CanJump = true;
    public bool m_IsGrounded = true;
    public float m_AirControl = 2.0f;
    public float m_LastJumpFinishedTime = -10.0f;
    public bool m_IsJumping = false;
    public bool m_IsFalling = false;
    private int m_JumpId = 0;
    public float m_JumpComboTime = 0.5f;
    public float m_DoubleJumpSpeed = 3.5f;
    public float m_TripleJumpSpeed = 7.0f;

    [Header("WallJump")] public bool m_WallJump;
    public float m_WallJumpForce = 6.0f;
    public float m_WallJumpDamping = 4.0f;
    public Vector3 m_WallNormal = Vector3.zero;
    public Vector3 m_WallJumpVelocity = Vector3.zero;
    private float m_WallJumpTime = 0.0f;
    private bool m_CanMove = true;

    [Header("LongJump")] public float m_LongJumpVerticalVelocity = 2.0f;
    public int m_LongJumpId = 3;

    [Header("Punch")] public float m_LastPunchFinishedTime = 0.0f;
    bool m_IsPunching = false;
    private int m_PunchId = 0;
    public float m_PunchComboTime = 1.0f;

    [Header("Platform")] 
    public float m_PlatformMaxAngle = 30.0f;
    Collider m_AttachedPlatform;
    
    [Header("Bridge")]
    public float m_BridgeForce = 10.0f;
    
    [Header("Enemy")]
    public Transform m_CenterMario;
    public float m_MaxAngleToKillWithFeet = 30.0f;
    public float m_KillEnemyJumpSpeed = 8.0f;
    public float m_RecoilForce = 6.0f;
    public float m_RecoilVerticalSpeed = 3.0f;

    [Header("Koopa Shell")]
    [SerializeField] private Key m_ShellInteractionKeyControl = Key.E;
    [SerializeField] private Transform m_ShellHoldPoint;
    [SerializeField] private float m_ShellPickupRange = 1.5f;
    private KoopaShell m_HeldShell;

    [Header("Checkpoint Positions")]
    public List<Transform> m_Checkpoints = new List<Transform>();
    public List<GameObject> m_CheckpointDoors = new List<GameObject>();
    [SerializeField] private AudioClip m_CheckPointSFX;
    private int m_CurrentCheckpointIndex = -1;
    private static string s_CheckpointScene;
    private static int s_CheckpointIndex = -1;

    [Header("Input")] public Key m_RightKeyControl = Key.D;
    public Key m_LeftKeyControl = Key.A;
    public Key m_ForwardKeyControl = Key.W;
    public Key m_BackwardKeyControl = Key.S;
    public Key m_RunKeyControl = Key.LeftShift;
    public Key m_JumpKeyControl = Key.Space;
    public Key m_RestartDebugKeyControl = Key.R;
    //public float m_LongJumpKeyControl = 0;

    [Header("Collider")] public GameObject m_LeftHandCollider;
    public GameObject m_RightHandCollider;
    public GameObject m_RightFootCollider;

    [Header("Angle Locking")] public Key m_DebugLockAngleKeyCode = Key.I;
    public Key m_DebugLockCursorKeyCode = Key.O;
    public bool m_AngleLocked;

    bool m_GameOver;
    bool m_IsBeingKilled;
    bool m_MovementDisabled;

    void Awake()
    {
        m_CharacterController = GetComponent<CharacterController>();
        m_Animator = GetComponent<Animator>();
        m_CameraController = m_Camera.GetComponent<CameraController>();
    }

    void Start()
    {
        GameController.GetGameController().SetPlayer(this);
        Cursor.lockState = CursorLockMode.Locked;
        m_RightHandCollider.SetActive(false);
        m_LeftHandCollider.SetActive(false);
        m_RightFootCollider.SetActive(false);

        m_StartPosition = transform.position;
        m_StartRotation = transform.rotation;
        m_LastPlayerPosition = transform.position;

        GameController.GetGameController().AddRestartGameElement(this);
        m_PlayerHealth = PlayerHealthManager.Instance;
        if (m_PlayerHealth != null)
            m_PlayerHealth.OnDiedByDamage += PlayDeathAnimation;
        RestoreCheckpoint();
    }

    void Update()
    {
        if (CantMove())
            return;

        UpdateIdleDetection();
        

        if (Keyboard.current[m_DebugLockAngleKeyCode].wasPressedThisFrame)
        {
            m_AngleLocked = !m_AngleLocked;
        }

        if (Keyboard.current[m_DebugLockCursorKeyCode].wasPressedThisFrame)
        {
            Cursor.lockState = Cursor.lockState != CursorLockMode.Locked ? CursorLockMode.Locked : CursorLockMode.None;
        }

        if (Keyboard.current[m_ShellInteractionKeyControl].wasPressedThisFrame)
        {
            HandleShellInteraction();
        }
        
        Vector3 l_Right = m_Camera.transform.right;
        Vector3 l_Forward = m_Camera.transform.forward;
        l_Right.y = 0.0f;
        l_Forward.y = 0.0f;
        l_Right.Normalize();
        l_Forward.Normalize();

        Vector3 l_Direction = Vector3.zero;

        if (m_CanMove)
        {
            if (Keyboard.current[m_RightKeyControl].isPressed)
                l_Direction += l_Right;
            else if (Keyboard.current[m_LeftKeyControl].isPressed)
                l_Direction += -l_Right;
            if (Keyboard.current[m_ForwardKeyControl].isPressed)
                l_Direction += l_Forward;
            else if (Keyboard.current[m_BackwardKeyControl].isPressed)
                l_Direction += -l_Forward;
        }
        else
        {
            UpdateWallJumpTime();
        }

        
        bool l_IsMoving = l_Direction.sqrMagnitude > 0.5f;
        float l_Speed = m_WalkSpeed;
        float l_AnimatorSpeed = 0.0f;
        float l_AnimatorVerticalSpeed = 0.0f;
        l_Direction.Normalize();

        if (l_IsMoving)
        {
            if (Keyboard.current[m_RunKeyControl].isPressed && m_IsGrounded)
            {
                l_Speed = m_RunSpeed;
                l_AnimatorSpeed = 1.0f;
            }
            else
            {
                l_AnimatorSpeed = 0.3f;
            }

            Quaternion l_DesiredRotation = Quaternion.LookRotation(l_Direction);
            transform.rotation =
                Quaternion.Lerp(transform.rotation, l_DesiredRotation, m_RotationLerpPct * Time.deltaTime);
        }

        if (Keyboard.current[m_JumpKeyControl].wasPressedThisFrame && m_CanJump)
        {
            m_VerticalSpeed = m_JumpSpeed;
            l_AnimatorVerticalSpeed = m_JumpSpeed;
            m_CanJump = false;
            SetIsJumping(true);
            SetIsFalling(false);
            
            if (m_WallJump)
            {
                m_WallJumpVelocity = m_WallNormal * m_WallJumpForce;
                OnWallJumped?.Invoke();
                SetWallJumpTime();
                m_WallJump = false;
                m_CanMove = false;
                m_JumpId = -1;
            }
            else if (Mouse.current.rightButton.isPressed)
            {
                m_LongJump = true;
                m_VerticalSpeed -= m_LongJumpVerticalVelocity;
                m_JumpId = -1;
                m_Animator.SetTrigger("Jump");
                m_Animator.SetInteger("JumpId", m_LongJumpId);
                OnJumped?.Invoke(m_LongJumpId);
            }
            else
            {
                UpdateJumpCombo();
            }
        }

        m_Animator.SetFloat("Speed", l_AnimatorSpeed);

        if (m_LongJump)
        {
            l_Speed += m_LongJumpVelocity;
        }

        Vector3 l_DesiredVelocity = l_Direction * l_Speed;

        UpdatePunch();

        if (Keyboard.current[m_RestartDebugKeyControl].wasPressedThisFrame)
        {
            GameController.GetGameController().RestartGame();
        }

        if (m_IsGrounded)
            m_HorizontalVelocity = l_DesiredVelocity;
        else
            m_HorizontalVelocity = Vector3.Lerp(m_HorizontalVelocity, l_DesiredVelocity, m_AirControl * Time.deltaTime);

        Vector3 l_Movement = (m_HorizontalVelocity + m_WallJumpVelocity) * Time.deltaTime;
        m_VerticalSpeed += m_Gravity * Time.deltaTime;
        l_Movement.y = m_VerticalSpeed * Time.deltaTime;

        m_WallJumpVelocity = Vector3.Lerp(m_WallJumpVelocity, Vector3.zero, m_WallJumpDamping * Time.deltaTime);

        CollisionFlags l_CollisionFlags = m_CharacterController.Move(l_Movement);
        if ((l_CollisionFlags & CollisionFlags.Below) != 0 && m_VerticalSpeed < 0.0f)
        {
            if (m_IsJumping)
            {
                SetJumpComboTime();
                m_IsJumping = false;
            }

            m_VerticalSpeed = -1.0f;
            m_CanJump = true;
            m_WallJump = false;
            m_LongJump = false;
            m_IsGrounded = true;
            SetIsFalling(false);
            m_Gravity = Physics.gravity.y;
            l_AnimatorVerticalSpeed = 0.0f;
        }
        else
        {
            m_IsGrounded = false;
            m_CanJump = false;
            m_WallJump = false;

            if ((l_CollisionFlags & CollisionFlags.Above) != 0 && m_VerticalSpeed > 0)
            {
                m_VerticalSpeed = 0.0f;
                SetIsFalling(true);
            }   
            
            if (m_VerticalSpeed < 0.0f)
            {
                SetIsFalling(true);
            }

            if ((l_CollisionFlags & CollisionFlags.Sides) != 0)
            {
                m_CanJump = true;
                m_WallJump = true;
                m_LongJump = false;
                transform.rotation = Quaternion.LookRotation(m_WallNormal);

                if (m_VerticalSpeed > 0)
                    m_VerticalSpeed = 0.0f;
                m_VerticalSpeed = Math.Max(-m_MaxWallVelocity, m_VerticalSpeed);
                m_Gravity = Physics.gravity.y / m_WallGravityReduction;
            }
            else
            {
                m_Gravity = Physics.gravity.y;
            }

            l_AnimatorVerticalSpeed = m_VerticalSpeed;
        }
        m_Animator.SetBool("IsFalling", m_IsFalling);
        m_Animator.SetFloat("VerticalSpeed", l_AnimatorVerticalSpeed);
    }

    private void UpdateIdleDetection()
    {
        float positionThresholdSquared = m_IdlePositionThreshold * m_IdlePositionThreshold;
        bool playerMoved = (transform.position - m_LastPlayerPosition).sqrMagnitude > positionThresholdSquared;
        bool cameraMoved = Mouse.current != null &&
                           Mouse.current.delta.ReadValue().sqrMagnitude >
                           m_IdleMouseDeltaThreshold * m_IdleMouseDeltaThreshold;

        bool l_AnyAction = playerMoved || cameraMoved || m_IsPunching || m_IsJumping;

        if (l_AnyAction)
        {
            m_CameraStillTimer = 0f;
            m_PlayerStillTimer = 0f;
            m_CameraResetForIdle = false;

            if (m_CameraController != null)
                m_CameraController.CancelIdleWaypointTransition();

            if (m_IsIdle && m_HasSpecialIdleTrigger)
                m_Animator.ResetTrigger(m_SpecialIdleTrigger);

            m_IsIdle = false;
        }
        else if (!m_CameraResetForIdle)
        {
            m_CameraStillTimer += Time.deltaTime;
            if (m_CameraStillTimer >= m_CameraResetTimeout)
            {
                if (m_CameraController != null && m_CameraController.TryMoveToIdleWaypoint())
                {
                    m_CameraResetForIdle = true;
                }
            }
        }
        else if (!m_IsIdle)
        {
            m_PlayerStillTimer += Time.deltaTime;
            if (m_PlayerStillTimer >= m_SpecialIdleTimeout)
            {
                m_IsIdle = true;
                if (m_HasSpecialIdleTrigger)
                {
                    //m_Animator.SetTrigger(m_SpecialIdleTrigger);
                }
            }
        }

        m_LastPlayerPosition = transform.position;
    }

    void SetWallJumpTime()
    {
        m_WallJumpTime = Time.time;
    }

    void UpdateWallJumpTime()
    {
        if (Time.time - m_WallJumpTime > 0.5f)
        {
            m_CanMove = true;
        }
}
    
    void UpdateJumpCombo()
    {
        float l_TotalTimeSinceLastJump = Time.time - m_LastJumpFinishedTime;
        if (l_TotalTimeSinceLastJump <= m_JumpComboTime)
            m_JumpId = (m_JumpId + 1) % 3;
        else
            m_JumpId = 0;

        if (m_JumpId == 1)
            m_VerticalSpeed += m_DoubleJumpSpeed;
        else if (m_JumpId == 2)
            m_VerticalSpeed += m_TripleJumpSpeed;

        m_Animator.SetInteger("JumpId", m_JumpId);
        m_Animator.SetTrigger("Jump");
        OnJumped?.Invoke(m_JumpId);
    }

    public void SetIsJumping(bool IsJumping)
    {
        m_IsJumping = IsJumping;
    }

    public void SetJumpComboTime()
    {
        m_LastJumpFinishedTime = Time.time;
    }
    
    public void SetIsFalling(bool IsFalling)
    {
        m_IsFalling = IsFalling;
    }
    void UpdatePunch()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame && CanPunch())
            Punch();
    }

    bool CanPunch()
    {
        return !m_IsPunching && !m_IsJumping;
    }

     public void SetIsPunching(bool IsPunching)
    {
        m_IsPunching = IsPunching;
        if(!IsPunching)
            m_LastPunchFinishedTime = Time.time;
    }
    
    void Punch()
    {
        SetIsPunching(true);
        float l_TotalTimeSinceLastPunch = Time.time - m_LastPunchFinishedTime;
        if (l_TotalTimeSinceLastPunch <= m_PunchComboTime)
            m_PunchId = (m_PunchId+1)%3;
        else
            m_PunchId = 0;
        m_Animator.SetInteger("PunchId", m_PunchId);
        m_Animator.SetTrigger("Punch");
        OnPunched?.Invoke(m_PunchId);
    }
    
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (Mathf.Abs(hit.normal.y) < 0.5f)
        {
            m_WallNormal = hit.normal;
            m_WallNormal.y = 0.0f;
            m_WallNormal.Normalize();
        }
        KoopaShell l_Shell = hit.collider.GetComponentInParent<KoopaShell>();
        if (l_Shell != null)
            HandleShellContact(l_Shell, hit.point);
        else if (hit.gameObject.CompareTag("Bridge"))
            hit.rigidbody.AddForceAtPosition(-hit.normal*m_BridgeForce, hit.point);
        else
        {
            Enemy l_Enemy = hit.collider.GetComponentInParent<Enemy>();
            if (l_Enemy != null && CanKillWithFeet(hit.point))
            {
                l_Enemy.Kill();
                JumpOverEnemy();
            }
        }
    }

    public void HandleShellContact(KoopaShell shell, Vector3 contactPoint)
    {
        if (shell == null || m_PlayerHealth == null)
            return;

        bool l_WasStomped = CanKillWithFeet(contactPoint);
        bool l_ShouldDamagePlayer = shell.HandlePlayerContact(transform.position, l_WasStomped);

        if (l_WasStomped)
            JumpOverEnemy();
        else if (l_ShouldDamagePlayer)
        {
            m_PlayerHealth.TakeDamage(1);
            Vector3 l_PushDirection = transform.position - shell.transform.position;
            l_PushDirection.y = 0f;
            Recoil(l_PushDirection);
        }
    }

    bool CanKillWithFeet(Vector3 point)
    {
        Vector3 l_Direction = m_CenterMario.position - point;
        l_Direction.Normalize();
        float l_DotAngle = Vector3.Dot(l_Direction, Vector3.up);
        return m_IsFalling && l_DotAngle > Mathf.Cos(m_MaxAngleToKillWithFeet * Mathf.Deg2Rad);
    }

    void JumpOverEnemy()
    {
        OnEnemyBounce?.Invoke();
        m_VerticalSpeed = m_KillEnemyJumpSpeed;
        SetIsFalling(false);
        SetIsJumping(true);
        m_JumpId = -1;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("DeadZone"))
        {
            m_PlayerHealth.Kill();
        }

        if (other.CompareTag(("Elevator")))
        {
            if (CanAttachToPlatform(other))
                AttachPlatform(other);
        }
        
        else if (other.CompareTag("Coin"))
        {
            other.GetComponent<CoinItem>().Pick();
        }
        
        else if (other.CompareTag("Star"))
        {
            LifeItem l_LifeItem = other.GetComponent<LifeItem>();
            if (l_LifeItem.CanPick())
                l_LifeItem.Pick();
        }

        else if (other.CompareTag("Checkpoint"))
        {
            if (m_Checkpoints == null)
                return;

            for (int i = 0; i < m_Checkpoints.Count; ++i)
            {
                Transform l_Checkpoint = m_Checkpoints[i];

                if (l_Checkpoint == null)
                {
                    continue;
                }

                if (other.transform == l_Checkpoint || other.transform.IsChildOf(l_Checkpoint))
                {
                    if (i > m_CurrentCheckpointIndex)
                    {
                        m_CurrentCheckpointIndex = i;
                        s_CheckpointScene = SceneManager.GetActiveScene().name;
                        s_CheckpointIndex = i;

                        if (m_CheckpointDoors != null &&
                            i < m_CheckpointDoors.Count &&
                            m_CheckpointDoors[i] != null)
                            m_CheckpointDoors[i].SetActive(true);
/*
                        if (m_CheckPointSFX != null && SFXManager.Instance != null)
                            SFXManager.Instance.PlaySFXClip(m_CheckPointSFX, transform, 1.0f);*/
                    }

                    break;
                }
            }

        }
        /*
        else if (other.CompareTag("Finish"))
        {
            WinImage.SetActive(true);
            m_Win = true;
        }*/
        
        else if (other.CompareTag("ScenePortal"))
        {
            string l_sceneName = other.gameObject.GetComponent<LevelPortal>().m_SceneToLoad;
            if (l_sceneName != "")
            {
                GameController.GetGameController().EnterLevel(l_sceneName);
            }
        }

        else if (other.GetComponentInParent<Enemy>() != null)
        {
            Enemy l_Enemy = other.GetComponentInParent<Enemy>();
            l_Enemy.NotifyPlayerHit(m_PlayerHealth.CurrentHealth <= 1);
            m_PlayerHealth.TakeDamage(1);
            Vector3 l_PushDir = transform.position - other.transform.position;
            l_PushDir.y = 0.0f;
            l_PushDir.Normalize();

            Recoil(l_PushDir);
            l_Enemy.SetHitState(-l_PushDir);
        }
    }

    private void HandleShellInteraction()
    {
        if (m_HeldShell != null)
        {
            m_HeldShell.Throw(transform.forward);
            m_HeldShell = null;
            return;
        }

        Collider[] l_NearbyColliders = Physics.OverlapSphere(m_CenterMario.position, m_ShellPickupRange);
        KoopaShell l_ClosestShell = null;
        float l_ClosestDistance = float.MaxValue;

        foreach (Collider l_Collider in l_NearbyColliders)
        {
            KoopaShell l_Shell = l_Collider.GetComponentInParent<KoopaShell>();
            if (l_Shell == null || !l_Shell.CanBePickedUp)
                continue;

            float l_Distance = (l_Shell.transform.position - m_CenterMario.position).sqrMagnitude;
            if (l_Distance < l_ClosestDistance)
            {
                l_ClosestDistance = l_Distance;
                l_ClosestShell = l_Shell;
            }
        }

        if (l_ClosestShell != null)
        {
            if (l_ClosestShell.TryPickUp(m_ShellHoldPoint))
            {
                m_HeldShell = l_ClosestShell;
                KoopaShellSFX l_ShellSFX = l_ClosestShell.GetComponent<KoopaShellSFX>();
                if (l_ShellSFX != null)
                    l_ShellSFX.PlayShellGrabbed();
            }
        }
    }

    public void Recoil(Vector3 HitDirection)
    {
        Vector3 l_HitDir = HitDirection;
        l_HitDir.y = 0.0f;
        l_HitDir.Normalize();

        Vector3 l_Forward = transform.forward;
        l_Forward.y = 0.0f;
        l_Forward.Normalize();

        float l_Dot = Vector3.Dot(l_Forward, l_HitDir);
        
        int l_HitId = l_Dot <= 0.0f ? 0 : 1;

        m_Animator.SetInteger("HitID", l_HitId);
        m_Animator.SetTrigger("Hit");

        if (m_IsBeingKilled)
            return;
        
        m_IsGrounded = false;
        m_CanJump = false;
        SetIsJumping(true);
        SetIsFalling(false);

        m_HorizontalVelocity = l_HitDir * m_RecoilForce;
        m_VerticalSpeed = m_RecoilVerticalSpeed;
    }

    bool CanAttachToPlatform(Collider _Collider)
    {
        float l_DotAngle = Vector3.Dot(_Collider.transform.up, Vector3.up);
        return l_DotAngle > Mathf.Cos(m_PlatformMaxAngle*Mathf.Deg2Rad);
    }

    void AttachPlatform(Collider _Collider)
    {
        m_AttachedPlatform = _Collider;
        transform.SetParent(m_AttachedPlatform.transform);
    }

    void DetachPlatform()
    {
        m_AttachedPlatform = null;
        var l_Euler = transform.rotation.eulerAngles;
        l_Euler.x = 0.0f;
        l_Euler.z = 0.0f;
        transform.rotation = Quaternion.Euler(l_Euler);
        transform.SetParent(null);
    }

    void UpdateAttachedPlatform()
    {
        if (m_AttachedPlatform != null)
        {
            Vector3 l_Euler = transform.rotation.eulerAngles;
            l_Euler.x = 0.0f;
            l_Euler.z = 0.0f;
            transform.rotation = Quaternion.Euler(l_Euler);
        }
    }
    
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Elevator") && other == m_AttachedPlatform)
        {
            DetachPlatform();
        }
    }

    void LateUpdate()
    {
        UpdateAttachedPlatform();
    }
    
    public void SetGameOver(bool gameOver)
    {
        m_GameOver = gameOver;
    }

    public bool GetGameOver()
    {
        return m_GameOver;
    }

    public void DisableMovement (bool disable)
    {
        m_MovementDisabled = disable;
        m_AngleLocked = disable;
        Cursor.lockState = Cursor.lockState != CursorLockMode.Locked ? CursorLockMode.Locked : CursorLockMode.None;

    }
    
    public bool CantMove()
    {
        return m_GameOver || m_IsBeingKilled || m_MovementDisabled;
    }

    public void RestartGame()
    {
        m_HeldShell = null;
        Transform l_Checkpoint = GetCurrentCheckpoint();
        Vector3 l_RespawnPosition = l_Checkpoint != null
            ? l_Checkpoint.position
            : m_StartPosition;
        Quaternion l_RespawnRotation = l_Checkpoint != null
            ? l_Checkpoint.rotation
            : m_StartRotation;

        m_CharacterController.enabled = false;
        transform.SetPositionAndRotation(l_RespawnPosition, l_RespawnRotation);
        m_CharacterController.enabled = true;
        m_HorizontalVelocity = Vector3.zero;
        m_VerticalSpeed = 0f;
        m_LastPlayerPosition = l_RespawnPosition;
        m_IsBeingKilled = false;
        m_Animator.SetBool("Death", false);
    }

    private void RestoreCheckpoint()
    {
        string l_ActiveScene = SceneManager.GetActiveScene().name;
        if (s_CheckpointScene != l_ActiveScene)
        {
            s_CheckpointScene = l_ActiveScene;
            s_CheckpointIndex = -1;
        }

        if (s_CheckpointIndex < 0 ||
            m_Checkpoints == null ||
            s_CheckpointIndex >= m_Checkpoints.Count ||
            m_Checkpoints[s_CheckpointIndex] == null)
            return;

        m_CurrentCheckpointIndex = s_CheckpointIndex;
        Transform l_Checkpoint = m_Checkpoints[m_CurrentCheckpointIndex];
        m_CharacterController.enabled = false;
        transform.SetPositionAndRotation(l_Checkpoint.position, l_Checkpoint.rotation);
        m_CharacterController.enabled = true;
        m_LastPlayerPosition = l_Checkpoint.position;

        if (m_CheckpointDoors == null)
            return;

        for (int i = 0; i <= m_CurrentCheckpointIndex && i < m_CheckpointDoors.Count; i++)
        {
            if (m_CheckpointDoors[i] != null)
                m_CheckpointDoors[i].SetActive(true);
        }
    }

    public static void ClearCheckpointProgress()
    {
        s_CheckpointScene = null;
        s_CheckpointIndex = -1;
    }

    private Transform GetCurrentCheckpoint()
    {
        if (m_Checkpoints == null ||
            m_CurrentCheckpointIndex < 0 ||
            m_CurrentCheckpointIndex >= m_Checkpoints.Count)
            return null;

        return m_Checkpoints[m_CurrentCheckpointIndex];
    }
    
    private void OnDestroy()
    {
        if (m_PlayerHealth != null)
            m_PlayerHealth.OnDiedByDamage -= PlayDeathAnimation;
    }

    private void PlayDeathAnimation()
    {
        m_IsBeingKilled = true;
        m_HorizontalVelocity = Vector3.zero;
        m_Animator.SetBool("Death", true);
    }
}
