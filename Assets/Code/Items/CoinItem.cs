using UnityEngine;

public class CoinItem : Item
{
    public override bool CanPick()
    {
        return isActiveAndEnabled;
    }

    public override void Pick()
    {
        if (!CanPick())
            return;

        DependencyInjector.GetDependency<CoinManager>().AddCoin();
        base.Pick();
    }
}
