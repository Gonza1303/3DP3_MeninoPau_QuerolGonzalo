using UnityEngine;

public class CoinItem : Item
{
    public override bool CanPick()
    {
        return true;
    }

    public override void Pick()
    {
        DependencyInjector.GetDependency<CoinManager>().AddCoin();
        base.Pick();
    }
}
