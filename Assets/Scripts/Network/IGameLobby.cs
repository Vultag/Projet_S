using Unity.Netcode;
using UnityEngine;


public enum GameType
{
    KOTH,
    Race,
    SuddenDeath,

}

public struct PlayerLobbyData : INetworkSerializable
{
    public ulong playerId;
    public byte slot;
    public bool playerReady;
    public void NetworkSerialize<T>(BufferSerializer<T> s)
     where T : IReaderWriter
        {
            s.SerializeValue(ref playerId);
            s.SerializeValue(ref slot);
            s.SerializeValue(ref playerReady);
        }
}


public interface IGameLobby
{
    byte playerMaxSizeInLobby { get;}
    byte playerNumInLobby { get; set; }

    PlayerLobbyData[] playersInLobby { get; }

    public void PlayerConnected(PlayerLobbyData playerData);

    public void PlayerChangeReadyness(ulong clientId, bool readyOrNot);

}
