using System;
using System.Collections;
using UnityEngine;

#if GOOGLE_MOBILE_ADS
using GoogleMobileAds.Api;
#endif

#pragma warning disable 0067, 0414

namespace TurupChaal.Ads
{
    public sealed class AdMobService : MonoBehaviour
    {
        [SerializeField] private bool initializeOnAwake = false;
        [SerializeField] private string bannerUnitIdAndroid = "";
        [SerializeField] private string interstitialUnitIdAndroid = "";
        [SerializeField] private string rewardedUnitIdAndroid = "";
        [SerializeField] private string rewardedInterstitialUnitIdAndroid = "";
        [SerializeField] private bool enableTestMode = false;
        [SerializeField] private bool preloadFullScreenAds = false;

        public event Action<string> OnAdError;
        public event Action OnRewardedReady;
        public event Action OnRewardedInterstitialReady;
        public event Action<string, double> OnRewardEarned;

        public bool IsInitialized
        {
            get
            {
#if GOOGLE_MOBILE_ADS
                return initialized;
#else
                return false;
#endif
            }
        }

        public bool IsRewardedReady
        {
            get
            {
#if GOOGLE_MOBILE_ADS
                return rewardedAd != null && rewardedAd.CanShowAd();
#else
                return false;
#endif
            }
        }

        public bool IsRewardedInterstitialReady
        {
            get
            {
#if GOOGLE_MOBILE_ADS
                return rewardedInterstitialAd != null && rewardedInterstitialAd.CanShowAd();
#else
                return false;
#endif
            }
        }

#if GOOGLE_MOBILE_ADS
        private BannerView bannerView;
        private InterstitialAd interstitialAd;
        private RewardedAd rewardedAd;
        private RewardedInterstitialAd rewardedInterstitialAd;
        private bool initialized;
        private bool initializing;
        private bool bannerVisible;
        private bool bannerLoadRequested;
        private bool interstitialLoadRequested;
        private bool rewardedLoadRequested;
        private bool rewardedInterstitialLoadRequested;
        private bool interstitialLoading;
        private bool rewardedLoading;
        private bool rewardedInterstitialLoading;
        private volatile bool postInitializeLoadPending;
        private const string TestBannerAndroid = "ca-app-pub-3940256099942544/6300978111";
        private const string TestInterstitialAndroid = "ca-app-pub-3940256099942544/1033173712";
        private const string TestRewardedAndroid = "ca-app-pub-3940256099942544/5224354917";
        private const string TestRewardedInterstitialAndroid = "ca-app-pub-3940256099942544/5354046379";
#endif

        private void Awake()
        {
            if (initializeOnAwake)
            {
                Initialize();
            }
        }

        public void Initialize()
        {
#if GOOGLE_MOBILE_ADS
            if (initialized || initializing)
            {
                return;
            }

            initializing = true;
            try
            {
                SetMainThreadAdCallbacksIfAvailable();
                MobileAds.Initialize(_ =>
                {
                    initializing = false;
                    initialized = true;
                    postInitializeLoadPending = true;
                });
            }
            catch (Exception ex)
            {
                initializing = false;
                OnAdError?.Invoke(ex.Message);
            }
#else
            OnAdError?.Invoke("Google Mobile Ads SDK is not installed.");
#endif
        }

        private void Update()
        {
#if GOOGLE_MOBILE_ADS
            if (!postInitializeLoadPending)
            {
                return;
            }

            postInitializeLoadPending = false;
            if (bannerVisible || bannerLoadRequested)
            {
                LoadBannerSafe();
            }
            if (preloadFullScreenAds)
            {
                StartCoroutine(PreloadFullScreenAds());
            }
            else
            {
                if (interstitialLoadRequested) LoadInterstitialSafe();
                if (rewardedLoadRequested) LoadRewardedSafe();
                if (rewardedInterstitialLoadRequested) LoadRewardedInterstitialSafe();
            }
#endif
        }

        public void ShowBanner()
        {
#if GOOGLE_MOBILE_ADS
            bannerVisible = true;
            bannerLoadRequested = true;
            if (!initialized)
            {
                Initialize();
                return;
            }

            if (bannerView == null)
            {
                LoadBannerSafe();
                return;
            }

            try
            {
                bannerView.Show();
            }
            catch (Exception ex)
            {
                OnAdError?.Invoke(ex.Message);
            }
#endif
        }

        public void HideBanner()
        {
#if GOOGLE_MOBILE_ADS
            bannerVisible = false;
            try
            {
                bannerView?.Hide();
            }
            catch (Exception ex)
            {
                OnAdError?.Invoke(ex.Message);
            }
#endif
        }

        public void ShowInterstitial()
        {
#if GOOGLE_MOBILE_ADS
            if (!initialized)
            {
                interstitialLoadRequested = true;
                Initialize();
                return;
            }
            if (interstitialAd != null && interstitialAd.CanShowAd())
            {
                try
                {
                    interstitialAd.Show();
                }
                catch (Exception ex)
                {
                    OnAdError?.Invoke(ex.Message);
                    LoadInterstitialSafe();
                }
                return;
            }
            LoadInterstitialSafe();
#endif
        }

        public bool ShowRewarded(Action<string, double> onUserEarnedReward)
        {
#if GOOGLE_MOBILE_ADS
            if (!initialized)
            {
                rewardedLoadRequested = true;
                Initialize();
                return false;
            }
            if (rewardedAd == null || !rewardedAd.CanShowAd())
            {
                LoadRewardedSafe();
                return false;
            }

            try
            {
                rewardedAd.Show(reward =>
                {
                    if (reward != null)
                    {
                        OnRewardEarned?.Invoke(reward.Type, reward.Amount);
                        onUserEarnedReward?.Invoke(reward.Type, reward.Amount);
                    }
                });
                return true;
            }
            catch (Exception ex)
            {
                OnAdError?.Invoke(ex.Message);
                LoadRewardedSafe();
                return false;
            }
#else
            return false;
#endif
        }

        public bool ShowRewardedInterstitial(Action<string, double> onUserEarnedReward)
        {
#if GOOGLE_MOBILE_ADS
            if (!initialized)
            {
                rewardedInterstitialLoadRequested = true;
                Initialize();
                return false;
            }
            if (rewardedInterstitialAd == null || !rewardedInterstitialAd.CanShowAd())
            {
                LoadRewardedInterstitialSafe();
                return false;
            }

            try
            {
                rewardedInterstitialAd.Show(reward =>
                {
                    if (reward != null)
                    {
                        OnRewardEarned?.Invoke(reward.Type, reward.Amount);
                        onUserEarnedReward?.Invoke(reward.Type, reward.Amount);
                    }
                });
                return true;
            }
            catch (Exception ex)
            {
                OnAdError?.Invoke(ex.Message);
                LoadRewardedInterstitialSafe();
                return false;
            }
#else
            return false;
#endif
        }

#if GOOGLE_MOBILE_ADS
        private IEnumerator PreloadFullScreenAds()
        {
            yield return new WaitForSecondsRealtime(4f);
            LoadInterstitialSafe();
            yield return new WaitForSecondsRealtime(4f);
            LoadRewardedSafe();
            yield return new WaitForSecondsRealtime(4f);
            LoadRewardedInterstitialSafe();
        }

        private void SetMainThreadAdCallbacksIfAvailable()
        {
            try
            {
                System.Reflection.PropertyInfo property = typeof(MobileAds).GetProperty("RaiseAdEventsOnUnityMainThread");
                if (property != null && property.CanWrite)
                {
                    property.SetValue(null, true, null);
                }
            }
            catch
            {
            }
        }

        private void LoadBannerSafe()
        {
            try
            {
                LoadBanner();
            }
            catch (Exception ex)
            {
                OnAdError?.Invoke(ex.Message);
            }
        }

        private void LoadInterstitialSafe()
        {
            try
            {
                LoadInterstitial();
            }
            catch (Exception ex)
            {
                interstitialLoadRequested = false;
                OnAdError?.Invoke(ex.Message);
            }
        }

        private void LoadRewardedSafe()
        {
            try
            {
                LoadRewarded();
            }
            catch (Exception ex)
            {
                rewardedLoadRequested = false;
                OnAdError?.Invoke(ex.Message);
            }
        }

        private void LoadRewardedInterstitialSafe()
        {
            try
            {
                LoadRewardedInterstitial();
            }
            catch (Exception ex)
            {
                rewardedInterstitialLoadRequested = false;
                OnAdError?.Invoke(ex.Message);
            }
        }

        private string ResolveUnitId(string configured, string testUnit)
        {
            if (enableTestMode)
            {
                return testUnit;
            }
            return string.IsNullOrWhiteSpace(configured) ? testUnit : configured;
        }

        private void LoadBanner()
        {
            bannerLoadRequested = true;
            string unit = ResolveUnitId(bannerUnitIdAndroid, TestBannerAndroid);
            if (string.IsNullOrWhiteSpace(unit))
            {
                OnAdError?.Invoke("Banner unit id is empty.");
                return;
            }

            if (bannerView != null)
            {
                bannerView.Destroy();
                bannerView = null;
            }

            bannerView = new BannerView(unit, AdSize.Banner, AdPosition.Bottom);
            bannerView.LoadAd(new AdRequest());
            if (!bannerVisible)
            {
                bannerView.Hide();
            }
        }

        private void LoadInterstitial()
        {
            if (interstitialLoading)
            {
                return;
            }
            interstitialLoading = true;
            interstitialLoadRequested = true;
            string unit = ResolveUnitId(interstitialUnitIdAndroid, TestInterstitialAndroid);
            if (string.IsNullOrWhiteSpace(unit))
            {
                interstitialLoading = false;
                OnAdError?.Invoke("Interstitial unit id is empty.");
                return;
            }

            if (interstitialAd != null)
            {
                interstitialAd.Destroy();
                interstitialAd = null;
            }

            InterstitialAd.Load(unit, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    interstitialLoading = false;
                    interstitialLoadRequested = false;
                    OnAdError?.Invoke(error != null ? error.GetMessage() : "Interstitial failed to load.");
                    return;
                }

                interstitialLoading = false;
                interstitialLoadRequested = false;
                interstitialAd = ad;
                interstitialAd.OnAdFullScreenContentClosed += () => LoadInterstitialSafe();
                interstitialAd.OnAdFullScreenContentFailed += _ => LoadInterstitialSafe();
            });
        }

        private void LoadRewarded()
        {
            if (rewardedLoading)
            {
                return;
            }
            rewardedLoading = true;
            rewardedLoadRequested = true;
            string unit = ResolveUnitId(rewardedUnitIdAndroid, TestRewardedAndroid);
            if (string.IsNullOrWhiteSpace(unit))
            {
                rewardedLoading = false;
                OnAdError?.Invoke("Rewarded unit id is empty.");
                return;
            }

            if (rewardedAd != null)
            {
                rewardedAd.Destroy();
                rewardedAd = null;
            }

            RewardedAd.Load(unit, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    rewardedLoading = false;
                    rewardedLoadRequested = false;
                    OnAdError?.Invoke(error != null ? error.GetMessage() : "Rewarded failed to load.");
                    return;
                }

                rewardedLoading = false;
                rewardedLoadRequested = false;
                rewardedAd = ad;
                rewardedAd.OnAdFullScreenContentClosed += () => LoadRewardedSafe();
                rewardedAd.OnAdFullScreenContentFailed += _ => LoadRewardedSafe();
                OnRewardedReady?.Invoke();
            });
        }

        private void LoadRewardedInterstitial()
        {
            if (rewardedInterstitialLoading)
            {
                return;
            }
            rewardedInterstitialLoading = true;
            rewardedInterstitialLoadRequested = true;
            string unit = ResolveUnitId(rewardedInterstitialUnitIdAndroid, TestRewardedInterstitialAndroid);
            if (string.IsNullOrWhiteSpace(unit))
            {
                rewardedInterstitialLoading = false;
                OnAdError?.Invoke("Rewarded interstitial unit id is empty.");
                return;
            }

            if (rewardedInterstitialAd != null)
            {
                rewardedInterstitialAd.Destroy();
                rewardedInterstitialAd = null;
            }

            RewardedInterstitialAd.Load(unit, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    rewardedInterstitialLoading = false;
                    rewardedInterstitialLoadRequested = false;
                    OnAdError?.Invoke(error != null ? error.GetMessage() : "Rewarded interstitial failed to load.");
                    return;
                }

                rewardedInterstitialLoading = false;
                rewardedInterstitialLoadRequested = false;
                rewardedInterstitialAd = ad;
                rewardedInterstitialAd.OnAdFullScreenContentClosed += () => LoadRewardedInterstitialSafe();
                rewardedInterstitialAd.OnAdFullScreenContentFailed += _ => LoadRewardedInterstitialSafe();
                OnRewardedInterstitialReady?.Invoke();
            });
        }
#endif
    }
}
