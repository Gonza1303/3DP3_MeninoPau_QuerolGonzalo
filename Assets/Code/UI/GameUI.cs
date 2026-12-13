using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    public TMP_Text m_CoinsText;
    public TMP_Text m_LifesText;
    public Image m_HealthDiscImage;
    
    private void Start()
    {
        DependencyInjector.GetDependency<CoinManager>().m_OnCoinAddedFn += OnCoinAdded;
        DependencyInjector.GetDependency<PlayerHealthManager>().OnHealthUpdated += OnHealthChanged;
        DependencyInjector.GetDependency<PlayerHealthManager>().OnLifesUpdated += OnLifeChanged;
    }

    private void OnDestroy()
    {
        DependencyInjector.GetDependency<CoinManager>().m_OnCoinAddedFn -= OnCoinAdded;
    }
    
    private void OnCoinAdded(int coins)
    {
        m_CoinsText.text = coins.ToString();
    }
    
    public void OnHealthChanged(int currentHealth)
    {
        if (m_HealthDiscImage != null)
        {
            float clampedHealth = Mathf.Clamp(currentHealth, 0, 8);
            m_HealthDiscImage.fillAmount = clampedHealth / 8;
        }
    }
    
    public void OnLifeChanged(int currentLifes)
    {
        m_LifesText.text = currentLifes.ToString();
    }
}
