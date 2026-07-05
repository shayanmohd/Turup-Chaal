using UnityEngine;
using TurupChaal.Ads;
using TurupChaal.Config;
using TurupChaal.Core;
using TurupChaal.Local;
using TurupChaal.Networking;

namespace TurupChaal.Bootstrap
{
    public sealed class GameSystemsAutoInstaller : MonoBehaviour
    {
        [SerializeField] private bool runOnAwake = true;

        private void Awake()
        {
            if (!runOnAwake)
            {
                return;
            }

            Ensure<TurupGameManager>("TurupGameManager");
            Ensure<PhotonRoomGateway>("PhotonRoomGateway");
            Ensure<TurupOnlineOrchestrator>("TurupOnlineOrchestrator");
            Ensure<LocalPassAndPlayBootstrap>("LocalPassAndPlayBootstrap");
            Ensure<AdMobService>("AdMobService");
            Ensure<AppBootstrap>("AppBootstrap");
            Ensure<LowMemoryGuard>("LowMemoryGuard");
        }

        private T Ensure<T>(string objectName) where T : Component
        {
            T found = FindObjectOfType<T>();
            if (found != null)
            {
                return found;
            }

            GameObject go = new GameObject(objectName);
            return go.AddComponent<T>();
        }
    }
}
