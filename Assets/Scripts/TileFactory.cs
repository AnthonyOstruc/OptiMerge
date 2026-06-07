using UnityEngine;

public class TileFactory : MonoBehaviour
{
    public static TileFactory Instance { get; private set; }

    [Tooltip("Assign one TileData per tier. Index 0 = level 1, index 1 = level 2, etc.")]
    public TileData[] tileDataByLevel;

    [Tooltip("TileData asset marked as a generator (isGenerator = true).")]
    public TileData generatorData;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public TileData GetDataForLevel(int level)
    {
        if (tileDataByLevel == null) return null;
        int index = level - 1;
        if (index < 0 || index >= tileDataByLevel.Length) return null;
        return tileDataByLevel[index];
    }

    public Tile SpawnTile(int level, Cell cell)
    {
        TileData data = GetDataForLevel(level);
        if (data == null)
        {
            Debug.LogWarning($"TileFactory: no TileData for level {level}");
            return null;
        }
        return SpawnTileWithData(data, cell);
    }

    public Tile SpawnGenerator(Cell cell)
    {
        if (generatorData == null)
        {
            Debug.LogWarning("TileFactory: generatorData not assigned");
            return null;
        }
        return SpawnTileWithData(generatorData, cell);
    }

    Tile SpawnTileWithData(TileData data, Cell cell)
    {
        if (cell == null || !cell.IsEmpty) return null;

        GameObject tileGO = new GameObject("Tile");
        tileGO.transform.SetParent(cell.transform, false);
        tileGO.transform.localPosition = Vector3.zero;
        tileGO.transform.localScale = Vector3.one;

        Tile tile = tileGO.AddComponent<Tile>();
        tile.Setup(data, cell);

        cell.occupant = tile;
        cell.level = data.isGenerator ? 0 : data.level;
        return tile;
    }
}
