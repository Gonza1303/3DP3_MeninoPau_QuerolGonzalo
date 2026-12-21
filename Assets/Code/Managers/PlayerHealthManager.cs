using System;
using UnityEngine;
using System.Collections;

public class PlayerHealthManager : MonoBehaviour, IRestartGameElement
{
    public static PlayerHealthManager Instance { get; private set; }
    
    public int m_MaxHealth = 8;
    public int m_Lifes = 3;
    private int m_CurrentHealth;
    private bool m_IsDead;
    private int m_StartingLifes;

    public int CurrentHealth => m_CurrentHealth;
    
    public Action<int> OnHealthUpdated;
    public Action<int> OnLifesUpdated;
    public Action OnDiedByDamage;
    
    public float m_DeathGameOverDelay = 1.5f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        
        Instance = this;
        m_CurrentHealth = m_MaxHealth;
        m_StartingLifes = m_Lifes;
        DependencyInjector.AddDependency<PlayerHealthManager>(this);
    }
    
    void Start()
    {
        GameController.GetGameController().AddRestartGameElement(this);
        OnHealthUpdated?.Invoke(m_CurrentHealth);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void TakeDamage(int damage)
    {
        if (m_IsDead || damage <= 0)
            return;

        m_CurrentHealth = Mathf.Max(0, m_CurrentHealth - damage);
        OnHealthUpdated?.Invoke(m_CurrentHealth);
    
        if (m_CurrentHealth > 0)
            return;

        HandleDeath(true);
    }

    public void Kill()
    {
        if (m_IsDead)
            return;

        m_CurrentHealth = 0;
        OnHealthUpdated?.Invoke(m_CurrentHealth);
        HandleDeath(false);
    }

    private void HandleDeath(bool fromDamage)
    {
        if (m_IsDead)
            return;

        m_IsDead = true;
        m_Lifes = Mathf.Max(0, m_Lifes - 1);
        OnLifesUpdated?.Invoke(m_Lifes);

        if (fromDamage)
        {
            OnDiedByDamage?.Invoke();
            StartCoroutine(DelayedGameOver());
        }
        else
        {
            GameController.GetGameController().GameOver();
        }
    }

    private IEnumerator DelayedGameOver()
    {
        yield return new WaitForSeconds(m_DeathGameOverDelay);
        GameController.GetGameController().GameOver();
    }
    
    public bool AddLife(int life)
    {
        if (!CanAddLife(life))
            return false;

        if (m_CurrentHealth + life > m_MaxHealth)
            m_CurrentHealth = m_MaxHealth;
        else
            m_CurrentHealth += life;

        OnHealthUpdated?.Invoke(m_CurrentHealth);
        return true;
    }
    
    public bool CanAddLife(int life)
    {
        return life > 0 && m_CurrentHealth < m_MaxHealth;
    }
    
    public void RestartHealth()
    {
        m_CurrentHealth = m_MaxHealth;
        m_IsDead = false;
        OnHealthUpdated?.Invoke(m_CurrentHealth);
    }

    public void RestartGame()
    {
        ResetRun();
    }

    public void ResetRun()
    {
        m_CurrentHealth = m_MaxHealth;
        m_Lifes = m_StartingLifes;
        m_IsDead = false;
        OnHealthUpdated?.Invoke(m_CurrentHealth);
        OnLifesUpdated?.Invoke(m_Lifes);
    }

    public bool IsDead()
    {
        return m_IsDead;
    }
}
