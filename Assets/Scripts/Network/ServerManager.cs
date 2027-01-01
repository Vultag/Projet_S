
using System;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Windows;

public class PlayerRigidbodyStates
{
    public byte playerRigidbodyStatesCount;
    public rigidbodyState[] playerRigidbodyStates = new rigidbodyState[16];
}

public class ServerManager : MonoBehaviour
{
    /// WRONG PLACE ?
    //[HideInInspector]
    //public uint tick = 0;
    [HideInInspector]
    public List<ulong> targetClientIds = new();

    [HideInInspector]
    public StatePayload[] statePayloads = new StatePayload[4];

    [HideInInspector]
    public bool[] clientJumpOrderFlags = new bool[8];

    private ServerManagerNet serverManagerNet;

    [HideInInspector]
    public ServerGameData serverGameData;

    private uint maximumTickGap = 30;

    private ushort CyclingRigidbodyStateCycleIdx;

    private void Awake()
    {
        if(!NetworkManager.Singleton.IsServer)
        {
            Destroy(this.GetComponent<ServerManager>());
            return;
        }


        serverManagerNet = this.GetComponent<ServerManagerNet>();
        for (int i = 0; i < statePayloads.Length; i++)
        {
            statePayloads[i] = new StatePayload
            {
                tick = 0,
                playerMechanicsState = MechanicsState.Default(),
            };
        }
        serverGameData = FindFirstObjectByType<ServerGameData>(FindObjectsInactive.Include).GetComponent<ServerGameData>();

    }

    private void Start()
    {
        foreach (var clientId in NetworkManager.Singleton.ConnectedClientsIds)
        {
            playerJoin(clientId);
        }
        NetworkManager.Singleton.OnClientDisconnectCallback += PlayerQuit;
    }

    private void OnDestroy()
    {
        NetworkManager.Singleton.OnClientDisconnectCallback -= PlayerQuit;
    }


    void FixedUpdate()
    {
        uint oldestCommonPayloadTick = 67676767;
        uint leadingPayloadTick = 0;


        if (GameSyncManager.PAUSED)
        {
            if(GameSyncManager.Players.Count < 1)
            {
                Debug.Log("server map empty -> quit");
                GameSyncManager.ClearGameData();
                Destroy(serverGameData.gameObject);
                RapierWorldManager.DestroyWorld();
                SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
                Destroy(this);
            }
            return;
        }
        if (GameSyncManager.Players.Count < 1)return;

        {
            int leadingPayloadTickEstimatedPlayerTickLatency =  0;
            for (int i = 0; i < GameSyncManager.Players.Count; i++)
            {
                var payload = GameSyncManager.Players[i].inputPayloadRBuffer.Read(0);
                oldestCommonPayloadTick = oldestCommonPayloadTick > payload.tick ? payload.tick : oldestCommonPayloadTick;
                leadingPayloadTick = payload.tick > leadingPayloadTick ? payload.tick : leadingPayloadTick;
                if(leadingPayloadTick == payload.tick)
                {
                    int estimatedPlayerLatencyTick = Mathf.RoundToInt((NetworkManager.Singleton.NetworkConfig.NetworkTransport.GetCurrentRtt(GameSyncManager.Players[i].OwnerClientId) * 0.001f) * 60 * 0.5f);
                    leadingPayloadTickEstimatedPlayerTickLatency = leadingPayloadTickEstimatedPlayerTickLatency > estimatedPlayerLatencyTick ? estimatedPlayerLatencyTick : leadingPayloadTickEstimatedPlayerTickLatency;
                }

            }
            /*
             * Check if the player instance's Tick is trailling behind the leading one on the server and if so jump frames
             */
            for (int i = 0; i < GameSyncManager.Players.Count; i++)
            {

                int estimatedPlayerLatencyTick = Mathf.RoundToInt((NetworkManager.Singleton.NetworkConfig.NetworkTransport.GetCurrentRtt(GameSyncManager.Players[i].OwnerClientId) * 0.001f) * 60 * 0.5f);

                var playerTick = GameSyncManager.Players[i].inputPayloadRBuffer.Read(0).tick;

                /*
                 * Check if the player instance's Tick is trailling behind the leading one on the server and if so jump frames
                 */
                int tickDiscrepency = (int)((leadingPayloadTick + leadingPayloadTickEstimatedPlayerTickLatency) - (playerTick + estimatedPlayerLatencyTick));

                //Debug.Log(clientJumpOrderFlags[i]);

                if (tickDiscrepency>0 && clientJumpOrderFlags[i] == true)
                {
                    clientJumpOrderFlags[i] = false;
                    Debug.Log("jump order : "+tickDiscrepency);
                    var clientTarget = new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = new[] { GameSyncManager.Players[i].OwnerClientId } } };
                    serverManagerNet.ClientTickJumpOrderClientRpc(tickDiscrepency, GameSyncManager.Players[i].OwnerClientId, clientTarget);

                }



            }
        }
   


        /* 
         * prevent simulation being stalled by a user with bad connection
         * -> limit the number of ticks user are allowed to trail behind
         * -> cut to newer tick at the cost of the user's old inputs drop
         */
        /// -> ADVANCE THE SIMULTATION OF THE TRAILLING PLAYER TO NOT INDER ON OTHERS ?
        {
            if ((leadingPayloadTick - oldestCommonPayloadTick) > maximumTickGap)
            {
                Debug.Log("qsdqsdaara    " + (leadingPayloadTick - oldestCommonPayloadTick));
                oldestCommonPayloadTick = leadingPayloadTick - maximumTickGap;
            }
            for (int i = 0; i < GameSyncManager.Players.Count; i++)
            {
                var payload = GameSyncManager.Players[i].inputPayloadRBuffer;
                if (payload.Read(0).tick <= (short)(leadingPayloadTick - maximumTickGap))
                {
                    Debug.Log("Inputs dropped at PLAYER " + i);
                    var newInputPayloadHead = new InputPayload { tick = payload.Read(0).tick };
                    payload.SlideHead(-1);
                    payload.Write(newInputPayloadHead);
                }
            }
        }

        ///serverManagerNet.SendClientsInputsClientRpc(inputPayloads);

        if (ServerManagerNet.tick >= oldestCommonPayloadTick)
        {
            return;
        }

        short relativeTick = 0;
        /// PROCESS AS MUCH INPUT AS POSSIBLE TO OUTPUT THE PHYSICSTATES
        while (ServerManagerNet.tick < oldestCommonPayloadTick)
        {
            foreach (PlayerNet playerNet in GameSyncManager.Players)
            {

                short leadingPayloadTickDiff = (short)(oldestCommonPayloadTick - playerNet.inputPayloadRBuffer.Read(0).tick);
                relativeTick = (short)((ServerManagerNet.tick - oldestCommonPayloadTick)+ leadingPayloadTickDiff);
                playerNet.Tick(relativeTick);

                //if (playerNet.inputPayloadRBuffer.Read(relativeTick).pistonPush) Debug.Log("arm at " + (ServerManagerNet.tick));
            }
            GameSyncManager.gameManager.Tick(0);

            RapierWorldManager.RapierWorldInstance.PhysicsStep(PlayerNet.gameFixedDeltaTime);
            ServerManagerNet.tick++;
        }

        /// DATA DISPATCHING
        {
            {
                for (int i = 0; i < GameSyncManager.Players.Count; i++)
                {
                    statePayloads[i] = new StatePayload
                    {
                        tick = ServerManagerNet.tick - 1,
                        playerPhyState = RapierWorld.body_get_state(RapierWorld.world, GameSyncManager.Players[i].PlayerBody.entityHandle),
                        pistonPhyState = RapierWorld.body_get_state(RapierWorld.world, GameSyncManager.Players[i].PistonBody.entityHandle),
                        cogPhyState = RapierWorld.body_get_state(RapierWorld.world, GameSyncManager.Players[i].CogBody.entityHandle),
                        playerMechanicsState = GameSyncManager.Players[i].mechanicalState
                    };
                    if (GameSyncManager.Players[i].mechanicalState.ticksTillPistonPushActivation == 0) Debug.Log("44454");
                }
            }

            CyclingRigidbodyStateCycleIdx = (ushort)((CyclingRigidbodyStateCycleIdx + 1) % serverManagerNet.CyclicSyncObjectsHandle.Count);
            //Debug.Log(CyclingRigidbodyStateCycleIdx);
            GameSyncManager.CyclingRigidbodyStateIdx = CyclingRigidbodyStateCycleIdx;
            GameSyncManager.CyclingRigidbodyState = RapierWorld.body_get_state(RapierWorld.world, serverManagerNet.CyclicSyncObjectsHandle[CyclingRigidbodyStateCycleIdx].entityHandle);
            //Debug.LogError(ServerManagerNet.tick - 1 + "   " + GameSyncManager.CyclingRigidbodyState.rotation);

            //Debug.Log(serverManagerNet.CyclicSyncObjectsHandle[0]);

            for (int i = 0; i < targetClientIds.Count; i++)
            {
                //Debug.Log("sent tick start : " + serverManager.statePayloads[0].tick);

                //Debug.Log(serverManager.CyclicSyncObjectsHandle.Count);

            
                
                serverManagerNet.SendLatestDataPayloadsClientRpc(

                 ServerManagerNet.tick-1,
                 statePayloads,
                 GameSyncManager.CyclingRigidbodyState,
                 GameSyncManager.CyclingRigidbodyStateIdx,
                 new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = new[] { targetClientIds[i] } } }
                 );

            }
         
        }


    }

    public void playerJoin(ulong newClientId)
    {
        //NetworkObject playerObj = NetworkManager.Singleton.ConnectedClients[newClientId].PlayerObject;

        Color newPlayerColor = Color.white;
        CollisionLayer newPlayerTeam = CollisionLayer.Player;
        Vector3 newPlayerSpawnPos = Vector3.zero;
        Vector2 startForceDir = Vector2.zero;

        switch (targetClientIds.Count)
        {
            case 0:
                newPlayerColor = Color.red;
                newPlayerTeam = CollisionLayer.TeamA;
                newPlayerSpawnPos = serverManagerNet.map.TeamAspawner.transform.position;
                startForceDir = serverManagerNet.map.TeamAspawner.transform.rotation * Vector2.up;
                break;
            case 1:
                newPlayerColor = Color.blue;
                newPlayerTeam = CollisionLayer.TeamB;
                newPlayerSpawnPos = serverManagerNet.map.TeamBspawner.transform.position;
                startForceDir = serverManagerNet.map.TeamBspawner.transform.rotation * Vector2.up;
                break;
            case 2:
                newPlayerColor = Color.green;
                newPlayerTeam = CollisionLayer.TeamC;
                break;
            case 3:
                newPlayerColor = Color.grey;
                newPlayerTeam = CollisionLayer.TeamD;
                break;
            default:
                Debug.LogError("4+ players not implemented");
                break;

        }



        GameObject newPlayer = Instantiate(
            serverManagerNet.playerPrefab,
            newPlayerSpawnPos,
            Quaternion.identity
        );
        var newPlayerNet = newPlayer.GetComponent<PlayerNet>();


        newPlayer.GetComponent<NetworkObject>()
              .SpawnAsPlayerObject(newClientId);

        var newPlyerIdx = targetClientIds.Count;
        newPlayerNet.playerIcon.color = newPlayerColor;
        newPlayerNet.team = newPlayerTeam;
        newPlayerNet.equipedPowerUpMap = serverGameData.menuEquipedPowerUpMaps[newPlyerIdx];


        serverManagerNet.playersInitialisationData.Add(new PlayerInitialisationData
        {
            playerIdx = newPlyerIdx,
            playerColor = newPlayerNet.playerIcon.color,
            playerTeam = newPlayerNet.team
        });

        /// Join rpc to new client for every other connected player
        ////var newClientTarget = new ClientRpcParams{ Send = new ClientRpcSendParams { TargetClientIds = new[] { newClientId } } };
        ////for (int i = 0; i < targetClientIds.Count; i++)
        ////{
        ////    serverManagerNet.playerJoinClientRpc(
        ////        serverManagerNet.playersInitialisationData[i],
        ////        statePayloads[i],
        ////        targetClientIds[i],
        ////        newClientTarget
        ////        );
        ////}
        ///

        targetClientIds.Add(newClientId);

        newPlayerNet.inputPayloadRBuffer = new RingBuffer<InputPayload>(PlayerNet.PayloadRBufferSize);
        newPlayerNet.inputPayloadRBuffer.SlideHead(-1);
        newPlayerNet.inputPayloadRBuffer.Write(new InputPayload { tick = ServerManagerNet.tick});
        newPlayerNet.latestInputsRecivedTick = ServerManagerNet.tick;


        RapierWorld.collider_set_memberships(
          RapierWorld.world,
          newPlayerNet.PlayerBody.gameObject.GetComponent<RapierCircleShape>().colliderHandle,
          (uint)(CollisionLayer.Player | newPlayerNet.team)
          );

        //RapierWorld.body_add_force(
        //    RapierWorld.world,
        //    newPlayerNet.PlayerBody.entityHandle,
        //    startForceDir.x * 100,
        //    startForceDir.y * 100,
        //    0
        //);

        newPlayerNet.enabled = true;

        ////serverManagerNet.playerJoinClientRpc(
        ////    serverManagerNet.playersInitialisationData[newPlyerIdx],
        ////    new StatePayload
        ////    {
        ////        tick = ServerManagerNet.tick,
        ////        playerMechanicsState = MechanicsState.Default(),
        ////    },
        ////    playerNet.OwnerClientId,
        ////    new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = targetClientIds } }
        ////    );



        Camera.main.GetComponent<TrackPlayer>().PlayerGB = newPlayer.gameObject;
        Camera.main.GetComponent<TrackPlayer>().enabled = true;

        //Debug.Log("spawn at  " + ServerManagerNet.tick);

    }

    public void CompleteGame(bool leftOrRightTeamWin)
    {
        var teamWin = leftOrRightTeamWin ? "RIGHT TEAM WINS" : "LEFT TEAM WINS";
        Debug.Log(teamWin);
        GameSyncManager.PAUSED = true;
        serverManagerNet.GameCompletionClientRpc(leftOrRightTeamWin);
    }

    public void PlayerQuit(ulong cliendId)
    {
        PlayerNet playerToRemove = null;
        foreach (var playerNet in GameSyncManager.Players)
        {
            if (playerNet.OwnerClientId == cliendId)
            {
                playerToRemove = playerNet;
                break;
            }
        }
        GameSyncManager.Players.Remove(playerToRemove);
    }

}
