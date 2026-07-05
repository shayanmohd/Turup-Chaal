using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TurupChaal.Ads;
using TurupChaal.Core;
using TurupChaal.Local;
using TurupChaal.Networking;

namespace TurupChaal.UI
{
    public sealed class GameUIManager : MonoBehaviour
    {
        [SerializeField] private TurupGameManager gameManager;
        [SerializeField] private LocalPassAndPlayBootstrap localBootstrap;
        [SerializeField] private TurupOnlineOrchestrator onlineOrchestrator;
        [SerializeField] private AdMobService adService;
        [SerializeField] private CardSpriteCatalog catalog;
        [SerializeField] private CardVisualPool cardPool;

        [SerializeField] private RectTransform handBottom;
        [SerializeField] private RectTransform handLeft;
        [SerializeField] private RectTransform handTop;
        [SerializeField] private RectTransform handRight;
        [SerializeField] private RectTransform trickArea;

        [SerializeField] private Text statusText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text roomCodeText;
        [SerializeField] private Text turnText;
        [SerializeField] private Text trumpBadgeText;

        [SerializeField] private GameObject trumpOverlayRoot;
        [SerializeField] private RectTransform trumpChoicesContainer;
        [SerializeField] private Button trumpClubsButton;
        [SerializeField] private Button trumpDiamondsButton;
        [SerializeField] private Button trumpHeartsButton;
        [SerializeField] private Button trumpSpadesButton;

        [SerializeField] private GameObject finishedOverlayRoot;
        [SerializeField] private Text finishedText;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button watchAdRewardButton;
        [SerializeField] private Button leaveMatchButton;

        [SerializeField] private float cardSpacingHorizontal = 60f;
        [SerializeField] private float cardSpacingVertical = 32f;
        [SerializeField] private int interstitialEveryNRounds = 3;

        private readonly Dictionary<int, List<CardVisual>> seatHands = new Dictionary<int, List<CardVisual>>();
        private readonly List<CardVisual> trickVisuals = new List<CardVisual>(4);
        private readonly List<CardVisual> trumpChoiceVisuals = new List<CardVisual>(5);
        private int lastMatchesPlayed = 0;
        private int localSeatOverride = -1;
        private bool onlineMode = false;
        private bool initialized;

        private static readonly string[] TeamNames = { "Team A", "Team B" };
        private static readonly string[] SuitGlyph = { "♣", "♦", "♥", "♠" };

        public void SetLocalSeat(int seat, bool online)
        {
            localSeatOverride = seat;
            onlineMode = online;
            if (gameManager != null)
            {
                OnStateChanged(gameManager.State);
            }
        }

        private void Awake()
        {
            for (int i = 0; i < 4; i++) seatHands[i] = new List<CardVisual>(13);
        }

        private void Start()
        {
            EnsureWired();
            if (statusText != null) statusText.text = "";
            if (scoreText != null) scoreText.text = "";
            if (roomCodeText != null) roomCodeText.text = "";
            if (turnText != null) turnText.text = "";
            if (trumpBadgeText != null) trumpBadgeText.text = "";
        }

        private void EnsureWired()
        {
            if (initialized) return;
            initialized = true;

            if (gameManager == null) gameManager = FindObjectOfType<TurupGameManager>();
            if (localBootstrap == null) localBootstrap = FindObjectOfType<LocalPassAndPlayBootstrap>();
            if (onlineOrchestrator == null) onlineOrchestrator = FindObjectOfType<TurupOnlineOrchestrator>();
            if (adService == null) adService = FindObjectOfType<AdMobService>();
            if (catalog == null) catalog = FindObjectOfType<CardSpriteCatalog>();
            if (cardPool == null) cardPool = FindObjectOfType<CardVisualPool>();

            if (gameManager != null)
            {
                gameManager.OnStateChanged += OnStateChanged;
                gameManager.OnRuleViolation += OnRuleViolation;
            }

            if (trumpClubsButton != null) trumpClubsButton.onClick.AddListener(() => SelectTrump(Suit.Clubs));
            if (trumpDiamondsButton != null) trumpDiamondsButton.onClick.AddListener(() => SelectTrump(Suit.Diamonds));
            if (trumpHeartsButton != null) trumpHeartsButton.onClick.AddListener(() => SelectTrump(Suit.Hearts));
            if (trumpSpadesButton != null) trumpSpadesButton.onClick.AddListener(() => SelectTrump(Suit.Spades));

            if (trumpOverlayRoot != null) trumpOverlayRoot.SetActive(false);
            if (finishedOverlayRoot != null) finishedOverlayRoot.SetActive(false);
        }

        public void ResetForNewMatch()
        {
            ClearAllVisuals();
            if (statusText != null) statusText.text = "";
            if (trumpBadgeText != null) trumpBadgeText.text = "";
        }

        private void SelectTrump(Suit suit)
        {
            if (gameManager == null) return;
            if (onlineMode && onlineOrchestrator != null)
            {
                onlineOrchestrator.RequestSelectTrump(suit);
                return;
            }

            PlayerState selector = null;
            for (int i = 0; i < gameManager.State.Players.Count; i++)
            {
                if (gameManager.State.Players[i].Seat == gameManager.State.TrumpSelectorSeat)
                {
                    selector = gameManager.State.Players[i];
                    break;
                }
            }
            if (selector == null) return;
            gameManager.SelectTrump(selector.PlayerId, suit);
        }

        private void OnRuleViolation(string message)
        {
            if (statusText != null) statusText.text = "<color=#ff7676>" + message + "</color>";
        }

        private void OnStateChanged(RoomState state)
        {
            if (state == null)
            {
                return;
            }

            try
            {
                UpdateHud(state);

                switch (state.Phase)
                {
                    case MatchPhase.None:
                    case MatchPhase.Lobby:
                        ClearAllVisuals();
                        if (trumpOverlayRoot != null) trumpOverlayRoot.SetActive(false);
                        if (finishedOverlayRoot != null) finishedOverlayRoot.SetActive(false);
                        break;

                    case MatchPhase.TrumpSelection:
                        LayoutAllHands(state, true);
                        ShowTrumpOverlay(state);
                        if (finishedOverlayRoot != null) finishedOverlayRoot.SetActive(false);
                        break;

                    case MatchPhase.Playing:
                        if (trumpOverlayRoot != null) trumpOverlayRoot.SetActive(false);
                        if (finishedOverlayRoot != null) finishedOverlayRoot.SetActive(false);
                        LayoutAllHands(state, true);
                        LayoutCurrentTrick(state);
                        SetInteractableForCurrentTurn(state);
                        break;

                    case MatchPhase.Finished:
                        LayoutAllHands(state, true);
                        LayoutCurrentTrick(state);
                        ShowFinished(state);
                        if (state.MatchesPlayed > lastMatchesPlayed && interstitialEveryNRounds > 0
                            && state.MatchesPlayed % interstitialEveryNRounds == 0)
                        {
                            if (adService != null) adService.ShowInterstitial();
                        }
                        lastMatchesPlayed = state.MatchesPlayed;
                        break;
                }
            }
            catch (System.Exception ex)
            {
                if (statusText != null) statusText.text = "<color=#ff7676>UI error: " + ex.GetType().Name + "</color>";
                Debug.LogException(ex);
            }
        }

        private void UpdateHud(RoomState state)
        {
            if (roomCodeText != null)
            {
                if (state.Mode == MatchMode.OnlineRoom && !string.IsNullOrEmpty(state.RoomCode))
                {
                    roomCodeText.text = "Room " + state.RoomCode;
                }
                else if (!onlineMode)
                {
                    roomCodeText.text = "Practice";
                }
                else
                {
                    roomCodeText.text = "";
                }
            }
            int team0 = state.TeamTricks != null && state.TeamTricks.Length > 0 ? state.TeamTricks[0] : 0;
            int team1 = state.TeamTricks != null && state.TeamTricks.Length > 1 ? state.TeamTricks[1] : 0;
            if (scoreText != null) scoreText.text = TeamNames[0] + " " + team0 + "  -  " + team1 + " " + TeamNames[1];

            int localSeat = ResolveLocalSeat();

            if (turnText != null)
            {
                if (state.Phase == MatchPhase.Playing || state.Phase == MatchPhase.TrumpSelection)
                {
                    bool isLocalTurn = state.CurrentTurnSeat == localSeat || (!onlineMode && state.Mode == MatchMode.LocalPassAndPlay);
                    string label = onlineMode ? (isLocalTurn ? "Your Turn" : "P" + (state.CurrentTurnSeat + 1) + "'s Turn") : "P" + (state.CurrentTurnSeat + 1);
                    turnText.text = label;
                }
                else
                {
                    turnText.text = "";
                }
            }

            if (trumpBadgeText != null)
            {
                if (state.TrumpSelected && state.Phase == MatchPhase.Playing)
                {
                    int suitIndex = (int)state.TrumpSuit;
                    string color = (state.TrumpSuit == Suit.Hearts || state.TrumpSuit == Suit.Diamonds) ? "#ff5b5b" : "#1d1d1d";
                    trumpBadgeText.text = "<color=#f4ecd8>Trump </color><color=" + color + ">" + SuitGlyph[suitIndex] + "</color>";
                }
                else
                {
                    trumpBadgeText.text = "";
                }
            }

            if (statusText != null)
            {
                switch (state.Phase)
                {
                    case MatchPhase.None:
                        statusText.text = "";
                        break;
                    case MatchPhase.Lobby:
                        statusText.text = "Waiting for players...";
                        break;
                    case MatchPhase.TrumpSelection:
                        if (onlineMode)
                        {
                            statusText.text = state.TrumpSelectorSeat == localSeat
                                ? "Choose Trump from your first 5 cards."
                                : "Player " + (state.TrumpSelectorSeat + 1) + " is choosing Trump...";
                        }
                        else
                        {
                            statusText.text = "Player " + (state.TrumpSelectorSeat + 1) + ", choose Trump from your first 5 cards.";
                        }
                        break;
                    case MatchPhase.Playing:
                        statusText.text = "Trick " + (state.TrickNumber + 1) + " of 13";
                        break;
                    case MatchPhase.Finished:
                        statusText.text = state.WinnerTeam >= 0 ? (TeamNames[state.WinnerTeam] + " wins the hand!") : "Match Over";
                        break;
                }
            }
        }

        private int ResolveLocalSeat()
        {
            if (localSeatOverride >= 0)
            {
                return localSeatOverride;
            }
            return 0;
        }

        private void ShowTrumpOverlay(RoomState state)
        {
            if (trumpOverlayRoot == null) return;
            if (state.TrumpChoiceCards == null) return;

            int localSeat = ResolveLocalSeat();
            bool canChoose = !onlineMode || state.TrumpSelectorSeat == localSeat;

            trumpOverlayRoot.SetActive(canChoose);
            if (!canChoose)
            {
                ReturnList(trumpChoiceVisuals);
                return;
            }

            ReturnList(trumpChoiceVisuals);

            if (trumpChoicesContainer != null && cardPool != null && catalog != null)
            {
                int count = state.TrumpChoiceCards.Count;
                if (count == 0 && onlineMode)
                {
                    return;
                }
                float spacing = 150f;
                float start = -((count - 1) * spacing) / 2f;
                for (int i = 0; i < count; i++)
                {
                    Card c = state.TrumpChoiceCards[i];
                    CardVisual cv = cardPool.Rent(trumpChoicesContainer);
                    cv.Bind(c, catalog.Get(c), catalog.Back, true, state.TrumpSelectorSeat);
                    cv.SetTargetTransform(new Vector2(start + i * spacing, 0), new Vector3(1.05f, 1.05f, 1f), Quaternion.identity, true);
                    cv.SetInteractable(false);
                    trumpChoiceVisuals.Add(cv);
                }
            }

            if (trumpClubsButton != null) trumpClubsButton.interactable = HasSuit(state, Suit.Clubs);
            if (trumpDiamondsButton != null) trumpDiamondsButton.interactable = HasSuit(state, Suit.Diamonds);
            if (trumpHeartsButton != null) trumpHeartsButton.interactable = HasSuit(state, Suit.Hearts);
            if (trumpSpadesButton != null) trumpSpadesButton.interactable = HasSuit(state, Suit.Spades);
        }

        private bool HasSuit(RoomState state, Suit suit)
        {
            if (state.TrumpChoiceCards == null)
            {
                return false;
            }
            for (int i = 0; i < state.TrumpChoiceCards.Count; i++)
            {
                if (state.TrumpChoiceCards[i].Suit == suit) return true;
            }
            return false;
        }

        private void ShowFinished(RoomState state)
        {
            if (finishedOverlayRoot == null) return;
            finishedOverlayRoot.SetActive(true);
            if (finishedText != null)
            {
                if (state.WinnerTeam >= 0)
                {
                    int localSeat = ResolveLocalSeat();
                    int localTeam = localSeat % 2;
                    bool youWon = (localTeam == state.WinnerTeam) && onlineMode;
                    string headline = youWon ? "You Win!" : (TeamNames[state.WinnerTeam] + " Wins!");
                    int team0 = state.TeamTricks != null && state.TeamTricks.Length > 0 ? state.TeamTricks[0] : 0;
                    int team1 = state.TeamTricks != null && state.TeamTricks.Length > 1 ? state.TeamTricks[1] : 0;
                    finishedText.text = headline + "\n<size=30>" + TeamNames[0] + " " + team0 + "  -  " + team1 + " " + TeamNames[1] + "</size>";
                }
                else
                {
                    finishedText.text = "Match Over";
                }
            }
        }

        private void LayoutAllHands(RoomState state, bool snap)
        {
            for (int seat = 0; seat < 4; seat++)
            {
                PlayerState player = null;
                for (int i = 0; i < state.Players.Count; i++)
                {
                    if (state.Players[i].Seat == seat) { player = state.Players[i]; break; }
                }
                if (player == null) continue;
                LayoutHand(player, state, snap);
            }
        }

        private int ScreenSlotForSeat(int seat)
        {
            int local = ResolveLocalSeat();
            return ((seat - local) + 4) % 4;
        }

        private RectTransform ParentForScreenSlot(int slot)
        {
            switch (slot)
            {
                case 0: return handBottom;
                case 1: return handLeft;
                case 2: return handTop;
                case 3: return handRight;
            }
            return handBottom;
        }

        private void LayoutHand(PlayerState player, RoomState state, bool snap)
        {
            int seat = player.Seat;
            int slot = ScreenSlotForSeat(seat);
            RectTransform parent = ParentForScreenSlot(slot);
            if (parent == null) return;

            if (seat < 0 || seat > 3)
            {
                return;
            }
            if (cardPool == null || catalog == null)
            {
                return;
            }
            if (!seatHands.TryGetValue(seat, out List<CardVisual> visuals))
            {
                visuals = new List<CardVisual>(13);
                seatHands[seat] = visuals;
            }

            int handCount = player.Hand != null ? player.Hand.Count : 0;
            int displayCount = handCount;
            if (onlineMode && slot != 0)
            {
                int total = 13;
                int trickIdx = state.TrickNumber;
                bool playedInTrick = false;
                if (state.CurrentTrick != null)
                {
                    for (int i = 0; i < state.CurrentTrick.Count; i++)
                    {
                        if (state.CurrentTrick[i].Seat == seat) { playedInTrick = true; break; }
                    }
                }
                displayCount = total - trickIdx - (playedInTrick ? 1 : 0);
                if (displayCount < 0) displayCount = 0;
                if (state.Phase == MatchPhase.Lobby || state.Phase == MatchPhase.None) displayCount = 0;
                if (state.Phase == MatchPhase.TrumpSelection && !state.TrumpSelected)
                {
                    displayCount = 5;
                }
            }

            while (visuals.Count > displayCount)
            {
                CardVisual cv = visuals[visuals.Count - 1];
                visuals.RemoveAt(visuals.Count - 1);
                cardPool.Return(cv);
            }
            while (visuals.Count < displayCount)
            {
                CardVisual cv = cardPool.Rent(parent);
                visuals.Add(cv);
            }

            bool faceUp = !onlineMode || slot == 0;

            for (int i = 0; i < displayCount; i++)
            {
                CardVisual cv = visuals[i];
                Card card;
                if (i < handCount)
                {
                    card = player.Hand[i];
                }
                else
                {
                    card = new Card(Suit.Clubs, 2);
                }
                cv.transform.SetParent(parent, false);
                cv.Bind(card, catalog.Get(card), catalog.Back, faceUp, seat);
                cv.Clicked -= OnCardClicked;
                cv.Clicked += OnCardClicked;

                Vector2 pos;
                Vector3 scale = Vector3.one;
                Quaternion rot = Quaternion.identity;

                if (slot == 0)
                {
                    float total = (displayCount - 1) * cardSpacingHorizontal;
                    pos = new Vector2(-total / 2f + i * cardSpacingHorizontal, 0);
                }
                else if (slot == 2)
                {
                    float total = (displayCount - 1) * cardSpacingHorizontal * 0.7f;
                    pos = new Vector2(total / 2f - i * cardSpacingHorizontal * 0.7f, 0);
                    scale = new Vector3(0.7f, 0.7f, 1f);
                    rot = Quaternion.Euler(0, 0, 180);
                }
                else if (slot == 1)
                {
                    float total = (displayCount - 1) * cardSpacingVertical;
                    pos = new Vector2(0, -total / 2f + i * cardSpacingVertical);
                    rot = Quaternion.Euler(0, 0, 90);
                    scale = new Vector3(0.7f, 0.7f, 1f);
                }
                else
                {
                    float total = (displayCount - 1) * cardSpacingVertical;
                    pos = new Vector2(0, total / 2f - i * cardSpacingVertical);
                    rot = Quaternion.Euler(0, 0, -90);
                    scale = new Vector3(0.7f, 0.7f, 1f);
                }

                cv.SetTargetTransform(pos, scale, rot, snap);
            }
        }

        private void LayoutCurrentTrick(RoomState state)
        {
            ReturnList(trickVisuals);
            if (trickArea == null || cardPool == null || catalog == null || state.CurrentTrick == null) return;
            for (int i = 0; i < state.CurrentTrick.Count; i++)
            {
                PlayedCard pc = state.CurrentTrick[i];
                CardVisual cv = cardPool.Rent(trickArea);
                cv.Bind(pc.Card, catalog.Get(pc.Card), catalog.Back, true, pc.Seat);
                int slot = ScreenSlotForSeat(pc.Seat);
                Vector2 pos = OffsetForSlot(slot) * 90f;
                cv.SetTargetTransform(pos, Vector3.one, Quaternion.identity, false);
                cv.SetInteractable(false);
                trickVisuals.Add(cv);
            }
        }

        private void SetInteractableForCurrentTurn(RoomState state)
        {
            int localSeat = ResolveLocalSeat();
            for (int seat = 0; seat < 4; seat++)
            {
                bool canPlayThisSeat;
                if (onlineMode)
                {
                    canPlayThisSeat = (seat == state.CurrentTurnSeat) && (seat == localSeat);
                }
                else
                {
                    canPlayThisSeat = (seat == state.CurrentTurnSeat);
                }
                if (!seatHands.TryGetValue(seat, out List<CardVisual> visuals))
                {
                    continue;
                }
                for (int i = 0; i < visuals.Count; i++)
                {
                    visuals[i].SetInteractable(canPlayThisSeat);
                }
            }
        }

        private void OnCardClicked(CardVisual visual)
        {
            if (gameManager == null) return;
            RoomState state = gameManager.State;
            if (state.Phase != MatchPhase.Playing) return;
            if (visual.OwnerSeat != state.CurrentTurnSeat) return;

            if (onlineMode)
            {
                int localSeat = ResolveLocalSeat();
                if (visual.OwnerSeat != localSeat) return;
                if (onlineOrchestrator != null) onlineOrchestrator.RequestPlayCard(visual.Card);
                return;
            }

            PlayerState player = null;
            for (int i = 0; i < state.Players.Count; i++)
            {
                if (state.Players[i].Seat == state.CurrentTurnSeat) { player = state.Players[i]; break; }
            }
            if (player == null) return;

            gameManager.PlayCard(player.PlayerId, visual.Card);
        }

        private static Vector2 OffsetForSlot(int slot)
        {
            switch (slot)
            {
                case 0: return new Vector2(0, -1);
                case 1: return new Vector2(-1, 0);
                case 2: return new Vector2(0, 1);
                case 3: return new Vector2(1, 0);
            }
            return Vector2.zero;
        }

        private void ClearAllVisuals()
        {
            for (int s = 0; s < 4; s++)
            {
                if (seatHands.TryGetValue(s, out List<CardVisual> visuals))
                {
                    ReturnList(visuals);
                }
            }
            ReturnList(trickVisuals);
            ReturnList(trumpChoiceVisuals);
        }

        private void ReturnList(List<CardVisual> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (cardPool != null)
                {
                    cardPool.Return(list[i]);
                }
                else if (list[i] != null)
                {
                    list[i].gameObject.SetActive(false);
                }
            }
            list.Clear();
        }

        public Button PlayAgainButton => playAgainButton;
        public Button WatchAdRewardButton => watchAdRewardButton;
        public Button LeaveMatchButton => leaveMatchButton;
        public GameObject FinishedOverlayRoot => finishedOverlayRoot;
        public GameObject TrumpOverlayRoot => trumpOverlayRoot;
    }
}
