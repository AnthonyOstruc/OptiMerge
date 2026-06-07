using UnityEngine;

namespace MergEra
{
    [CreateAssetMenu(fileName = "MergeChain", menuName = "MergEra/Merge Chain", order = 11)]
    public class MergeChain : ScriptableObject
    {
        [Tooltip("Ordered list of merge objects. Index 0 = level 1.")]
        public MergeObjectData[] levels;

        [Tooltip("Highest level the spawner may roll for a new falling object.")]
        public int maxSpawnLevel = 3;

        public int MaxLevel => levels != null ? levels.Length : 0;

        public MergeObjectData Get(int level)
        {
            if (levels == null) return null;
            int idx = level - 1;
            if (idx < 0 || idx >= levels.Length) return null;
            return levels[idx];
        }

        public MergeObjectData GetNext(int level) => Get(level + 1);
        public MergeObjectData GetPrev(int level) => Get(level - 1);
    }
}
