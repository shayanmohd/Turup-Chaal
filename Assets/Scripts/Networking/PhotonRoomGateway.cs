using System;
using UnityEngine;

#if PHOTON_UNITY_NETWORKING
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
#endif

namespace TurupChaal.Networking
{
#if PHOTON_UNITY_NETWORKING
    public sealed class PhotonRoomGateway : MonoBehaviourPunCallbacks, IOnEventCallback
    {
        [SerializeField] private string appVersion = "1.0.2";
        [SerializeField] private byte maxPlayers = 4;

        public event Action ConnectingEvent;
        public event Action ConnectedToLobbyEvent;
        public event Action<string> ConnectionFailedEvent;
        public event Action<string> RoomJoinFailedEvent;
        public event Action JoinedRoomEvent;
        public event Action LeftRoomEvent;
        public event Action<int> RemotePlayerJoinedEvent;
        public event Action<int> RemotePlayerLeftEvent;
        public event Action MasterClientSwitchedEvent;
        public event Action<byte, object, int> NetworkEventReceivedEvent;

        public string CurrentRoomCode => PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom.Name : string.Empty;
        public bool IsMasterClient => PhotonNetwork.IsMasterClient;
        public bool IsConnectedAndReady => PhotonNetwork.IsConnectedAndReady;
        public bool InRoom => PhotonNetwork.InRoom;
        public int LocalActorNumber => PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.ActorNumber : -1;
        public int PlayersInRoom => PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom.PlayerCount : 0;
        public int MasterActorNumber => PhotonNetwork.MasterClient != null ? PhotonNetwork.MasterClient.ActorNumber : -1;

        public override void OnEnable()
        {
            base.OnEnable();
            PhotonNetwork.AddCallbackTarget(this);
        }

        public override void OnDisable()
        {
            PhotonNetwork.RemoveCallbackTarget(this);
            base.OnDisable();
        }

        public void Connect(string nickname)
        {
            PhotonNetwork.AutomaticallySyncScene = false;
            PhotonNetwork.NickName = nickname;
            PhotonNetwork.GameVersion = appVersion;

            if (PhotonNetwork.IsConnectedAndReady)
            {
                if (!PhotonNetwork.InLobby)
                {
                    PhotonNetwork.JoinLobby();
                }
                else
                {
                    ConnectedToLobbyEvent?.Invoke();
                }
                return;
            }

            ConnectingEvent?.Invoke();
            PhotonNetwork.ConnectUsingSettings();
        }

        public void Disconnect()
        {
            if (PhotonNetwork.IsConnected)
            {
                PhotonNetwork.Disconnect();
            }
        }

        public void CreatePrivateRoom(string roomCode)
        {
            RoomOptions options = new RoomOptions
            {
                IsVisible = false,
                IsOpen = true,
                MaxPlayers = maxPlayers,
                PublishUserId = true,
                CleanupCacheOnLeave = true,
                PlayerTtl = 10000,
                EmptyRoomTtl = 10000
            };

            PhotonNetwork.CreateRoom(roomCode, options, TypedLobby.Default);
        }

        public void JoinPrivateRoom(string roomCode)
        {
            PhotonNetwork.JoinRoom(roomCode);
        }

        public void LeaveCurrentRoom()
        {
            if (PhotonNetwork.InRoom)
            {
                PhotonNetwork.LeaveRoom();
            }
        }

        public bool RaiseToMaster(byte eventCode, object payload, bool reliable = true)
        {
            if (!PhotonNetwork.InRoom)
            {
                return false;
            }

            RaiseEventOptions options = new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient };
            SendOptions sendOptions = reliable ? SendOptions.SendReliable : SendOptions.SendUnreliable;
            return PhotonNetwork.RaiseEvent(eventCode, payload, options, sendOptions);
        }

        public bool RaiseToAll(byte eventCode, object payload, bool reliable = true)
        {
            if (!PhotonNetwork.InRoom)
            {
                return false;
            }

            RaiseEventOptions options = new RaiseEventOptions { Receivers = ReceiverGroup.All };
            SendOptions sendOptions = reliable ? SendOptions.SendReliable : SendOptions.SendUnreliable;
            return PhotonNetwork.RaiseEvent(eventCode, payload, options, sendOptions);
        }

        public bool RaiseToActor(byte eventCode, object payload, int actorNumber, bool reliable = true)
        {
            if (!PhotonNetwork.InRoom)
            {
                return false;
            }

            RaiseEventOptions options = new RaiseEventOptions { TargetActors = new[] { actorNumber } };
            SendOptions sendOptions = reliable ? SendOptions.SendReliable : SendOptions.SendUnreliable;
            return PhotonNetwork.RaiseEvent(eventCode, payload, options, sendOptions);
        }

        public override void OnConnectedToMaster()
        {
            PhotonNetwork.JoinLobby();
        }

        public override void OnDisconnected(DisconnectCause cause)
        {
            ConnectionFailedEvent?.Invoke(cause.ToString());
        }

        public override void OnJoinedLobby()
        {
            ConnectedToLobbyEvent?.Invoke();
        }

        public override void OnCreateRoomFailed(short returnCode, string message)
        {
            RoomJoinFailedEvent?.Invoke(message);
        }

        public override void OnJoinRoomFailed(short returnCode, string message)
        {
            RoomJoinFailedEvent?.Invoke(message);
        }

        public override void OnJoinedRoom()
        {
            JoinedRoomEvent?.Invoke();
        }

        public override void OnLeftRoom()
        {
            LeftRoomEvent?.Invoke();
        }

        public override void OnPlayerEnteredRoom(Player newPlayer)
        {
            RemotePlayerJoinedEvent?.Invoke(newPlayer.ActorNumber);
        }

        public override void OnPlayerLeftRoom(Player otherPlayer)
        {
            RemotePlayerLeftEvent?.Invoke(otherPlayer.ActorNumber);
        }

        public override void OnMasterClientSwitched(Player newMasterClient)
        {
            MasterClientSwitchedEvent?.Invoke();
        }

        public void OnEvent(EventData photonEvent)
        {
            NetworkEventReceivedEvent?.Invoke(photonEvent.Code, photonEvent.CustomData, photonEvent.Sender);
        }
    }
#else
    public sealed class PhotonRoomGateway : MonoBehaviour
    {
        public event Action ConnectingEvent;
        public event Action ConnectedToLobbyEvent;
        public event Action<string> ConnectionFailedEvent;
        public event Action<string> RoomJoinFailedEvent;
        public event Action JoinedRoomEvent;
        public event Action LeftRoomEvent;
        public event Action<int> RemotePlayerJoinedEvent;
        public event Action<int> RemotePlayerLeftEvent;
        public event Action MasterClientSwitchedEvent;
        public event Action<byte, object, int> NetworkEventReceivedEvent;

        public string CurrentRoomCode => string.Empty;
        public bool IsMasterClient => false;
        public bool IsConnectedAndReady => false;
        public bool InRoom => false;
        public int LocalActorNumber => -1;
        public int PlayersInRoom => 0;
        public int MasterActorNumber => -1;

        public void Connect(string nickname)
        {
            ConnectionFailedEvent?.Invoke("Photon SDK is not installed.");
        }

        public void Disconnect()
        {
        }

        public void CreatePrivateRoom(string roomCode)
        {
            RoomJoinFailedEvent?.Invoke("Photon SDK is not installed.");
        }

        public void JoinPrivateRoom(string roomCode)
        {
            RoomJoinFailedEvent?.Invoke("Photon SDK is not installed.");
        }

        public void LeaveCurrentRoom()
        {
        }

        public bool RaiseToMaster(byte eventCode, object payload, bool reliable = true)
        {
            return false;
        }

        public bool RaiseToAll(byte eventCode, object payload, bool reliable = true)
        {
            return false;
        }

        public bool RaiseToActor(byte eventCode, object payload, int actorNumber, bool reliable = true)
        {
            return false;
        }
    }
#endif
}
