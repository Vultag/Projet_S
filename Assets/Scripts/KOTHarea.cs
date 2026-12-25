using UnityEngine;

public class KOTHarea : MonoBehaviour,IRapierTriggerListener
{
    [SerializeField]
    KOTHmanager manager;

    public void OnRapierTriggerEnter(GameObject EntityEntering, ulong EntityEnteringID)
    {
        if (GameSyncManager.damageableDatabase.TryGet(EntityEnteringID, out IDamageable damageable))
        {
            PlayerNet player = (PlayerNet)damageable;
            ushort teamID = (ushort)(player.team == CollisionLayer.TeamA ? 1 : 2);
            manager.TeamCaptureInitiate(teamID, true);
        }
    }

    public void OnRapierTriggerExit(GameObject EntityExiting, ulong EntityExitingID)
    {
        if (GameSyncManager.damageableDatabase.TryGet(EntityExitingID, out IDamageable damageable))
        {
            PlayerNet player = (PlayerNet)damageable;
            ushort teamID = (ushort)(player.team == CollisionLayer.TeamA ? 1 : 2);
            manager.TeamCaptureInitiate(teamID, false);
        }
    }
}
