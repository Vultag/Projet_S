using UnityEngine;
using UnityEngine.SceneManagement;

public class ServerGameData : MonoBehaviour
{
    [HideInInspector]
    public PowerUp[][] menuEquipedPowerUpMaps = new PowerUp[8][];


    private void Awake()
    {
        for (int i = 0; i < menuEquipedPowerUpMaps.Length; i++)
        {
            menuEquipedPowerUpMaps[i] = new PowerUp[8];
        }
        DontDestroyOnLoad(gameObject);
    }



}
