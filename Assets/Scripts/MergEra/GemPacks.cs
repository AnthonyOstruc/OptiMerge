namespace MergEra
{
    [System.Serializable]
    public class GemPack
    {
        public string productId;
        public string displayName;
        public int gems;
        public string priceLabel;
        public bool featured;
    }

    public static class GemPacks
    {
        /// Matches the brief's IAP table. The priceLabel is the store-side string the
        /// real IAP SDK would return; the mock just renders it directly.
        public static readonly GemPack[] All = new GemPack[]
        {
            new GemPack { productId = "mergera.gems.handful",   displayName = "Handful",            gems = 80,    priceLabel = "€0.99" },
            new GemPack { productId = "mergera.gems.bag",       displayName = "Bag",                gems = 500,   priceLabel = "€4.99" },
            new GemPack { productId = "mergera.gems.chest",     displayName = "Chest",              gems = 1200,  priceLabel = "€9.99",  featured = true },
            new GemPack { productId = "mergera.gems.treasure",  displayName = "Treasure",           gems = 2600,  priceLabel = "€19.99" },
            new GemPack { productId = "mergera.gems.royal",     displayName = "Royal Vault",        gems = 7000,  priceLabel = "€49.99" },
            new GemPack { productId = "mergera.gems.legendary", displayName = "Legendary Treasure", gems = 20000, priceLabel = "€99.99" },
            new GemPack { productId = "mergera.gems.founder",   displayName = "Founder Pack",       gems = 50000, priceLabel = "€119.99" },
        };
    }
}
