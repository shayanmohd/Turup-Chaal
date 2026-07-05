using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TurupChaal.Ads;
using TurupChaal.Core;
using TurupChaal.Local;
using TurupChaal.Networking;

namespace TurupChaal.UI
{
    public sealed class TurupAppController : MonoBehaviour
    {
        public enum Screen
        {
            Boot = 0,
            MainMenu = 1,
            OnlineModeSelect = 2,
            HostWaiting = 3,
            JoinEntry = 4,
            OnlineLobby = 5,
            Game = 6
        }

        [SerializeField] private TurupGameManager gameManager;
        [SerializeField] private LocalPassAndPlayBootstrap localBootstrap;
        [SerializeField] private TurupOnlineOrchestrator onlineOrchestrator;
        [SerializeField] private GameUIManager gameUI;
        [SerializeField] private AdMobService adService;

        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject onlineModePanel;
        [SerializeField] private GameObject hostWaitingPanel;
        [SerializeField] private GameObject joinEntryPanel;
        [SerializeField] private GameObject onlineLobbyPanel;
        [SerializeField] private GameObject gamePanel;
        [SerializeField] private GameObject toastPanel;
        [SerializeField] private Text toastText;

        [SerializeField] private Button playOnlineButton;
        [SerializeField] private Button playLocalButton;

        [SerializeField] private Button onlineHostButton;
        [SerializeField] private Button onlineJoinButton;
        [SerializeField] private Button onlineBackButton;
        [SerializeField] private InputField playerNameInput;

        [SerializeField] private Text hostRoomCodeText;
        [SerializeField] private Text hostStatusText;
        [SerializeField] private Button hostCancelButton;
        [SerializeField] private Button hostCopyButton;

        [SerializeField] private InputField joinCodeInput;
        [SerializeField] private Button joinSubmitButton;
        [SerializeField] private Button joinBackButton;
        [SerializeField] private Text joinStatusText;

        [SerializeField] private Text lobbyRoomCodeText;
        [SerializeField] private Text[] lobbySeatLabels = new Text[4];
        [SerializeField] private Button lobbyStartButton;
        [SerializeField] private Button lobbyLeaveButton;
        [SerializeField] private Text lobbyHintText;

        [SerializeField] private Button gameMenuButton;
        [SerializeField] private GameObject gameMenuPanel;
        [SerializeField] private Button gameMenuResumeButton;
        [SerializeField] private Button gameMenuLeaveButton;

        private Screen current = Screen.Boot;
        private float toastClearTime;

        private void Awake()
        {
            if (gameManager == null) gameManager = FindObjectOfType<TurupGameManager>();
            if (localBootstrap == null) localBootstrap = FindObjectOfType<LocalPassAndPlayBootstrap>();
            if (onlineOrchestrator == null) onlineOrchestrator = FindObjectOfType<TurupOnlineOrchestrator>();
            if (gameUI == null) gameUI = FindObjectOfType<GameUIManager>();
            if (adService == null) adService = FindObjectOfType<AdMobService>();
        }

        private void Start()
        {
            WireButtons();
            HideAll();
            SetScreen(Screen.MainMenu);
            HideToast();

            if (onlineOrchestrator != null)
            {
                onlineOrchestrator.OnConnecting += HandleConnecting;
                onlineOrchestrator.OnConnectedToLobby += HandleConnectedToLobby;
                onlineOrchestrator.OnJoinedRoom += HandleJoinedRoom;
                onlineOrchestrator.OnLeftRoom += HandleLeftRoom;
                onlineOrchestrator.OnError += HandleError;
                onlineOrchestrator.OnStateChanged += HandleOnlineState;
            }

            if (gameManager != null)
            {
                gameManager.OnStateChanged += HandleGameState;
            }

            if (playerNameInput != null)
            {
                string saved = PlayerPrefs.GetString("turup.player.name", "");
                if (!string.IsNullOrWhiteSpace(saved))
                {
                    playerNameInput.text = saved;
                    if (onlineOrchestrator != null) onlineOrchestrator.PlayerName = saved;
                }
                playerNameInput.onValueChanged.AddListener(OnPlayerNameChanged);
            }

            if (adService != null)
            {
                StartCoroutine(ShowBannerDelayed());
            }
        }

        private void OnDestroy()
        {
            if (onlineOrchestrator != null)
            {
                onlineOrchestrator.OnConnecting -= HandleConnecting;
                onlineOrchestrator.OnConnectedToLobby -= HandleConnectedToLobby;
                onlineOrchestrator.OnJoinedRoom -= HandleJoinedRoom;
                onlineOrchestrator.OnLeftRoom -= HandleLeftRoom;
                onlineOrchestrator.OnError -= HandleError;
                onlineOrchestrator.OnStateChanged -= HandleOnlineState;
            }
            if (gameManager != null)
            {
                gameManager.OnStateChanged -= HandleGameState;
            }
        }

        private void WireButtons()
        {
            if (playOnlineButton != null) playOnlineButton.onClick.AddListener(OnClickPlayOnline);
            if (playLocalButton != null) playLocalButton.onClick.AddListener(OnClickPlayLocal);

            if (onlineHostButton != null) onlineHostButton.onClick.AddListener(OnClickHost);
            if (onlineJoinButton != null) onlineJoinButton.onClick.AddListener(OnClickJoin);
            if (onlineBackButton != null) onlineBackButton.onClick.AddListener(() => SetScreen(Screen.MainMenu));

            if (hostCancelButton != null) hostCancelButton.onClick.AddListener(OnClickHostCancel);
            if (hostCopyButton != null) hostCopyButton.onClick.AddListener(OnClickHostCopy);

            if (joinSubmitButton != null) joinSubmitButton.onClick.AddListener(OnClickJoinSubmit);
            if (joinBackButton != null) joinBackButton.onClick.AddListener(OnClickJoinBack);

            if (lobbyStartButton != null) lobbyStartButton.onClick.AddListener(OnClickLobbyStart);
            if (lobbyLeaveButton != null) lobbyLeaveButton.onClick.AddListener(OnClickLobbyLeave);

            if (gameMenuButton != null) gameMenuButton.onClick.AddListener(OnClickGameMenu);
            if (gameMenuResumeButton != null) gameMenuResumeButton.onClick.AddListener(OnClickGameMenuResume);
            if (gameMenuLeaveButton != null) gameMenuLeaveButton.onClick.AddListener(OnClickGameMenuLeave);

            if (gameUI != null && gameUI.PlayAgainButton != null)
            {
                gameUI.PlayAgainButton.onClick.AddListener(OnClickPlayAgain);
            }
            if (gameUI != null && gameUI.LeaveMatchButton != null)
            {
                gameUI.LeaveMatchButton.onClick.AddListener(OnClickLeaveMatch);
            }
            if (gameUI != null && gameUI.WatchAdRewardButton != null)
            {
                gameUI.WatchAdRewardButton.onClick.AddListener(OnClickWatchAdReward);
            }
        }

        private void OnPlayerNameChanged(string value)
        {
            string trimmed = string.IsNullOrWhiteSpace(value) ? "Player" : value.Trim();
            if (trimmed.Length > 14) trimmed = trimmed.Substring(0, 14);
            PlayerPrefs.SetString("turup.player.name", trimmed);
            if (onlineOrchestrator != null) onlineOrchestrator.PlayerName = trimmed;
        }

        private void Update()
        {
            if (toastClearTime > 0f && Time.unscaledTime >= toastClearTime)
            {
                HideToast();
            }
        }

        public void SetScreen(Screen screen)
        {
            current = screen;
            HideAllMenus();
            switch (screen)
            {
                case Screen.MainMenu:
                    SetActive(mainMenuPanel, true);
                    break;
                case Screen.OnlineModeSelect:
                    SetActive(onlineModePanel, true);
                    break;
                case Screen.HostWaiting:
                    SetActive(hostWaitingPanel, true);
                    if (hostStatusText != null) hostStatusText.text = "Waiting for players to join...";
                    break;
                case Screen.JoinEntry:
                    SetActive(joinEntryPanel, true);
                    if (joinStatusText != null) joinStatusText.text = "";
                    break;
                case Screen.OnlineLobby:
                    SetActive(onlineLobbyPanel, true);
                    UpdateLobbyView();
                    break;
                case Screen.Game:
                    // gamePanel is always active behind menus; nothing to do here.
                    break;
            }
        }

        private void HideAllMenus()
        {
            SetActive(mainMenuPanel, false);
            SetActive(onlineModePanel, false);
            SetActive(hostWaitingPanel, false);
            SetActive(joinEntryPanel, false);
            SetActive(onlineLobbyPanel, false);
            SetActive(gameMenuPanel, false);
        }

        private void HideAll()
        {
            HideAllMenus();
        }

        private void SetActive(GameObject go, bool value)
        {
            if (go != null) go.SetActive(value);
        }

        private void OnClickPlayOnline()
        {
            if (string.IsNullOrWhiteSpace(playerNameInput != null ? playerNameInput.text : ""))
            {
                ShowToast("Enter a name first.");
                return;
            }
            SetScreen(Screen.OnlineModeSelect);
        }

        private void OnClickPlayLocal()
        {
            if (gameUI != null) gameUI.SetLocalSeat(0, false);
            if (gameUI != null) gameUI.ResetForNewMatch();
            int seed = Random.Range(1, int.MaxValue);
            bool started = localBootstrap != null && localBootstrap.StartLocalMatch("Player 1", "Player 2", "Player 3", "Player 4", seed);
            if (started)
            {
                SetScreen(Screen.Game);
            }
            else
            {
                ShowToast("Could not start local match.");
            }
        }

        private void OnClickHost()
        {
            if (onlineOrchestrator == null) return;
            ShowToast("Connecting...");
            SetScreen(Screen.HostWaiting);
            if (hostRoomCodeText != null) hostRoomCodeText.text = "------";
            StartCoroutineWhenLobby(() =>
            {
                onlineOrchestrator.HostRoom("");
            });
            onlineOrchestrator.Connect();
        }

        private void OnClickJoin()
        {
            SetScreen(Screen.JoinEntry);
            if (joinCodeInput != null) joinCodeInput.text = "";
        }

        private void OnClickHostCancel()
        {
            if (onlineOrchestrator != null) onlineOrchestrator.LeaveRoom();
            SetScreen(Screen.OnlineModeSelect);
        }

        private void OnClickHostCopy()
        {
            if (onlineOrchestrator == null) return;
            string code = onlineOrchestrator.CurrentRoomCode;
            if (!string.IsNullOrEmpty(code))
            {
                GUIUtility.systemCopyBuffer = code;
                ShowToast("Code copied: " + code);
            }
        }

        private void OnClickJoinSubmit()
        {
            if (onlineOrchestrator == null) return;
            if (joinCodeInput == null) return;
            string code = joinCodeInput.text;
            if (string.IsNullOrWhiteSpace(code))
            {
                if (joinStatusText != null) joinStatusText.text = "Enter a room code.";
                return;
            }
            if (joinStatusText != null) joinStatusText.text = "Connecting...";
            string roomCode = code.Trim().ToUpperInvariant();
            StartCoroutineWhenLobby(() =>
            {
                onlineOrchestrator.JoinRoom(roomCode);
            });
            onlineOrchestrator.Connect();
        }

        private void OnClickJoinBack()
        {
            if (onlineOrchestrator != null) onlineOrchestrator.LeaveRoom();
            SetScreen(Screen.OnlineModeSelect);
        }

        private void OnClickLobbyStart()
        {
            if (onlineOrchestrator == null) return;
            if (!onlineOrchestrator.IsMasterClient) return;
            if (onlineOrchestrator.PlayersInRoom < 4)
            {
                ShowToast("Need 4 players to start.");
                return;
            }
            int seed = Random.Range(1, int.MaxValue);
            if (gameUI != null) gameUI.SetLocalSeat(onlineOrchestrator.GetLocalSeat(), true);
            if (gameUI != null) gameUI.ResetForNewMatch();
            onlineOrchestrator.RequestStartMatch(seed);
        }

        private void OnClickLobbyLeave()
        {
            if (onlineOrchestrator != null) onlineOrchestrator.LeaveRoom();
        }

        private void OnClickGameMenu()
        {
            SetActive(gameMenuPanel, true);
        }

        private void OnClickGameMenuResume()
        {
            SetActive(gameMenuPanel, false);
        }

        private void OnClickGameMenuLeave()
        {
            SetActive(gameMenuPanel, false);
            if (onlineOrchestrator != null && onlineOrchestrator.IsInRoom)
            {
                onlineOrchestrator.LeaveRoom();
            }
            else
            {
                SetScreen(Screen.MainMenu);
            }
        }

        private void OnClickPlayAgain()
        {
            if (onlineOrchestrator != null && onlineOrchestrator.IsInRoom)
            {
                if (onlineOrchestrator.IsMasterClient)
                {
                    int seed = Random.Range(1, int.MaxValue);
                    if (gameUI != null && gameUI.FinishedOverlayRoot != null) gameUI.FinishedOverlayRoot.SetActive(false);
                    if (gameUI != null) gameUI.ResetForNewMatch();
                    onlineOrchestrator.RequestStartMatch(seed);
                }
                else
                {
                    // Non-master: keep the finished overlay (and its controls) up until the host restarts.
                    ShowToast("Waiting for host...");
                }
                return;
            }

            int seedLocal = Random.Range(1, int.MaxValue);
            if (gameUI != null && gameUI.FinishedOverlayRoot != null) gameUI.FinishedOverlayRoot.SetActive(false);
            if (gameUI != null) gameUI.ResetForNewMatch();
            // Reuse the existing local room so the trump selector rotates and MatchesPlayed accrues,
            // instead of recreating a fresh room (which resets both — leaving seat 0 as picker forever).
            if (gameManager != null && gameManager.State.Players.Count == 4 && gameManager.State.Phase == MatchPhase.Finished)
            {
                gameManager.StartMatch(seedLocal);
            }
            else if (localBootstrap != null)
            {
                localBootstrap.StartLocalMatch("Player 1", "Player 2", "Player 3", "Player 4", seedLocal);
            }
        }

        private void OnClickLeaveMatch()
        {
            if (gameUI != null && gameUI.FinishedOverlayRoot != null) gameUI.FinishedOverlayRoot.SetActive(false);
            if (onlineOrchestrator != null && onlineOrchestrator.IsInRoom)
            {
                onlineOrchestrator.LeaveRoom();
            }
            else
            {
                SetScreen(Screen.MainMenu);
            }
        }

        private void OnClickWatchAdReward()
        {
            if (adService == null) return;
            if (adService.IsRewardedReady)
            {
                adService.ShowRewarded((type, amount) =>
                {
                    ShowToast("Reward earned!");
                });
                return;
            }
            if (adService.IsRewardedInterstitialReady)
            {
                adService.ShowRewardedInterstitial((type, amount) =>
                {
                    ShowToast("Reward earned!");
                });
                return;
            }
            ShowToast("Ad not ready, try again.");
        }

        private void HandleConnecting()
        {
        }

        private void HandleConnectedToLobby()
        {
            if (pendingLobbyAction != null)
            {
                System.Action a = pendingLobbyAction;
                pendingLobbyAction = null;
                a();
            }
        }

        private System.Action pendingLobbyAction;

        private void StartCoroutineWhenLobby(System.Action whenReady)
        {
            if (onlineOrchestrator == null) return;
            if (onlineOrchestrator.IsInRoom)
            {
                whenReady();
                return;
            }
            pendingLobbyAction = whenReady;
        }

        private void HandleJoinedRoom()
        {
            SetScreen(Screen.OnlineLobby);
        }

        private void HandleLeftRoom()
        {
            SetScreen(Screen.MainMenu);
            ShowToast("You left the room.");
        }

        private void HandleError(string message)
        {
            ShowToast(message);
            if (current == Screen.HostWaiting || current == Screen.JoinEntry || current == Screen.OnlineLobby)
            {
                SetScreen(Screen.OnlineModeSelect);
            }
        }

        private void HandleOnlineState(RoomState state)
        {
            if (state == null)
            {
                return;
            }
            // The orchestrator relays EVERY gameManager state change here, including LOCAL practice
            // matches. Only online-room state may drive online-mode UI/navigation — otherwise a local
            // match's TrumpSelection emit would flip GameUIManager into onlineMode and dead-end every
            // trump/card tap into the (not-in-room) Photon path, leaving the game permanently stuck.
            if (state.Mode != MatchMode.OnlineRoom)
            {
                return;
            }
            if (current == Screen.OnlineLobby)
            {
                UpdateLobbyView();
            }

            if (state.Phase == MatchPhase.TrumpSelection || state.Phase == MatchPhase.Playing)
            {
                if (current != Screen.Game)
                {
                    if (gameUI != null && onlineOrchestrator != null) gameUI.SetLocalSeat(onlineOrchestrator.GetLocalSeat(), true);
                    SetScreen(Screen.Game);
                }
            }
        }

        private void HandleGameState(RoomState state)
        {
        }

        private void UpdateLobbyView()
        {
            if (onlineOrchestrator == null) return;
            string code = onlineOrchestrator.CurrentRoomCode;
            if (lobbyRoomCodeText != null) lobbyRoomCodeText.text = string.IsNullOrEmpty(code) ? "------" : code;

            RoomState state = onlineOrchestrator.GetCurrentState();
            if (state == null || state.Players == null)
            {
                return;
            }
            for (int i = 0; i < lobbySeatLabels.Length && i < 4; i++)
            {
                Text label = lobbySeatLabels[i];
                if (label == null) continue;
                PlayerState p = null;
                for (int j = 0; j < state.Players.Count; j++)
                {
                    if (state.Players[j].Seat == i) { p = state.Players[j]; break; }
                }
                if (p == null)
                {
                    label.text = "P" + (i + 1) + " — waiting...";
                    label.color = new Color(0.85f, 0.85f, 0.78f, 0.55f);
                }
                else
                {
                    string suffix = (p.PlayerId == onlineOrchestrator.LocalPlayerId) ? " (You)" : "";
                    label.text = "P" + (i + 1) + " — " + p.Name + suffix;
                    label.color = new Color(0.96f, 0.93f, 0.85f, 1f);
                }
            }

            if (lobbyStartButton != null)
            {
                bool isHost = onlineOrchestrator.IsMasterClient;
                lobbyStartButton.gameObject.SetActive(isHost);
                lobbyStartButton.interactable = isHost && onlineOrchestrator.PlayersInRoom == 4;
            }

            if (lobbyHintText != null)
            {
                int count = onlineOrchestrator.PlayersInRoom;
                lobbyHintText.text = onlineOrchestrator.IsMasterClient
                    ? (count < 4 ? ("Share the code. " + count + "/4 joined.") : "Ready! Tap Start.")
                    : "Waiting for host to start (" + count + "/4)...";
            }
        }

        public void ShowToast(string message)
        {
            if (toastPanel == null || toastText == null) return;
            toastText.text = message;
            toastPanel.SetActive(true);
            toastClearTime = Time.unscaledTime + 2.5f;
        }

        private void HideToast()
        {
            if (toastPanel != null) toastPanel.SetActive(false);
            toastClearTime = 0f;
        }

        private IEnumerator ShowBannerDelayed()
        {
            yield return new WaitForSecondsRealtime(3f);
            if (adService != null)
            {
                adService.ShowBanner();
            }
        }
    }
}
