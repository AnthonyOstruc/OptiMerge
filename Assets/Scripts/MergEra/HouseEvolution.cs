using UnityEngine;

namespace MergEra
{
    /// One stop on the house-evolution ladder. Pure data; visuals are rendered by HousePanel.
    [System.Serializable]
    public class HouseStage
    {
        public string displayName;
        public int upgradeCost;       // coins required to reach this stage from the previous one
        public Color bodyColor;
        public Color roofColor;
        public float scale;           // 0..1 visual size hint (relative to panel area)
    }

    public static class HouseEvolution
    {
        /// Stages 0..6. Stage 0 is the starter (free); each subsequent stage's cost is what
        /// the player pays to upgrade FROM the previous stage TO this one.
        public static readonly HouseStage[] Stages = new HouseStage[]
        {
            new HouseStage {
                displayName = "Nest",
                upgradeCost = 0,
                bodyColor = new Color(0.55f, 0.40f, 0.25f),
                roofColor = new Color(0.40f, 0.30f, 0.18f),
                scale = 0.30f,
            },
            new HouseStage {
                displayName = "Stone Den",
                upgradeCost = 100,
                bodyColor = new Color(0.85f, 0.75f, 0.55f),
                roofColor = new Color(0.65f, 0.30f, 0.25f),
                scale = 0.40f,
            },
            new HouseStage {
                displayName = "Lava Cave",
                upgradeCost = 300,
                bodyColor = new Color(0.95f, 0.92f, 0.82f),
                roofColor = new Color(0.45f, 0.30f, 0.20f),
                scale = 0.50f,
            },
            new HouseStage {
                displayName = "Ancient Roost",
                upgradeCost = 750,
                bodyColor = new Color(0.92f, 0.88f, 0.78f),
                roofColor = new Color(0.30f, 0.25f, 0.20f),
                scale = 0.62f,
            },
            new HouseStage {
                displayName = "Crystal Vault",
                upgradeCost = 1500,
                bodyColor = new Color(0.60f, 0.60f, 0.65f),
                roofColor = new Color(0.35f, 0.35f, 0.45f),
                scale = 0.75f,
            },
            new HouseStage {
                displayName = "Dragon Keep",
                upgradeCost = 3000,
                bodyColor = new Color(0.95f, 0.90f, 0.70f),
                roofColor = new Color(0.85f, 0.55f, 0.15f),
                scale = 0.85f,
            },
            new HouseStage {
                displayName = "Legendary Citadel",
                upgradeCost = 7500,
                bodyColor = new Color(0.85f, 0.70f, 1f),
                roofColor = new Color(0.95f, 0.80f, 0.25f),
                scale = 1.00f,
            },
        };

        public static int MaxStage => Stages.Length - 1;

        public static HouseStage Get(int stage)
        {
            int idx = Mathf.Clamp(stage, 0, Stages.Length - 1);
            return Stages[idx];
        }

        public static HouseStage GetNext(int currentStage)
        {
            int next = currentStage + 1;
            if (next > MaxStage) return null;
            return Stages[next];
        }

        /// Locale-aware display name for a stage. The `displayName` field on `HouseStage` is the
        /// English fallback (used only if the locale key is missing). Always go through this
        /// helper from UI code so the label follows the player's chosen language.
        public static string DisplayName(int stage)
        {
            int idx = Mathf.Clamp(stage, 0, MaxStage);
            return MergEraLocale.Get($"house.{idx}_name");
        }

        public static string DisplayNameOf(HouseStage s)
        {
            if (s == null) return string.Empty;
            int idx = System.Array.IndexOf(Stages, s);
            return idx >= 0 ? DisplayName(idx) : s.displayName;
        }
    }
}
