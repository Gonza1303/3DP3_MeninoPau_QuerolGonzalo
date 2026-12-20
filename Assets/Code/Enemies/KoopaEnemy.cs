using UnityEngine;

public class KoopaEnemy : Enemy
{
    [SerializeField] private KoopaShell m_Shell;

    protected override void Awake()
    {
        base.Awake();

        if (m_Shell != null)
            m_Shell.gameObject.SetActive(false);
    }

    public override void Kill()
    {
        if (m_Shell != null)
            m_Shell.DropAt(transform.position, transform.rotation);

        base.Kill();
    }

    public override void RestartGame()
    {
        if (m_Shell != null)
            m_Shell.RestartShell();

        base.RestartGame();
    }
}
