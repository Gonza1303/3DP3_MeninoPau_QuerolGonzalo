using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    public TMP_Text m_CoinsText;
    public TMP_Text m_LifesText;
    public Image m_HealthDiscImage;
    public Image m_HealthBackgroundImage;
    public Image m_HealthOverlayImage;

    [SerializeField] private float m_HealthVisibleDuration = 5f;
    [SerializeField] private float m_HealthFadeDuration = 0.5f;

    private CoinManager m_CoinManager;
    private PlayerHealthManager m_PlayerHealthManager;
    private int m_PreviousHealth;

    private void Awake()
    {
        CrossFadeHealthImages(0f, 0f);
    }
    
    private void Start()
    {
        m_CoinManager = DependencyInjector.GetDependency<CoinManager>();
        m_CoinManager.m_OnCoinAddedFn += OnCoinAdded;
        OnCoinAdded(m_CoinManager.GetCoins());
        m_PlayerHealthManager = DependencyInjector.GetDependency<PlayerHealthManager>();
        m_PreviousHealth = m_PlayerHealthManager.CurrentHealth;
        if (m_HealthDiscImage != null)
        {
            if (m_PlayerHealthManager.m_MaxHealth > 0)
                m_HealthDiscImage.fillAmount = (float)m_PlayerHealthManager.CurrentHealth / 
                                               m_PlayerHealthManager.m_MaxHealth;
            else
                m_HealthDiscImage.fillAmount = 0f;
        }
        m_PlayerHealthManager.OnHealthUpdated += OnHealthChanged;
        m_PlayerHealthManager.OnLifesUpdated += OnLifeChanged;
        OnLifeChanged(m_PlayerHealthManager.m_Lifes);
    }

    private void OnDestroy()
    {
        CancelInvoke(nameof(HideHealthImage));
        if (m_CoinManager != null)
            m_CoinManager.m_OnCoinAddedFn -= OnCoinAdded;
        if (m_PlayerHealthManager != null)
        {
            m_PlayerHealthManager.OnHealthUpdated -= OnHealthChanged;
            m_PlayerHealthManager.OnLifesUpdated -= OnLifeChanged;
        }
    }
    
    private void OnCoinAdded(int coins)
    {
        m_CoinsText.text = coins.ToString();
    }
    
    public void OnHealthChanged(int currentHealth)
    {
        if (m_HealthDiscImage != null)
        {
            int l_clampedHealth = Mathf.Clamp(currentHealth, 0, m_PlayerHealthManager.m_MaxHealth);
            if (m_PlayerHealthManager.m_MaxHealth > 0)
                m_HealthDiscImage.fillAmount = (float)l_clampedHealth / 
                                               m_PlayerHealthManager.m_MaxHealth;
            else
                m_HealthDiscImage.fillAmount = 0f;
        }
            
        if (currentHealth == m_PreviousHealth) return;

        m_PreviousHealth = currentHealth;
        CancelInvoke(nameof(HideHealthImage));
        CrossFadeHealthImages(1f, m_HealthFadeDuration);
        Invoke(nameof(HideHealthImage), m_HealthVisibleDuration + m_HealthFadeDuration);
    }

    private void HideHealthImage()
    {
        CrossFadeHealthImages(0f, m_HealthFadeDuration);
    }

    private void CrossFadeHealthImages(float alpha, float duration)
    {
        if (m_HealthDiscImage != null)
            m_HealthDiscImage.CrossFadeAlpha(alpha, duration, true);
        if (m_HealthBackgroundImage != null)
            m_HealthBackgroundImage.CrossFadeAlpha(alpha, duration, true);
        if (m_HealthOverlayImage != null)
            m_HealthOverlayImage.CrossFadeAlpha(alpha, duration, true);
    }
    
    public void OnLifeChanged(int currentLifes)
    {
        m_LifesText.text = currentLifes.ToString();
    }
}
