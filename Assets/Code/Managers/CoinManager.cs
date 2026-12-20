using System;
using UnityEngine;

public class CoinManager : MonoBehaviour, IRestartGameElement
{
    public static CoinManager Instance { get; private set; }

    public delegate void OnCoinAddedFn(int coins);
    public event OnCoinAddedFn m_OnCoinAddedFn;
    
    int m_Coins = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        DependencyInjector.AddDependency<CoinManager>(this);
    }

    private void Start()
    {
        GameController.GetGameController().AddRestartGameElement(this);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void AddCoin()
    {
        ++m_Coins;
        m_OnCoinAddedFn?.Invoke(m_Coins);
    }

    public int GetCoins()
    {
        return m_Coins;
    }

    public void RestartGame()
    {
        m_Coins = 0;
        m_OnCoinAddedFn?.Invoke(m_Coins);
    }
}
