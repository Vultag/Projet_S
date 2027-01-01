using System;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ConfigureLobbyNet : NetworkBehaviour
{
    //[SerializeField] private UI gameUI;

    //[SerializeField] private GameObject serverManagerGB;

    public IGameLobby gamelobby;

    ServerGameData serverGameData;

    void Start()
    {
        GameSyncManager.PAUSED = false;
        ServerManagerNet.tick = 0;
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        if(NetworkManager.Singleton.IsListening)NetworkManager.Singleton.Shutdown();
    }

    public override void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= OnLoadEventCompleted;
        }
    }

    void OnClientConnected(ulong clientId)
    {

        if(clientId == NetworkManager.Singleton.LocalClientId)
        {
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += OnLoadEventCompleted;
        }

        if (NetworkManager.Singleton.IsServer)
        {

            var newPlayerTarget = new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = new[] { clientId } } };
            byte newPlayerSlot = 67;
            for (byte i = 0; i < gamelobby.playerMaxSizeInLobby; i++)
            {
                if (gamelobby.playersInLobby[i].playerId == 0)
                {
                    newPlayerSlot = i < newPlayerSlot ? i : newPlayerSlot;
                    continue;
                }
                PlayerConnectedClientRpc(gamelobby.playersInLobby[i], newPlayerTarget);
            }

            var newPlayerData = new PlayerLobbyData
            {
                playerId = clientId,
                slot = newPlayerSlot
            };
            gamelobby.PlayerConnected(newPlayerData);
            PlayerConnectedClientRpc(newPlayerData, new ClientRpcParams{Send=new ClientRpcSendParams { TargetClientIds = NetworkManager.Singleton.ConnectedClientsIds }});

            gamelobby.playerNumInLobby++;

        }
        //else
        //{
        //    if (serverManagerGB.GetComponent<ServerManager>() != null)
        //        Destroy(serverManagerGB.GetComponent<ServerManager>());
        //}
    }

    public void StartServer()
    {
        //var serverManagerNet = serverManagerGB.GetComponent<ServerManagerNet>();
        //var bodies = FindObjectsByType<RapierBody>(FindObjectsSortMode.InstanceID);
        //foreach (var item in bodies)
        //{
        //    if (item.cyclicSyncing) serverManagerNet.CyclicSyncObjectsHandle.Add(item.entityHandle);
        //}

        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();

        transport.SetConnectionData(
             "192.168.1.52",
             7777,
             "0.0.0.0"
         );

        GameSyncManager.IsServer = true;

        bool result = NetworkManager.Singleton.StartServer();


        serverGameData = Instantiate(Resources.Load<GameObject>("ScenePrefab/ServerGameData")).GetComponent<ServerGameData>();


    }
    public void JoinServer()
    {
        //var serverManagerNet = serverManagerGB.GetComponent<ServerManagerNet>();
        //var bodies = FindObjectsByType<RapierBody>(FindObjectsSortMode.InstanceID);
        //foreach (var item in bodies)
        //{
        //    if (item.cyclicSyncing) serverManagerNet.CyclicSyncObjectsHandle.Add(item.entityHandle);
        //}

        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();

        transport.SetConnectionData(
            "192.168.1.52",
            7777
        );
        var test = NetworkManager.Singleton.StartClient();
    }

    public void LoadGame(GameType gameType)
    {
        if (NetworkManager.Singleton.IsServer)
        {
            NetworkManager.Singleton.SceneManager.LoadScene(
                "ArenaScene",
                LoadSceneMode.Single
            );
        }

    }
    private void OnLoadEventCompleted(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        Debug.Log("finished loading");
    }



    //[ServerRpc(Delivery = RpcDelivery.Reliable)]
    //public void PlayerConnectedServerRpc(PlayerLobbyData PlayerData)
    //{

    //}
    [ClientRpc(Delivery = RpcDelivery.Reliable)]
    public void PlayerConnectedClientRpc(PlayerLobbyData PlayerData, ClientRpcParams rpcParams)
    {
        gamelobby.PlayerConnected(PlayerData);
    }


    [Rpc(SendTo.Server, Delivery = RpcDelivery.Reliable, InvokePermission = RpcInvokePermission.Everyone)]
    public void PlayerChangeReadynessServerRpc(ulong clientId, bool readyOrNot)
    {
        gamelobby.PlayerChangeReadyness(clientId, readyOrNot);
        PlayerChangeReadynessClientRpc(clientId, readyOrNot);
    }
    [ClientRpc(Delivery = RpcDelivery.Reliable)]
    public void PlayerChangeReadynessClientRpc(ulong clientId, bool readyOrNot)
    {
        gamelobby.PlayerChangeReadyness(clientId, readyOrNot);
    }

    [Rpc(SendTo.Server, Delivery = RpcDelivery.Reliable, InvokePermission = RpcInvokePermission.Everyone)]
    public void ConfirmPlayerLoadoutRpc(ulong clientId, PowerUp[] menuEquipedPowerUpMap)
    {
        int playerIdx = 0;
        for (int i = 0; i < gamelobby.playersInLobby.Length; i++)
        {
            if (gamelobby.playersInLobby[i].playerId == clientId)
            {
                playerIdx = i; break;
            }
        }
        serverGameData.menuEquipedPowerUpMaps[playerIdx] = menuEquipedPowerUpMap;
    }

}
