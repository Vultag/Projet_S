using Unity.Netcode;
using UnityEngine;

public class PlayerInitializer : MonoBehaviour
{


    //[HideInInspector]
    //public PlayerInitialisationData initialisationData;
    //[HideInInspector]
    //public StatePayload statePayload;
    //[HideInInspector]
    //public PowerUp[] equipedPowerUpMap;

    private ServerManagerNet serverManagerNet;

    private void Start()
    {
        if (NetworkManager.Singleton.IsServer)
            Destroy(this);
        else
        {
            serverManagerNet = FindAnyObjectByType<ServerManagerNet>();
            serverManagerNet.RequestPlayerInitializationDataRpc(GetComponent<NetworkObject>().OwnerClientId, NetworkManager.Singleton.LocalClientId);
        }
    }


    public void InitializePlayer(PlayerInitialisationData playerInitialisationData, PowerUp[] equipedPowerUpMap, StatePayload statePayload)
    {
        //Debug.Log("initialize " + playerInitialisationData.playerColor.ToString());

        var newPlayer = GetComponent<PlayerNet>();

        newPlayer.playerIcon.color = playerInitialisationData.playerColor;
        newPlayer.team = playerInitialisationData.playerTeam;
        newPlayer.latestServerStatePayload = statePayload;
        newPlayer.latestInputsRecivedTick = statePayload.tick;
        newPlayer.equipedPowerUpMap = equipedPowerUpMap;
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
                startForceDir = GameSyncManager.gameManager.map.TeamAspawner.transform.rotation * Vector2.up;
                break;
            case CollisionLayer.TeamB:
                startForceDir = GameSyncManager.gameManager.map.TeamBspawner.transform.rotation * Vector2.up;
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

        serverManagerNet.ReturnClientJumpOrderFlagServerRpc(NetworkManager.Singleton.LocalClientId, newPlayer.inputPayloadRBufferTransmitor.GetArray(), newPlayer.inputPayloadRBufferTransmitor.head, statePayload.tick);


        Destroy(this);
    }

    private void Update()
    {

    }

}
