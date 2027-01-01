using System.Collections.Generic;
using UnityEngine;

public static class GameSyncManager
{

    //public static GameSyncManager Instance { get; private set; }

    public static bool IsServer = false;

    public static bool PAUSED = false;

    public static GameManager gameManager;

    [HideInInspector]
    public static List<PlayerNet> Players;
    public static BodyStateFFI CyclingRigidbodyState;
    public static ushort CyclingRigidbodyStateIdx;

    /// OPTI : bitmask to know which one to update instead of ifs ?
    public static RapierToUnityDatabase rapierToUnityDatabase { get; private set; }
    public static IDamageableDatabase damageableDatabase { get; private set; }

    public static PoolManager poolManager;



    public static bool DEBUGreconciliating = false;
    public static bool syncingPhase = false;
    public static bool DEBUGprojection = false;

    static GameSyncManager()
    {
        rapierToUnityDatabase = new RapierToUnityDatabase(512);
        damageableDatabase = new IDamageableDatabase(32);
        Players = new List<PlayerNet>();
    }

    public static void ClearGameData()
    {
        rapierToUnityDatabase = new RapierToUnityDatabase(512);
        damageableDatabase = new IDamageableDatabase(32);
        Players = new List<PlayerNet>();
        poolManager = null;
        gameManager = null;
        CyclingRigidbodyStateIdx = 0;
    }

    public static void GameSyncSave()
    {

        //if(GameSyncManager.Players.Count == 2)
            //Debug.Log("save");

        poolManager.SavePoolsState();
        gameManager.ROLLBACKsave();

        if (!rapierToUnityDatabase.IsDatabaseSynced())
        {
            rapierToUnityDatabase.ROLLBACKsave();
        }
        /// have to do it regardless for damageable fields
        ///if (!damageableDatabase.IsDatabaseSynced())
        {
            damageableDatabase.ROLLBACKsave();
        }

        foreach (PlayerNet player in GameSyncManager.Players)
        {
            player.SaveSyncedStates();
            ///player.latestSyncedMechanicsStatePayload = player.mechanicalState;
        }
        RapierWorld.world_store_snapshot(RapierWorld.world);
    }

    public static void GameSyncRestore()
    {
        //Debug.LogError("restore");
        RapierWorld.world_restore_snapshot(RapierWorld.world);

        poolManager.RestorePoolsState();
        gameManager.ROLLBACKrestore();

        if (!rapierToUnityDatabase.IsDatabaseSynced())
        {
            //Debug.Log("ROLLBACKrestore");
            rapierToUnityDatabase.ROLLBACKrestore();
        }
        /// have to do it regardless for damageable fields
        ///if (!damageableDatabase.IsDatabaseSynced())
        {
            damageableDatabase.ROLLBACKrestore();
        }

        foreach (PlayerNet player in Players)
        {
            player.RestoreState(player.latestSyncedMechanicsStatePayload);
            //player.anteriorConfigurationActionQueue.Clear();
        }
    }

}
