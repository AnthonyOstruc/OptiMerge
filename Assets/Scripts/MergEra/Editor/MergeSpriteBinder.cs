using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using MergEra;
using UnityEditor;
using UnityEngine;

namespace MergEra.EditorTools
{
    /// One-click sprite import + assignment pipeline.
    ///
    /// Scans Assets/Sprites/MergEra/Objects/ for `MergeObject_NN_*.png` files, configures
    /// their TextureImporter settings (Sprite, alpha, PPU = texture width so each sprite is
    /// 1 world unit in diameter), then assigns each one to the matching MergeObjectData
    /// (matched by level number, regardless of the name suffix).
    public static class MergeSpriteBinder
    {
        const string SpritesFolder = "Assets/Sprites/MergEra/Objects";
        const string DataFolder    = "Assets/Data/MergEra/Objects";
        static readonly Regex NamePattern = new Regex(@"MergeObject_(\d{2})_.*\.png$", RegexOptions.IgnoreCase);

        [MenuItem("MergEra/Auto-Bind Sprites")]
        public static void Run()
        {
            if (!Directory.Exists(SpritesFolder))
            {
                EditorUtility.DisplayDialog("MergEra", $"Folder not found:\n{SpritesFolder}", "OK");
                return;
            }

            // 1. Configure import settings on every PNG in the folder.
            string[] pngPaths = Directory.GetFiles(SpritesFolder, "MergeObject_*.png");
            int configured = 0;
            foreach (string raw in pngPaths)
            {
                string path = raw.Replace('\\', '/');
                if (ConfigureImporter(path)) configured++;
            }
            if (configured > 0) AssetDatabase.Refresh();

            // 2. Index MergeObjectData assets by level.
            var dataByLevel = new Dictionary<int, MergeObjectData>();
            string[] dataGuids = AssetDatabase.FindAssets("t:MergeObjectData", new[] { DataFolder });
            foreach (string guid in dataGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var data = AssetDatabase.LoadAssetAtPath<MergeObjectData>(path);
                if (data != null) dataByLevel[data.level] = data;
            }

            // 3. Match each PNG to a data asset by level number and assign.
            int bound = 0;
            int skipped = 0;
            var unmatchedSprites = new List<string>();
            var fillLog = new List<string>();
            foreach (string raw in pngPaths)
            {
                string path = raw.Replace('\\', '/');
                var m = NamePattern.Match(Path.GetFileName(path));
                if (!m.Success) { skipped++; continue; }
                int level = int.Parse(m.Groups[1].Value);

                if (!dataByLevel.TryGetValue(level, out var data) || data == null)
                {
                    unmatchedSprites.Add($"L{level}: no MergeObjectData found");
                    continue;
                }

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) { skipped++; continue; }

                data.sprite = sprite;
                data.bodyColor = Color.white;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                float fill = DetectFillFactor(tex);
                data.spriteFillFactor = fill;
                fillLog.Add($"L{level:D2} {Path.GetFileNameWithoutExtension(path)} → fill {fill:0.00}");
                EditorUtility.SetDirty(data);
                bound++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string summary = $"Configured {configured} PNG import settings.\nBound {bound} sprites to MergeObjectData.";
            if (skipped > 0) summary += $"\nSkipped {skipped}.";
            if (unmatchedSprites.Count > 0) summary += "\n\nUnmatched:\n - " + string.Join("\n - ", unmatchedSprites);
            if (fillLog.Count > 0)
            {
                summary += "\n\nDetected fill factors (see Console for full list):";
                int max = Mathf.Min(6, fillLog.Count);
                for (int i = 0; i < max; i++) summary += "\n - " + fillLog[i];
                if (fillLog.Count > max) summary += $"\n - ... and {fillLog.Count - max} more";
            }
            Debug.Log("MergEra Auto-Bind:\n" + summary + "\n\nAll fill factors:\n" + string.Join("\n", fillLog));
            EditorUtility.DisplayDialog("MergEra Auto-Bind", summary, "OK");
        }

        static bool ConfigureImporter(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return false;

            // Load the source texture to read its real pixel size.
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            int ppu = tex != null ? Mathf.Max(64, Mathf.Max(tex.width, tex.height)) : 256;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (importer.alphaIsTransparency != true) { importer.alphaIsTransparency = true; changed = true; }
            if (importer.mipmapEnabled != false) { importer.mipmapEnabled = false; changed = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; changed = true; }
            // Required so we can sample pixel alpha to auto-detect the visible bounds.
            if (importer.isReadable != true) { importer.isReadable = true; changed = true; }
            if (Mathf.Abs(importer.spritePixelsPerUnit - ppu) > 0.5f) { importer.spritePixelsPerUnit = ppu; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.CompressedHQ) { importer.textureCompression = TextureImporterCompression.CompressedHQ; changed = true; }

            if (changed)
            {
                importer.SaveAndReimport();
            }
            return changed;
        }

        /// Walk the texture's alpha channel and return the fraction of its bounds the visible
        /// art actually occupies (along the larger axis). 1.0 = fills full bounds; 0.7 = lots of
        /// transparent padding. Clamped so we never scale a sprite too aggressively.
        static float DetectFillFactor(Texture2D tex)
        {
            if (tex == null) return 1f;
            try
            {
                var pixels = tex.GetPixels32();
                int w = tex.width;
                int h = tex.height;
                int minX = w, minY = h, maxX = -1, maxY = -1;
                // Higher threshold ignores faint anti-alias / AI haze around the subject so
                // only meaningfully opaque pixels count toward the visible bounding box.
                const byte alphaThreshold = 80;
                for (int y = 0; y < h; y++)
                {
                    int row = y * w;
                    for (int x = 0; x < w; x++)
                    {
                        if (pixels[row + x].a > alphaThreshold)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                    }
                }
                if (maxX < 0) return 1f;
                int visibleW = maxX - minX + 1;
                int visibleH = maxY - minY + 1;
                float dim = Mathf.Max(visibleW, visibleH);
                float total = Mathf.Max(w, h);
                return Mathf.Clamp(dim / total, 0.4f, 1f);
            }
            catch
            {
                return 1f;
            }
        }
    }
}
