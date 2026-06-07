using System.Collections.Generic;

[System.Serializable]
public class SaveData
{
    public int version = 1;
    public int score;
    public int highestTier;
    public string highestTierName = "-";
    public int generatorCharges = -1;
    public List<TileEntry> tiles = new List<TileEntry>();
}

[System.Serializable]
public class TileEntry
{
    public int x;
    public int y;
    public int level;
    public bool isGenerator;
}
