using UnityEngine;

public class ConfigureLobby : MonoBehaviour
{
    [SerializeField]
    ConfigureLobbyNet configureLobbyNet;

    private bool started = false;

    private void Update()
    {
        byte readyPlayersNum = 0;
        for (byte i = 0; i < configureLobbyNet.gamelobby.playerMaxSizeInLobby; i++)
        {
            readyPlayersNum += (byte)(configureLobbyNet.gamelobby.playersInLobby[i].playerReady ? 1 : 0);
        }
        if (readyPlayersNum > 0 && readyPlayersNum == configureLobbyNet.gamelobby.playerNumInLobby && started == false) 
        {
            Debug.Log("game start");
            configureLobbyNet.LoadGame(GameType.KOTH);
            started = true;
        }

    }
}
