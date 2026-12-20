using FMODUnity;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(GoombaEnemy))]
public class GoombaSFX : MonoBehaviour
{
    [SerializeField] private EventReference m_Roar;
    [SerializeField] private EventReference m_Meow;
    [SerializeField] private EventReference m_KillMario;

    private GoombaEnemy m_Goomba;

    private void Awake() => m_Goomba = GetComponent<GoombaEnemy>();

    private void OnEnable()
    {
        m_Goomba.OnAlerted += PlayRoar;
        m_Goomba.OnDied += PlayMeow;
        m_Goomba.OnKilledMario += PlayKillMario;
    }

    private void OnDisable()
    {
        m_Goomba.OnAlerted -= PlayRoar;
        m_Goomba.OnDied -= PlayMeow;
        m_Goomba.OnKilledMario -= PlayKillMario;
    }

    private void PlayRoar() => Play(m_Roar, "event:/SFX/Goomba/Roar");
    private void PlayMeow() => Play(m_Meow, "event:/SFX/Goomba/Meow");
    private void PlayKillMario() => Play(m_KillMario, "event:/SFX/Goomba/KillMario");

    private void Play(EventReference sound, string fallbackPath)
    {
        if (!sound.IsNull)
            RuntimeManager.PlayOneShot(sound, transform.position);
        else
            RuntimeManager.PlayOneShot(fallbackPath, transform.position);
    }
}
