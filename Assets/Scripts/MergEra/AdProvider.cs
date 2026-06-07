using System.Collections;
using UnityEngine;

namespace MergEra
{
    /// Swap-point for the ad SDK. Production will be a wrapper around Google AdMob's
    /// RewardedAd / InterstitialAd. The mock implementation here just delays and reports
    /// success so the gameplay flow can be exercised end-to-end.
    public interface IAdProvider
    {
        bool IsRewardedAvailable { get; }
        void LoadRewarded();
        /// Returns success via callback. true = user watched the ad, reward should be granted.
        void ShowRewarded(System.Action<bool> onComplete);

        void ShowInterstitial();
    }

    public class MockAdProvider : MonoBehaviour, IAdProvider
    {
        public float fakeWatchSeconds = 1.0f;
        public bool simulateFailureRate = false;
        [Range(0f, 1f)] public float failureChance = 0.05f;

        public bool IsRewardedAvailable { get; private set; } = true;

        public static IAdProvider Get()
        {
            var existing = FindAnyObjectByType<MockAdProvider>();
            if (existing != null) return existing;
            var go = new GameObject("MockAdProvider");
            return go.AddComponent<MockAdProvider>();
        }

        public void LoadRewarded()
        {
            IsRewardedAvailable = true;
            Debug.Log("MockAdProvider: rewarded ad loaded.");
        }

        public void ShowRewarded(System.Action<bool> onComplete)
        {
            if (!IsRewardedAvailable)
            {
                Debug.LogWarning("MockAdProvider: rewarded ad not available.");
                onComplete?.Invoke(false);
                return;
            }
            StartCoroutine(ShowRewardedRoutine(onComplete));
        }

        IEnumerator ShowRewardedRoutine(System.Action<bool> onComplete)
        {
            Debug.Log($"MockAdProvider: 'playing' rewarded ad for {fakeWatchSeconds:0.0}s...");
            IsRewardedAvailable = false;
            yield return new WaitForSecondsRealtime(fakeWatchSeconds);
            bool reward = !(simulateFailureRate && Random.value < failureChance);
            Debug.Log($"MockAdProvider: ad complete, granted={reward}");
            onComplete?.Invoke(reward);
            // Auto-reload the next ad so the next request can succeed.
            LoadRewarded();
        }

        public void ShowInterstitial()
        {
            Debug.Log("MockAdProvider: shown interstitial (mock).");
        }
    }
}
