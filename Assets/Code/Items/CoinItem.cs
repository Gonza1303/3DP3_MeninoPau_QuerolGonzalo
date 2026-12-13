using UnityEngine;
using UnityEngine.Serialization;

public class CoinItem : MonoBehaviour
{
    public void Pick()
    {
        DependencyInjector.GetDependency<CoinManager>().AddCoin();
        gameObject.SetActive(false);
    }
}
