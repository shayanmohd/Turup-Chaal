using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TurupChaal.Core;

namespace TurupChaal.EditorTools
{
    public static class RealCardImporter
    {
        private const string SourceFolder = "Playing Cards/PNG-cards-1.3";
        private const string OutputDir = "Assets/Resources/Cards";

        private static readonly Dictionary<string, string> RankMap = new Dictionary<string, string>
        {
            { "2", "2" }, { "3", "3" }, { "4", "4" }, { "5", "5" },
            { "6", "6" }, { "7", "7" }, { "8", "8" }, { "9", "9" }, { "10", "10" },
            { "jack", "11" }, { "queen", "12" }, { "king", "13" }, { "ace", "14" }
        };

        private static readonly Dictionary<string, string> SuitMap = new Dictionary<string, string>
        {
            { "clubs", "Clubs" }, { "diamonds", "Diamonds" },
            { "hearts", "Hearts" }, { "spades", "Spades" }
        };

        [MenuItem("Turup Chaal/1. Import Real Card Sprites")]
        public static void Import()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string sourcePath = Path.Combine(projectRoot, SourceFolder);

            if (!Directory.Exists(sourcePath))
            {
                Debug.LogWarning("[Turup Chaal] No 'Playing Cards/PNG-cards-1.3' folder found. Falling back to procedural cards.");
                CardArtGenerator.Generate();
                return;
            }

            if (!Directory.Exists(OutputDir))
            {
                Directory.CreateDirectory(OutputDir);
            }

            ClearExistingSprites();

            int copied = 0;
            try
            {
                foreach (KeyValuePair<string, string> rank in RankMap)
                {
                    foreach (KeyValuePair<string, string> suit in SuitMap)
                    {
                        EditorUtility.DisplayProgressBar("Turup Chaal", "Importing " + suit.Key + " " + rank.Key, (float)copied / 52f);
                        string srcFile = Path.Combine(sourcePath, rank.Key + "_of_" + suit.Key + ".png");
                        if (!File.Exists(srcFile))
                        {
                            Debug.LogWarning("[Turup Chaal] Missing source card: " + srcFile);
                            continue;
                        }
                        string dstFile = OutputDir + "/" + suit.Value + "_" + rank.Value + ".png";
                        File.Copy(srcFile, dstFile, true);
                        copied++;
                    }
                }

                EditorUtility.DisplayProgressBar("Turup Chaal", "Generating card back", 1f);
                GenerateBack();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.Refresh();
            ApplySpriteSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Turup Chaal] Imported " + copied + " real card sprites + 1 procedural back into " + OutputDir);
        }

        private static void ClearExistingSprites()
        {
            if (!Directory.Exists(OutputDir)) return;
            string[] existing = Directory.GetFiles(OutputDir, "*.png");
            for (int i = 0; i < existing.Length; i++)
            {
                File.Delete(existing[i]);
                string metaFile = existing[i] + ".meta";
                if (File.Exists(metaFile)) File.Delete(metaFile);
            }
        }

        private static void GenerateBack()
        {
            const int W = 256;
            const int H = 384;
            Color primary = new Color(0.10f, 0.18f, 0.40f, 1f);
            Color accent = new Color(0.88f, 0.78f, 0.30f, 1f);
            Color border = new Color(0.05f, 0.05f, 0.07f, 1f);

            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[W * H];

            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int idx = y * W + x;
                    bool inside = InRoundedRect(x, y, W, H, 18);
                    if (!inside) { pixels[idx] = new Color(0, 0, 0, 0); continue; }

                    bool isBorder = !InRoundedRect(x, y, W - 8, H - 8, 14, 4, 4);
                    if (isBorder) { pixels[idx] = border; continue; }

                    bool isInnerLine = !InRoundedRect(x, y, W - 28, H - 28, 12, 14, 14)
                                       && InRoundedRect(x, y, W - 22, H - 22, 12, 11, 11);
                    if (isInnerLine) { pixels[idx] = accent; continue; }

                    int gx = (x - 14) / 18;
                    int gy = (y - 14) / 18;
                    int lx = (x - 14) - gx * 18;
                    int ly = (y - 14) - gy * 18;
                    int dxFromCenter = lx - 9;
                    int dyFromCenter = ly - 9;
                    int diamondDist = Mathf.Abs(dxFromCenter) + Mathf.Abs(dyFromCenter);
                    if (diamondDist == 4 || diamondDist == 5)
                    {
                        pixels[idx] = accent;
                        continue;
                    }

                    pixels[idx] = primary;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(OutputDir + "/Back.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static bool InRoundedRect(int px, int py, int w, int h, int radius, int offX = 0, int offY = 0)
        {
            int x = px - offX;
            int y = py - offY;
            if (x < 0 || y < 0 || x >= w || y >= h) return false;
            if (radius <= 0) return true;

            int rx = -1, ry = -1;
            if (x < radius && y < radius) { rx = radius - x; ry = radius - y; }
            else if (x >= w - radius && y < radius) { rx = x - (w - radius - 1); ry = radius - y; }
            else if (x < radius && y >= h - radius) { rx = radius - x; ry = y - (h - radius - 1); }
            else if (x >= w - radius && y >= h - radius) { rx = x - (w - radius - 1); ry = y - (h - radius - 1); }

            if (rx < 0) return true;
            return rx * rx + ry * ry <= radius * radius;
        }

        private static void ApplySpriteSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { OutputDir });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.isReadable = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 512;
                TextureImporterPlatformSettings android = new TextureImporterPlatformSettings
                {
                    name = "Android",
                    overridden = true,
                    maxTextureSize = 512,
                    format = TextureImporterFormat.ASTC_6x6,
                    compressionQuality = 100
                };
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
        }
    }
}
