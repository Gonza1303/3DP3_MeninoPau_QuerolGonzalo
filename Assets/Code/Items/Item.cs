using UnityEngine;

public abstract class Item : MonoBehaviour, IRestartGameElement
{
    protected virtual void Start()
    {
        GameController.GetGameController().AddRestartGameElement(this);
    }

    public abstract bool CanPick();

    public virtual void Pick()
    {
        gameObject.SetActive(false);
    }

    public void RestartGame()
    {
        gameObject.SetActive(true);
    }
}
