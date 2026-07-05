using System;
using System.Collections.Generic;
using UnityEngine;
using TurupChaal.Core;

namespace TurupChaal.Networking
{
    public sealed class TurupOnlineOrchestrator : MonoBehaviour
    {
        [SerializeField] private PhotonRoomGateway gateway;
        [SerializeField] private TurupGameManager gameManager;
        [SerializeField] private string playerName = "Player";

        public event Action<string> OnError;
        public event Action<RoomState> OnStateChanged;
        public event Action OnConnecting;
        public event Action OnConnectedToLobby;
        public event Action OnJoinedRoom;
        public event Action OnLeftRoom;

        private string localPlayerId;
        private bool waitingToCreateState;
        private bool waitingToJoinState;
        private string pendingRoomCode = string.Empty;

        private readonly Dictionary<int, string> actorToPlayerId = new Dictionary<int, string>(8);
        private readonly Dictionary<string, int> playerIdToActor = new Dictionary<string, int>(8);

        public string LocalPlayerId => localPlayerId;
        public string PlayerName
        {
            get { return playerName; }
            set { playerName = string.IsNullOrWhiteSpace(value) ? "Player" : value.Trim(); }
        }

        public bool IsInRoom => gateway != null && gateway.InRoom;
        public bool IsMasterClient => gateway != null && gateway.IsMasterClient;
        public string CurrentRoomCode => gateway != null ? gateway.CurrentRoomCode : string.Empty;
        public int PlayersInRoom => gateway != null ? gateway.PlayersInRoom : 0;

        public int GetLocalSeat()
        {
            if (gameManager == null || string.IsNullOrEmpty(localPlayerId))
            {
                return 0;
            }
            int seat = gameManager.SeatOf(localPlayerId);
            return seat >= 0 ? seat : 0;
        }

        private void Awake()
        {
            if (gateway == null)
            {
                gateway = FindObjectOfType<PhotonRoomGateway>();
            }

            if (gameManager == null)
            {
                gameManager = FindObjectOfType<TurupGameManager>();
            }

            if (gateway == null || gameManager == null)
            {
                OnError?.Invoke("TurupOnlineOrchestrator dependencies are missing.");
                enabled = false;
                return;
            }

            localPlayerId = LoadOrCreatePlayerId();

            gateway.ConnectingEvent += HandleConnecting;
            gateway.ConnectedToLobbyEvent += HandleConnectedToLobby;
            gateway.ConnectionFailedEvent += HandleError;
            gateway.RoomJoinFailedEvent += HandleError;
            gateway.JoinedRoomEvent += HandleJoinedRoom;
            gateway.LeftRoomEvent += HandleLeftRoom;
            gateway.RemotePlayerLeftEvent += HandleRemotePlayerLeft;
            gateway.MasterClientSwitchedEvent += HandleMasterSwitched;
            gateway.NetworkEventReceivedEvent += HandleNetworkEvent;
            gameManager.OnStateChanged += HandleStateChanged;
            gameManager.OnRuleViolation += HandleRuleViolation;
        }

        private void OnDestroy()
        {
            if (gateway == null || gameManager == null)
            {
                return;
            }

            gateway.ConnectingEvent -= HandleConnecting;
            gateway.ConnectedToLobbyEvent -= HandleConnectedToLobby;
            gateway.ConnectionFailedEvent -= HandleError;
            gateway.RoomJoinFailedEvent -= HandleError;
            gateway.JoinedRoomEvent -= HandleJoinedRoom;
            gateway.LeftRoomEvent -= HandleLeftRoom;
            gateway.RemotePlayerLeftEvent -= HandleRemotePlayerLeft;
            gateway.MasterClientSwitchedEvent -= HandleMasterSwitched;
            gateway.NetworkEventReceivedEvent -= HandleNetworkEvent;
            gameManager.OnStateChanged -= HandleStateChanged;
            gameManager.OnRuleViolation -= HandleRuleViolation;
        }

        public void Connect()
        {
            if (gateway == null) return;
            gateway.Connect(playerName);
        }

        public void Disconnect()
        {
            if (gateway == null) return;
            gateway.Disconnect();
        }

        public void HostRoom(string roomCode)
        {
            if (gateway == null) return;
            waitingToCreateState = true;
            waitingToJoinState = false;
            pendingRoomCode = string.IsNullOrWhiteSpace(roomCode) ? GenerateRoomCode() : roomCode.Trim().ToUpperInvariant();
            gateway.CreatePrivateRoom(pendingRoomCode);
        }

        public void JoinRoom(string roomCode)
        {
            if (gateway == null) return;
            if (string.IsNullOrWhiteSpace(roomCode))
            {
                OnError?.Invoke("Room code is required.");
                return;
            }

            waitingToCreateState = false;
            waitingToJoinState = true;
            pendingRoomCode = roomCode.Trim().ToUpperInvariant();
            gateway.JoinPrivateRoom(pendingRoomCode);
        }

        public void LeaveRoom()
        {
            if (gateway == null) return;
            gateway.LeaveCurrentRoom();
        }

        public void RequestStartMatch(int seed = 0)
        {
            if (gateway == null) return;
            if (gateway.IsMasterClient)
            {
                bool changed = gameManager.StartMatch(seed);
                if (changed)
                {
                    BroadcastSnapshots();
                }
                return;
            }

            object[] payload = { seed };
            if (!gateway.RaiseToMaster(TurupNetEvents.StartMatchIntent, payload))
            {
                OnError?.Invoke("Not connected to the room.");
            }
        }

        public void RequestSelectTrump(Suit suit)
        {
            if (gateway == null) return;
            if (gateway.IsMasterClient)
            {
                bool changed = gameManager.SelectTrump(localPlayerId, suit);
                if (changed)
                {
                    BroadcastSnapshots();
                }
                return;
            }

            object[] payload = { localPlayerId, (int)suit };
            if (!gateway.RaiseToMaster(TurupNetEvents.SelectTrumpIntent, payload))
            {
                OnError?.Invoke("Not connected to the room.");
            }
        }

        public void RequestPlayCard(Card card)
        {
            if (gateway == null) return;
            if (gateway.IsMasterClient)
            {
                bool changed = gameManager.PlayCard(localPlayerId, card);
                if (changed)
                {
                    BroadcastSnapshots();
                }
                return;
            }

            object[] payload = { localPlayerId, card.Key() };
            if (!gateway.RaiseToMaster(TurupNetEvents.PlayCardIntent, payload))
            {
                OnError?.Invoke("Not connected to the room.");
            }
        }

        public RoomState GetCurrentState()
        {
            return gameManager.State;
        }

        private void HandleConnecting()
        {
            OnConnecting?.Invoke();
        }

        private void HandleConnectedToLobby()
        {
            OnConnectedToLobby?.Invoke();
        }

        private void HandleJoinedRoom()
        {
            actorToPlayerId.Clear();
            playerIdToActor.Clear();

            if (gateway.IsMasterClient && waitingToCreateState)
            {
                gameManager.CreateRoom(localPlayerId, playerName, MatchMode.OnlineRoom, pendingRoomCode);
                actorToPlayerId[gateway.LocalActorNumber] = localPlayerId;
                playerIdToActor[localPlayerId] = gateway.LocalActorNumber;
                waitingToCreateState = false;
                BroadcastSnapshots();
                OnJoinedRoom?.Invoke();
                return;
            }

            if (waitingToJoinState)
            {
                object[] payload = { localPlayerId, playerName };
                gateway.RaiseToMaster(TurupNetEvents.JoinIntent, payload);
                waitingToJoinState = false;
                OnJoinedRoom?.Invoke();
                return;
            }

            OnJoinedRoom?.Invoke();
        }

        private void HandleLeftRoom()
        {
            actorToPlayerId.Clear();
            playerIdToActor.Clear();
            OnLeftRoom?.Invoke();
        }

        private void HandleRemotePlayerLeft(int actorNumber)
        {
            // A departure mid-match cannot be resumed (host-authoritative state + redacted snapshots),
            // and leaving a ghost seat would deadlock on that seat's turn. End the match for everyone;
            // this callback fires on all remaining clients.
            MatchPhase phase = gameManager.State.Phase;
            if (phase == MatchPhase.TrumpSelection || phase == MatchPhase.Playing)
            {
                OnError?.Invoke("A player left. Match ended.");
                gateway.LeaveCurrentRoom();
                return;
            }

            if (!gateway.IsMasterClient)
            {
                return;
            }

            if (actorToPlayerId.TryGetValue(actorNumber, out string pid))
            {
                actorToPlayerId.Remove(actorNumber);
                playerIdToActor.Remove(pid);
                // Free the lobby seat so it can be re-filled, and let clients see the updated roster.
                if (gameManager.RemovePlayer(pid))
                {
                    BroadcastSnapshots();
                }
            }
        }

        private void HandleMasterSwitched()
        {
            // The promoted client only ever held redacted snapshots and empty actor maps, so it cannot
            // act as authority. End the match gracefully rather than silently stalling.
            OnError?.Invoke("Host left. Match ended.");
            gateway.LeaveCurrentRoom();
        }

        private void HandleNetworkEvent(byte eventCode, object data, int sender)
        {
            if (eventCode == TurupNetEvents.Snapshot)
            {
                object[] snapshotPayload = data as object[];
                if (snapshotPayload == null || snapshotPayload.Length == 0)
                {
                    return;
                }

                string json = snapshotPayload[0] as string;
                if (string.IsNullOrEmpty(json))
                {
                    return;
                }

                gameManager.ImportStateJson(json);
                return;
            }

            if (eventCode == TurupNetEvents.Error)
            {
                object[] errorPayload = data as object[];
                string reason = (errorPayload != null && errorPayload.Length > 0)
                    ? errorPayload[0] as string
                    : "Online error.";
                OnError?.Invoke(reason);
                return;
            }

            if (!gateway.IsMasterClient)
            {
                return;
            }

            object[] payload = data as object[];
            if (payload == null)
            {
                return;
            }

            bool changed = false;

            switch (eventCode)
            {
                case TurupNetEvents.JoinIntent:
                    if (payload.Length >= 2)
                    {
                        string playerId = payload[0] as string;
                        string name = payload[1] as string;
                        if (!string.IsNullOrEmpty(playerId) && !string.IsNullOrEmpty(name))
                        {
                            changed = gameManager.JoinRoom(playerId, name);
                            if (changed)
                            {
                                actorToPlayerId[sender] = playerId;
                                playerIdToActor[playerId] = sender;
                            }
                            else
                            {
                                // Don't register a stale mapping or dump the client into a redacted
                                // spectator board; tell that specific actor why the join failed.
                                gateway.RaiseToActor(TurupNetEvents.Error, new object[] { "Could not join — the room is full or the match already started." }, sender);
                            }
                        }
                    }
                    break;

                case TurupNetEvents.StartMatchIntent:
                    if (payload.Length >= 1)
                    {
                        int seed = Convert.ToInt32(payload[0]);
                        changed = gameManager.StartMatch(seed);
                    }
                    break;

                case TurupNetEvents.SelectTrumpIntent:
                    if (payload.Length >= 2)
                    {
                        string playerId = payload[0] as string;
                        int suitValue = Convert.ToInt32(payload[1]);
                        if (!string.IsNullOrEmpty(playerId))
                        {
                            changed = gameManager.SelectTrump(playerId, (Suit)suitValue);
                        }
                    }
                    break;

                case TurupNetEvents.PlayCardIntent:
                    if (payload.Length >= 2)
                    {
                        string playerId = payload[0] as string;
                        string cardKey = payload[1] as string;
                        if (!string.IsNullOrEmpty(playerId) && !string.IsNullOrEmpty(cardKey))
                        {
                            changed = gameManager.PlayCard(playerId, Card.FromKey(cardKey));
                        }
                    }
                    break;
            }

            if (changed)
            {
                BroadcastSnapshots();
            }
        }

        private void BroadcastSnapshots()
        {
            if (!gateway.IsMasterClient)
            {
                return;
            }

            for (int i = 0; i < gameManager.State.Players.Count; i++)
            {
                PlayerState ps = gameManager.State.Players[i];
                if (!playerIdToActor.TryGetValue(ps.PlayerId, out int actor))
                {
                    continue;
                }
                BroadcastSnapshotToActor(actor);
            }
        }

        private void BroadcastSnapshotToActor(int actor)
        {
            if (actor == gateway.LocalActorNumber)
            {
                return;
            }

            if (!actorToPlayerId.TryGetValue(actor, out string targetPlayerId))
            {
                return;
            }

            string json = BuildRedactedSnapshotJson(targetPlayerId);
            object[] payload = { json };
            gateway.RaiseToActor(TurupNetEvents.Snapshot, payload, actor);
        }

        private string BuildRedactedSnapshotJson(string targetPlayerId)
        {
            string fullJson = gameManager.ExportStateJson();
            RoomState clone = JsonUtility.FromJson<RoomState>(fullJson);
            if (clone == null)
            {
                return fullJson;
            }

            int trumpSelectorSeat = clone.TrumpSelectorSeat;
            int targetSeat = -1;
            if (clone.Players != null)
            {
                for (int i = 0; i < clone.Players.Count; i++)
                {
                    PlayerState p = clone.Players[i];
                    if (p.PlayerId == targetPlayerId)
                    {
                        targetSeat = p.Seat;
                        continue;
                    }
                    if (p.Hand != null)
                    {
                        p.Hand.Clear();
                    }
                }
            }

            if (clone.RemainingDeck != null)
            {
                clone.RemainingDeck.Clear();
            }

            if (clone.TrumpChoiceCards != null && targetSeat != trumpSelectorSeat)
            {
                clone.TrumpChoiceCards.Clear();
            }

            return JsonUtility.ToJson(clone);
        }

        private void HandleStateChanged(RoomState state)
        {
            OnStateChanged?.Invoke(state);
        }

        private void HandleRuleViolation(string reason)
        {
            OnError?.Invoke(reason);
        }

        private void HandleError(string reason)
        {
            OnError?.Invoke(reason);
        }

        private string LoadOrCreatePlayerId()
        {
            const string key = "turup.player.id";
            string existing = PlayerPrefs.GetString(key, string.Empty);
            if (!string.IsNullOrWhiteSpace(existing))
            {
                return existing;
            }

            string created = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(key, created);
            PlayerPrefs.Save();
            return created;
        }

        private string GenerateRoomCode()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            char[] chars = new char[6];
            System.Random random = new System.Random(Guid.NewGuid().GetHashCode());
            for (int i = 0; i < chars.Length; i++)
            {
                chars[i] = alphabet[random.Next(alphabet.Length)];
            }
            return new string(chars);
        }
    }
}
