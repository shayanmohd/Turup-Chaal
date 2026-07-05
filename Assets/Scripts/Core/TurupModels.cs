using System;
using System.Collections.Generic;

namespace TurupChaal.Core
{
    public enum MatchMode
    {
        LocalPassAndPlay = 0,
        OnlineRoom = 1
    }

    public enum MatchPhase
    {
        None = 0,
        Lobby = 1,
        TrumpSelection = 2,
        Playing = 3,
        Finished = 4
    }

    public enum Suit
    {
        Clubs = 0,
        Diamonds = 1,
        Hearts = 2,
        Spades = 3
    }

    [Serializable]
    public struct Card : IEquatable<Card>
    {
        public Suit Suit;
        public int Rank;

        public Card(Suit suit, int rank)
        {
            Suit = suit;
            Rank = rank;
        }

        public bool Equals(Card other)
        {
            return Suit == other.Suit && Rank == other.Rank;
        }

        public override bool Equals(object obj)
        {
            return obj is Card other && Equals(other);
        }

        public override int GetHashCode()
        {
            return ((int)Suit * 97) ^ Rank;
        }

        public string Key()
        {
            return ((int)Suit).ToString() + ":" + Rank.ToString();
        }

        public static Card FromKey(string key)
        {
            string[] parts = key.Split(':');
            return new Card((Suit)int.Parse(parts[0]), int.Parse(parts[1]));
        }
    }

    [Serializable]
    public struct PlayedCard
    {
        public int Seat;
        public Card Card;

        public PlayedCard(int seat, Card card)
        {
            Seat = seat;
            Card = card;
        }
    }

    [Serializable]
    public class PlayerState
    {
        public string PlayerId;
        public string Name;
        public int Seat;
        public List<Card> Hand = new List<Card>(13);
        public int Team = 0;
    }

    [Serializable]
    public class RoomState
    {
        public string RoomCode = string.Empty;
        public MatchMode Mode = MatchMode.LocalPassAndPlay;
        public MatchPhase Phase = MatchPhase.None;
        public int CreatorSeat = 0;
        public int TrumpSelectorSeat = 0;
        public int CurrentTurnSeat = 0;
        public int LastTrickWinnerSeat = -1;
        public int MatchesPlayed = 0;
        public int TrickNumber = 0;
        public int DealStage = 0;
        public bool TrumpSelected = false;
        public Suit TrumpSuit = Suit.Spades;
        public int WinnerTeam = -1;
        public int[] TeamTricks = new int[2];
        public List<Card> TrumpChoiceCards = new List<Card>(5);
        public List<Card> RemainingDeck = new List<Card>(52);
        public List<PlayedCard> CurrentTrick = new List<PlayedCard>(4);
        public List<PlayerState> Players = new List<PlayerState>(4);
    }
}
