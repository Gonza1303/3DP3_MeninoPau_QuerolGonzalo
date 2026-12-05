using UnityEngine;

public class GoombaEnemy : MonoBehaviour
{

    public void Kill()
    {
        GetComponent<CharacterController>().enabled = false;
    }
    void Update()
    {
        
    }
}
