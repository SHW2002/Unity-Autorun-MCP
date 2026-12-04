using System;
using Unity.Collections;
using UnityEngine;

namespace UnityAutorun.Recording
{
    internal sealed class RecordingCaseLabel
    {
        private static readonly string[] FontNames =
        {
            "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "WenQuanYi Zen Hei",
            "Arial Unicode MS", "Arial", "DejaVu Sans"
        };

        private readonly byte[] _ink;
        private readonly int _width;
        private readonly int _height;
        private readonly int _margin;

        internal RecordingCaseLabel(string name, int frameWidth, int frameHeight)
        {
            int shortSide = Mathf.Min(frameWidth, frameHeight);
            _margin = Mathf.Max(2, Mathf.RoundToInt(shortSide * 0.025f));
            int fontSize = Mathf.Clamp(Mathf.RoundToInt(shortSide * 0.04f), 12, 44);
            int padding = Mathf.Max(2, fontSize / 4);
            int availableWidth = frameWidth - 2 * (_margin + padding);
            Font font = Font.CreateDynamicFontFromOSFont(FontNames, fontSize);
            try
            {
                if (font == null) throw new InvalidOperationException("No system font was available for the recording case name.");
                font.RequestCharactersInTexture(name, fontSize);
                var glyphs = new CharacterInfo[name.Length];
                int pen = 0;
                int left = 0;
                int right = 0;
                int bottom = 0;
                int top = 0;
                for (int i = 0; i < name.Length; i++)
                {
                    if (!font.GetCharacterInfo(name[i], out CharacterInfo glyph, fontSize))
                        throw new InvalidOperationException("The recording font cannot draw character U+" + ((int)name[i]).ToString("X4") + ".");
                    glyphs[i] = glyph;
                    left = Mathf.Min(left, pen + glyph.minX);
                    right = Mathf.Max(right, pen + glyph.maxX);
                    bottom = Mathf.Min(bottom, glyph.minY);
                    top = Mathf.Max(top, glyph.maxY);
                    pen += glyph.advance;
                }
                float scale = Mathf.Min(1f, availableWidth / (float)Mathf.Max(1, right - left));
                _width = Mathf.CeilToInt((right - left) * scale) + 2 * padding;
                _height = Mathf.CeilToInt((top - bottom) * scale) + 2 * padding;
                _ink = new byte[_width * _height];

                Texture atlas = font.material.mainTexture;
                Color32[] atlasPixels = ReadAtlas(atlas);
                pen = 0;
                foreach (CharacterInfo glyph in glyphs)
                {
                    int x = padding + Mathf.RoundToInt((pen + glyph.minX - left) * scale);
                    int y = padding + Mathf.RoundToInt((glyph.minY - bottom) * scale);
                    Rasterize(glyph, atlasPixels, atlas.width, atlas.height, x, y, scale);
                    pen += glyph.advance;
                }
                if (!Array.Exists(_ink, alpha => alpha != 0))
                    throw new InvalidOperationException("The recording case name produced no visible glyphs.");
            }
            finally
            {
                if (font != null) UnityEngine.Object.DestroyImmediate(font);
            }
        }

        private static Color32[] ReadAtlas(Texture atlas)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture copy = RenderTexture.GetTemporary(atlas.width, atlas.height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Texture2D pixels = null;
            try
            {
                pixels = new Texture2D(atlas.width, atlas.height, TextureFormat.RGBA32, false, true);
                Graphics.Blit(atlas, copy);
                RenderTexture.active = copy;
                pixels.ReadPixels(new Rect(0, 0, atlas.width, atlas.height), 0, 0, false);
                return pixels.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(copy);
                if (pixels != null) UnityEngine.Object.DestroyImmediate(pixels);
            }
        }

        private void Rasterize(CharacterInfo glyph, Color32[] atlas, int atlasWidth, int atlasHeight,
            int left, int bottom, float scale)
        {
            int width = Mathf.RoundToInt((glyph.maxX - glyph.minX) * scale);
            int height = Mathf.RoundToInt((glyph.maxY - glyph.minY) * scale);
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                Vector2 uvLeft = Vector2.Lerp(glyph.uvBottomLeft, glyph.uvTopLeft, v);
                Vector2 uvRight = Vector2.Lerp(glyph.uvBottomRight, glyph.uvTopRight, v);
                int row = (bottom + y) * _width + left;
                for (int x = 0; x < width; x++)
                {
                    Vector2 uv = Vector2.Lerp(uvLeft, uvRight, (x + 0.5f) / width);
                    int ax = Mathf.Clamp((int)(uv.x * atlasWidth), 0, atlasWidth - 1);
                    int ay = Mathf.Clamp((int)(uv.y * atlasHeight), 0, atlasHeight - 1);
                    _ink[row + x] = (byte)Mathf.Max(_ink[row + x], atlas[ay * atlasWidth + ax].a);
                }
            }
        }

        internal void BurnInto(Texture2D frame)
        {
            NativeArray<Color32> pixels = frame.GetRawTextureData<Color32>();
            int bottom = frame.height - _margin - _height;
            for (int y = 0; y < _height; y++)
            {
                int row = (bottom + y) * frame.width + _margin;
                for (int x = 0; x < _width; x++)
                {
                    int ink = _ink[y * _width + x];
                    Color32 background = pixels[row + x];
                    // White glyphs over a translucent black backing, composited into the same frame.
                    int weight = (255 - ink) * 75;
                    pixels[row + x] = new Color32(
                        (byte)(ink + background.r * weight / 65025),
                        (byte)(ink + background.g * weight / 65025),
                        (byte)(ink + background.b * weight / 65025), 255);
                }
            }
        }
    }
}
