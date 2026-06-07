using UnityEngine;

namespace MergEra
{
    public enum PurchaseResult { Success, Cancelled, Failure }

    /// Swap-point for Unity IAP (or another store wrapper). Production should validate
    /// receipts and grant entitlements server-side; the mock just succeeds and lets the
    /// caller grant the in-game reward directly.
    public interface IIapProvider
    {
        void Purchase(string productId, System.Action<PurchaseResult> onResult);
        bool IsAvailable { get; }
    }

    public class MockIapProvider : MonoBehaviour, IIapProvider
    {
        public bool IsAvailable => true;

        public static IIapProvider Get()
        {
            var existing = FindAnyObjectByType<MockIapProvider>();
            if (existing != null) return existing;
            var go = new GameObject("MockIapProvider");
            return go.AddComponent<MockIapProvider>();
        }

        public void Purchase(string productId, System.Action<PurchaseResult> onResult)
        {
            Debug.Log($"MockIapProvider: purchase({productId}) → simulated success.");
            onResult?.Invoke(PurchaseResult.Success);
        }
    }
}
