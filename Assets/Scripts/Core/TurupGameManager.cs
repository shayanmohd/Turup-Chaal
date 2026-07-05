using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurupChaal.Core
{
    public sealed class TurupGameManager : MonoBehaviour
    {
        public RoomState State { get; private set; } = new RoomState();

        public event Action<RoomState> OnStateChanged;
        public event Action<string> OnRuleViolation;

        public string CreateRoom(string hostPlayerId, string hostName, MatchMode mode, string roomCode = "")
        {
            State = new RoomState
            {
                RoomCode = string.IsNullOrWhiteSpace(roomCode) ? GenerateRoomCode() : roomCode.Trim().ToUpperInvariant(),
                Mode = mode,
                Phase = MatchPhase.Lobby,
                CreatorSeat = 0,
                TrumpSelectorSeat = 0,
                CurrentTurnSeat = 0
            };
            NormalizeState(State);

            State.Players.Add(new PlayerState
            {
                PlayerId = hostPlayerId,
                Name = hostName,
                Seat = 0,
                Team = 0
            });

            EmitState();
            return State.RoomCode;
        }

        public bool JoinRoom(string playerId, string playerName)
        {
            NormalizeState(State);
            if (State.Phase != MatchPhase.Lobby)
            {
                return Reject("Room is not in lobby.");
            }

            if (State.Players.Count >= 4)
            {
                return Reject("Room is full.");
            }

            if (FindPlayerById(playerId) != null)
            {
                return Reject("Player already exists in room.");
            }

            int seat = FindNextAvailableSeat();
            if (seat < 0)
            {
                return Reject("No seat available.");
            }

            State.Players.Add(new PlayerState
            {
                PlayerId = playerId,
                Name = playerName,
                Seat = seat,
                Team = seat % 2
            });

            EmitState();
            return true;
        }

        public bool StartMatch(int seed = 0)
        {
            NormalizeState(State);
            if (State.Players.Count != 4)
            {
                return Reject("Exactly 4 players are required.");
            }

            if (State.Phase != MatchPhase.Lobby && State.Phase != MatchPhase.Finished)
            {
                return Reject("Match cannot start in current phase.");
            }

            for (int i = 0; i < State.Players.Count; i++)
            {
                State.Players[i].Hand.Clear();
            }

            State.TeamTricks[0] = 0;
            State.TeamTricks[1] = 0;
            State.WinnerTeam = -1;
            State.TrickNumber = 0;
            State.DealStage = 0;
            State.TrumpSelected = false;
            State.TrumpChoiceCards.Clear();
            State.CurrentTrick.Clear();
            State.LastTrickWinnerSeat = -1;

            if (State.MatchesPlayed == 0)
            {
                State.TrumpSelectorSeat = State.CreatorSeat;
            }
            else
            {
                State.TrumpSelectorSeat = (State.TrumpSelectorSeat + 1) % 4;
            }

            List<Card> deck = BuildDeck();
            ShuffleDeck(deck, seed);
            State.RemainingDeck = deck;

            if (!DealBatch(5))
            {
                return Reject("Failed during first dealing batch.");
            }

            State.DealStage = 1;

            PlayerState trumpSelector = FindPlayerBySeat(State.TrumpSelectorSeat);
            if (trumpSelector == null || trumpSelector.Hand.Count < 5)
            {
                return Reject("Trump selector cards are not available.");
            }

            State.TrumpChoiceCards.Clear();
            for (int i = 0; i < 5; i++)
            {
                State.TrumpChoiceCards.Add(trumpSelector.Hand[i]);
            }

            State.Phase = MatchPhase.TrumpSelection;
            State.CurrentTurnSeat = State.TrumpSelectorSeat;
            EmitState();
            return true;
        }

        public bool SelectTrump(string playerId, Suit suit)
        {
            NormalizeState(State);
            if (State.Phase != MatchPhase.TrumpSelection)
            {
                return Reject("Not in trump selection phase.");
            }

            PlayerState selector = FindPlayerBySeat(State.TrumpSelectorSeat);
            if (selector == null || selector.PlayerId != playerId)
            {
                return Reject("Only the trump selector can select trump.");
            }

            bool suitAllowed = false;
            for (int i = 0; i < State.TrumpChoiceCards.Count; i++)
            {
                if (State.TrumpChoiceCards[i].Suit == suit)
                {
                    suitAllowed = true;
                    break;
                }
            }

            if (!suitAllowed)
            {
                return Reject("Selected suit is not available in trump choice cards.");
            }

            State.TrumpSuit = suit;
            State.TrumpSelected = true;

            if (!DealBatch(4))
            {
                return Reject("Failed during second dealing batch.");
            }

            State.DealStage = 2;

            if (!DealBatch(4))
            {
                return Reject("Failed during final dealing batch.");
            }

            State.DealStage = 3;

            if (State.RemainingDeck.Count != 0)
            {
                return Reject("Deck did not end cleanly after 5-4-4 dealing.");
            }

            State.TrumpChoiceCards.Clear();
            State.Phase = MatchPhase.Playing;
            State.CurrentTurnSeat = State.TrumpSelectorSeat;
            EmitState();
            return true;
        }

        public bool PlayCard(string playerId, Card card)
        {
            NormalizeState(State);
            if (State.Phase != MatchPhase.Playing)
            {
                return Reject("Game is not in playing phase.");
            }

            PlayerState player = FindPlayerById(playerId);
            if (player == null)
            {
                return Reject("Player not found.");
            }

            if (player.Seat != State.CurrentTurnSeat)
            {
                return Reject("It is not this player's turn.");
            }

            int cardIndex = IndexOfCard(player.Hand, card);
            if (cardIndex < 0)
            {
                return Reject("Card is not in player's hand.");
            }

            if (State.CurrentTrick.Count > 0)
            {
                Suit ledSuit = State.CurrentTrick[0].Card.Suit;
                bool hasLedSuit = HasSuit(player.Hand, ledSuit);
                if (hasLedSuit && card.Suit != ledSuit)
                {
                    return Reject("Player must follow led suit.");
                }
            }

            player.Hand.RemoveAt(cardIndex);
            State.CurrentTrick.Add(new PlayedCard(player.Seat, card));

            if (State.CurrentTrick.Count < 4)
            {
                State.CurrentTurnSeat = (State.CurrentTurnSeat + 1) % 4;
                EmitState();
                return true;
            }

            int winnerSeat = ResolveTrickWinner(State.CurrentTrick, State.TrumpSuit);
            int winnerTeam = winnerSeat % 2;
            State.TeamTricks[winnerTeam] += 1;
            State.TrickNumber += 1;
            State.LastTrickWinnerSeat = winnerSeat;
            State.CurrentTrick.Clear();

            if (State.TeamTricks[winnerTeam] >= 7)
            {
                State.WinnerTeam = winnerTeam;
                State.Phase = MatchPhase.Finished;
                State.CurrentTurnSeat = winnerSeat;
                State.MatchesPlayed += 1;
                EmitState();
                return true;
            }

            State.CurrentTurnSeat = winnerSeat;
            EmitState();
            return true;
        }

        public bool ForceFinishAndAssignWinner(int team)
        {
            if (team < 0 || team > 1)
            {
                return Reject("Invalid team.");
            }

            State.WinnerTeam = team;
            State.Phase = MatchPhase.Finished;
            State.MatchesPlayed += 1;
            EmitState();
            return true;
        }

        public string ExportStateJson()
        {
            return JsonUtility.ToJson(State);
        }

        public void ImportStateJson(string json)
        {
            RoomState imported = JsonUtility.FromJson<RoomState>(json);
            if (imported == null)
            {
                Reject("Could not import room state.");
                return;
            }

            NormalizeState(imported);

            State = imported;
            EmitState();
        }

        public int SeatOf(string playerId)
        {
            PlayerState player = FindPlayerById(playerId);
            return player == null ? -1 : player.Seat;
        }

        public bool RemovePlayer(string playerId)
        {
            if (State.Phase != MatchPhase.Lobby)
            {
                return false;
            }

            for (int i = 0; i < State.Players.Count; i++)
            {
                if (State.Players[i].PlayerId == playerId)
                {
                    State.Players.RemoveAt(i);
                    EmitState();
                    return true;
                }
            }

            return false;
        }

        private bool DealBatch(int cardsPerPlayer)
        {
            NormalizeState(State);
            if (cardsPerPlayer <= 0)
            {
                return false;
            }

            for (int seat = 0; seat < 4; seat++)
            {
                PlayerState player = FindPlayerBySeat(seat);
                if (player == null)
                {
                    return false;
                }

                for (int i = 0; i < cardsPerPlayer; i++)
                {
                    if (State.RemainingDeck.Count == 0)
                    {
                        return false;
                    }

                    Card top = State.RemainingDeck[0];
                    player.Hand.Add(top);
                    State.RemainingDeck.RemoveAt(0);
                }
            }

            return true;
        }

        private int ResolveTrickWinner(List<PlayedCard> trick, Suit trumpSuit)
        {
            Suit ledSuit = trick[0].Card.Suit;
            int winningSeat = trick[0].Seat;
            int bestRank = -1;
            bool hasTrump = false;

            for (int i = 0; i < trick.Count; i++)
            {
                PlayedCard played = trick[i];
                if (played.Card.Suit == trumpSuit)
                {
                    if (!hasTrump || played.Card.Rank > bestRank)
                    {
                        hasTrump = true;
                        bestRank = played.Card.Rank;
                        winningSeat = played.Seat;
                    }
                }
            }

            if (hasTrump)
            {
                return winningSeat;
            }

            bestRank = -1;
            for (int i = 0; i < trick.Count; i++)
            {
                PlayedCard played = trick[i];
                if (played.Card.Suit == ledSuit && played.Card.Rank > bestRank)
                {
                    bestRank = played.Card.Rank;
                    winningSeat = played.Seat;
                }
            }

            return winningSeat;
        }

        private bool HasSuit(List<Card> hand, Suit suit)
        {
            for (int i = 0; i < hand.Count; i++)
            {
                if (hand[i].Suit == suit)
                {
                    return true;
                }
            }

            return false;
        }

        private int IndexOfCard(List<Card> hand, Card card)
        {
            for (int i = 0; i < hand.Count; i++)
            {
                if (hand[i].Equals(card))
                {
                    return i;
                }
            }

            return -1;
        }

        private int FindNextAvailableSeat()
        {
            for (int seat = 0; seat < 4; seat++)
            {
                bool occupied = false;
                for (int i = 0; i < State.Players.Count; i++)
                {
                    if (State.Players[i].Seat == seat)
                    {
                        occupied = true;
                        break;
                    }
                }

                if (!occupied)
                {
                    return seat;
                }
            }

            return -1;
        }

        private PlayerState FindPlayerById(string playerId)
        {
            for (int i = 0; i < State.Players.Count; i++)
            {
                if (State.Players[i].PlayerId == playerId)
                {
                    return State.Players[i];
                }
            }

            return null;
        }

        private PlayerState FindPlayerBySeat(int seat)
        {
            for (int i = 0; i < State.Players.Count; i++)
            {
                if (State.Players[i].Seat == seat)
                {
                    return State.Players[i];
                }
            }

            return null;
        }

        private bool Reject(string reason)
        {
            OnRuleViolation?.Invoke(reason);
            return false;
        }

        private void EmitState()
        {
            OnStateChanged?.Invoke(State);
        }

        private static List<Card> BuildDeck()
        {
            List<Card> deck = new List<Card>(52);
            for (int suit = 0; suit < 4; suit++)
            {
                for (int rank = 2; rank <= 14; rank++)
                {
                    deck.Add(new Card((Suit)suit, rank));
                }
            }

            return deck;
        }

        private static void ShuffleDeck(List<Card> deck, int seed)
        {
            int randomSeed = seed == 0 ? Environment.TickCount : seed;
            System.Random random = new System.Random(randomSeed);

            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                Card temp = deck[i];
                deck[i] = deck[j];
                deck[j] = temp;
            }
        }

        private static string GenerateRoomCode()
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

        private static void NormalizeState(RoomState state)
        {
            if (state == null)
            {
                return;
            }

            if (state.TeamTricks == null || state.TeamTricks.Length != 2)
            {
                int[] replacement = new int[2];
                if (state.TeamTricks != null)
                {
                    for (int i = 0; i < state.TeamTricks.Length && i < 2; i++)
                    {
                        replacement[i] = state.TeamTricks[i];
                    }
                }
                state.TeamTricks = replacement;
            }

            if (state.TrumpChoiceCards == null)
            {
                state.TrumpChoiceCards = new List<Card>(5);
            }

            if (state.RemainingDeck == null)
            {
                state.RemainingDeck = new List<Card>(52);
            }

            if (state.CurrentTrick == null)
            {
                state.CurrentTrick = new List<PlayedCard>(4);
            }

            if (state.Players == null)
            {
                state.Players = new List<PlayerState>(4);
            }

            for (int i = 0; i < state.Players.Count; i++)
            {
                if (state.Players[i] == null)
                {
                    state.Players[i] = new PlayerState();
                }
                if (state.Players[i].Hand == null)
                {
                    state.Players[i].Hand = new List<Card>(13);
                }
            }
        }
    }
}
