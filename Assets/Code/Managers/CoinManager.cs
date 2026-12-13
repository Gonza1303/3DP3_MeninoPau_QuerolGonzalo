using System;
using UnityEngine;

public class CoinManager : MonoBehaviour
{
    public delegate void OnCoinAddedFn(int coins);
    public event OnCoinAddedFn m_OnCoinAddedFn;
    
    int m_Coins = 0;

    private void Awake()
    {
        DependencyInjector.AddDependency<CoinManager>(this);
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
}
