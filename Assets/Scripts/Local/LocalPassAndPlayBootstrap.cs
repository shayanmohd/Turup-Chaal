using UnityEngine;
using TurupChaal.Core;

namespace TurupChaal.Local
{
    public sealed class LocalPassAndPlayBootstrap : MonoBehaviour
    {
        [SerializeField] private TurupGameManager gameManager;

        public bool StartLocalMatch(string player1, string player2, string player3, string player4, int seed = 0)
        {
            if (gameManager == null)
            {
                gameManager = FindObjectOfType<TurupGameManager>();
            }

            if (gameManager == null)
            {
                return false;
            }

            gameManager.CreateRoom("local-p1", player1, MatchMode.LocalPassAndPlay);
            bool ok2 = gameManager.JoinRoom("local-p2", player2);
            bool ok3 = gameManager.JoinRoom("local-p3", player3);
            bool ok4 = gameManager.JoinRoom("local-p4", player4);

            if (!ok2 || !ok3 || !ok4)
            {
                return false;
            }

            return gameManager.StartMatch(seed);
        }

        public string CurrentRoomCode()
        {
            if (gameManager == null)
            {
                return string.Empty;
            }

            return gameManager.State.RoomCode;
        }
    }
}
