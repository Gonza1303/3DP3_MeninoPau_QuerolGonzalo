using FMODUnity;
using UnityEngine;

[DisallowMultipleComponent]
public class KoopaShellSFX : MonoBehaviour
{
    [SerializeField] private EventReference m_ShellGrabbed;

    public void PlayShellGrabbed()
    {
        if (!isActiveAndEnabled)
            return;

        if (!m_ShellGrabbed.IsNull)
            RuntimeManager.PlayOneShot(m_ShellGrabbed, transform.position);
        else
            RuntimeManager.PlayOneShot("event:/SFX/Koopa/ShellGrabbed", transform.position);
    }
}
