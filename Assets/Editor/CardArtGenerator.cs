using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TurupChaal.Core;

namespace TurupChaal.EditorTools
{
    public static class CardArtGenerator
    {
        private const int CardWidth = 256;
        private const int CardHeight = 384;
        private const int CornerRadius = 18;

        private static readonly Color CardFace = new Color(0.985f, 0.985f, 0.965f, 1f);
        private static readonly Color CardBorder = new Color(0.10f, 0.10f, 0.12f, 1f);
        private static readonly Color RedSuit = new Color(0.78f, 0.10f, 0.13f, 1f);
        private static readonly Color BlackSuit = new Color(0.08f, 0.08f, 0.10f, 1f);
        private static readonly Color BackPrimary = new Color(0.10f, 0.18f, 0.40f, 1f);
        private static readonly Color BackAccent = new Color(0.88f, 0.78f, 0.30f, 1f);

        private const string OutputDir = "Assets/Resources/Cards";

        [MenuItem("Turup Chaal/Fallback - Generate Procedural Cards")]
        public static void Generate()
        {
            if (!Directory.Exists(OutputDir))
            {
                Directory.CreateDirectory(OutputDir);
            }

            int total = 52 + 1;
            int done = 0;

            try
            {
                for (int s = 0; s < 4; s++)
                {
                    Suit suit = (Suit)s;
                    for (int rank = 2; rank <= 14; rank++)
                    {
                        EditorUtility.DisplayProgressBar("Turup Chaal", "Drawing " + suit + " " + rank, (float)done / total);
                        Texture2D tex = BuildCardFace(suit, rank);
                        string path = OutputDir + "/" + suit + "_" + rank + ".png";
                        SaveAsPng(tex, path);
                        Object.DestroyImmediate(tex);
                        done++;
                    }
                }

                EditorUtility.DisplayProgressBar("Turup Chaal", "Drawing card back", (float)done / total);
                Texture2D back = BuildCardBack();
                SaveAsPng(back, OutputDir + "/Back.png");
                Object.DestroyImmediate(back);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.Refresh();
            ApplySpriteSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Turup Chaal] Generated 53 card sprites at " + OutputDir);
        }

        private static void SaveAsPng(Texture2D tex, string path)
        {
            byte[] bytes = tex.EncodeToPNG();
            File.WriteAllBytes(path, bytes);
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

        private static Texture2D BuildCardFace(Suit suit, int rank)
        {
            Texture2D tex = NewTexture(new Color(0, 0, 0, 0));
            DrawRoundedRect(tex, 0, 0, CardWidth, CardHeight, CornerRadius, CardFace, CardBorder, 4);

            Color suitColor = (suit == Suit.Hearts || suit == Suit.Diamonds) ? RedSuit : BlackSuit;

            string label = RankToLabel(rank);

            DrawCornerCluster(tex, 14, CardHeight - 14, label, suit, suitColor, false);
            DrawCornerCluster(tex, CardWidth - 14, 14, label, suit, suitColor, true);

            DrawCenter(tex, suit, rank, suitColor);

            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D BuildCardBack()
        {
            Texture2D tex = NewTexture(new Color(0, 0, 0, 0));
            DrawRoundedRect(tex, 0, 0, CardWidth, CardHeight, CornerRadius, BackPrimary, CardBorder, 4);

            int inset = 14;
            DrawRoundedRectOutline(tex, inset, inset, CardWidth - inset * 2, CardHeight - inset * 2, 12, BackAccent, 3);

            for (int y = inset + 16; y < CardHeight - inset - 16; y += 18)
            {
                for (int x = inset + 16; x < CardWidth - inset - 16; x += 18)
                {
                    DrawDiamondPattern(tex, x, y, 5, BackAccent);
                }
            }

            int cx = CardWidth / 2;
            int cy = CardHeight / 2;
            DrawSpadeShape(tex, cx, cy, 32, BackAccent);

            tex.Apply(false, false);
            return tex;
        }

        private static Texture2D NewTexture(Color clear)
        {
            Texture2D tex = new Texture2D(CardWidth, CardHeight, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[CardWidth * CardHeight];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;
            tex.SetPixels(pixels);
            return tex;
        }

        private static void DrawCornerCluster(Texture2D tex, int x, int y, string label, Suit suit, Color color, bool flip)
        {
            int textScale = 4;
            int suitSize = 18;

            if (flip)
            {
                DrawTextFlipped(tex, x, y, label, textScale, color);
                DrawSuitGlyph(tex, x - 12, y - (label.Length > 1 ? 38 : 32), suitSize, suit, color, true);
            }
            else
            {
                DrawText(tex, x, y, label, textScale, color);
                DrawSuitGlyph(tex, x + 12, y - (label.Length > 1 ? 38 : 32), suitSize, suit, color, false);
            }
        }

        private static void DrawCenter(Texture2D tex, Suit suit, int rank, Color color)
        {
            int cx = CardWidth / 2;
            int cy = CardHeight / 2;

            if (rank == 14)
            {
                DrawSuitGlyph(tex, cx, cy, 90, suit, color, false);
                return;
            }

            if (rank >= 11 && rank <= 13)
            {
                DrawSuitGlyph(tex, cx, cy, 70, suit, color, false);
                string crown = rank == 11 ? "J" : rank == 12 ? "Q" : "K";
                DrawText(tex, cx - 12, cy + 100, crown, 6, color);
                return;
            }

            int count = rank;
            int columns = count <= 3 ? 1 : 2;
            int rowSize = count <= 3 ? count : (count + 1) / 2;
            int spacingX = 60;
            int spacingY = 40;
            int startY = cy + (rowSize - 1) * spacingY / 2;

            int placed = 0;
            for (int row = 0; row < rowSize && placed < count; row++)
            {
                int colsThisRow = (placed + columns <= count) ? columns : (count - placed);
                int colStart = -((colsThisRow - 1) * spacingX) / 2;
                for (int col = 0; col < colsThisRow && placed < count; col++)
                {
                    int px = cx + colStart + col * spacingX;
                    int py = startY - row * spacingY;
                    bool flip = py < cy;
                    DrawSuitGlyph(tex, px, py, 24, suit, color, flip);
                    placed++;
                }
            }
        }

        private static string RankToLabel(int rank)
        {
            if (rank >= 2 && rank <= 9) return rank.ToString();
            if (rank == 10) return "10";
            if (rank == 11) return "J";
            if (rank == 12) return "Q";
            if (rank == 13) return "K";
            return "A";
        }

        private static void DrawRoundedRect(Texture2D tex, int x, int y, int w, int h, int radius, Color fill, Color border, int borderThickness)
        {
            for (int py = 0; py < h; py++)
            {
                for (int px = 0; px < w; px++)
                {
                    if (!InsideRoundedRect(px, py, w, h, radius)) continue;
                    bool isBorder = !InsideRoundedRect(px, py, w, h, radius - borderThickness)
                                    || px < borderThickness || py < borderThickness
                                    || px >= w - borderThickness || py >= h - borderThickness;
                    if (radius > borderThickness)
                    {
                        isBorder = !InsideRoundedRect(px, py, w - borderThickness * 2, h - borderThickness * 2, radius - borderThickness, borderThickness, borderThickness);
                    }
                    tex.SetPixel(x + px, y + py, isBorder ? border : fill);
                }
            }
        }

        private static void DrawRoundedRectOutline(Texture2D tex, int x, int y, int w, int h, int radius, Color color, int thickness)
        {
            for (int py = 0; py < h; py++)
            {
                for (int px = 0; px < w; px++)
                {
                    bool inside = InsideRoundedRect(px, py, w, h, radius);
                    bool insideInner = InsideRoundedRect(px, py, w - thickness * 2, h - thickness * 2, radius - thickness, thickness, thickness);
                    if (inside && !insideInner)
                    {
                        tex.SetPixel(x + px, y + py, color);
                    }
                }
            }
        }

        private static bool InsideRoundedRect(int px, int py, int w, int h, int radius)
        {
            return InsideRoundedRect(px, py, w, h, radius, 0, 0);
        }

        private static bool InsideRoundedRect(int px, int py, int w, int h, int radius, int offX, int offY)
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

        private static void DrawSuitGlyph(Texture2D tex, int cx, int cy, int size, Suit suit, Color color, bool flip)
        {
            switch (suit)
            {
                case Suit.Hearts: DrawHeart(tex, cx, cy, size, color, flip); break;
                case Suit.Diamonds: DrawDiamond(tex, cx, cy, size, color); break;
                case Suit.Spades: DrawSpadeShape(tex, cx, cy, size, color); if (flip) DrawSpadeShape(tex, cx, cy, size, color); break;
                case Suit.Clubs: DrawClub(tex, cx, cy, size, color); break;
            }
        }

        private static void DrawHeart(Texture2D tex, int cx, int cy, int size, Color color, bool flip)
        {
            int s = size;
            for (int dy = -s; dy <= s; dy++)
            {
                for (int dx = -s; dx <= s; dx++)
                {
                    float fx = (float)dx / s;
                    float fy = flip ? (float)dy / s : -(float)dy / s;
                    float v = (fx * fx + fy * fy - 1f);
                    float h = v * v * v - fx * fx * fy * fy * fy;
                    if (h <= 0) tex.SetPixel(cx + dx, cy + dy, color);
                }
            }
        }

        private static void DrawDiamond(Texture2D tex, int cx, int cy, int size, Color color)
        {
            for (int dy = -size; dy <= size; dy++)
            {
                int span = size - Mathf.Abs(dy);
                for (int dx = -span; dx <= span; dx++)
                {
                    tex.SetPixel(cx + dx, cy + dy, color);
                }
            }
        }

        private static void DrawSpadeShape(Texture2D tex, int cx, int cy, int size, Color color)
        {
            int s = size;
            for (int dy = -s; dy <= s; dy++)
            {
                for (int dx = -s; dx <= s; dx++)
                {
                    float fx = (float)dx / s;
                    float fy = (float)dy / s;
                    float v = (fx * fx + fy * fy - 1f);
                    float h = v * v * v - fx * fx * fy * fy * fy;
                    if (h <= 0) tex.SetPixel(cx + dx, cy + dy, color);
                }
            }
            int stemHalfW = Mathf.Max(2, size / 6);
            int stemHeight = Mathf.Max(4, size / 2);
            for (int dy = 0; dy < stemHeight; dy++)
            {
                int width = stemHalfW + dy / 3;
                for (int dx = -width; dx <= width; dx++)
                {
                    tex.SetPixel(cx + dx, cy - size - dy, color);
                }
            }
        }

        private static void DrawClub(Texture2D tex, int cx, int cy, int size, Color color)
        {
            int r = Mathf.Max(4, size * 2 / 5);
            DrawCircle(tex, cx, cy + r, r, color);
            DrawCircle(tex, cx - r, cy - r / 2, r, color);
            DrawCircle(tex, cx + r, cy - r / 2, r, color);
            int stemHalfW = Mathf.Max(2, size / 6);
            int stemHeight = Mathf.Max(4, size / 2);
            for (int dy = 0; dy < stemHeight; dy++)
            {
                int width = stemHalfW + dy / 3;
                for (int dx = -width; dx <= width; dx++)
                {
                    tex.SetPixel(cx + dx, cy - r - dy, color);
                }
            }
        }

        private static void DrawCircle(Texture2D tex, int cx, int cy, int radius, Color color)
        {
            int r2 = radius * radius;
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dy * dy <= r2) tex.SetPixel(cx + dx, cy + dy, color);
                }
            }
        }

        private static void DrawDiamondPattern(Texture2D tex, int cx, int cy, int size, Color color)
        {
            for (int dy = -size; dy <= size; dy++)
            {
                int span = size - Mathf.Abs(dy);
                for (int dx = -span; dx <= span; dx++)
                {
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) >= size - 1)
                    {
                        tex.SetPixel(cx + dx, cy + dy, color);
                    }
                }
            }
        }

        private static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            { '0', new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" } },
            { '1', new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" } },
            { '2', new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" } },
            { '3', new[] { "11110", "00001", "00001", "00110", "00001", "00001", "11110" } },
            { '4', new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" } },
            { '5', new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" } },
            { '6', new[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" } },
            { '7', new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" } },
            { '8', new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" } },
            { '9', new[] { "01110", "10001", "10001", "01111", "00001", "00010", "01100" } },
            { 'A', new[] { "00100", "01010", "10001", "10001", "11111", "10001", "10001" } },
            { 'J', new[] { "00111", "00010", "00010", "00010", "00010", "10010", "01100" } },
            { 'Q', new[] { "01110", "10001", "10001", "10001", "10101", "10010", "01101" } },
            { 'K', new[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" } }
        };

        private static void DrawText(Texture2D tex, int x, int y, string text, int scale, Color color)
        {
            int cursor = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (!Glyphs.ContainsKey(c)) continue;
                DrawGlyph(tex, x + cursor, y, Glyphs[c], scale, color, false);
                cursor += 6 * scale;
            }
        }

        private static void DrawTextFlipped(Texture2D tex, int x, int y, string text, int scale, Color color)
        {
            int cursor = 0;
            for (int i = text.Length - 1; i >= 0; i--)
            {
                char c = text[i];
                if (!Glyphs.ContainsKey(c)) continue;
                DrawGlyph(tex, x - cursor - 5 * scale, y - 7 * scale, Glyphs[c], scale, color, true);
                cursor += 6 * scale;
            }
        }

        private static void DrawGlyph(Texture2D tex, int x, int y, string[] rows, int scale, Color color, bool flip)
        {
            for (int r = 0; r < rows.Length; r++)
            {
                string row = rows[r];
                for (int c = 0; c < row.Length; c++)
                {
                    if (row[c] != '1') continue;
                    int gx = flip ? (row.Length - 1 - c) : c;
                    int gy = flip ? r : (rows.Length - 1 - r);
                    for (int sy = 0; sy < scale; sy++)
                    {
                        for (int sx = 0; sx < scale; sx++)
                        {
                            int px = x + gx * scale + sx;
                            int py = y + gy * scale + sy;
                            if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                            {
                                tex.SetPixel(px, py, color);
                            }
                        }
                    }
                }
            }
        }
    }
}
