using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance;

    public int score;
    public int highestTier;
    public string highestTierName = "-";

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    public void OnMerge(int newLevel, string tierName)
    {
        int points = (int)(Mathf.Pow(2, newLevel) * 10f);
        score += points;
        if (newLevel > highestTier)
        {
            highestTier = newLevel;
            highestTierName = tierName;
        }

        if (HUDManager.Instance != null)
        {
            HUDManager.Instance.SetScore(score);
            HUDManager.Instance.SetBest(highestTierName);
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMerge(newLevel);
        }
    }
}
