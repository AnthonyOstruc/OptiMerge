using UnityEngine;

namespace MergEra
{
    [CreateAssetMenu(fileName = "MergeObject_Lvl", menuName = "MergEra/Merge Object Data", order = 10)]
    public class MergeObjectData : ScriptableObject
    {
        [Header("Identity")]
        public int level = 1;
        public string displayName = "Dragon Egg";
        public Era era = Era.Prehistory;

        [Header("Physics")]
        [Tooltip("Base world-space half-size used to derive the square block size.")]
        [Range(0.2f, 3f)] public float radius = 0.4f;
        [Tooltip("Rigidbody mass; heavier objects settle faster and resist pushes more.")]
        [Range(0.1f, 20f)] public float mass = 1f;

        [Header("Visual")]
        public Color bodyColor = Color.gray;
        [Tooltip("Optional sprite override. If null, a procedural circle is used.")]
        public Sprite sprite;
        [Tooltip("Fraction of the sprite's bounds actually covered by visible art (1.0 = fills full bounds). " +
                 "Lower values mean more transparent padding; the visual is scaled up to compensate so two touching pieces look touching.")]
        [Range(0.3f, 1f)] public float spriteFillFactor = 1f;

        [Header("Scoring")]
        [Tooltip("XP awarded when this object is produced by a merge.")]
        public int xpReward = 10;
    }
}
