using System;
using System.Collections.Generic;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;


public struct rigidbodyState : INetworkSerializable
{
    public ulong rigidbodyNetId;
    public BodyStateFFI phyState;

    public void NetworkSerialize<T>(BufferSerializer<T> s)
        where T : IReaderWriter
    {
        s.SerializeValue(ref rigidbodyNetId);
        s.SerializeValue(ref phyState);
    }
}

public struct PlayerInitialisationData : INetworkSerializable
{
    public int playerIdx;
    public Color playerColor;
    public CollisionLayer playerTeam;

    public void NetworkSerialize<T>(BufferSerializer<T> s)
     where T : IReaderWriter
    {
        s.SerializeValue(ref playerIdx);
        s.SerializeValue(ref playerColor);
        s.SerializeValue(ref playerTeam);
    }
}


public class ServerManagerNet : NetworkBehaviour
{

    public GameObject playerPrefab;
    public Map map;

    [SerializeField]
    private ServerManager serverManager;

    static public uint tick;

    ////[HideInInspector]
    ////public List<PlayerNet> Players;
    [HideInInspector]
    public List<PlayerInitialisationData> playersInitialisationData = new List<PlayerInitialisationData>();

    private uint latestServerStatePayloadTick = forcedInputDelay;
    private uint latestSyncedTick = 0;
    private uint syncedTick = 0;
    public const int forcedInputDelay = 10;

    private bool pendingServerData;

    public List<RapierBody> CyclicSyncObjectsHandle;

    [ClientRpc(Delivery = RpcDelivery.Unreliable)]
    public void SendLatestDataPayloadsClientRpc(uint tick,
        StatePayload[] playersStatePayloads,
        BodyStateFFI CycleSyncObjectState,
        ushort CycleSyncObjectStateIdx,
        ClientRpcParams rpcParams)
    {
        /// Discard outdated ServerStatePayloads
        if (tick <= latestServerStatePayloadTick)
            return;

        /// Discard if earlyer ServerStatePayloads not yet processed
        if (pendingServerData)
            return;

        //if (tick == latestServerStatePayloadTick + 1)
        //    Debug.Log("sdqsd");

        //if (pendingServerData)
        //    Debug.Log("remplace");

        latestServerStatePayloadTick = tick;
        pendingServerData = true;

        for (int i = 0; i < GameSyncManager.Players.Count; i++)
        {
            GameSyncManager.Players[i].latestServerStatePayload = playersStatePayloads[i];
            //Debug.Log("receive tick start : " +playersStatePayloads[i].tick);
        }
        GameSyncManager.CyclingRigidbodyState = CycleSyncObjectState;
        GameSyncManager.CyclingRigidbodyStateIdx = CycleSyncObjectStateIdx;
        //Debug.Log(CyclicSyncObjectsHandle[0]);
    }


    [ClientRpc(Delivery = RpcDelivery.Reliable)]
    public void ClientTickJumpOrderClientRpc(int leadingPlayerTickEstimatedPlayerTickLatency, ulong clientID, ClientRpcParams rpcParams)
    {
        Debug.Log("advance " + leadingPlayerTickEstimatedPlayerTickLatency + " frames");

        ///OPTI
        /// identify local player
        if (GameSyncManager.Players.Count == 0) Debug.LogError("888888888888888888888888888888888");
        PlayerNet localPlayer = GameSyncManager.Players[0];
        foreach (var player in GameSyncManager.Players)
        {
            if(player.IsLocalPlayer)
                localPlayer = (PlayerNet)player;
        }

        var paddingInputPayload = new InputPayload();
        while (leadingPlayerTickEstimatedPlayerTickLatency>0)
        {
            paddingInputPayload.tick = tick + forcedInputDelay;

            localPlayer.inputPayloadRBuffer.Write(paddingInputPayload);
            localPlayer.inputPayloadRBufferTransmitor.Write(paddingInputPayload);

            foreach (var player in GameSyncManager.Players)
            {
                ////player.Tick((short)(player.tickDelay - ServerManagerNet.forcedInputDelay));
                ////player.tickDelay = (short)Mathf.Min(player.tickDelay+1,0);
                player.Tick((short)Mathf.Min((short)(ServerManagerNet.tick - player.latestInputsRecivedTick), 0));
            }
            GameSyncManager.gameManager.Tick(0);
            RapierWorld.PhysicsStep(PlayerNet.gameFixedDeltaTime);

            ServerManagerNet.tick++;

            leadingPlayerTickEstimatedPlayerTickLatency--;
        }

        localPlayer.latestInputsRecivedTick = tick + forcedInputDelay;

        ReturnClientJumpOrderFlagServerRpc(clientID, localPlayer.inputPayloadRBufferTransmitor.GetArray(), localPlayer.inputPayloadRBufferTransmitor.head, tick + forcedInputDelay);

    }
    [Rpc(SendTo.Server, Delivery = RpcDelivery.Reliable, InvokePermission = RpcInvokePermission.Everyone)]
    public void ReturnClientJumpOrderFlagServerRpc(ulong clientID, InputPayload[] inputPayloadTransmitor, short transmitorHead, uint tick)
    {
        int localPlayerIdx = 0;
        for (int i = 0; i < GameSyncManager.Players.Count; i++)
        {

            if (GameSyncManager.Players[i].OwnerClientId == clientID)
                localPlayerIdx = i;
        }
        serverManager.clientJumpOrderFlags[localPlayerIdx] = true;
        /// Make sure inputs are up to date
        GameSyncManager.Players[localPlayerIdx].TransmitInputs(ref inputPayloadTransmitor, transmitorHead, tick);
    }


    [Rpc(SendTo.Server, Delivery = RpcDelivery.Reliable, InvokePermission = RpcInvokePermission.Everyone)]
    public void RequestPlayerInitializationDataRpc(ulong playerID,ulong fromClientID)
    {
        var playerIdx = 0;
        for (int i = 0; i < serverManager.targetClientIds.Count; i++)
        {
            if(serverManager.targetClientIds[i] == playerID)
            {
                playerIdx = i;
                break;
            }
        }

        SendPlayerInitialisationDataClientRpc(
                playersInitialisationData[playerIdx],
                new StatePayload
                {
                    tick = ServerManagerNet.tick,
                    playerMechanicsState = MechanicsState.Default(),
                },
                playerID,
                new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = new ulong[] { fromClientID } } }
            );
    }

    [ClientRpc(Delivery = RpcDelivery.Reliable)]
    public void SendPlayerInitialisationDataClientRpc(PlayerInitialisationData playerInitialisationData, StatePayload statePayload, ulong clientID, ClientRpcParams rpcParams)
    {
        PlayerInitializer playerInitialize = null;

        foreach (NetworkObject obj in NetworkManager.Singleton.SpawnManager.SpawnedObjectsList)
        {
            if (obj.IsPlayerObject && obj.OwnerClientId == clientID)
                playerInitialize = obj.GetComponent<PlayerInitializer>();
        }


        playerInitialize.initialisationData = playerInitialisationData;
        playerInitialize.statePayload = statePayload;

        playerInitialize.InitializePlayer(playerInitialisationData,statePayload);

    }


    [ClientRpc(Delivery = RpcDelivery.Reliable)]
    public void playerJoinClientRpc(PlayerInitialisationData playerInitialisationData, StatePayload statePayload, ulong newClientID, ClientRpcParams rpcParams)
    {
        //GameObject newPlayer = Instantiate(PlayerPrefab);
        //Debug.Log("azeaze");

        Debug.Log("start");

        //NetworkObject networkObject = newPlayer.GetComponent<NetworkObject>();
        //networkObject.SpawnAsPlayerObject(newClientID);
        //networkObject.NetworkShow(newClientID);

        //NetworkManager.Singleton.ConnectedClients.TryGetValue(newClientID, out var newPlayerNetwork);

        if(NetworkManager.Singleton.SpawnManager.GetPlayerNetworkObject(newClientID) == null)
        {
            Debug.Log(newClientID);
        }
        

        var newPlayer = NetworkManager.Singleton.SpawnManager.GetPlayerNetworkObject(newClientID).GetComponent<PlayerNet>();

        newPlayer.playerIcon.color = playerInitialisationData.playerColor;
        newPlayer.team = playerInitialisationData.playerTeam;
        newPlayer.latestServerStatePayload = statePayload;
        newPlayer.latestInputsRecivedTick = statePayload.tick;
        newPlayer.enabled = true;

        RapierWorld.collider_set_memberships(
           RapierWorld.world,
            newPlayer.PlayerBody.gameObject.GetComponent<RapierCircleShape>().colliderHandle,
           (uint)(CollisionLayer.Player | playerInitialisationData.playerTeam)
           );

        Vector2 startForceDir = Vector2.zero;
        switch (playerInitialisationData.playerTeam)
        {
            case CollisionLayer.TeamA:
                startForceDir = map.TeamAspawner.transform.rotation * Vector2.up;
                break;
            case CollisionLayer.TeamB:
                startForceDir = map.TeamBspawner.transform.rotation * Vector2.up;
                break;
            case CollisionLayer.TeamC:
                break;
            case CollisionLayer.TeamD:
                break;
            default:
                break;
        }

        ////RapierWorld.body_add_force(
        ////      RapierWorld.world,
        ////      newPlayer.PlayerBody.entityHandle,
        ////      startForceDir.x * 100,
        ////      startForceDir.y * 100,
        ////      0
        ////  );


        /// Sync stick
        if (newPlayer.IsLocalPlayer)
        {
            ServerManagerNet.tick = statePayload.tick;
            //Debug.Log(newPlayer.IsLocalPlayer);
        }

        ReturnClientJumpOrderFlagServerRpc(newClientID, newPlayer.inputPayloadRBufferTransmitor.GetArray(), newPlayer.inputPayloadRBufferTransmitor.head, statePayload.tick);


        //Debug.Log("spawn at  " + ServerManagerNet.tick);

        //for (int i = 0; i < GameSyncManager.Players.Count; i++)
        //{
        //    if (GameSyncManager.Players[i].IsOwner)
        //    {
        //        GameSyncManager.Players[i].GetComponent<Player>().enabled = true;
        //        GameSyncManager.Players[i].GetComponent<Player>().syncTick(statePayload.tick);
        //    }
        //}

    }

    /// <summary>
    /// To avoid rolling back to a tick where some phy object didn't exist yet
    /// </summary>
    public void PromoteTickAsSynced()
    {
        //Debug.Log("rrrrrr  " + tick);
        //Debug.LogError("ROLLBACKsave");
        GameSyncManager.GameSyncSave();
        latestServerStatePayloadTick = tick;
        syncedTick = tick;
        
    }


    public bool ServerCheckUp()
    {
        bool syncingTick = false;

        if (pendingServerData)
        {
            if (latestServerStatePayloadTick == tick)
            {
                //syncingTick = true;
            }
            else if (latestServerStatePayloadTick < tick)
            {
                uint latestCommonConfirmedInputTick = uint.MaxValue;
                foreach (PlayerNet player in GameSyncManager.Players)
                {
                    latestCommonConfirmedInputTick = latestCommonConfirmedInputTick > player.latestInputsConfirmedTick ? player.latestInputsConfirmedTick : latestCommonConfirmedInputTick;
                }
                if (latestCommonConfirmedInputTick >= latestServerStatePayloadTick)
                    CompleteReconciliation();
            }

        }

            return syncingTick;
    }

    public void CopyServerAndSave()
    {
        /// NEW LATEST WORLD SYNC
        foreach (PlayerNet player in GameSyncManager.Players)
        {
            player.RestoreState(player.latestServerStatePayload);
            if (player.latestServerStatePayload.playerMechanicsState.ticksTillPistonPushActivation != player.mechanicalState.ticksTillPistonPushActivation) Debug.LogError("ccccccccc " + player.latestServerStatePayload.playerMechanicsState.ticksTillPistonPushActivation + "   " + player.mechanicalState.ticksTillPistonPushActivation);
        }
        RapierWorld.body_set_state(RapierWorld.world, CyclicSyncObjectsHandle[GameSyncManager.CyclingRigidbodyStateIdx].entityHandle, GameSyncManager.CyclingRigidbodyState);
        GameSyncManager.GameSyncSave();
        syncedTick = latestServerStatePayloadTick;
        pendingServerData = false;
    }


    public void Reconciliation()
    {
        if (latestServerStatePayloadTick>tick) Debug.LogError("azeazeazeazeazeazeazeazeazeazeazeazeaze");



        return;

        uint latestCommonInputTick = uint.MaxValue;
        foreach (PlayerNet player in GameSyncManager.Players)
        {
            latestCommonInputTick = latestCommonInputTick > player.latestInputsRecivedTick ? player.latestInputsRecivedTick : latestCommonInputTick;
        }
        //if (latestCommonInputTick <= latestServerStatePayloadTick)
        //{
        //    if (latestCommonInputTick > syncedTick)
        //        SimulationJump(latestCommonInputTick);
        //}
        //else
        //{
        //    if(pendingServerData)
        //        CompleteReconciliation();
        //}

        //if (latestCommonInputTick > syncedTick)
        //{
        //    if (latestCommonInputTick <= latestServerStatePayloadTick | !pendingServerData)
        //        SimulationJump(latestCommonInputTick);
        //    else
        //        CompleteReconciliation();
        //}
       
        if (latestServerStatePayloadTick > syncedTick && latestCommonInputTick > latestServerStatePayloadTick)
        {
            CompleteReconciliation();
        }
        else if(latestCommonInputTick > syncedTick)
        {
            //SimulationJump(latestCommonInputTick);
        }


    }
    /*
    private void SimulationJump(uint latestCommonInputTick)
    {

        var referenceSyncTick = syncedTick;

        /// WORLD STATE AT LAST SYNC
        {
            GameSyncManager.GameSyncRestore();
        }
        /// syncing
        {
            //GameSyncManager.syncingPhase = true;

            short RollbackTicksTillSync = (short)(referenceSyncTick - latestCommonInputTick);
            short relativeRollbackTicksTillSync = 0;
            while (referenceSyncTick <= latestCommonInputTick)
            {
                foreach (PlayerNet playerNet in GameSyncManager.Players)
                {
                    relativeRollbackTicksTillSync = (short)(RollbackTicksTillSync + (latestCommonInputTick - playerNet.latestInputsRecivedTick));
                    playerNet.Tick(relativeRollbackTicksTillSync);
                    ///Debug.Log(player.inputPayloadRBuffer.Read(relativeRollbackTicksTillSync).direction);
                }
                GameSyncManager.gameManager.Tick((short)(referenceSyncTick - tick));

                RapierWorld.PhysicsStep(PlayerNet.gameFixedDeltaTime);
                RollbackTicksTillSync++;
                referenceSyncTick++;
            }
            //GameSyncManager.syncingPhase = false;
        }

        short rollbackTicksForProjection = (short)(referenceSyncTick - tick);
        if (rollbackTicksForProjection > 0) Debug.Log("wxcwxcwxc " + rollbackTicksForProjection);

        /// projection
        {
            GameSyncManager.DEBUGprojection = true;
            while (rollbackTicksForProjection < 0)
            {
                foreach (PlayerNet playerNet in GameSyncManager.Players)
                {
                    short relativeRollbackTicksForProjection = (short)Mathf.Min((rollbackTicksForProjection + (tick - playerNet.latestInputsRecivedTick)), 0);
                    playerNet.Tick(relativeRollbackTicksForProjection);
                }
                GameSyncManager.gameManager.Tick(rollbackTicksForProjection);

                RapierWorld.PhysicsStep(PlayerNet.gameFixedDeltaTime);
                rollbackTicksForProjection++;
            }
            foreach (PlayerNet playerNet in GameSyncManager.Players)
            {
                playerNet.tickDelay = 0;
            }
            GameSyncManager.DEBUGprojection = false;
        }

    }
    */
    private void CompleteReconciliation()
    {
        { 
            //debug
            uint latestCommonInputTick = uint.MaxValue;
            foreach (PlayerNet player in GameSyncManager.Players)
            {
                latestCommonInputTick = latestCommonInputTick > player.latestInputsConfirmedTick ? player.latestInputsConfirmedTick : latestCommonInputTick;
            }
            if (latestCommonInputTick < latestServerStatePayloadTick) Debug.LogError("PB   " + latestCommonInputTick + "    " + latestServerStatePayloadTick);
        }

        ///debug
        /*
        if (newServerStatePayloadTick != statePayloadRBuffer.tick)
        {
            Debug.Log("TICK  " + newServerStatePayloadTick + "   " + statePayloadRBuffer.tick);
        }
        if (statePayloadRBuffer.activeRevertCooldown != Players[0].latestServerStatePayload.activeRevertCooldown)
            Debug.Log("activeRevertCooldown " + statePayloadRBuffer.activeRevertCooldown + "   " + Players[0].latestServerStatePayload.activeRevertCooldown);

        if (statePayloadRBuffer.revertCooldown != Players[0].latestServerStatePayload.revertCooldown)
            Debug.Log("revertCooldown " + statePayloadRBuffer.revertCooldown + "   " + Players[0].latestServerStatePayload.revertCooldown);

        if (statePayloadRBuffer.ticksTillPistonPushActivation != Players[0].latestServerStatePayload.ticksTillPistonPushActivation)
            Debug.Log("ticksTillPistonPushActivation " + statePayloadRBuffer.ticksTillPistonPushActivation + "   " + Players[0].latestServerStatePayload.ticksTillPistonPushActivation);

        if (statePayloadRBuffer.pistonAngle != Players[0].latestServerStatePayload.pistonAngle)
            Debug.Log("pistonAngle " + statePayloadRBuffer.pistonAngle + "   " + Players[0].latestServerStatePayload.pistonAngle);

        if (statePayloadRBuffer.pistonPushArmed != Players[0].latestServerStatePayload.pistonPushArmed)
            Debug.Log("pistonPushArmed " + statePayloadRBuffer.pistonPushArmed + "   " + Players[0].latestServerStatePayload.pistonPushArmed);
        if (statePayloadRBuffer.pistonPushOrPull != Players[0].latestServerStatePayload.pistonPushOrPull)
            Debug.Log("pistonPushOrPull " + statePayloadRBuffer.pistonPushArmed + "   " + Players[0].latestServerStatePayload.pistonPushOrPull);
        */

        //Debug.Log("recon " + ServerManagerNet.tick);

        /// WORLD STATE AT LAST SYNC
        {
            GameSyncManager.GameSyncRestore();
        }
        /// syncing
        {
            GameSyncManager.syncingPhase = true;

            while (syncedTick < latestServerStatePayloadTick)
            {
                syncedTick++;
                foreach (PlayerNet playerNet in GameSyncManager.Players)
                {
                    playerNet.Tick((short)((syncedTick - playerNet.latestInputsRecivedTick)));
                    ///Debug.Log(player.inputPayloadRBuffer.Read(relativeRollbackTicksTillSync).direction);
                }
                GameSyncManager.gameManager.Tick((short)(syncedTick - tick));

                RapierWorld.PhysicsStep(PlayerNet.gameFixedDeltaTime);
            }
            GameSyncManager.syncingPhase = false;
        }

        /// NEW LATEST WORLD SYNC
        foreach (PlayerNet player in GameSyncManager.Players)
        {
            /// Debuging restore and condition, its supposed to be the same
            /// IT Breakes non synced dynamic objects somehow -> exacts data wrong?
            //var temp = RapierWorld.body_get_state(RapierWorld.world, player.PlayerBody.entityHandle);
            player.RestoreState(player.latestServerStatePayload);
            //Debug.Log(new Vector2(player.latestServerStatePayload.playerPhyState.x- temp.x, player.latestServerStatePayload.playerPhyState.y-temp.y));

            if (player.latestServerStatePayload.playerMechanicsState.ticksTillPistonPushActivation != player.mechanicalState.ticksTillPistonPushActivation) Debug.LogError("ccccccccc " + player.latestServerStatePayload.playerMechanicsState.ticksTillPistonPushActivation + "   " + player.mechanicalState.ticksTillPistonPushActivation);
        }

        //Debug.Log("ROLLBACKsave");

        RapierWorld.body_set_state(RapierWorld.world, CyclicSyncObjectsHandle[GameSyncManager.CyclingRigidbodyStateIdx].entityHandle, GameSyncManager.CyclingRigidbodyState);
        //Debug.LogError(latestServerStatePayloadTick + "   " + GameSyncManager.CyclingRigidbodyState.rotation);

        GameSyncManager.GameSyncSave();
        if (syncedTick != latestServerStatePayloadTick) Debug.Log("azeaze  " + syncedTick + "    " + latestServerStatePayloadTick );
   
        short rollbackTicksForProjection = (short)(syncedTick - tick);
        if (rollbackTicksForProjection > 0) Debug.Log("wxcwxcwxc");

        /// projection
        {
            GameSyncManager.DEBUGprojection = true;
            while (rollbackTicksForProjection < -1)
            {
                rollbackTicksForProjection++;
                foreach (PlayerNet playerNet in GameSyncManager.Players)
                {
                    short relativeRollbackTicksForProjection = (short)Mathf.Min((rollbackTicksForProjection + (short)(tick - playerNet.latestInputsRecivedTick)), 0);
                    playerNet.Tick((short)(relativeRollbackTicksForProjection));
                }
                GameSyncManager.gameManager.Tick(rollbackTicksForProjection);

                RapierWorld.PhysicsStep(PlayerNet.gameFixedDeltaTime);
            }
            ////foreach (PlayerNet playerNet in GameSyncManager.Players)
            ////{
            ////    playerNet.tickDelay = (short)Mathf.Min((short)(tick - playerNet.latestInputsRecivedTick),0f);
            ////}
            GameSyncManager.DEBUGprojection = false;
        }


        //GameSyncManager.rapierToUnityDatabase.TryGet(CyclicSyncObjectsHandle[GameSyncManager.CyclingRigidbodyStateIdx].entityHandle, out var teete);
        //Debug.Log(ServerManagerNet.tick + "   " +  teete.GameObject.name);

        pendingServerData = false;

    }
}
