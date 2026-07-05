using UnityEngine;
using System.Collections;
using TurupChaal.Ads;

namespace TurupChaal.Bootstrap
{
    public sealed class AppBootstrap : MonoBehaviour
    {
        [SerializeField] private int targetFrameRate = 60;
        [SerializeField] private AdMobService adMobService;
        [SerializeField] private bool initializeAdsOnStart = false;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;

            if (adMobService == null)
            {
                adMobService = FindObjectOfType<AdMobService>();
            }

            if (adMobService != null && initializeAdsOnStart)
            {
                StartCoroutine(InitializeAdsDelayed());
            }
        }

        private IEnumerator InitializeAdsDelayed()
        {
            yield return new WaitForSecondsRealtime(1f);
            if (adMobService != null)
            {
                adMobService.Initialize();
            }
        }
    }
}
