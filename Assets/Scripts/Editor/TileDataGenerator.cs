using UnityEditor;
using UnityEngine;
using System.IO;

public static class TileDataGenerator
{
    const string TargetFolder = "Assets/Data/TileData";

    static readonly (string name, string hexBody, string hexGlow, float glowIntensity)[] Tiers = new[]
    {
        ("Bit",         "00BFFF", "00BFFF", 1.0f),
        ("Byte",        "00FFFF", "00FFFF", 1.1f),
        ("Code",        "00FF88", "00FFAA", 1.2f),
        ("Program",     "88FF00", "AAFF00", 1.2f),
        ("Script",      "FFEE00", "FFFF44", 1.3f),
        ("Bot",         "FF9500", "FFAA22", 1.3f),
        ("Drone",       "FF5500", "FF7733", 1.4f),
        ("Android",     "FF2244", "FF4466", 1.4f),
        ("Cyborg",      "FF00AA", "FF33BB", 1.5f),
        ("AGI Core",    "DD00FF", "EE44FF", 1.7f),
        ("Hive Mind",   "9900FF", "BB44FF", 1.8f),
        ("Quantum",     "5500FF", "7744FF", 2.0f),
        ("Cosmic",      "2266FF", "5588FF", 2.2f),
        ("Galactic",    "FFD700", "FFEE66", 2.5f),
        ("Singularity", "FFFFFF", "FFFFFF", 3.0f),
    };

    const string GeneratorAssetPath = "Assets/Data/TileData/TileData_00_Generator.asset";

    [MenuItem("OptiMerge/Generate Default TileData Assets")]
    public static void Generate()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data"))
            AssetDatabase.CreateFolder("Assets", "Data");
        if (!AssetDatabase.IsValidFolder(TargetFolder))
            AssetDatabase.CreateFolder("Assets/Data", "TileData");

        for (int i = 0; i < Tiers.Length; i++)
        {
            int level = i + 1;
            var (name, hexBody, hexGlow, glowIntensity) = Tiers[i];

            string fileName = $"TileData_{level:00}_{name.Replace(" ", "")}.asset";
            string path = Path.Combine(TargetFolder, fileName);

            TileData asset = AssetDatabase.LoadAssetAtPath<TileData>(path);
            bool isNew = asset == null;
            if (isNew) asset = ScriptableObject.CreateInstance<TileData>();

            asset.level = level;
            asset.displayName = name;
            asset.bodyColor = HexToColor(hexBody);
            asset.glowColor = HexToColor(hexGlow);
            asset.glowIntensity = glowIntensity;
            asset.bodyScale = 0.7f;
            asset.glowScale = 1.05f + (level * 0.01f);
            asset.isGenerator = false;

            if (isNew) AssetDatabase.CreateAsset(asset, path);
            else EditorUtility.SetDirty(asset);
        }

        TileData gen = AssetDatabase.LoadAssetAtPath<TileData>(GeneratorAssetPath);
        bool genIsNew = gen == null;
        if (genIsNew) gen = ScriptableObject.CreateInstance<TileData>();
        gen.level = 0;
        gen.displayName = "Source";
        gen.bodyColor = HexToColor("FFFFFF");
        gen.glowColor = HexToColor("66CCFF");
        gen.glowIntensity = 2.5f;
        gen.bodyScale = 0.75f;
        gen.glowScale = 1.2f;
        gen.isGenerator = true;
        gen.maxCharges = 5;
        gen.rechargeSeconds = 6f;
        gen.outputLevel = 1;
        if (genIsNew) AssetDatabase.CreateAsset(gen, GeneratorAssetPath);
        else EditorUtility.SetDirty(gen);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"TileDataGenerator: created/updated {Tiers.Length} tier assets + 1 generator asset in {TargetFolder}");
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(TargetFolder);
    }

    [MenuItem("OptiMerge/Auto-Assign TileData to TileFactory")]
    public static void AutoAssign()
    {
        var factory = Object.FindAnyObjectByType<TileFactory>();
        if (factory == null)
        {
            EditorUtility.DisplayDialog("OptiMerge", "No TileFactory found in the open scene. Add a GameObject with the TileFactory component first.", "OK");
            return;
        }

        var datas = new TileData[Tiers.Length];
        for (int i = 0; i < Tiers.Length; i++)
        {
            int level = i + 1;
            string fileName = $"TileData_{level:00}_{Tiers[i].name.Replace(" ", "")}.asset";
            string path = Path.Combine(TargetFolder, fileName);
            datas[i] = AssetDatabase.LoadAssetAtPath<TileData>(path);
            if (datas[i] == null)
            {
                EditorUtility.DisplayDialog("OptiMerge", $"Missing TileData asset: {path}\nRun 'Generate Default TileData Assets' first.", "OK");
                return;
            }
        }

        TileData genData = AssetDatabase.LoadAssetAtPath<TileData>(GeneratorAssetPath);
        if (genData == null)
        {
            EditorUtility.DisplayDialog("OptiMerge", $"Missing generator asset: {GeneratorAssetPath}\nRun 'Generate Default TileData Assets' first.", "OK");
            return;
        }

        Undo.RecordObject(factory, "Assign TileData array");
        factory.tileDataByLevel = datas;
        factory.generatorData = genData;
        EditorUtility.SetDirty(factory);
        Debug.Log("TileDataGenerator: assigned 15 tier assets + generator to TileFactory");
    }

    static Color HexToColor(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        return c;
    }
}
