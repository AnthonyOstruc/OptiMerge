using System.IO;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance;

    public SaveData data = new SaveData();
    public bool hasSavedData;

    const string SaveFileName = "optimerge_save.json";
    static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        Load();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    void OnApplicationQuit()
    {
        Save();
    }

    public void Save()
    {
        CaptureState();
        try
        {
            string json = JsonUtility.ToJson(data);
            File.WriteAllText(SavePath, json);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"SaveManager: save failed: {e.Message}");
        }
    }

    public void Load()
    {
        if (!File.Exists(SavePath))
        {
            hasSavedData = false;
            return;
        }
        try
        {
            string json = File.ReadAllText(SavePath);
            data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
            hasSavedData = data.tiles != null && data.tiles.Count > 0;
            Debug.Log($"SaveManager: loaded {data.tiles?.Count ?? 0} tiles, score {data.score}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"SaveManager: load failed: {e.Message}");
            data = new SaveData();
            hasSavedData = false;
        }
    }

    void CaptureState()
    {
        data.tiles.Clear();
        data.generatorCharges = -1;

        if (ScoreManager.Instance != null)
        {
            data.score = ScoreManager.Instance.score;
            data.highestTier = ScoreManager.Instance.highestTier;
            data.highestTierName = ScoreManager.Instance.highestTierName;
        }

        Cell[] cells = Object.FindObjectsByType<Cell>();
        foreach (var c in cells)
        {
            if (c.occupant == null) continue;
            bool isGen = c.occupant.IsGenerator;
            data.tiles.Add(new TileEntry
            {
                x = c.gridX,
                y = c.gridY,
                level = isGen ? 0 : c.occupant.data.level,
                isGenerator = isGen
            });
            if (isGen)
            {
                data.generatorCharges = c.occupant.generator.currentCharges;
            }
        }
    }

    public void ApplyState(GridManager gridManager)
    {
        if (!hasSavedData || TileFactory.Instance == null) return;

        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.score = data.score;
            ScoreManager.Instance.highestTier = data.highestTier;
            ScoreManager.Instance.highestTierName = string.IsNullOrEmpty(data.highestTierName) ? "-" : data.highestTierName;
            if (HUDManager.Instance != null)
            {
                HUDManager.Instance.SetScore(ScoreManager.Instance.score);
                HUDManager.Instance.SetBest(ScoreManager.Instance.highestTierName);
            }
        }

        foreach (var entry in data.tiles)
        {
            Cell cell = gridManager.GetCell(entry.x, entry.y);
            if (cell == null) continue;

            Tile spawned;
            if (entry.isGenerator)
                spawned = TileFactory.Instance.SpawnGenerator(cell);
            else
                spawned = TileFactory.Instance.SpawnTile(entry.level, cell);

            if (spawned != null && spawned.IsGenerator && data.generatorCharges >= 0)
            {
                spawned.generator.SetCharges(data.generatorCharges);
            }
        }
    }

#if UNITY_EDITOR
    [MenuItem("OptiMerge/Delete Save Data")]
    static void DeleteSaveMenu()
    {
        string path = Path.Combine(Application.persistentDataPath, SaveFileName);
        if (File.Exists(path))
        {
            File.Delete(path);
            Debug.Log($"Deleted save file: {path}");
        }
        else
        {
            Debug.Log("No save file to delete.");
        }
    }

    [MenuItem("OptiMerge/Reveal Save File Location")]
    static void RevealSaveMenu()
    {
        string path = Path.Combine(Application.persistentDataPath, SaveFileName);
        Debug.Log($"Save file path: {path}");
        EditorUtility.RevealInFinder(path);
    }
#endif
}
