using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class KOTHlobby : MonoBehaviour, IGameLobby
{
    [SerializeField]
    GameObject matchFoundUI;
    [SerializeField]
    GameObject searchIcon;
    [SerializeField]
    Toggle readyToggle;

    [SerializeField]
    ConfigureLobbyNet configureLobbyNet;

    [SerializeField]
    GameObject[] playerSlots;


    private const byte maxPlayersInLobby = 8;

    public PlayerLobbyData[] playersInLobby { get; } = new PlayerLobbyData[maxPlayersInLobby];
    public byte playerMaxSizeInLobby { get => maxPlayersInLobby; }
    public byte playerNumInLobby { get; set; } = 0;

    private void Start()
    {
        readyToggle.image.color = Color.green;
    }


    public void PlayerConnected(PlayerLobbyData playerData)
    {
        playersInLobby[playerData.slot] = playerData;
        PlayerChangeReadyness(playerData.playerId,playerData.playerReady);
        matchFoundUI.SetActive(true);
        playerSlots[playerData.slot].SetActive(true);
        playerSlots[playerData.slot].transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = playerData.playerId == NetworkManager.Singleton.LocalClientId ? "YOU " + playerData.slot.ToString() : "player " + playerData.slot.ToString();
        searchIcon.SetActive(false);
    }


    public void ReadyButton(bool readyOrNot)
    {
        configureLobbyNet.PlayerChangeReadynessServerRpc(NetworkManager.Singleton.LocalClientId, readyOrNot);
    }

    public void PlayerChangeReadyness(ulong clientId,bool readyOrNot)
    {
        /// opti menu
        for (byte i = 0; i < playerMaxSizeInLobby; i++)
        {
            if (playersInLobby[i].playerId == clientId)
            {
                playersInLobby[i].playerReady = readyOrNot;
                playerSlots[i].transform.GetChild(0).GetChild(0).gameObject.SetActive(readyOrNot);
                if(clientId == NetworkManager.Singleton.LocalClientId)
                {
                    readyToggle.image.color = readyOrNot ? Color.red : Color.green;
                    readyToggle.GetComponentInChildren<TextMeshProUGUI>().text = readyOrNot ? "UNREADY" : "READY";
                }
                break;
            }
        }
    }


}
