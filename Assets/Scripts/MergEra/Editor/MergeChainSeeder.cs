using System.IO;
using MergEra;
using UnityEditor;
using UnityEngine;

namespace MergEra.EditorTools
{
    /// One-shot generator: builds MergeObjectData assets for the full creature
    /// chain (levels 1..33) and a MergeChain asset that references them.
    public static class MergeChainSeeder
    {
        const string DataFolder = "Assets/Data/MergEra";
        const string ObjectsFolder = "Assets/Data/MergEra/Objects";
        const string ChainAssetPath = "Assets/Data/MergEra/MergeChain.asset";

        struct Entry
        {
            public string name;
            public Era era;
            public Color color;
            public float radius;
            public Entry(string n, Era e, Color c, float r) { name = n; era = e; color = c; radius = r; }
        }

        static readonly Entry[] Chain = new Entry[]
        {
            // Era 1 - Dragon Hatchery (levels 1-8)
            new Entry("Dragon Egg",      Era.Prehistory, new Color(0.78f, 0.42f, 0.20f), 0.35f),
            new Entry("Cracked Egg",     Era.Prehistory, new Color(0.82f, 0.50f, 0.25f), 0.40f),
            new Entry("Hatchling",       Era.Prehistory, new Color(0.70f, 0.42f, 0.24f), 0.46f),
            new Entry("Ember Hatchling", Era.Prehistory, new Color(0.95f, 0.38f, 0.16f), 0.52f),
            new Entry("Young Drake",     Era.Prehistory, new Color(0.64f, 0.37f, 0.20f), 0.60f),
            new Entry("Cave Imp",        Era.Prehistory, new Color(0.48f, 0.28f, 0.20f), 0.68f),
            new Entry("Forest Whelp",    Era.Prehistory, new Color(0.42f, 0.52f, 0.28f), 0.78f),
            new Entry("Horned Whelp",    Era.Prehistory, new Color(0.52f, 0.38f, 0.22f), 0.90f),

            // Era 2 - Wyvern Ruins (levels 9-15)
            new Entry("Wyvern Claw",     Era.Antiquity,  new Color(0.78f, 0.68f, 0.48f), 0.38f),
            new Entry("Wyvern",          Era.Antiquity,  new Color(0.45f, 0.54f, 0.34f), 0.46f),
            new Entry("Basilisk",        Era.Antiquity,  new Color(0.38f, 0.48f, 0.32f), 0.54f),
            new Entry("Griffin",         Era.Antiquity,  new Color(0.72f, 0.65f, 0.42f), 0.64f),
            new Entry("Manticore",       Era.Antiquity,  new Color(0.54f, 0.48f, 0.30f), 0.74f),
            new Entry("Chimera",         Era.Antiquity,  new Color(0.48f, 0.52f, 0.34f), 0.84f),
            new Entry("Ancient Wyvern",  Era.Antiquity,  new Color(0.40f, 0.46f, 0.30f), 0.96f),

            // Era 3 - Frost Beast Peaks (levels 16-22)
            new Entry("Frost Egg",       Era.MiddleAges, new Color(0.70f, 0.90f, 0.96f), 0.40f),
            new Entry("Ice Whelp",       Era.MiddleAges, new Color(0.62f, 0.82f, 0.90f), 0.48f),
            new Entry("Frost Drake",     Era.MiddleAges, new Color(0.58f, 0.78f, 0.88f), 0.56f),
            new Entry("Snow Behemoth",   Era.MiddleAges, new Color(0.76f, 0.88f, 0.92f), 0.66f),
            new Entry("Crystal Wyvern",  Era.MiddleAges, new Color(0.50f, 0.78f, 0.90f), 0.76f),
            new Entry("Ice Dragon",      Era.MiddleAges, new Color(0.45f, 0.72f, 0.86f), 0.88f),
            new Entry("Storm Roc",       Era.MiddleAges, new Color(0.55f, 0.72f, 0.82f), 1.00f),

            // Era 4 - Hydra Swamp (levels 23-28)
            new Entry("Swamp Scale",     Era.Industrial, new Color(0.22f, 0.58f, 0.30f), 0.42f),
            new Entry("Bog Serpent",     Era.Industrial, new Color(0.30f, 0.52f, 0.30f), 0.52f),
            new Entry("Hydra Head",      Era.Industrial, new Color(0.22f, 0.48f, 0.26f), 0.62f),
            new Entry("Lesser Hydra",    Era.Industrial, new Color(0.20f, 0.42f, 0.24f), 0.74f),
            new Entry("Shadow Hydra",    Era.Industrial, new Color(0.16f, 0.30f, 0.20f), 0.86f),
            new Entry("Bone Dragon",     Era.Industrial, new Color(0.72f, 0.68f, 0.58f), 1.00f),

            // Era 5 - Elder Dragon Citadel (levels 29-33)
            new Entry("Elder Scale",     Era.Modernity,  new Color(0.60f, 0.45f, 0.85f), 0.44f),
            new Entry("Ancient Dragon",  Era.Modernity,  new Color(0.48f, 0.36f, 0.65f), 0.56f),
            new Entry("Dragon Lord",     Era.Modernity,  new Color(0.76f, 0.56f, 0.26f), 0.70f),
            new Entry("Celestial Dragon", Era.Modernity, new Color(0.65f, 0.55f, 0.95f), 0.86f),
            new Entry("Eternal Dragon",  Era.Modernity,  new Color(0.86f, 0.66f, 0.30f), 1.05f),
        };

        [MenuItem("MergEra/Generate Merge Chain")]
        public static void Generate()
        {
            EnsureFolder(DataFolder);
            EnsureFolder(ObjectsFolder);

            var datas = new MergeObjectData[Chain.Length];
            for (int i = 0; i < Chain.Length; i++)
            {
                int level = i + 1;
                var e = Chain[i];
                string assetPath = ExistingObjectAssetPath(level) ?? $"{ObjectsFolder}/MergeObject_{level:D2}_{Sanitize(e.name)}.asset";

                var data = AssetDatabase.LoadAssetAtPath<MergeObjectData>(assetPath);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<MergeObjectData>();
                    AssetDatabase.CreateAsset(data, assetPath);
                }

                data.level = level;
                data.displayName = e.name;
                data.era = e.era;
                data.bodyColor = e.color;
                data.radius = e.radius;
                data.mass = Mathf.Lerp(1f, 6f, (level - 1f) / Mathf.Max(1, Chain.Length - 1));
                data.xpReward = XpRewardForLevel(level);
                EditorUtility.SetDirty(data);
                datas[i] = data;
            }

            var chain = AssetDatabase.LoadAssetAtPath<MergeChain>(ChainAssetPath);
            if (chain == null)
            {
                chain = ScriptableObject.CreateInstance<MergeChain>();
                AssetDatabase.CreateAsset(chain, ChainAssetPath);
            }
            chain.levels = datas;
            chain.maxSpawnLevel = 3;
            EditorUtility.SetDirty(chain);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = chain;
            EditorGUIUtility.PingObject(chain);
            Debug.Log($"MergEra: generated {datas.Length} MergeObjectData assets and MergeChain at {ChainAssetPath}.");
        }

        static int XpRewardForLevel(int level)
        {
            if (level <= 4) return 10;
            if (level <= 10) return 25;
            if (level <= 20) return 50;
            if (level <= 28) return 100;
            return 200;
        }

        static string ExistingObjectAssetPath(int level)
        {
            string prefix = $"MergeObject_{level:D2}_";
            var guids = AssetDatabase.FindAssets("t:MergeObjectData", new[] { ObjectsFolder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path).StartsWith(prefix))
                    return path;
            }
            return null;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        static string Sanitize(string s)
        {
            return s.Replace(" ", "");
        }
    }
}
