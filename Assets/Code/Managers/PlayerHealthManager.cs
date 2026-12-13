using System;
using UnityEngine;

public class PlayerHealthManager : MonoBehaviour
{
    public static PlayerHealthManager Instance { get; private set; }
    
    public int m_MaxHealth = 8;
    public int m_Lifes = 3;
    private int m_CurrentHealth;
    private bool m_IsDead;
    
    public Action<int> OnHealthUpdated;
    public Action<int> OnLifesUpdated;

    private void Awake()
    {
        if (Instance == null) 
        {
            Instance = this;
        }
        else 
        {
            Destroy(gameObject);
        }
        
        DependencyInjector.AddDependency<PlayerHealthManager>(this);
    }
    
    void Start()
    {
        m_CurrentHealth = m_MaxHealth;
        OnHealthUpdated?.Invoke(m_CurrentHealth);
    }

    public void TakeDamage(int damage)
    {
        m_CurrentHealth -= damage;
        OnHealthUpdated?.Invoke(m_CurrentHealth);
        
        if (m_CurrentHealth <= 0)
        {
            m_IsDead = true;
            m_Lifes--;
            //Falta veure com gestionar lo de quan et quedes sense vides
            OnLifesUpdated?.Invoke(m_Lifes);
        }
    }
    
    public bool AddLife(int life)
    {
        if (m_CurrentHealth + life > m_MaxHealth)
            m_CurrentHealth = m_MaxHealth;
        else
            m_CurrentHealth += life;

        OnHealthUpdated?.Invoke(m_CurrentHealth);
        return true;
    }
    
    public bool CanAddLife(int life)
    {
        return m_CurrentHealth < m_MaxHealth;
    }
    
    public void RestartHealth()
    {
        m_CurrentHealth = m_MaxHealth;
        OnHealthUpdated?.Invoke(m_CurrentHealth);
    }

    public bool IsDead()
    {
        return m_IsDead;
    }
}
