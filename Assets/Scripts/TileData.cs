using UnityEngine;

[CreateAssetMenu(fileName = "TileData_Lvl", menuName = "OptiMerge/Tile Data", order = 0)]
public class TileData : ScriptableObject
{
    [Header("Identity")]
    public int level = 1;
    public string displayName = "Bit";

    [Header("Visual")]
    public Color bodyColor = Color.cyan;
    public Color glowColor = Color.cyan;
    [Range(0f, 3f)] public float glowIntensity = 1f;
    [Range(0.4f, 0.95f)] public float bodyScale = 0.7f;
    [Range(0.6f, 1.5f)] public float glowScale = 1.05f;
    public Sprite sprite;
    [Range(0.3f, 1f)] public float spriteFillFactor = 1f;

    [Header("Generator (optional)")]
    public bool isGenerator = false;
    public int maxCharges = 5;
    public float rechargeSeconds = 6f;
    public int outputLevel = 1;
}
